using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using SDG.Unturned;
using UnityEngine;

namespace AtelierClothingClient.MapSystem.UI
{
    public class Minimap3DRenderer
    {
        private const float WorldToMini = 0.1f;
        private const float BaseY = -5000f;
        private const int MiniLayer = 30;

        private static readonly string[] BuildingWhitelist =
        {
            "house", "building", "apt", "apartment", "shop", "store", "market", "mall",
            "garage", "hangar", "warehouse", "shed", "barn", "cabin", "cottage", "shack",
            "office", "bank", "police", "hospital", "clinic", "firestation", "motel",
            "hotel", "diner", "cafe", "restaurant", "factory", "mill", "bunker", "hut",
            "villa", "church", "school", "depot", "station", "pharmacy", "gas_station",
            "bina", "ev", "dukkan", "magaza", "hastane", "karakol", "apartman", "depo",
            "fabrika", "belediye", "galeri"
        };

        private static readonly string[] BuildingBlacklist =
        {
            "tree", "pine", "birch", "oak", "maple", "palm", "bush", "shrub", "grass",
            "rock", "stone", "boulder", "cliff", "hill", "terrain", "ground", "mound",
            "slope", "dirt", "sand", "island", "road", "curb", "sidewalk", "crosswalk",
            "rail", "fence", "railing", "guardrail", "sign", "lamp", "streetlight", "hydrant",
            "trash", "bin", "bench", "cone", "barrel", "wreck", "debris", "rubble", "crate",
            "pallet", "decal", "water", "particle", "effect", "trigger", "mailbox", "flower",
            "fern", "powerline", "telephone", "bridge", "overpass", "underpass", "tunnel",
            "pier", "dock", "runway", "parking", "clip", "nav", "volume", "occlusion"
        };

        private GameObject _sceneRoot;
        private Camera _cam;
        private RenderTexture _rt;
        private Material _groundMat;
        private Material _buildingMat;
        private Material _routeMat;
        private Transform _groundQuadTr;
        private Mesh _routeMesh;

        private readonly List<GameObject> _buildingChunkObjs = new List<GameObject>();
        private readonly List<Mesh> _allocatedMeshes = new List<Mesh>();
        private readonly List<Vector3> _routeMiniPoints = new List<Vector3>();

        private float _mapSize = 2048f;
        private float _offX;
        private float _offZ;
        private float _smoothedHeading;
        private bool _hasHeading;

        public RenderTexture OutputTexture => _rt;
        public bool IsReady => _sceneRoot != null && _cam != null && _rt != null;

        public void EnsureInitialized(Texture mapTexture, Color oceanColor, float mapSize, float offX, float offZ)
        {
            _mapSize = Mathf.Max(512f, mapSize);
            _offX = offX;
            _offZ = offZ;

            if (_sceneRoot == null)
            {
                _sceneRoot = new GameObject("_AtelierMinimap3DScene");
                UnityEngine.Object.DontDestroyOnLoad(_sceneRoot);
                _sceneRoot.transform.position = Vector3.zero;

                _rt = new RenderTexture(512, 368, 16, RenderTextureFormat.ARGB32);
                _rt.antiAliasing = 2;
                _rt.Create();

                GameObject camGo = new GameObject("Mini3DCamera");
                camGo.transform.SetParent(_sceneRoot.transform, false);
                _cam = camGo.AddComponent<Camera>();
                _cam.enabled = false;
                _cam.targetTexture = _rt;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.cullingMask = 1 << MiniLayer;
                _cam.fieldOfView = 42f;
                _cam.nearClipPlane = 0.3f;
                _cam.farClipPlane = 450f;
                _cam.useOcclusionCulling = false;

                Shader spriteShader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default") ?? Shader.Find("Unlit/Texture");

                _groundMat = new Material(spriteShader) { color = Color.white, renderQueue = 2000 };
                _buildingMat = new Material(spriteShader) { color = Color.white, renderQueue = 3001 };
                _routeMat = new Material(spriteShader) { color = Color.white, renderQueue = 3002 };

                CreateGroundQuad();
                CreateRouteMeshObject();
            }

            if (_cam != null) _cam.backgroundColor = oceanColor;
            if (_groundMat != null && mapTexture != null) _groundMat.mainTexture = mapTexture;

            if (_groundQuadTr != null)
            {
                float miniMapSize = _mapSize * WorldToMini;
                _groundQuadTr.localScale = new Vector3(miniMapSize, 1f, miniMapSize);
            }
        }

        private void CreateGroundQuad()
        {
            GameObject go = new GameObject("Mini3DGround");
            go.layer = MiniLayer;
            go.transform.SetParent(_sceneRoot.transform, false);
            go.transform.position = new Vector3(0f, BaseY, 0f);
            _groundQuadTr = go.transform;

            Mesh m = new Mesh();
            m.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f,  0.5f),
                new Vector3( 0.5f, 0f,  0.5f),
                new Vector3( 0.5f, 0f, -0.5f)
            };
            m.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f)
            };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            _allocatedMeshes.Add(m);

            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _groundMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private void CreateRouteMeshObject()
        {
            GameObject go = new GameObject("Mini3DRoute");
            go.layer = MiniLayer;
            go.transform.SetParent(_sceneRoot.transform, false);
            go.transform.position = Vector3.zero;

            _routeMesh = new Mesh();
            _allocatedMeshes.Add(_routeMesh);

            go.AddComponent<MeshFilter>().sharedMesh = _routeMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _routeMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        public Vector3 WorldXZToMini(Vector2 worldXZ, float heightOffset = 0f)
        {
            return new Vector3(
                (worldXZ.x + _offX) * WorldToMini,
                BaseY + heightOffset,
                (worldXZ.y + _offZ) * WorldToMini);
        }

        public void UpdateRoute(List<Vector2> normalizedPoints)
        {
            if (_routeMesh == null) return;
            _routeMesh.Clear();
            if (normalizedPoints == null || normalizedPoints.Count < 2) return;

            _routeMiniPoints.Clear();
            float halfMini = _mapSize * 0.5f * WorldToMini;
            for (int i = 0; i < normalizedPoints.Count; i++)
            {
                Vector2 np = normalizedPoints[i];
                Vector3 mp = new Vector3(
                    (np.x - 0.5f) * 2f * halfMini,
                    BaseY + 0.18f,
                    (np.y - 0.5f) * 2f * halfMini);
                if (_routeMiniPoints.Count == 0 || (_routeMiniPoints[_routeMiniPoints.Count - 1] - mp).sqrMagnitude > 0.02f)
                    _routeMiniPoints.Add(mp);
            }

            if (_routeMiniPoints.Count < 2) return;

            int segs = _routeMiniPoints.Count - 1;
            List<Vector3> verts = new List<Vector3>(segs * 4);
            List<Vector2> uvs = new List<Vector2>(segs * 4);
            List<Color32> cols = new List<Color32>(segs * 4);
            List<int> tris = new List<int>(segs * 6);

            const float halfW = 0.30f;
            Color32 routeCol = new Color32(204, 86, 255, 250);

            for (int i = 0; i < segs; i++)
            {
                Vector3 a = _routeMiniPoints[i];
                Vector3 b = _routeMiniPoints[i + 1];
                Vector3 dir = b - a;
                dir.y = 0f;
                float len = dir.magnitude;
                if (len < 0.005f) continue;
                dir /= len;

                Vector3 side = new Vector3(-dir.z, 0f, dir.x) * halfW;
                Vector3 capExt = dir * (halfW * 0.50f);

                int idx = verts.Count;
                verts.Add(a - capExt - side);
                verts.Add(a - capExt + side);
                verts.Add(b + capExt + side);
                verts.Add(b + capExt - side);

                uvs.Add(Vector2.zero); uvs.Add(Vector2.zero); uvs.Add(Vector2.zero); uvs.Add(Vector2.zero);
                cols.Add(routeCol); cols.Add(routeCol); cols.Add(routeCol); cols.Add(routeCol);

                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
            }

            _routeMesh.SetVertices(verts);
            _routeMesh.SetUVs(0, uvs);
            _routeMesh.SetColors(cols);
            _routeMesh.SetTriangles(tris, 0);
            _routeMesh.RecalculateNormals();
            _routeMesh.RecalculateBounds();
        }

        public void RebuildBuildingsFromLevel()
        {
            ClearBuildingChunks();
            if (_sceneRoot == null) return;

            try
            {
                Type loType = typeof(LevelObjects);
                PropertyInfo pObjects = loType.GetProperty("objects", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                FieldInfo fObjects = loType.GetField("objects", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                                  ?? loType.GetField("_objects", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                Array gridArr = (pObjects != null ? pObjects.GetValue(null, null) : fObjects?.GetValue(null)) as Array;
                if (gridArr == null || gridArr.Rank != 2) return;

                List<Vector3> verts = new List<Vector3>(16000);
                List<Vector2> uvs = new List<Vector2>(16000);
                List<Color32> cols = new List<Color32>(16000);
                List<int> tris = new List<int>(24000);

                int len0 = gridArr.GetLength(0), len1 = gridArr.GetLength(1);
                for (int rx = 0; rx < len0; rx++)
                {
                    for (int ry = 0; ry < len1; ry++)
                    {
                        IEnumerable regionList = gridArr.GetValue(rx, ry) as IEnumerable;
                        if (regionList == null) continue;

                        foreach (object lvlObj in regionList)
                        {
                            if (lvlObj == null) continue;
                            if (!TryExtractBuildingBox(lvlObj, out Vector3 worldCenter, out Vector3 worldSize, out float yawDeg))
                                continue;

                            Vector3 miniPos = new Vector3(
                                (worldCenter.x + _offX) * WorldToMini,
                                BaseY,
                                (worldCenter.z + _offZ) * WorldToMini);

                            Vector3 miniSize = new Vector3(
                                worldSize.x * WorldToMini,
                                Mathf.Clamp(worldSize.y, 3.5f, 26f) * WorldToMini,
                                worldSize.z * WorldToMini);

                            if (verts.Count + 24 >= 60000)
                                FlushBuildingChunk(verts, uvs, cols, tris);

                            AppendBoxToMesh(verts, uvs, cols, tris, miniPos, miniSize, yawDeg);
                        }
                    }
                }

                if (verts.Count > 0)
                    FlushBuildingChunk(verts, uvs, cols, tris);
            }
            catch { }
        }

        private void FlushBuildingChunk(List<Vector3> verts, List<Vector2> uvs, List<Color32> cols, List<int> tris)
        {
            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetColors(cols);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            _allocatedMeshes.Add(m);

            GameObject go = new GameObject($"Mini3DBuildings_{_buildingChunkObjs.Count}");
            go.layer = MiniLayer;
            go.transform.SetParent(_sceneRoot.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _buildingMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _buildingChunkObjs.Add(go);

            verts.Clear();
            uvs.Clear();
            cols.Clear();
            tris.Clear();
        }

        private static void AppendBoxToMesh(List<Vector3> verts, List<Vector2> uvs, List<Color32> cols, List<int> tris, Vector3 baseCenter, Vector3 size, float yawDeg)
        {
            float hx = size.x * 0.5f;
            float hz = size.z * 0.5f;
            float h = size.y;
            Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);

            Vector3 p0 = baseCenter + rot * new Vector3(-hx, 0f, -hz);
            Vector3 p1 = baseCenter + rot * new Vector3( hx, 0f, -hz);
            Vector3 p2 = baseCenter + rot * new Vector3( hx, 0f,  hz);
            Vector3 p3 = baseCenter + rot * new Vector3(-hx, 0f,  hz);

            Vector3 t0 = p0 + Vector3.up * h;
            Vector3 t1 = p1 + Vector3.up * h;
            Vector3 t2 = p2 + Vector3.up * h;
            Vector3 t3 = p3 + Vector3.up * h;

            Color32 roofCol = new Color32(76, 102, 142, 180);
            Color32 sideA   = new Color32(48, 66, 94, 180);
            Color32 sideB   = new Color32(32, 44, 64, 180);

            AddQuad(verts, uvs, cols, tris, t0, t3, t2, t1, roofCol);
            AddQuad(verts, uvs, cols, tris, p0, t0, t1, p1, sideB);
            AddQuad(verts, uvs, cols, tris, p2, t2, t3, p3, sideB);
            AddQuad(verts, uvs, cols, tris, p3, t3, t0, p0, sideA);
            AddQuad(verts, uvs, cols, tris, p1, t1, t2, p2, sideA);
        }

        private static void AddQuad(List<Vector3> verts, List<Vector2> uvs, List<Color32> cols, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 col)
        {
            int idx = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            uvs.Add(Vector2.zero); uvs.Add(Vector2.zero); uvs.Add(Vector2.zero); uvs.Add(Vector2.zero);
            cols.Add(col); cols.Add(col); cols.Add(col); cols.Add(col);
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
        }

        private static bool IsBuildingAssetName(string lower)
        {
            for (int i = 0; i < BuildingBlacklist.Length; i++)
                if (lower.Contains(BuildingBlacklist[i])) return false;

            for (int i = 0; i < BuildingWhitelist.Length; i++)
                if (lower.Contains(BuildingWhitelist[i])) return true;

            return false;
        }

        private bool TryExtractBuildingBox(object lvlObj, out Vector3 worldCenter, out Vector3 worldSize, out float yawDeg)
        {
            worldCenter = Vector3.zero;
            worldSize = Vector3.zero;
            yawDeg = 0f;

            try
            {
                Type t = lvlObj.GetType();
                PropertyInfo pAsset = t.GetProperty("asset", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                FieldInfo fAsset = t.GetField("asset", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                                ?? t.GetField("_asset", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                object assetObj = pAsset != null ? pAsset.GetValue(lvlObj, null) : fAsset?.GetValue(lvlObj);
                if (assetObj == null) return false;

                Type at = assetObj.GetType();
                string objName = ReadStringMember(at, assetObj, "objectName");
                string assetName = ReadStringMember(at, assetObj, "name");
                string friendly = ReadStringMember(at, assetObj, "FriendlyName");
                string lower = $"{objName} {assetName} {friendly}".ToLowerInvariant();

                if (!IsBuildingAssetName(lower)) return false;

                PropertyInfo pTr = t.GetProperty("transform", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                FieldInfo fTr = t.GetField("transform", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                             ?? t.GetField("_transform", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                Transform tr = (pTr != null ? pTr.GetValue(lvlObj, null) : fTr?.GetValue(lvlObj)) as Transform;
                if (tr == null) return false;

                Bounds localBounds = default(Bounds);
                bool hasBounds = false;
                Matrix4x4 worldToRoot = tr.worldToLocalMatrix;

                MeshFilter[] filters = tr.GetComponentsInChildren<MeshFilter>(true);
                if (filters == null || filters.Length == 0) return false;

                for (int i = 0; i < filters.Length; i++)
                {
                    MeshFilter mf = filters[i];
                    if (mf == null || mf.sharedMesh == null) continue;
                    MeshRenderer mr = mf.GetComponent<MeshRenderer>();
                    if (mr != null && !mr.enabled) continue;
                    EncapsulateLocalBounds(ref localBounds, ref hasBounds, worldToRoot * mf.transform.localToWorldMatrix, mf.sharedMesh.bounds);
                }

                if (!hasBounds) return false;

                Vector3 sc = tr.lossyScale;
                worldSize = new Vector3(
                    Mathf.Abs(localBounds.size.x * sc.x),
                    Mathf.Abs(localBounds.size.y * sc.y),
                    Mathf.Abs(localBounds.size.z * sc.z));

                // Sadece gerçek bina boyutları: 4m - 44m arası, yüksekliği 3.2m - 36m arası
                if (worldSize.x < 4.0f || worldSize.z < 4.0f || worldSize.y < 3.2f) return false;
                if (worldSize.x > 44f || worldSize.z > 44f || worldSize.y > 38f) return false;

                float aspect = Mathf.Max(worldSize.x, worldSize.z) / Mathf.Max(0.1f, Mathf.Min(worldSize.x, worldSize.z));
                if (aspect > 4.2f) return false;

                worldCenter = tr.TransformPoint(localBounds.center);
                yawDeg = tr.eulerAngles.y;
                return true;
            }
            catch { return false; }
        }

        private static void EncapsulateLocalBounds(ref Bounds localBounds, ref bool hasBounds, Matrix4x4 childToRoot, Bounds mb)
        {
            Vector3 c = childToRoot.MultiplyPoint3x4(mb.center);
            Vector3 e = mb.extents;
            Vector3 ax = childToRoot.MultiplyVector(new Vector3(e.x, 0f, 0f));
            Vector3 ay = childToRoot.MultiplyVector(new Vector3(0f, e.y, 0f));
            Vector3 az = childToRoot.MultiplyVector(new Vector3(0f, 0f, e.z));
            Vector3 ext = new Vector3(
                Mathf.Abs(ax.x) + Mathf.Abs(ay.x) + Mathf.Abs(az.x),
                Mathf.Abs(ax.y) + Mathf.Abs(ay.y) + Mathf.Abs(az.y),
                Mathf.Abs(ax.z) + Mathf.Abs(ay.z) + Mathf.Abs(az.z));

            Bounds rootChildBounds = new Bounds(c, ext * 2f);
            if (!hasBounds) { localBounds = rootChildBounds; hasBounds = true; }
            else localBounds.Encapsulate(rootChildBounds);
        }

        private static string ReadStringMember(Type t, object obj, string memberName)
        {
            PropertyInfo p = t.GetProperty(memberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null && p.PropertyType == typeof(string)) return (p.GetValue(obj, null) as string) ?? "";
            FieldInfo f = t.GetField(memberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null && f.FieldType == typeof(string)) return (f.GetValue(obj) as string) ?? "";
            return "";
        }

        public void RenderFrame(Vector2 playerWorldXZ, float playerYawDeg, float speedMps, bool isInVehicle)
        {
            if (!IsReady) return;

            if (!_hasHeading)
            {
                _smoothedHeading = playerYawDeg;
                _hasHeading = true;
            }
            else
            {
                _smoothedHeading = Mathf.LerpAngle(_smoothedHeading, playerYawDeg, Mathf.Clamp01(Time.unscaledDeltaTime * 9f));
            }

            Vector3 playerMini = WorldXZToMini(playerWorldXZ, 0f);
            Vector3 fwd = Quaternion.Euler(0f, _smoothedHeading, 0f) * Vector3.forward;

            float speedFactor = isInVehicle ? Mathf.InverseLerp(2f, 30f, speedMps) : 0f;
            float camDist = isInVehicle ? Mathf.Lerp(17f, 27f, speedFactor) : 14.5f;
            float pitchDeg = isInVehicle ? Mathf.Lerp(48f, 41f, speedFactor) : 53f;

            Vector3 lookTarget = playerMini + fwd * (camDist * 0.13f);
            float rad = pitchDeg * Mathf.Deg2Rad;
            Vector3 camPos = lookTarget - fwd * (camDist * Mathf.Cos(rad)) + Vector3.up * (camDist * Mathf.Sin(rad));

            _cam.transform.position = camPos;
            _cam.transform.LookAt(lookTarget, Vector3.up);
            _cam.Render();
        }

        public bool TryProjectWorldXZ(Vector2 worldXZ, out Vector2 viewportUV)
        {
            viewportUV = Vector2.zero;
            if (!IsReady) return false;
            Vector3 vp = _cam.WorldToViewportPoint(WorldXZToMini(worldXZ, 0.02f));
            if (vp.z <= 0.1f) return false;
            viewportUV = new Vector2(vp.x, vp.y);
            return vp.x >= -0.15f && vp.x <= 1.15f && vp.y >= -0.15f && vp.y <= 1.15f;
        }

        private void ClearBuildingChunks()
        {
            for (int i = 0; i < _buildingChunkObjs.Count; i++)
                if (_buildingChunkObjs[i] != null) UnityEngine.Object.Destroy(_buildingChunkObjs[i]);
            _buildingChunkObjs.Clear();
        }

        public void Dispose()
        {
            ClearBuildingChunks();
            for (int i = 0; i < _allocatedMeshes.Count; i++)
                if (_allocatedMeshes[i] != null) UnityEngine.Object.Destroy(_allocatedMeshes[i]);
            _allocatedMeshes.Clear();

            if (_groundMat != null) UnityEngine.Object.Destroy(_groundMat);
            if (_buildingMat != null) UnityEngine.Object.Destroy(_buildingMat);
            if (_routeMat != null) UnityEngine.Object.Destroy(_routeMat);
            if (_rt != null) { _rt.Release(); UnityEngine.Object.Destroy(_rt); _rt = null; }
            if (_sceneRoot != null) UnityEngine.Object.Destroy(_sceneRoot);
            _sceneRoot = null;
            _cam = null;
        }
    }
}
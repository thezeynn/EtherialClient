using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using AtelierClothingClient.RPSystem.Core;
using UnityEngine;

namespace AtelierClothingClient.RPSystem.Character
{
    public class CharStudioRenderer
    {
        public const int StudioLayer = 29;
        public static readonly Vector3 StudioOrigin = new Vector3(0f, -4500f, 0f);

        private GameObject _sceneRoot;
        private Camera _cam;
        private RenderTexture _rt;
        private int _rtWidth;
        private int _rtHeight;

        private Transform _backdropTr;
        private Material _backdropMat;
        private Material _floorMat;
        private Texture2D _backdropTex;
        private Texture2D _floorTex;
        private bool _hasCustomBackground;
        private readonly List<Mesh> _meshes = new List<Mesh>();

        private readonly object _urlLock = new object();
        private byte[] _pendingUrlBytes;
        private string _requestedUrl = "";

        private bool _renderSettingsResolved;
        private PropertyInfo _pFog;
        private PropertyInfo _pAmbientLight;

        public RenderTexture OutputTexture => _rt;
        public bool IsReady => _sceneRoot != null && _cam != null && _rt != null;
        public Transform SceneRoot => _sceneRoot != null ? _sceneRoot.transform : null;

        public void EnsureInitialized(string backgroundUrl = null)
        {
            int targetW = Mathf.Clamp(Screen.width, 960, 1920);
            int targetH = Mathf.Clamp(Screen.height, 540, 1080);

            if (_sceneRoot == null)
            {
                _sceneRoot = new GameObject("_AtelierCharStudioScene");
                UnityEngine.Object.DontDestroyOnLoad(_sceneRoot);
                _sceneRoot.transform.position = StudioOrigin;

                GameObject camGo = new GameObject("StudioCamera");
                camGo.transform.SetParent(_sceneRoot.transform, false);
                _cam = camGo.AddComponent<Camera>();
                _cam.enabled = false;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = new Color(0.045f, 0.056f, 0.084f, 1f);
                _cam.cullingMask = 1 << StudioLayer;
                _cam.fieldOfView = 38f;
                _cam.nearClipPlane = 0.15f;
                _cam.farClipPlane = 30f;
                _cam.useOcclusionCulling = false;

                CreateStudioLights();
                CreateStudioBackdrop();
                CreateStudioFloor();
            }

            if (_rt == null || _rtWidth != targetW || _rtHeight != targetH)
            {
                ReleaseRenderTarget();

                _rtWidth = targetW;
                _rtHeight = targetH;
                _rt = new RenderTexture(_rtWidth, _rtHeight, 24, RenderTextureFormat.ARGB32);
                _rt.antiAliasing = 2;
                _rt.Create();
                _cam.targetTexture = _rt;
            }

            if (!_hasCustomBackground && !string.IsNullOrWhiteSpace(backgroundUrl) && _requestedUrl != backgroundUrl)
            {
                _requestedUrl = backgroundUrl.Trim();
                BeginDownloadBackground(_requestedUrl);
            }

            ApplyPendingUrlImage();
        }

        public void ReleaseRenderTarget()
        {
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null)
            {
                _rt.Release();
                UnityEngine.Object.Destroy(_rt);
                _rt = null;
            }
            _rtWidth = 0;
            _rtHeight = 0;
        }

        private void CreateStudioLights()
        {
            int mask = 1 << StudioLayer;

            Light key = CreateLight("StudioKeyLight", Quaternion.Euler(22f, 24f, 0f), new Color(1.00f, 0.97f, 0.93f), 1.15f, mask);
            Light fill = CreateLight("StudioFillLight", Quaternion.Euler(10f, -52f, 0f), new Color(0.68f, 0.82f, 1.00f), 0.50f, mask);
            Light rim = CreateLight("StudioRimLight", Quaternion.Euler(18f, 152f, 0f), new Color(0.32f, 0.68f, 1.00f), 0.90f, mask);
            key.shadows = LightShadows.None;
            fill.shadows = LightShadows.None;
            rim.shadows = LightShadows.None;
        }

        private Light CreateLight(string name, Quaternion rot, Color col, float intensity, int mask)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_sceneRoot.transform, false);
            go.transform.localRotation = rot;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = col;
            l.intensity = intensity;
            l.cullingMask = mask;
            return l;
        }

        private void CreateStudioBackdrop()
        {
            _backdropTex = TryLoadLocalBackgroundTexture(out _hasCustomBackground) ?? CreateDefaultBackdropTexture(512);
            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Texture");
            _backdropMat = new Material(sh) { color = Color.white, mainTexture = _backdropTex };

            GameObject go = new GameObject("StudioBackdrop");
            go.layer = StudioLayer;
            go.transform.SetParent(_sceneRoot.transform, false);
            _backdropTr = go.transform;

            Mesh m = new Mesh();
            m.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f)
            };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateNormals();
            _meshes.Add(m);

            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _backdropMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private void CreateStudioFloor()
        {
            _floorTex = CreateFloorTexture(256, _hasCustomBackground);
            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Texture");
            _floorMat = new Material(sh) { color = Color.white, mainTexture = _floorTex };

            GameObject go = new GameObject("StudioFloor");
            go.layer = StudioLayer;
            go.transform.SetParent(_sceneRoot.transform, false);
            go.transform.localPosition = new Vector3(0f, 0.004f, 0f);
            go.transform.localScale = new Vector3(2.8f, 1f, 2.8f);

            Mesh m = new Mesh();
            m.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f,  0.5f),
                new Vector3( 0.5f, 0f,  0.5f),
                new Vector3( 0.5f, 0f, -0.5f)
            };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateNormals();
            _meshes.Add(m);

            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _floorMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private void RebuildFloorForCustomState()
        {
            if (_floorMat == null) return;
            Texture2D oldFloor = _floorTex;
            _floorTex = CreateFloorTexture(256, _hasCustomBackground);
            _floorMat.mainTexture = _floorTex;
            if (oldFloor != null) UnityEngine.Object.Destroy(oldFloor);
        }

        private static Texture2D TryLoadLocalBackgroundTexture(out bool loaded)
        {
            loaded = false;
            try
            {
                string dllDir = Path.GetDirectoryName(typeof(CharStudioRenderer).Assembly.Location) ?? "";
                string[] candidates =
                {
                    Path.Combine(dllDir, "StudioBackground.png"),
                    Path.Combine(dllDir, "StudioBackground.jpg"),
                    Path.Combine(dllDir, "StudioBackground.jpeg"),
                    Path.Combine(dllDir, "Textures", "StudioBackground.png"),
                    Path.Combine(dllDir, "Textures", "StudioBackground.jpg")
                };

                for (int i = 0; i < candidates.Length; i++)
                {
                    if (!File.Exists(candidates[i])) continue;
                    byte[] bytes = File.ReadAllBytes(candidates[i]);
                    Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Bilinear;
                    if (RpUiReflectionHelper.LoadImageIntoTexture(tex, bytes, false))
                    {
                        loaded = true;
                        ModuleEntry.LogDebug("Karakter studyo arka plan resmi yuklendi: " + candidates[i]);
                        return tex;
                    }
                    UnityEngine.Object.Destroy(tex);
                }
            }
            catch { }
            return null;
        }

        private void BeginDownloadBackground(string url)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                using (WebClient wc = new WebClient())
                {
                    wc.DownloadDataCompleted += (sender, e) =>
                    {
                        if (e.Cancelled || e.Error != null || e.Result == null || e.Result.Length == 0) return;
                        lock (_urlLock)
                        {
                            _pendingUrlBytes = e.Result;
                        }
                    };
                    wc.DownloadDataAsync(new Uri(url));
                }
            }
            catch { }
        }

        private void ApplyPendingUrlImage()
        {
            byte[] bytes = null;
            lock (_urlLock)
            {
                if (_pendingUrlBytes != null)
                {
                    bytes = _pendingUrlBytes;
                    _pendingUrlBytes = null;
                }
            }
            if (bytes == null) return;

            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            if (RpUiReflectionHelper.LoadImageIntoTexture(tex, bytes, false))
            {
                Texture2D old = _backdropTex;
                _backdropTex = tex;
                _hasCustomBackground = true;
                if (_backdropMat != null) _backdropMat.mainTexture = _backdropTex;
                if (old != null) UnityEngine.Object.Destroy(old);
                RebuildFloorForCustomState();
            }
            else
            {
                UnityEngine.Object.Destroy(tex);
            }
        }

        public void RenderFrame(float distance, float pitchDeg)
        {
            if (!IsReady) return;
            ApplyPendingUrlImage();

            float zoomT = Mathf.InverseLerp(3.55f, 1.45f, distance);
            float focusHeight = Mathf.Lerp(1.00f, 1.86f, zoomT);
            float sideShift = Mathf.Lerp(-0.38f, -0.18f, zoomT);

            Vector3 focusPoint = StudioOrigin + new Vector3(sideShift, focusHeight, 0f);
            Vector3 camDir = Quaternion.Euler(pitchDeg, 0f, 0f) * Vector3.back;
            _cam.transform.position = focusPoint + camDir.normalized * distance;
            _cam.transform.LookAt(focusPoint);

            UpdateBackdropCoverTransform();

            ResolveRenderSettingsReflection();
            bool prevFog = false;
            Color prevAmb = Color.gray;
            try
            {
                if (_pFog != null) { prevFog = (bool)_pFog.GetValue(null, null); _pFog.SetValue(null, false, null); }
                if (_pAmbientLight != null) { prevAmb = (Color)_pAmbientLight.GetValue(null, null); _pAmbientLight.SetValue(null, new Color(0.42f, 0.45f, 0.52f, 1f), null); }
            }
            catch { }

            _cam.Render();

            try
            {
                if (_pFog != null) _pFog.SetValue(null, prevFog, null);
                if (_pAmbientLight != null) _pAmbientLight.SetValue(null, prevAmb, null);
            }
            catch { }
        }

        private void UpdateBackdropCoverTransform()
        {
            if (_backdropTr == null || _cam == null || _backdropTex == null) return;

            const float bgDist = 14f;
            _backdropTr.position = _cam.transform.position + _cam.transform.forward * bgDist;
            _backdropTr.rotation = _cam.transform.rotation;

            float frustumH = 2f * bgDist * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float camAspect = _rtWidth / (float)Mathf.Max(1, _rtHeight);
            float frustumW = frustumH * camAspect;
            float imgAspect = _backdropTex.width / (float)Mathf.Max(1, _backdropTex.height);

            float sx, sy;
            if (imgAspect > camAspect)
            {
                sy = frustumH * 1.02f;
                sx = sy * imgAspect;
            }
            else
            {
                sx = frustumW * 1.02f;
                sy = sx / Mathf.Max(0.01f, imgAspect);
            }
            _backdropTr.localScale = new Vector3(sx, sy, 1f);
        }

        private void ResolveRenderSettingsReflection()
        {
            if (_renderSettingsResolved) return;
            _renderSettingsResolved = true;
            Type tRs = RpUiReflectionHelper.FindType("UnityEngine.RenderSettings");
            if (tRs != null)
            {
                BindingFlags stat = BindingFlags.Public | BindingFlags.Static;
                _pFog = tRs.GetProperty("fog", stat);
                _pAmbientLight = tRs.GetProperty("ambientLight", stat);
            }
        }

        private static Texture2D CreateDefaultBackdropTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[size * size];

            Color edge = new Color(0.036f, 0.044f, 0.068f, 1f);
            Color mid = new Color(0.078f, 0.105f, 0.165f, 1f);
            Color glow = new Color(0.140f, 0.240f, 0.410f, 1f);
            Vector2 spotCenter = new Vector2(0.56f, 0.54f);

            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)(size - 1);
                    float d = Vector2.Distance(new Vector2(nx, ny), spotCenter);
                    float spot = Mathf.Clamp01(1f - d * 1.45f);
                    spot = spot * spot;

                    float vig = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.5f)) * 1.15f);
                    Color c = Color.Lerp(edge, mid, vig);
                    c = Color.Lerp(c, glow, spot * 0.65f);
                    px[y * size + x] = c;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D CreateFloorTexture(int size, bool softShadowOnly)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[size * size];

            Color centerCol = softShadowOnly
                ? new Color(0.01f, 0.01f, 0.02f, 0.55f)
                : new Color(0.12f, 0.16f, 0.25f, 0.90f);
            Color ringCol = new Color(0.28f, 0.62f, 0.96f, 0.78f);

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 0.98f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float baseFade = Mathf.Clamp01(1f - (r / 0.86f));
                    baseFade = Mathf.Pow(baseFade, softShadowOnly ? 2.0f : 1.4f);

                    Color c = new Color(centerCol.r, centerCol.g, centerCol.b, centerCol.a * baseFade);
                    if (!softShadowOnly)
                    {
                        float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.66f) * 32f);
                        c = Color.Lerp(c, ringCol, ring * 0.85f);
                        c.a = Mathf.Max(c.a, ring * ringCol.a);
                    }
                    px[y * size + x] = c;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        public void Dispose()
        {
            for (int i = 0; i < _meshes.Count; i++)
                if (_meshes[i] != null) UnityEngine.Object.Destroy(_meshes[i]);
            _meshes.Clear();

            if (_backdropMat != null) UnityEngine.Object.Destroy(_backdropMat);
            if (_floorMat != null) UnityEngine.Object.Destroy(_floorMat);
            if (_backdropTex != null) UnityEngine.Object.Destroy(_backdropTex);
            if (_floorTex != null) UnityEngine.Object.Destroy(_floorTex);

            ReleaseRenderTarget();

            if (_sceneRoot != null)
            {
                UnityEngine.Object.Destroy(_sceneRoot);
                _sceneRoot = null;
            }
            _cam = null;
        }
    }
}
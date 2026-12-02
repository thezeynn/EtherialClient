using System;
using System.Reflection;
using AtelierClothingClient.MapSystem.Roads;
using AtelierClothingClient.MapSystem.UI;
using SDG.Unturned;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.MapSystem.Core
{
    public class RoadPlacementGuard
    {
        private const float BlockRadiusMeters = 10.5f;

        private readonly RoadGraphBuilder _roadBuilder;
        private readonly MapTextureFactory _texFactory;

        private GameObject _warnCanvasObj;
        private GameObject _warnBannerObj;
        private bool _localHooked;

        private bool _refDone;
        private FieldInfo _fBarricadePoint;
        private FieldInfo _fBarricadeValid;
        private FieldInfo _fStructurePoint;
        private FieldInfo _fStructureValid;
        private MethodInfo _mRaycastAll;
        private PropertyInfo _pHitTransform;
        private PropertyInfo _pHitPoint;

        public RoadPlacementGuard(RoadGraphBuilder roadBuilder, MapTextureFactory texFactory)
        {
            _roadBuilder = roadBuilder;
            _texFactory = texFactory;
        }

        public void Initialize()
        {
            EnsureReflection();
            if (!_localHooked)
            {
                _localHooked = true;
                BarricadeManager.onDeployBarricadeRequested += OnLocalDeployBarricade;
                StructureManager.onDeployStructureRequested += OnLocalDeployStructure;
            }
        }

        public void Dispose()
        {
            if (_localHooked)
            {
                _localHooked = false;
                BarricadeManager.onDeployBarricadeRequested -= OnLocalDeployBarricade;
                StructureManager.onDeployStructureRequested -= OnLocalDeployStructure;
            }

            if (_warnCanvasObj != null)
            {
                UnityEngine.Object.Destroy(_warnCanvasObj);
                _warnCanvasObj = null;
                _warnBannerObj = null;
            }
        }

        public void UpdateGuard(Player localPlayer, bool uiBlockingOpen)
        {
            if (localPlayer == null || uiBlockingOpen || !_roadBuilder.IsBuilt)
            {
                SetWarningVisible(false);
                return;
            }

            if (localPlayer.channel != null && localPlayer.channel.owner != null && localPlayer.channel.owner.isAdmin)
            {
                SetWarningVisible(false);
                return;
            }

            Useable u = localPlayer.equipment != null ? localPlayer.equipment.useable : null;
            if (u == null)
            {
                SetWarningVisible(false);
                return;
            }

            bool isBarricade = u is UseableBarricade;
            bool isStructure = u is UseableStructure;
            if (!isBarricade && !isStructure)
            {
                SetWarningVisible(false);
                return;
            }

            Vector3 aimPoint = Vector3.zero;
            bool hasPoint = TryReadUseablePoint(u, isBarricade, out aimPoint);

            if (!hasPoint)
                hasPoint = TryRaycastAimPoint(localPlayer, out aimPoint);

            bool blocked = hasPoint && IsNearRoad(aimPoint);
            if (!blocked && TryRaycastHitRoadObject(localPlayer))
                blocked = true;

            if (blocked)
            {
                InvalidateUseablePreview(u, isBarricade);
                SetWarningVisible(true);
            }
            else
            {
                SetWarningVisible(false);
            }
        }

        private bool IsNearRoad(Vector3 worldPos)
        {
            return _roadBuilder.TryFindNearestRoadProjection(
                new Vector2(worldPos.x, worldPos.z),
                BlockRadiusMeters,
                false,
                out _, out _, out _, out _);
        }

        private static bool IsRoadTransformName(Transform hit)
        {
            Transform cur = hit;
            for (int d = 0; cur != null && d < 6; d++)
            {
                string n = cur.name.ToLowerInvariant();
                if (n.Contains("road") || n.Contains("crosswalk") || n.Contains("intersection") ||
                    n.Contains("bridge") || n.Contains("highway") || n.Contains("asphalt") ||
                    n.Contains("pavement") || n.Contains("sidewalk") || n.Contains("curb"))
                    return true;
                cur = cur.parent;
            }
            return false;
        }

        private void OnLocalDeployBarricade(
            Barricade barricade,
            ItemBarricadeAsset asset,
            Transform hit,
            ref Vector3 point,
            ref float angle_x,
            ref float angle_y,
            ref float angle_z,
            ref ulong owner,
            ref ulong group,
            ref bool shouldAllow)
        {
            if (!Provider.isServer || !shouldAllow || !_roadBuilder.IsBuilt) return;
            Player lp = Player.LocalPlayer;
            if (lp != null && lp.channel != null && lp.channel.owner != null && lp.channel.owner.isAdmin) return;

            if ((hit != null && IsRoadTransformName(hit)) || IsNearRoad(point))
            {
                shouldAllow = false;
                SetWarningVisible(true);
            }
        }

        private void OnLocalDeployStructure(
            Structure structure,
            ItemStructureAsset asset,
            ref Vector3 point,
            ref float angle_x,
            ref float angle_y,
            ref float angle_z,
            ref ulong owner,
            ref ulong group,
            ref bool shouldAllow)
        {
            if (!Provider.isServer || !shouldAllow || !_roadBuilder.IsBuilt) return;
            Player lp = Player.LocalPlayer;
            if (lp != null && lp.channel != null && lp.channel.owner != null && lp.channel.owner.isAdmin) return;

            if (IsNearRoad(point))
            {
                shouldAllow = false;
                SetWarningVisible(true);
            }
        }

        private void EnsureReflection()
        {
            if (_refDone) return;
            _refDone = true;

            BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            Type tb = typeof(UseableBarricade);
            _fBarricadePoint = tb.GetField("point", f) ?? tb.GetField("pendingPosition", f);
            _fBarricadeValid = tb.GetField("isValid", f) ?? tb.GetField("isPlacementValid", f);

            Type ts = typeof(UseableStructure);
            _fStructurePoint = ts.GetField("point", f) ?? ts.GetField("pendingPosition", f);
            _fStructureValid = ts.GetField("isValid", f) ?? ts.GetField("isPlacementValid", f);

            Type tPhys = MapReflectionHelper.FindType("UnityEngine.Physics");
            if (tPhys != null)
                _mRaycastAll = tPhys.GetMethod("RaycastAll", new[] { typeof(Vector3), typeof(Vector3), typeof(float), typeof(int) });

            Type tHit = MapReflectionHelper.FindType("UnityEngine.RaycastHit");
            if (tHit != null)
            {
                _pHitTransform = tHit.GetProperty("transform");
                _pHitPoint = tHit.GetProperty("point");
            }
        }

        private bool TryReadUseablePoint(Useable u, bool isBarricade, out Vector3 pt)
        {
            pt = Vector3.zero;
            try
            {
                FieldInfo f = isBarricade ? _fBarricadePoint : _fStructurePoint;
                if (f != null && f.GetValue(u) is Vector3 v)
                {
                    pt = v;
                    return v.sqrMagnitude > 0.01f;
                }
            }
            catch { }
            return false;
        }

        private void InvalidateUseablePreview(Useable u, bool isBarricade)
        {
            try
            {
                FieldInfo f = isBarricade ? _fBarricadeValid : _fStructureValid;
                if (f != null) f.SetValue(u, false);
            }
            catch { }
        }

        private bool TryRaycastAimPoint(Player localPlayer, out Vector3 hitPt)
        {
            hitPt = Vector3.zero;
            if (_mRaycastAll == null || _pHitPoint == null || localPlayer.look == null || localPlayer.look.aim == null)
                return false;

            try
            {
                Transform aim = localPlayer.look.aim;
                Array hits = _mRaycastAll.Invoke(null, new object[] { aim.position, aim.forward, 12f, RayMasks.BLOCK_BARRICADE }) as Array;
                if (hits == null || hits.Length == 0) return false;
                hitPt = (Vector3)_pHitPoint.GetValue(hits.GetValue(0), null);
                return true;
            }
            catch { return false; }
        }

        private bool TryRaycastHitRoadObject(Player localPlayer)
        {
            if (_mRaycastAll == null || _pHitTransform == null || localPlayer.look == null || localPlayer.look.aim == null)
                return false;

            try
            {
                Transform aim = localPlayer.look.aim;
                Array hits = _mRaycastAll.Invoke(null, new object[] { aim.position, aim.forward, 12f, RayMasks.BLOCK_BARRICADE }) as Array;
                if (hits == null || hits.Length == 0) return false;

                for (int i = 0; i < hits.Length; i++)
                {
                    Transform tr = _pHitTransform.GetValue(hits.GetValue(i), null) as Transform;
                    if (tr != null && IsRoadTransformName(tr))
                        return true;
                }
            }
            catch { }
            return false;
        }

        private void SetWarningVisible(bool show)
        {
            if (show && _warnCanvasObj == null)
                BuildWarningUI();

            if (_warnBannerObj != null && _warnBannerObj.activeSelf != show)
                _warnBannerObj.SetActive(show);
        }

        private void BuildWarningUI()
        {
            _texFactory.EnsureBuilt();
            object font = MapReflectionHelper.ResolveBuiltinFont();

            _warnCanvasObj = new GameObject("_AtelierRoadGuardCanvas", typeof(RectTransform), typeof(CanvasScaler));
            UnityEngine.Object.DontDestroyOnLoad(_warnCanvasObj);
            MapReflectionHelper.ConfigureOverlayCanvas(_warnCanvasObj, 185);

            CanvasScaler scaler = _warnCanvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject box = new GameObject("RoadGuardBanner", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(_warnCanvasObj.transform, false);
            RectTransform rt = box.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 128f);
            rt.sizeDelta = new Vector2(440f, 38f);

            Image bg = box.GetComponent<Image>();
            bg.sprite = _texFactory.RoundedFill;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.28f, 0.06f, 0.08f, 0.92f);
            bg.raycastTarget = false;

            GameObject border = new GameObject("Border", typeof(RectTransform), typeof(Image));
            border.transform.SetParent(box.transform, false);
            MapUIBuilder.StretchFull(border.GetComponent<RectTransform>());
            Image bImg = border.GetComponent<Image>();
            bImg.sprite = _texFactory.RoundedBorder;
            bImg.type = Image.Type.Sliced;
            bImg.color = new Color(0.96f, 0.24f, 0.28f, 0.85f);
            bImg.raycastTarget = false;

            Text txt = MapUIBuilder.CreateText("Txt_Warn", box.transform, font, "⚠  Yollara ve yol objelerine yapı/eşya yerleştirilemez!", 12, MapFontStyle.Bold, MapTextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.88f));
            MapUIBuilder.StretchFull(txt.rectTransform, 10f);

            box.SetActive(false);
            _warnBannerObj = box;
        }
    }
}
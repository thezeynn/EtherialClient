using System;
using System.Collections.Generic;
using AtelierClothingClient.MapSystem.Core;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.MapSystem.UI
{
    public class MapUIReferences
    {
        public GameObject RootObj;
        public Component RootCanvas;

        // Tam Ekran Harita
        public GameObject FullscreenPanel;
        public Image FullscreenBgImage;
        public Image ViewportBgImage;
        public RectTransform MapViewportRt;
        public RectTransform MapContentRt;
        public Image MapBgImage;
        public UIRouteLineRenderer FullRouteRenderer;

        public RectTransform LayerZones;
        public RectTransform LayerCities;
        public RectTransform LayerBlips;
        public RectTransform PersonalCarMarker;
        public RectTransform GpsTargetMarker;
        public RectTransform PlayerArrowMarker;

        public RectTransform TopBarRt;
        public RectTransform LeftSidebarRt;
        public RectTransform RightSidebarRt;
        public RectTransform BottomLeftRt;
        public RectTransform BottomCenterRt;
        public RectTransform BottomRightRt;

        public Text TxtOnline;
        public Text TxtTopZoom;
        public Text TxtLeftCount;
        public InputField SearchInput;
        public Text TxtPlayerCoords;
        public Text TxtActiveGps;

        public Text TxtInfoCategory;
        public Text TxtInfoTitle;
        public Text TxtInfoDistance;
        public Text TxtInfoEta;
        public Text TxtInfoStatus;
        public Text TxtInfoDesc;
        public Image ImgInfoAccentBar;

        public Button BtnToggleZones;
        public Image ImgToggleZonesBg;
        public Button BtnToggleMinimap3D;
        public Image ImgToggleMinimap3DBg;
        public Text TxtToggleMinimap3D;
        public readonly Dictionary<string, Image> FilterTabBgs = new Dictionary<string, Image>();

        public Transform LeftListContent;

        // Minimap HUD (Hem 2D hem 3D destekli)
        public GameObject MinimapPanel;
        public Image MinimapMaskBg;

        public GameObject Minimap2DContentObj;
        public GameObject Minimap2DArrowObj;
        public RectTransform MinimapContentRt;
        public Image MinimapBgImage;
        public UIRouteLineRenderer MiniRouteRenderer;
        public RectTransform MiniLayerCities;
        public RectTransform MiniLayerBlips;
        public RectTransform MiniPersonalCarMarker;
        public RectTransform MiniGpsTargetMarker;
        public RectTransform MiniPlayerArrowRt;

        public GameObject Minimap3DViewObj;
        public RawImage Minimap3DRawImage;
        public GameObject Minimap3DOverlayObj;
        public RectTransform Mini3DCities;
        public RectTransform Mini3DBlips;
        public RectTransform Mini3DPersonalCar;
        public RectTransform Mini3DGpsTarget;
        public RectTransform Mini3DPlayerArrow;

        public Text TxtMiniDist;
        public Text TxtMiniZone;

        // Minimap Üstü Turn-by-Turn GPS Yönlendirme Kutusu
        public GameObject NavTurnBannerObj;
        public Image ImgNavTurnIcon;
        public Text TxtNavTurn;
    }

    public static class MapUIBuilder
    {
        private static readonly Color ColGlassDark = new Color(0.045f, 0.058f, 0.088f, 0.91f);
        private static readonly Color ColGlassCard = new Color(0.075f, 0.095f, 0.140f, 0.93f);
        private static readonly Color ColBorderHair = new Color(1f, 1f, 1f, 0.09f);
        private static readonly Color ColAccentCyan = new Color(0.14f, 0.68f, 0.88f, 1f);
        private static readonly Color ColMutedText = new Color(0.56f, 0.64f, 0.75f, 1f);

        public static MapUIReferences Build(
            MapTextureFactory tex,
            object font,
            Action onClose,
            Action onZoomIn,
            Action onZoomOut,
            Action onFocusPlayer,
            Action onToggleZones,
            Action onToggleMinimap3D,
            Action onStartGps,
            Action onClearGps,
            Action<string> onFilterSelected,
            Action<string> onSearchChanged,
            Action onPersonalCarClicked,
            Action onOpenFromMinimap)
        {
            tex.EnsureBuilt();
            MapUIReferences refs = new MapUIReferences();

            GameObject root = new GameObject("_AtelierClientMapCanvas", typeof(RectTransform), typeof(CanvasScaler), typeof(GraphicRaycaster));
            UnityEngine.Object.DontDestroyOnLoad(root);

            refs.RootObj = root;
            refs.RootCanvas = MapReflectionHelper.ConfigureOverlayCanvas(root, 180);

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            BuildMinimap(root.transform, refs, tex, font, onOpenFromMinimap);

            BuildFullscreenMap(root.transform, refs, tex, font,
                onClose, onZoomIn, onZoomOut, onFocusPlayer, onToggleZones,
                onToggleMinimap3D, onStartGps, onClearGps, onFilterSelected, onSearchChanged, onPersonalCarClicked);

            refs.FullscreenPanel.SetActive(false);
            refs.MinimapPanel.SetActive(false);
            return refs;
        }

        private static void BuildMinimap(Transform root, MapUIReferences refs, MapTextureFactory tex, object font, Action onOpenFromMinimap)
        {
            GameObject miniRoot = new GameObject("Panel_Minimap", typeof(RectTransform), typeof(GraphicRaycaster));
            miniRoot.transform.SetParent(root, false);
            MapReflectionHelper.ConfigureOverrideCanvas(miniRoot, 181);
            refs.MinimapPanel = miniRoot;

            RectTransform mRt = miniRoot.GetComponent<RectTransform>();
            mRt.anchorMin = Vector2.zero;
            mRt.anchorMax = Vector2.zero;
            mRt.pivot = Vector2.zero;
            mRt.anchoredPosition = new Vector2(16f, 200f);
            mRt.sizeDelta = new Vector2(260f, 186f);

            GameObject maskGo = new GameObject("MinimapMask", typeof(RectTransform), typeof(Image), typeof(Mask));
            maskGo.transform.SetParent(miniRoot.transform, false);
            StretchFull(maskGo.GetComponent<RectTransform>());
            Image maskBg = maskGo.GetComponent<Image>();
            maskBg.sprite = tex.MiniMask;
            maskBg.color = new Color(0.06f, 0.10f, 0.16f, 1f);
            maskBg.raycastTarget = false;
            maskGo.GetComponent<Mask>().showMaskGraphic = true;
            refs.MinimapMaskBg = maskBg;

            // --- 2D MİNİMAP KATMANI ---
            GameObject mContent = new GameObject("MinimapContent", typeof(RectTransform));
            mContent.transform.SetParent(maskGo.transform, false);
            RectTransform mcRt = mContent.GetComponent<RectTransform>();
            mcRt.anchorMin = new Vector2(0.5f, 0.5f);
            mcRt.anchorMax = new Vector2(0.5f, 0.5f);
            mcRt.pivot = new Vector2(0.5f, 0.5f);
            mcRt.sizeDelta = new Vector2(2040f, 2040f);
            mcRt.anchoredPosition = Vector2.zero;
            refs.Minimap2DContentObj = mContent;
            refs.MinimapContentRt = mcRt;

            GameObject mBg = new GameObject("Img_MiniMapBg", typeof(RectTransform), typeof(Image));
            mBg.transform.SetParent(mcRt, false);
            StretchFull(mBg.GetComponent<RectTransform>());
            Image mBgImg = mBg.GetComponent<Image>();
            mBgImg.raycastTarget = false;
            refs.MinimapBgImage = mBgImg;

            GameObject mRoute = new GameObject("MiniRouteLine", typeof(RectTransform), typeof(UIRouteLineRenderer));
            mRoute.transform.SetParent(mcRt, false);
            StretchFull(mRoute.GetComponent<RectTransform>());
            UIRouteLineRenderer miniRoute = mRoute.GetComponent<UIRouteLineRenderer>();
            miniRoute.raycastTarget = false;
            miniRoute.SetStyle(6.8f);
            refs.MiniRouteRenderer = miniRoute;

            GameObject mCities = new GameObject("MiniLayer_Cities", typeof(RectTransform));
            mCities.transform.SetParent(mcRt, false);
            StretchFull(mCities.GetComponent<RectTransform>());
            refs.MiniLayerCities = mCities.GetComponent<RectTransform>();

            GameObject mBlips = new GameObject("MiniLayer_Blips", typeof(RectTransform));
            mBlips.transform.SetParent(mcRt, false);
            StretchFull(mBlips.GetComponent<RectTransform>());
            refs.MiniLayerBlips = mBlips.GetComponent<RectTransform>();

            GameObject mCar = new GameObject("MiniPersonalCar", typeof(RectTransform), typeof(Image));
            mCar.transform.SetParent(mcRt, false);
            RectTransform mCarRt = mCar.GetComponent<RectTransform>();
            mCarRt.sizeDelta = new Vector2(30f, 30f);
            Image mCarImg = mCar.GetComponent<Image>();
            mCarImg.sprite = tex.PersonalCar;
            mCarImg.raycastTarget = false;
            mCar.SetActive(false);
            refs.MiniPersonalCarMarker = mCarRt;

            GameObject mGps = new GameObject("MiniGpsTarget", typeof(RectTransform), typeof(Image));
            mGps.transform.SetParent(mcRt, false);
            RectTransform mgRt = mGps.GetComponent<RectTransform>();
            mgRt.sizeDelta = new Vector2(42f, 42f);
            mgRt.pivot = new Vector2(0.5f, 44f / 128f);
            Image mgImg = mGps.GetComponent<Image>();
            mgImg.sprite = tex.GpsPin;
            mgImg.raycastTarget = false;
            mGps.SetActive(false);
            refs.MiniGpsTargetMarker = mgRt;

            GameObject pArrow = new GameObject("MinimapCenterArrow", typeof(RectTransform), typeof(Image));
            pArrow.transform.SetParent(maskGo.transform, false);
            RectTransform paRt = pArrow.GetComponent<RectTransform>();
            paRt.anchorMin = new Vector2(0.5f, 0.5f);
            paRt.anchorMax = new Vector2(0.5f, 0.5f);
            paRt.sizeDelta = new Vector2(26f, 26f);
            paRt.anchoredPosition = Vector2.zero;
            Image paImg = pArrow.GetComponent<Image>();
            paImg.sprite = tex.NavArrow;
            paImg.raycastTarget = false;
            refs.Minimap2DArrowObj = pArrow;
            refs.MiniPlayerArrowRt = paRt;

            // --- 3D MİNİMAP KATMANI ---
            GameObject view3d = new GameObject("Minimap3DView", typeof(RectTransform), typeof(RawImage));
            view3d.transform.SetParent(maskGo.transform, false);
            StretchFull(view3d.GetComponent<RectTransform>());
            RawImage raw3d = view3d.GetComponent<RawImage>();
            raw3d.color = Color.white;
            raw3d.raycastTarget = false;
            refs.Minimap3DViewObj = view3d;
            refs.Minimap3DRawImage = raw3d;

            GameObject ov3d = new GameObject("Minimap3DOverlay", typeof(RectTransform));
            ov3d.transform.SetParent(maskGo.transform, false);
            StretchFull(ov3d.GetComponent<RectTransform>());
            refs.Minimap3DOverlayObj = ov3d;

            refs.Mini3DCities = CreateEmptyLayer("Mini3D_Cities", ov3d.transform);
            refs.Mini3DBlips = CreateEmptyLayer("Mini3D_Blips", ov3d.transform);

            GameObject car3d = new GameObject("Mini3D_PersonalCar", typeof(RectTransform), typeof(Image));
            car3d.transform.SetParent(ov3d.transform, false);
            RectTransform c3Rt = car3d.GetComponent<RectTransform>();
            c3Rt.sizeDelta = new Vector2(24f, 24f);
            Image c3Img = car3d.GetComponent<Image>();
            c3Img.sprite = tex.PersonalCar;
            c3Img.raycastTarget = false;
            car3d.SetActive(false);
            refs.Mini3DPersonalCar = c3Rt;

            GameObject gps3d = new GameObject("Mini3D_GpsTarget", typeof(RectTransform), typeof(Image));
            gps3d.transform.SetParent(ov3d.transform, false);
            RectTransform g3Rt = gps3d.GetComponent<RectTransform>();
            g3Rt.sizeDelta = new Vector2(36f, 36f);
            g3Rt.pivot = new Vector2(0.5f, 44f / 128f);
            Image g3Img = gps3d.GetComponent<Image>();
            g3Img.sprite = tex.GpsPin;
            g3Img.raycastTarget = false;
            gps3d.SetActive(false);
            refs.Mini3DGpsTarget = g3Rt;

            GameObject pa3d = new GameObject("Mini3D_PlayerArrow", typeof(RectTransform), typeof(Image));
            pa3d.transform.SetParent(ov3d.transform, false);
            RectTransform pa3Rt = pa3d.GetComponent<RectTransform>();
            pa3Rt.sizeDelta = new Vector2(24f, 24f);
            Image pa3Img = pa3d.GetComponent<Image>();
            pa3Img.sprite = tex.NavArrow;
            pa3Img.raycastTarget = false;
            refs.Mini3DPlayerArrow = pa3Rt;

            // --- ORTAK MİNİMAP YAZI & ÇERÇEVE ---
            Text distTxt = CreateText("Txt_MiniDist", miniRoot.transform, font, "", 13, MapFontStyle.Bold, MapTextAnchor.UpperLeft, Color.white);
            RectTransform dtRt = distTxt.rectTransform;
            dtRt.anchorMin = new Vector2(0f, 1f);
            dtRt.anchorMax = new Vector2(0f, 1f);
            dtRt.pivot = new Vector2(0f, 1f);
            dtRt.anchoredPosition = new Vector2(12f, -9f);
            dtRt.sizeDelta = new Vector2(120f, 24f);
            AddDropShadow(distTxt.gameObject);
            refs.TxtMiniDist = distTxt;

            Text zoneTxt = CreateText("Txt_MiniZone", miniRoot.transform, font, "", 11, MapFontStyle.Bold, MapTextAnchor.LowerLeft, new Color(0.92f, 0.95f, 1f, 0.94f));
            RectTransform ztRt = zoneTxt.rectTransform;
            ztRt.anchorMin = Vector2.zero;
            ztRt.anchorMax = Vector2.zero;
            ztRt.pivot = Vector2.zero;
            ztRt.anchoredPosition = new Vector2(12f, 8f);
            ztRt.sizeDelta = new Vector2(236f, 20f);
            AddDropShadow(zoneTxt.gameObject);
            refs.TxtMiniZone = zoneTxt;

            GameObject rimGo = new GameObject("MinimapRim", typeof(RectTransform), typeof(Image));
            rimGo.transform.SetParent(miniRoot.transform, false);
            StretchFull(rimGo.GetComponent<RectTransform>());
            Image rimImg = rimGo.GetComponent<Image>();
            rimImg.sprite = tex.MiniRim;
            rimImg.raycastTarget = false;

            GameObject btnGo = new GameObject("Btn_OpenMapHud", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(miniRoot.transform, false);
            StretchFull(btnGo.GetComponent<RectTransform>());
            btnGo.GetComponent<Image>().color = Color.clear;
            Button openBtn = btnGo.GetComponent<Button>();
            openBtn.transition = Selectable.Transition.None;
            openBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            openBtn.onClick.AddListener(() => onOpenFromMinimap?.Invoke());

            // --- MİNİMAP ÜSTÜ TURN-BY-TURN NAVİGASYON KUTUSU ---
            RectTransform navRt = CreateGlassCard("NavTurnBanner", miniRoot.transform, tex, ColGlassDark);
            navRt.GetComponent<Image>().raycastTarget = false;
            navRt.anchorMin = new Vector2(0f, 1f);
            navRt.anchorMax = new Vector2(1f, 1f);
            navRt.pivot = new Vector2(0.5f, 0f);
            navRt.anchoredPosition = new Vector2(0f, 8f);
            navRt.sizeDelta = new Vector2(0f, 34f);

            GameObject navIconGo = new GameObject("Img_NavTurnIcon", typeof(RectTransform), typeof(Image));
            navIconGo.transform.SetParent(navRt, false);
            RectTransform niRt = navIconGo.GetComponent<RectTransform>();
            niRt.anchorMin = new Vector2(0f, 0.5f);
            niRt.anchorMax = new Vector2(0f, 0.5f);
            niRt.pivot = new Vector2(0.5f, 0.5f);
            niRt.anchoredPosition = new Vector2(20f, 0f);
            niRt.sizeDelta = new Vector2(18f, 18f);
            Image niImg = navIconGo.GetComponent<Image>();
            niImg.sprite = tex.TurnStraight;
            niImg.color = new Color(0.84f, 0.42f, 1.0f, 1f);
            niImg.raycastTarget = false;
            refs.ImgNavTurnIcon = niImg;

            Text navTxt = CreateText("Txt_NavTurn", navRt, font, "Düz devam et", 12, MapFontStyle.Bold, MapTextAnchor.MiddleLeft, Color.white);
            RectTransform ntRt = navTxt.rectTransform;
            ntRt.anchorMin = Vector2.zero;
            ntRt.anchorMax = Vector2.one;
            ntRt.offsetMin = new Vector2(38f, 2f);
            ntRt.offsetMax = new Vector2(-10f, -2f);
            navTxt.resizeTextForBestFit = true;
            navTxt.resizeTextMinSize = 9;
            navTxt.resizeTextMaxSize = 12;
            refs.TxtNavTurn = navTxt;

            navRt.gameObject.SetActive(false);
            refs.NavTurnBannerObj = navRt.gameObject;
        }

        private static void BuildFullscreenMap(
            Transform root,
            MapUIReferences refs,
            MapTextureFactory tex,
            object font,
            Action onClose,
            Action onZoomIn,
            Action onZoomOut,
            Action onFocusPlayer,
            Action onToggleZones,
            Action onToggleMinimap3D,
            Action onStartGps,
            Action onClearGps,
            Action<string> onFilterSelected,
            Action<string> onSearchChanged,
            Action onPersonalCarClicked)
        {
            GameObject mainObj = new GameObject("Panel_Main", typeof(RectTransform), typeof(Image));
            mainObj.transform.SetParent(root, false);
            StretchFull(mainObj.GetComponent<RectTransform>());
            Image mainBg = mainObj.GetComponent<Image>();
            mainBg.color = new Color(0.06f, 0.10f, 0.16f, 1f);
            refs.FullscreenPanel = mainObj;
            refs.FullscreenBgImage = mainBg;

            GameObject vpObj = new GameObject("Panel_MapViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            vpObj.transform.SetParent(mainObj.transform, false);
            RectTransform vpRt = vpObj.GetComponent<RectTransform>();
            StretchFull(vpRt);
            Image vpImg = vpObj.GetComponent<Image>();
            vpImg.color = new Color(0.06f, 0.10f, 0.16f, 1f);
            refs.ViewportBgImage = vpImg;
            refs.MapViewportRt = vpRt;

            GameObject contentObj = new GameObject("MapContentRoot", typeof(RectTransform));
            contentObj.transform.SetParent(vpRt, false);
            RectTransform contentRt = contentObj.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0.5f, 0.5f);
            contentRt.anchorMax = new Vector2(0.5f, 0.5f);
            contentRt.pivot = new Vector2(0.5f, 0.5f);
            contentRt.sizeDelta = new Vector2(1900f, 1900f);
            contentRt.anchoredPosition = Vector2.zero;
            refs.MapContentRt = contentRt;

            GameObject bgObj = new GameObject("Img_MapBackground", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(contentRt, false);
            StretchFull(bgObj.GetComponent<RectTransform>());
            Image mapBg = bgObj.GetComponent<Image>();
            mapBg.color = Color.white;
            mapBg.raycastTarget = false;
            refs.MapBgImage = mapBg;

            refs.LayerZones = CreateEmptyLayer("Layer_Zones", contentRt);

            GameObject routeObj = new GameObject("Line_GPSRoute", typeof(RectTransform), typeof(UIRouteLineRenderer));
            routeObj.transform.SetParent(contentRt, false);
            StretchFull(routeObj.GetComponent<RectTransform>());
            UIRouteLineRenderer fullRoute = routeObj.GetComponent<UIRouteLineRenderer>();
            fullRoute.raycastTarget = false;
            fullRoute.SetStyle(5.0f);
            refs.FullRouteRenderer = fullRoute;

            refs.LayerCities = CreateEmptyLayer("Layer_Cities", contentRt);
            refs.LayerBlips = CreateEmptyLayer("Layer_Blips", contentRt);

            GameObject carObj = new GameObject("Icon_PersonalCar", typeof(RectTransform), typeof(Image), typeof(Button));
            carObj.transform.SetParent(contentRt, false);
            RectTransform carRt = carObj.GetComponent<RectTransform>();
            carRt.sizeDelta = new Vector2(36f, 36f);
            Image carImg = carObj.GetComponent<Image>();
            carImg.sprite = tex.PersonalCar;
            Button carBtn = carObj.GetComponent<Button>();
            carBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            carBtn.onClick.AddListener(() => onPersonalCarClicked?.Invoke());
            carObj.SetActive(false);
            refs.PersonalCarMarker = carRt;

            GameObject gpsObj = new GameObject("Icon_GpsTarget", typeof(RectTransform), typeof(Image));
            gpsObj.transform.SetParent(contentRt, false);
            RectTransform gpsRt = gpsObj.GetComponent<RectTransform>();
            gpsRt.sizeDelta = new Vector2(56f, 56f);
            gpsRt.pivot = new Vector2(0.5f, 44f / 128f);
            Image gpsImg = gpsObj.GetComponent<Image>();
            gpsImg.sprite = tex.GpsPin;
            gpsImg.raycastTarget = false;
            gpsObj.SetActive(false);
            refs.GpsTargetMarker = gpsRt;

            GameObject playerObj = new GameObject("Icon_PlayerArrow", typeof(RectTransform), typeof(Image));
            playerObj.transform.SetParent(contentRt, false);
            RectTransform pRt = playerObj.GetComponent<RectTransform>();
            pRt.sizeDelta = new Vector2(30f, 30f);
            Image pImg = playerObj.GetComponent<Image>();
            pImg.sprite = tex.NavArrow;
            pImg.raycastTarget = false;
            refs.PlayerArrowMarker = pRt;

            // TOP BAR
            RectTransform topBar = CreateGlassCard("Panel_TopBar", mainObj.transform, tex, ColGlassDark);
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.offsetMin = new Vector2(16f, -68f);
            topBar.offsetMax = new Vector2(-16f, -14f);
            refs.TopBarRt = topBar;

            RectTransform badge = CreateRoundedBox("Badge_RP", topBar, tex, ColAccentCyan);
            SetFixedRect(badge, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(36f, 28f));
            Text bTxt = CreateText("Txt_Badge", badge, font, "RP", 13, MapFontStyle.Bold, MapTextAnchor.MiddleCenter, Color.white);
            StretchFull(bTxt.rectTransform);

            Text titleTxt = CreateText("Txt_HeaderTitle", topBar, font, "HARİTA & NAVİGASYON", 15, MapFontStyle.Bold, MapTextAnchor.MiddleLeft, Color.white);
            SetFixedRect(titleTxt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(158f, 0f), new Vector2(196f, 30f));

            Text onlineTxt = CreateText("Txt_Online", topBar, font, "● 1 Çevrimiçi", 11, MapFontStyle.Bold, MapTextAnchor.MiddleLeft, new Color(0.28f, 0.88f, 0.55f));
            SetFixedRect(onlineTxt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(314f, 0f), new Vector2(110f, 26f));
            refs.TxtOnline = onlineTxt;

            CreateFilterButton(refs, "ALL", "TÜMÜ", topBar, tex, font, -202f, 68f, true, () => onFilterSelected?.Invoke("ALL"));
            CreateFilterButton(refs, "STATE", "DEVLET", topBar, tex, font, -124f, 74f, false, () => onFilterSelected?.Invoke("STATE"));
            CreateFilterButton(refs, "BUSINESS", "TİCARET", topBar, tex, font, -41f, 78f, false, () => onFilterSelected?.Invoke("BUSINESS"));
            CreateFilterButton(refs, "JOBS", "MESLEK", topBar, tex, font, 42f, 74f, false, () => onFilterSelected?.Invoke("JOBS"));
            CreateFilterButton(refs, "ILLEGAL", "İLLEGAL", topBar, tex, font, 122f, 72f, false, () => onFilterSelected?.Invoke("ILLEGAL"));

            Button btnZones = CreateRoundedButton("Btn_Toggle_Zones", topBar, tex, font, "BÖLGELER", new Color(0.16f, 0.66f, 0.45f, 1f), 11);
            SetFixedRect(btnZones.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(207f, 0f), new Vector2(84f, 30f));
            btnZones.onClick.AddListener(() => onToggleZones?.Invoke());
            refs.BtnToggleZones = btnZones;
            refs.ImgToggleZonesBg = btnZones.GetComponent<Image>();

            Button btn3d = CreateRoundedButton("Btn_Toggle_3D", topBar, tex, font, "3D RADAR", ColAccentCyan, 11);
            SetFixedRect(btn3d.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-364f, 0f), new Vector2(86f, 30f));
            btn3d.onClick.AddListener(() => onToggleMinimap3D?.Invoke());
            refs.BtnToggleMinimap3D = btn3d;
            refs.ImgToggleMinimap3DBg = btn3d.GetComponent<Image>();
            refs.TxtToggleMinimap3D = btn3d.GetComponentInChildren<Text>();

            Text zoomTxt = CreateText("Txt_TopZoom", topBar, font, "1.0x", 12, MapFontStyle.Bold, MapTextAnchor.MiddleCenter, ColMutedText);
            SetFixedRect(zoomTxt.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-284f, 0f), new Vector2(60f, 30f));
            refs.TxtTopZoom = zoomTxt;

            Button btnZOut = CreateGlassButton("Btn_Zoom_Out", topBar, tex, font, "-", ColGlassCard, ColBorderHair);
            SetFixedRect(btnZOut.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-232f, 0f), new Vector2(32f, 32f));
            btnZOut.onClick.AddListener(() => onZoomOut?.Invoke());

            Button btnZIn = CreateGlassButton("Btn_Zoom_In", topBar, tex, font, "+", ColGlassCard, ColBorderHair);
            SetFixedRect(btnZIn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-194f, 0f), new Vector2(32f, 32f));
            btnZIn.onClick.AddListener(() => onZoomIn?.Invoke());

            Button btnFocus = CreateGlassButton("Btn_Focus_Player", topBar, tex, font, "KONUMUM", ColGlassCard, new Color(0.14f, 0.68f, 0.88f, 0.35f));
            SetFixedRect(btnFocus.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-114f, 0f), new Vector2(106f, 32f));
            btnFocus.onClick.AddListener(() => onFocusPlayer?.Invoke());

            Button btnClose = CreateGlassButton("Btn_CloseMap", topBar, tex, font, "✕", new Color(0.45f, 0.14f, 0.18f, 0.78f), new Color(1f, 0.3f, 0.3f, 0.38f));
            SetFixedRect(btnClose.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(40f, 32f));
            btnClose.onClick.AddListener(() => onClose?.Invoke());

            // LEFT SIDEBAR
            RectTransform leftPanel = CreateGlassCard("Panel_LeftSidebar", mainObj.transform, tex, ColGlassDark);
            SetFixedRect(leftPanel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(154f, -342f), new Vector2(276f, 518f));
            refs.LeftSidebarRt = leftPanel;

            Text lHeader = CreateText("Txt_LeftHeader", leftPanel, font, "BLİP REHBERİ", 13, MapFontStyle.Bold, MapTextAnchor.MiddleLeft, Color.white);
            SetFixedRect(lHeader.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(88f, -24f), new Vector2(140f, 24f));

            Text lCount = CreateText("Txt_LeftCount", leftPanel, font, "0 Nokta", 11, MapFontStyle.Bold, MapTextAnchor.MiddleRight, ColAccentCyan);
            SetFixedRect(lCount.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-60f, -24f), new Vector2(80f, 24f));
            refs.TxtLeftCount = lCount;

            InputField searchInput = CreateSearchInput("Input_SearchBlips", leftPanel, tex, font, "Blip ara...");
            SetFixedRect(searchInput.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(250f, 32f));
            searchInput.onValueChanged.AddListener(val => onSearchChanged?.Invoke(val ?? ""));
            refs.SearchInput = searchInput;

            GameObject svObj = new GameObject("LeftListViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            svObj.transform.SetParent(leftPanel, false);
            RectTransform svRt = svObj.GetComponent<RectTransform>();
            svRt.anchorMin = Vector2.zero;
            svRt.anchorMax = Vector2.one;
            svRt.offsetMin = new Vector2(8f, 10f);
            svRt.offsetMax = new Vector2(-8f, -86f);
            svObj.GetComponent<Image>().color = Color.clear;

            GameObject svContent = new GameObject("LeftListContent", typeof(RectTransform));
            svContent.transform.SetParent(svObj.transform, false);
            RectTransform cRt = svContent.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 1f);
            cRt.anchorMax = new Vector2(0.5f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = new Vector2(252f, 0f);

            ScrollRect sr = svObj.GetComponent<ScrollRect>();
            sr.viewport = svRt;
            sr.content = cRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 28f;
            refs.LeftListContent = svContent.transform;

            // RIGHT SIDEBAR
            RectTransform rightPanel = CreateGlassCard("Panel_RightSidebar", mainObj.transform, tex, ColGlassDark);
            SetFixedRect(rightPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-174f, -328f), new Vector2(316f, 490f));
            refs.RightSidebarRt = rightPanel;

            GameObject accentObj = new GameObject("Img_AccentBar", typeof(RectTransform), typeof(Image));
            accentObj.transform.SetParent(rightPanel, false);
            RectTransform accRt = accentObj.GetComponent<RectTransform>();
            SetFixedRect(accRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(280f, 3f));
            Image accImg = accentObj.GetComponent<Image>();
            accImg.color = ColAccentCyan;
            accImg.raycastTarget = false;
            refs.ImgInfoAccentBar = accImg;

            Text infoCat = CreateText("Txt_InfoCategory", rightPanel, font, "GENEL GÖRÜNÜM", 11, MapFontStyle.Bold, MapTextAnchor.MiddleLeft, ColAccentCyan);
            SetFixedRect(infoCat.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(276f, 22f));
            refs.TxtInfoCategory = infoCat;

            Text infoTitle = CreateText("Txt_InfoTitle", rightPanel, font, "Harita Gezgini", 20, MapFontStyle.Bold, MapTextAnchor.UpperLeft, Color.white);
            SetFixedRect(infoTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(276f, 50f));
            refs.TxtInfoTitle = infoTitle;

            RectTransform statDist = CreateGlassCard("Stat_Dist", rightPanel, tex, ColGlassCard);
            SetFixedRect(statDist, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(87f, -142f), new Vector2(132f, 56f));
            Text lblD = CreateText("Lbl_D", statDist, font, "MESAFE", 10, MapFontStyle.Bold, MapTextAnchor.UpperLeft, ColMutedText);
            SetFixedRect(lblD.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(108f, 18f));
            Text valD = CreateText("Txt_InfoDistance", statDist, font, "-- m", 17, MapFontStyle.Bold, MapTextAnchor.LowerLeft, Color.white);
            SetFixedRect(valD.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(108f, 24f));
            refs.TxtInfoDistance = valD;

            RectTransform statEta = CreateGlassCard("Stat_Eta", rightPanel, tex, ColGlassCard);
            SetFixedRect(statEta, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-87f, -142f), new Vector2(132f, 56f));
            Text lblE = CreateText("Lbl_E", statEta, font, "ARAÇ SÜRESİ", 10, MapFontStyle.Bold, MapTextAnchor.UpperLeft, ColMutedText);
            SetFixedRect(lblE.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(108f, 18f));
            Text valE = CreateText("Txt_InfoEta", statEta, font, "-- sn", 17, MapFontStyle.Bold, MapTextAnchor.LowerLeft, ColAccentCyan);
            SetFixedRect(valE.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(108f, 24f));
            refs.TxtInfoEta = valE;

            Text infoStatus = CreateText("Txt_InfoStatus", rightPanel, font, "●  GPS Sistemi Hazır", 12, MapFontStyle.Bold, MapTextAnchor.MiddleLeft, new Color(0.32f, 0.90f, 0.58f));
            SetFixedRect(infoStatus.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(276f, 26f));
            refs.TxtInfoStatus = infoStatus;

            RectTransform descBox = CreateGlassCard("Box_Description", rightPanel, tex, ColGlassCard);
            SetFixedRect(descBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -282f), new Vector2(276f, 138f));
            Text infoDesc = CreateText("Txt_InfoDesc", descBox, font, "Sol listeden veya haritadan bir noktaya tıklayın.\n\nHaritada su dışı herhangi bir noktaya tıklayarak GPS rotası oluşturabilirsiniz.", 13, MapFontStyle.Normal, MapTextAnchor.UpperLeft, new Color(0.78f, 0.84f, 0.92f));
            StretchFull(infoDesc.rectTransform, 14f);
            refs.TxtInfoDesc = infoDesc;

            Button btnStartGps = CreateRoundedButton("Btn_StartGPS", rightPanel, tex, font, "GPS ROTASI BAŞLAT", ColAccentCyan, 12);
            SetFixedRect(btnStartGps.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(276f, 42f));
            btnStartGps.onClick.AddListener(() => onStartGps?.Invoke());

            Button btnClearGps = CreateGlassButton("Btn_ClearGPS", rightPanel, tex, font, "GPS TEMİZLE", new Color(0.24f, 0.11f, 0.14f, 0.9f), new Color(0.9f, 0.3f, 0.35f, 0.25f));
            SetFixedRect(btnClearGps.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(276f, 38f));
            btnClearGps.onClick.AddListener(() => onClearGps?.Invoke());

            // BOTTOM BARS
            RectTransform botLeft = CreateGlassCard("Panel_BottomLeft", mainObj.transform, tex, ColGlassDark);
            SetFixedRect(botLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(154f, -630f), new Vector2(276f, 38f));
            refs.BottomLeftRt = botLeft;
            Text coordsTxt = CreateText("Txt_PlayerCoords", botLeft, font, "X 0  •  Z 0", 12, MapFontStyle.Bold, MapTextAnchor.MiddleCenter, Color.white);
            StretchFull(coordsTxt.rectTransform, 10f);
            refs.TxtPlayerCoords = coordsTxt;

            RectTransform botMid = CreateGlassCard("Panel_BottomCenter", mainObj.transform, tex, ColGlassDark);
            SetFixedRect(botMid, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-24f, 34f), new Vector2(580f, 34f));
            refs.BottomCenterRt = botMid;
            Text hintsTxt = CreateText("Txt_KeyHints", botMid, font, "Sürükle: Gez  •  Tekerlek: Zoom  •  Tıkla: GPS İşaretle  •  Space: Odakla  •  M / ESC: Kapat", 11, MapFontStyle.Normal, MapTextAnchor.MiddleCenter, ColMutedText);
            StretchFull(hintsTxt.rectTransform, 8f);

            RectTransform botRight = CreateGlassCard("Panel_BottomRight", mainObj.transform, tex, ColGlassDark);
            SetFixedRect(botRight, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-184f, 34f), new Vector2(336f, 36f));
            refs.BottomRightRt = botRight;
            Text gpsTxt = CreateText("Txt_ActiveGPS", botRight, font, "GPS: İşaret Yok", 12, MapFontStyle.Bold, MapTextAnchor.MiddleCenter, new Color(0.80f, 0.56f, 1f));
            gpsTxt.resizeTextForBestFit = true;
            gpsTxt.resizeTextMinSize = 9;
            gpsTxt.resizeTextMaxSize = 12;
            StretchFull(gpsTxt.rectTransform, 10f);
            refs.TxtActiveGps = gpsTxt;
        }

        private static InputField CreateSearchInput(string name, Transform parent, MapTextureFactory tex, object font, string placeholderText)
        {
            RectTransform rt = CreateGlassCard(name, parent, tex, new Color(0.08f, 0.10f, 0.15f, 0.96f));
            InputField inp = rt.gameObject.AddComponent<InputField>();
            inp.navigation = new Navigation { mode = Navigation.Mode.None };

            Text ph = CreateText("Placeholder", rt, font, placeholderText, 12, MapFontStyle.Normal, MapTextAnchor.MiddleLeft, new Color(0.50f, 0.58f, 0.70f, 0.85f));
            StretchFull(ph.rectTransform, 10f);

            Text txt = CreateText("Text", rt, font, "", 12, MapFontStyle.Normal, MapTextAnchor.MiddleLeft, Color.white);
            txt.supportRichText = false;
            StretchFull(txt.rectTransform, 10f);

            inp.placeholder = ph;
            inp.textComponent = txt;
            return inp;
        }

        private static void CreateFilterButton(
            MapUIReferences refs,
            string filterKey,
            string label,
            Transform parent,
            MapTextureFactory tex,
            object font,
            float offsetX,
            float width,
            bool active,
            Action onClick)
        {
            Color bg = active ? ColAccentCyan : new Color(0.11f, 0.14f, 0.20f, 0.92f);
            Button btn = CreateRoundedButton($"Btn_Filter_{filterKey}", parent, tex, font, label, bg, 11);
            SetFixedRect(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(offsetX, 0f), new Vector2(width, 30f));
            btn.onClick.AddListener(() => onClick?.Invoke());
            refs.FilterTabBgs[filterKey] = btn.GetComponent<Image>();
        }

        private static RectTransform CreateEmptyLayer(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            StretchFull(rt);
            return rt;
        }

        private static RectTransform CreateRoundedBox(string name, Transform parent, MapTextureFactory tex, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = tex.RoundedFill;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return go.GetComponent<RectTransform>();
        }

        private static RectTransform CreateGlassCard(string name, Transform parent, MapTextureFactory tex, Color bgColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image bg = go.GetComponent<Image>();
            bg.sprite = tex.RoundedFill;
            bg.type = Image.Type.Sliced;
            bg.color = bgColor;

            GameObject border = new GameObject("HairlineBorder", typeof(RectTransform), typeof(Image));
            border.transform.SetParent(go.transform, false);
            StretchFull(border.GetComponent<RectTransform>());
            Image bImg = border.GetComponent<Image>();
            bImg.sprite = tex.RoundedBorder;
            bImg.type = Image.Type.Sliced;
            bImg.color = ColBorderHair;
            bImg.raycastTarget = false;

            return go.GetComponent<RectTransform>();
        }

        private static Button CreateRoundedButton(string name, Transform parent, MapTextureFactory tex, object font, string label, Color bgColor, int fontSize)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = tex.RoundedFill;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };

            Text t = CreateText("Text", go.transform, font, label, fontSize, MapFontStyle.Bold, MapTextAnchor.MiddleCenter, Color.white);
            StretchFull(t.rectTransform);
            return btn;
        }

        private static Button CreateGlassButton(string name, Transform parent, MapTextureFactory tex, object font, string label, Color bgColor, Color borderColor)
        {
            Button btn = CreateRoundedButton(name, parent, tex, font, label, bgColor, 12);
            GameObject border = new GameObject("Border", typeof(RectTransform), typeof(Image));
            border.transform.SetParent(btn.transform, false);
            StretchFull(border.GetComponent<RectTransform>());
            Image bImg = border.GetComponent<Image>();
            bImg.sprite = tex.RoundedBorder;
            bImg.type = Image.Type.Sliced;
            bImg.color = borderColor;
            bImg.raycastTarget = false;
            return btn;
        }

        public static Text CreateText(string name, Transform parent, object font, string content, int size, MapFontStyle style, MapTextAnchor align, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.raycastTarget = false;
            MapReflectionHelper.ApplyTextStyle(t, font, style, align);
            return t;
        }

        public static void AddDropShadow(GameObject go)
        {
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.02f, 0.03f, 0.06f, 0.96f);
            sh.effectDistance = new Vector2(1.4f, -1.4f);
        }

        public static void StretchFull(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        public static void SetFixedRect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
using System;
using AtelierClothingClient.DealershipSystem.Core;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.DealershipSystem.UI
{
    public class DealershipUIReferences
    {
        public GameObject RootObj;

        public GameObject PromptBanner;
        public Text TxtPromptTitle;
        public Text TxtPromptSub;

        public GameObject InspectPanel;
        public RectTransform InspectPanelRt;
        public GameObject CameraHintBar;

        public Text TxtBrandRight;
        public Text TxtCategoryBadge;
        public Text TxtVehicleName;
        public Text TxtBalance;
        public Text TxtPriceLabel;
        public Text TxtPriceValue;
        public Text TxtSpeedValue;
        public Text TxtSeatsValue;
        public Text TxtFuelTrunkValue;

        public GameObject ColorSectionObj;
        public Text TxtColorName;
        public readonly Button[] SwatchButtons = new Button[8];
        public readonly Image[] SwatchFills = new Image[8];
        public readonly Image[] SwatchBorders = new Image[8];

        public GameObject PlateSectionObj;
        public Button BtnPlateAuto;
        public Image ImgPlateAutoBg;
        public Text TxtPlateAuto;
        public Button BtnPlateCustom;
        public Image ImgPlateCustomBg;
        public Text TxtPlateCustom;
        public Text TxtPlatePreview;
        public Text TxtPlateCityFixed;
        public GameObject CustomPlateInputsObj;
        public GameObject AutoPlateHintObj;
        public InputField InputPlateLetters;
        public InputField InputPlateDigits;
        public Text TxtPlateFeeInfo;

        public GameObject P2PSectionObj;
        public RectTransform P2PSectionRt;
        public Text TxtP2PHeader;
        public Text TxtP2PPlate;
        public Text TxtP2PInfo;
        public GameObject P2PSellerControlsObj;
        public InputField InputP2PPrice;
        public Button BtnP2PList;
        public Text TxtP2PListBtn;
        public Button BtnP2PCancel;

        public Button BtnTest;
        public Image ImgTestBg;
        public Text TxtTestBtn;
        public Text TxtHint;

        public Button BtnBuy;
        public RectTransform BtnBuyRt;
        public Image ImgBuyBg;
        public Text TxtBuyBtn;

        public GameObject TestHudPanel;
        public Text TxtTestVehicle;
        public Text TxtTestTimer;

        public GameObject ToastBanner;
        public Image ImgToastBorder;
        public Text TxtToast;
    }

    public static class DealershipUIBuilder
    {
        private static readonly Color ColCharcoalPanel = new Color(0.082f, 0.086f, 0.102f, 0.96f);
        private static readonly Color ColCharcoalCard  = new Color(0.114f, 0.118f, 0.141f, 0.97f);
        private static readonly Color ColCharcoalBtn   = new Color(0.155f, 0.160f, 0.192f, 1.00f);
        private static readonly Color ColBorderHair    = new Color(1f, 1f, 1f, 0.14f);
        private static readonly Color ColBorderPanel   = new Color(1f, 1f, 1f, 0.16f);
        private static readonly Color ColPink          = new Color(1.00f, 0.48f, 0.76f, 1f);
        private static readonly Color ColPinkSoft      = new Color(1.00f, 0.62f, 0.83f, 1f);
        private static readonly Color ColMint          = new Color(0.18f, 0.88f, 0.66f, 1f);
        private static readonly Color ColMuted         = new Color(0.55f, 0.58f, 0.65f, 1f);
        private static readonly Color ColDarkText      = new Color(0.07f, 0.07f, 0.09f, 1f);

        public static DealershipUIReferences Build(
            DealershipTextureFactory tex,
            object font,
            Action onCloseMenu,
            Action onTestDriveClicked,
            Action onBuyClicked,
            Action onFinishTestClicked,
            Action<int> onSwatchClicked,
            Action<bool> onPlateModeChanged,
            Action onPlateInputChanged,
            Action<string> onP2PListClicked,
            Action onP2PCancelClicked,
            Action onP2PPriceChanged)
        {
            tex.EnsureBuilt();
            DealershipUIReferences refs = new DealershipUIReferences();

            GameObject root = new GameObject("_AtelierDealershipCanvas", typeof(RectTransform), typeof(CanvasScaler), typeof(GraphicRaycaster));
            UnityEngine.Object.DontDestroyOnLoad(root);
            refs.RootObj = root;
            DealershipReflectionHelper.ConfigureOverlayCanvas(root, 182);

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            BuildPromptBanner(root.transform, refs, tex, font);
            BuildInspectPanel(root.transform, refs, tex, font, onCloseMenu, onTestDriveClicked, onBuyClicked, onSwatchClicked, onPlateModeChanged, onPlateInputChanged, onP2PListClicked, onP2PCancelClicked, onP2PPriceChanged);
            BuildCameraHintBar(root.transform, refs, tex, font);
            BuildTestDriveHud(root.transform, refs, tex, font, onFinishTestClicked);
            BuildToastBanner(root.transform, refs, tex, font);

            refs.PromptBanner.SetActive(false);
            refs.InspectPanel.SetActive(false);
            refs.CameraHintBar.SetActive(false);
            refs.TestHudPanel.SetActive(false);
            refs.ToastBanner.SetActive(false);
            return refs;
        }

        private static void BuildPromptBanner(Transform root, DealershipUIReferences refs, DealershipTextureFactory tex, object font)
        {
            RectTransform card = CreateGlassCard("DealershipPrompt", root, tex, ColCharcoalPanel, new Color(1.00f, 0.48f, 0.76f, 0.50f));
            card.anchorMin = new Vector2(0.5f, 0f);
            card.anchorMax = new Vector2(0.5f, 0f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = new Vector2(0f, 120f);
            card.sizeDelta = new Vector2(400f, 62f);
            refs.PromptBanner = card.gameObject;

            Text title = CreateText("Txt_PromptTitle", card, font, "Araç Adı", 15, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, Color.white);
            SetRect(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 11f), new Vector2(-32f, 24f));
            refs.TxtPromptTitle = title;

            Text sub = CreateText("Txt_PromptSub", card, font, "ETHERIAL GALERİ  •  İncele, dene veya satın al [F]", 11, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, ColMuted);
            SetRect(sub.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -11f), new Vector2(-32f, 20f));
            refs.TxtPromptSub = sub;
        }

        private static void BuildInspectPanel(
            Transform root,
            DealershipUIReferences refs,
            DealershipTextureFactory tex,
            object font,
            Action onClose,
            Action onTest,
            Action onBuy,
            Action<int> onSwatchClicked,
            Action<bool> onPlateModeChanged,
            Action onPlateInputChanged,
            Action<string> onP2PListClicked,
            Action onP2PCancelClicked,
            Action onP2PPriceChanged)
        {
            RectTransform panel = CreateGlassCard("DealershipInspectPanel", root, tex, ColCharcoalPanel, ColBorderPanel);
            panel.anchorMin = new Vector2(1f, 0.5f);
            panel.anchorMax = new Vector2(1f, 0.5f);
            panel.pivot = new Vector2(1f, 0.5f);
            panel.anchoredPosition = new Vector2(-26f, 0f);
            panel.sizeDelta = new Vector2(436f, 586f);
            refs.InspectPanel = panel.gameObject;
            refs.InspectPanelRt = panel;

            GameObject topBar = new GameObject("TopAccentPink", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(panel, false);
            SetRect(topBar.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(396f, 2f));
            topBar.GetComponent<Image>().color = ColPink;
            topBar.GetComponent<Image>().raycastTarget = false;

            Text ethBrand = CreateText("Txt_EthBrand", panel, font, "ETHERIAL", 15, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, Color.white);
            SetRect(ethBrand.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -28f), new Vector2(84f, 24f));

            Text ethMotors = CreateText("Txt_EthMotors", panel, font, "MOTORS", 15, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, ColPink);
            SetRect(ethMotors.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(174f, -28f), new Vector2(140f, 24f));
            refs.TxtBrandRight = ethMotors;

            Button closeBtn = CreateBadgeButton("Btn_Close", panel, tex, font, "✕", ColCharcoalBtn, Color.white, 12, ColBorderHair);
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -28f), new Vector2(28f, 28f));
            closeBtn.onClick.AddListener(() => onClose?.Invoke());

            GameObject div = new GameObject("HeaderDivider", typeof(RectTransform), typeof(Image));
            div.transform.SetParent(panel, false);
            SetRect(div.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(392f, 1f));
            div.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.09f);
            div.GetComponent<Image>().raycastTarget = false;

            Text vName = CreateText("Txt_VehName", panel, font, "Araç Adı", 20, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, Color.white);
            SetRect(vName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(162f, -74f), new Vector2(280f, 32f));
            refs.TxtVehicleName = vName;

            RectTransform catBadge = CreateBadgeBox("Badge_Cat", panel, tex, new Color(1.00f, 0.48f, 0.76f, 0.15f), new Color(1.00f, 0.48f, 0.76f, 0.65f));
            SetRect(catBadge, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-70f, -74f), new Vector2(96f, 24f));
            Text catTxt = CreateText("Txt_Cat", catBadge, font, "GALERİ", 10, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, ColPinkSoft);
            Stretch(catTxt.rectTransform);
            refs.TxtCategoryBadge = catTxt;

            refs.TxtPriceValue = CreateStatBox(panel, tex, font, "SATIŞ FİYATI", "$0", new Vector2(-101f, -123f), ColPink, out refs.TxtPriceLabel);
            refs.TxtSpeedValue = CreateStatBox(panel, tex, font, "MAKSİMUM HIZ", "0 km/h", new Vector2(101f, -123f), ColMint, out _);
            refs.TxtSeatsValue = CreateStatBox(panel, tex, font, "KOLTUK", "2 Kişilik", new Vector2(-101f, -185f), Color.white, out _);
            refs.TxtFuelTrunkValue = CreateStatBox(panel, tex, font, "YAKIT & BAGAJ", "0 L • 0x0", new Vector2(101f, -185f), Color.white, out _);

            RectTransform colorBox = CreateGlassCard("ColorSection", panel, tex, ColCharcoalCard, ColBorderHair);
            SetRect(colorBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -263f), new Vector2(392f, 80f));
            refs.ColorSectionObj = colorBox.gameObject;

            Text colorLbl = CreateText("Txt_ColorLbl", colorBox, font, "RENK SEÇİMİ", 10, DealerFontStyle.Bold, DealerTextAnchor.UpperLeft, ColMuted);
            SetRect(colorLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(74f, -16f), new Vector2(120f, 18f));

            Text colorName = CreateText("Txt_ColorName", colorBox, font, "Orijinal", 11, DealerFontStyle.Bold, DealerTextAnchor.UpperRight, Color.white);
            SetRect(colorName.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-100f, -16f), new Vector2(170f, 18f));
            refs.TxtColorName = colorName;

            for (int i = 0; i < 8; i++)
            {
                float x = -154f + i * 44f;
                GameObject sw = new GameObject($"Swatch_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                sw.transform.SetParent(colorBox, false);
                SetRect(sw.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 25f), new Vector2(32f, 32f));

                Image fill = sw.GetComponent<Image>();
                fill.sprite = tex.CircleFill;
                fill.type = Image.Type.Simple;
                fill.color = Color.white;

                GameObject brd = new GameObject("SelBorder", typeof(RectTransform), typeof(Image));
                brd.transform.SetParent(sw.transform, false);
                Stretch(brd.GetComponent<RectTransform>(), -2f);
                Image bImg = brd.GetComponent<Image>();
                bImg.sprite = tex.CircleBorder;
                bImg.type = Image.Type.Simple;
                bImg.color = ColBorderHair;
                bImg.raycastTarget = false;

                Button btn = sw.GetComponent<Button>();
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                int captured = i;
                btn.onClick.AddListener(() => onSwatchClicked?.Invoke(captured));

                refs.SwatchButtons[i] = btn;
                refs.SwatchFills[i] = fill;
                refs.SwatchBorders[i] = bImg;
            }

            BuildPlateSection(panel, refs, tex, font, onPlateModeChanged, onPlateInputChanged);
            BuildP2PSection(panel, refs, tex, font, onP2PListClicked, onP2PCancelClicked, onP2PPriceChanged);

            Text info = CreateText("Txt_Hint", panel, font, "Test sürüşü 60 sn sürer, araç hasar almaz.\nSatın alımda araç dış teslimat alanına çıkarılır.", 10, DealerFontStyle.Normal, DealerTextAnchor.MiddleCenter, ColMuted);
            SetRect(info.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 88f), new Vector2(392f, 30f));
            refs.TxtHint = info;

            Button btnTest = CreateBadgeButton("Btn_TestDrive", panel, tex, font, "DENE (60 SN)", ColCharcoalBtn, Color.white, 12, ColBorderHair);
            SetRect(btnTest.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-101f, 44f), new Vector2(190f, 44f));
            btnTest.onClick.AddListener(() => onTest?.Invoke());
            refs.BtnTest = btnTest;
            refs.ImgTestBg = btnTest.GetComponent<Image>();
            refs.TxtTestBtn = btnTest.GetComponentInChildren<Text>();

            Button btnBuy = CreateBadgeButton("Btn_Buy", panel, tex, font, "SATIN AL", ColPink, ColDarkText, 13, new Color(1f, 0.72f, 0.88f, 0.6f));
            RectTransform buyRt = btnBuy.GetComponent<RectTransform>();
            SetRect(buyRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(101f, 44f), new Vector2(190f, 44f));
            btnBuy.onClick.AddListener(() => onBuy?.Invoke());
            refs.BtnBuy = btnBuy;
            refs.BtnBuyRt = buyRt;
            refs.ImgBuyBg = btnBuy.GetComponent<Image>();
            refs.TxtBuyBtn = btnBuy.GetComponentInChildren<Text>();
        }

        private static void BuildPlateSection(
            Transform panel,
            DealershipUIReferences refs,
            DealershipTextureFactory tex,
            object font,
            Action<bool> onPlateModeChanged,
            Action onPlateInputChanged)
        {
            RectTransform box = CreateGlassCard("PlateSection", panel, tex, ColCharcoalCard, ColBorderHair);
            SetRect(box, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -391f), new Vector2(392f, 156f));
            refs.PlateSectionObj = box.gameObject;

            Text lbl = CreateText("Txt_PlateLbl", box, font, "PLAKA TERCİHİ", 10, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, ColMuted);
            SetRect(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(72f, -20f), new Vector2(116f, 20f));

            Button btnAuto = CreateBadgeButton("Btn_PlateAuto", box, tex, font, "OTOMATİK", ColPink, ColDarkText, 10, ColBorderHair);
            SetRect(btnAuto.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -20f), new Vector2(88f, 24f));
            btnAuto.onClick.AddListener(() => onPlateModeChanged?.Invoke(false));
            refs.BtnPlateAuto = btnAuto;
            refs.ImgPlateAutoBg = btnAuto.GetComponent<Image>();
            refs.TxtPlateAuto = btnAuto.GetComponentInChildren<Text>();

            Button btnCustom = CreateBadgeButton("Btn_PlateCustom", box, tex, font, "ÖZEL PLAKA", ColCharcoalBtn, Color.white, 10, ColBorderHair);
            SetRect(btnCustom.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-56f, -20f), new Vector2(90f, 24f));
            btnCustom.onClick.AddListener(() => onPlateModeChanged?.Invoke(true));
            refs.BtnPlateCustom = btnCustom;
            refs.ImgPlateCustomBg = btnCustom.GetComponent<Image>();
            refs.TxtPlateCustom = btnCustom.GetComponentInChildren<Text>();

            RectTransform plateCard = CreateBadgeBox("PlatePreviewCard", box, tex, new Color(0.95f, 0.96f, 0.98f, 1f), new Color(0.08f, 0.09f, 0.12f, 1f));
            SetRect(plateCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -57f), new Vector2(228f, 38f));

            RectTransform trStrip = CreateBadgeBox("TR_Strip", plateCard, tex, new Color(0.06f, 0.30f, 0.64f, 1f));
            SetRect(trStrip, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(22f, 32f));
            Text trTxt = CreateText("Txt_TR", trStrip, font, "TR", 9, DealerFontStyle.Bold, DealerTextAnchor.LowerCenter, Color.white);
            Stretch(trTxt.rectTransform, 3f);

            Text previewTxt = CreateText("Txt_PlatePreview", plateCard, font, "34 ??? ???", 18, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, ColDarkText);
            SetRect(previewTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(11f, 0f), new Vector2(190f, 32f));
            refs.TxtPlatePreview = previewTxt;

            GameObject autoHintObj = new GameObject("AutoPlateHint", typeof(RectTransform));
            autoHintObj.transform.SetParent(box, false);
            SetRect(autoHintObj.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(360f, 44f));
            Text autoHint = CreateText("Txt_AutoHint", autoHintObj.transform, font, "Satın alımda benzersiz 34 XXX 000 plaka ücretsiz atanır.\nÖzel harf ve 2-3 haneli rakam için 'ÖZEL PLAKA' seçin.", 11, DealerFontStyle.Normal, DealerTextAnchor.MiddleCenter, ColMuted);
            Stretch(autoHint.rectTransform);
            refs.AutoPlateHintObj = autoHintObj;

            GameObject customObj = new GameObject("CustomPlateInputs", typeof(RectTransform));
            customObj.transform.SetParent(box, false);
            SetRect(customObj.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(366f, 34f));
            refs.CustomPlateInputsObj = customObj;

            RectTransform fixedBox = CreateBadgeBox("Box_FixedCity", customObj.transform, tex, ColCharcoalPanel, ColBorderHair);
            SetRect(fixedBox, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(48f, 32f));
            Text fixedCity = CreateText("Txt_CityCode", fixedBox, font, "34", 13, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, ColPink);
            Stretch(fixedCity.rectTransform);
            refs.TxtPlateCityFixed = fixedCity;

            InputField inpLetters = CreatePlateInput("Input_PlateLetters", customObj.transform, tex, font, "HARF (örn: ETH)", 3, false);
            SetRect(inpLetters.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-34f, 0f), new Vector2(146f, 32f));
            inpLetters.onValueChanged.AddListener(_ => onPlateInputChanged?.Invoke());
            refs.InputPlateLetters = inpLetters;

            InputField inpDigits = CreatePlateInput("Input_PlateDigits", customObj.transform, tex, font, "2-3 RAKAM (01)", 3, true);
            SetRect(inpDigits.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-70f, 0f), new Vector2(138f, 32f));
            inpDigits.onValueChanged.AddListener(_ => onPlateInputChanged?.Invoke());
            refs.InputPlateDigits = inpDigits;

            Text feeInfo = CreateText("Txt_PlateFeeInfo", box, font, "", 11, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, ColPink);
            SetRect(feeInfo.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 13f), new Vector2(366f, 20f));
            refs.TxtPlateFeeInfo = feeInfo;

            customObj.SetActive(false);
            feeInfo.gameObject.SetActive(false);
        }

        private static void BuildP2PSection(
            Transform panel,
            DealershipUIReferences refs,
            DealershipTextureFactory tex,
            object font,
            Action<string> onListClicked,
            Action onCancelClicked,
            Action onPriceChanged)
        {
            RectTransform box = CreateGlassCard("P2PSection", panel, tex, ColCharcoalCard, ColBorderHair);
            SetRect(box, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -328f), new Vector2(392f, 206f));
            refs.P2PSectionObj = box.gameObject;
            refs.P2PSectionRt = box;

            Text hdr = CreateText("Txt_P2PHdr", box, font, "2. EL ARAÇ SATIŞI", 10, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, ColPinkSoft);
            SetRect(hdr.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(360f, 18f));
            refs.TxtP2PHeader = hdr;

            RectTransform plateCard = CreateBadgeBox("P2PPlateCard", box, tex, new Color(0.95f, 0.96f, 0.98f, 1f), new Color(0.08f, 0.09f, 0.12f, 1f));
            SetRect(plateCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(228f, 38f));

            RectTransform trStrip = CreateBadgeBox("TR_Strip", plateCard, tex, new Color(0.06f, 0.30f, 0.64f, 1f));
            SetRect(trStrip, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(22f, 32f));
            Text trTxt = CreateText("Txt_TR", trStrip, font, "TR", 9, DealerFontStyle.Bold, DealerTextAnchor.LowerCenter, Color.white);
            Stretch(trTxt.rectTransform, 3f);

            Text pTxt = CreateText("Txt_P2PPlate", plateCard, font, "34 ??? ???", 18, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, ColDarkText);
            SetRect(pTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(11f, 0f), new Vector2(190f, 32f));
            refs.TxtP2PPlate = pTxt;

            Text info = CreateText("Txt_P2PInfo", box, font, "Satın alındığında araç ve plaka size devredilir.", 11, DealerFontStyle.Normal, DealerTextAnchor.MiddleCenter, ColMuted);
            SetRect(info.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(360f, 34f));
            refs.TxtP2PInfo = info;

            GameObject sellerObj = new GameObject("P2PSellerControls", typeof(RectTransform));
            sellerObj.transform.SetParent(box, false);
            SetRect(sellerObj.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(366f, 76f));
            refs.P2PSellerControlsObj = sellerObj;

            InputField inpPrice = CreatePlateInput("Input_P2PPrice", sellerObj.transform, tex, font, "Satış Fiyatı ($)", 11, false);
            SetRect(inpPrice.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -17f), new Vector2(360f, 34f));
            inpPrice.onValueChanged.AddListener(_ => onPriceChanged?.Invoke());
            refs.InputP2PPrice = inpPrice;

            Button btnList = CreateBadgeButton("Btn_P2PList", sellerObj.transform, tex, font, "SATIŞA ÇIKAR", ColPink, ColDarkText, 12, ColBorderHair);
            SetRect(btnList.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-92f, 17f), new Vector2(174f, 34f));
            btnList.onClick.AddListener(() => onListClicked?.Invoke(inpPrice.text));
            refs.BtnP2PList = btnList;
            refs.TxtP2PListBtn = btnList.GetComponentInChildren<Text>();

            Button btnCancel = CreateBadgeButton("Btn_P2PCancel", sellerObj.transform, tex, font, "SATIŞTAN KALDIR", new Color(0.42f, 0.14f, 0.18f, 1f), Color.white, 11, ColBorderHair);
            SetRect(btnCancel.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(92f, 17f), new Vector2(174f, 34f));
            btnCancel.onClick.AddListener(() => onCancelClicked?.Invoke());
            refs.BtnP2PCancel = btnCancel;

            box.gameObject.SetActive(false);
        }

        private static InputField CreatePlateInput(string name, Transform parent, DealershipTextureFactory tex, object font, string placeholder, int charLimit, bool digitsOnly)
        {
            RectTransform rt = CreateBadgeBox(name, parent, tex, new Color(0.065f, 0.068f, 0.082f, 0.98f), new Color(1.00f, 0.48f, 0.76f, 0.55f));
            Image bgImg = rt.GetComponent<Image>();
            bgImg.raycastTarget = true;

            InputField inp = rt.gameObject.AddComponent<InputField>();
            inp.targetGraphic = bgImg;
            inp.navigation = new Navigation { mode = Navigation.Mode.None };
            inp.characterLimit = charLimit;
            if (digitsOnly) inp.contentType = InputField.ContentType.IntegerNumber;

            Text ph = CreateText("Placeholder", rt, font, placeholder, 11, DealerFontStyle.Normal, DealerTextAnchor.MiddleCenter, new Color(0.54f, 0.56f, 0.63f, 0.75f));
            Stretch(ph.rectTransform, 6f);

            Text txt = CreateText("Text", rt, font, "", 13, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, Color.white);
            txt.supportRichText = false;
            Stretch(txt.rectTransform, 6f);

            inp.placeholder = ph;
            inp.textComponent = txt;
            return inp;
        }

        private static void BuildCameraHintBar(Transform root, DealershipUIReferences refs, DealershipTextureFactory tex, object font)
        {
            RectTransform bar = CreateGlassCard("CameraHintBar", root, tex, ColCharcoalPanel, ColBorderHair);
            bar.anchorMin = new Vector2(0.5f, 0f);
            bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(-190f, 24f);
            bar.sizeDelta = new Vector2(560f, 36f);
            refs.CameraHintBar = bar.gameObject;

            Text txt = CreateText("Txt_CamHint", bar, font, "Sağ Tık Sürükle: 360° Döndür  •  Tekerlek: Yakınlaş/Uzaklaş  •  ESC: Kapat", 12, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, ColMuted);
            Stretch(txt.rectTransform, 10f);
        }

        private static Text CreateStatBox(Transform parent, DealershipTextureFactory tex, object font, string label, string defaultVal, Vector2 centerPos, Color valColor, out Text labelRef)
        {
            RectTransform box = CreateGlassCard("Stat_" + label, parent, tex, ColCharcoalCard, ColBorderHair);
            SetRect(box, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), centerPos, new Vector2(190f, 54f));

            Text lbl = CreateText("Lbl", box, font, label, 10, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, ColMuted);
            RectTransform lrt = lbl.rectTransform;
            lrt.anchorMin = new Vector2(0f, 1f);
            lrt.anchorMax = new Vector2(0f, 1f);
            lrt.pivot = new Vector2(0f, 1f);
            lrt.anchoredPosition = new Vector2(14f, -8f);
            lrt.sizeDelta = new Vector2(162f, 16f);
            labelRef = lbl;

            Text val = CreateText("Val", box, font, defaultVal, 15, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, valColor);
            RectTransform vrt = val.rectTransform;
            vrt.anchorMin = new Vector2(0f, 1f);
            vrt.anchorMax = new Vector2(0f, 1f);
            vrt.pivot = new Vector2(0f, 1f);
            vrt.anchoredPosition = new Vector2(14f, -25f);
            vrt.sizeDelta = new Vector2(162f, 22f);
            return val;
        }

        private static void BuildTestDriveHud(Transform root, DealershipUIReferences refs, DealershipTextureFactory tex, object font, Action onFinish)
        {
            RectTransform hud = CreateGlassCard("TestDriveHud", root, tex, ColCharcoalPanel, new Color(1.00f, 0.48f, 0.76f, 0.55f));
            hud.anchorMin = new Vector2(0.5f, 1f);
            hud.anchorMax = new Vector2(0.5f, 1f);
            hud.pivot = new Vector2(0.5f, 1f);
            hud.anchoredPosition = new Vector2(0f, -18f);
            hud.sizeDelta = new Vector2(476f, 68f);
            refs.TestHudPanel = hud.gameObject;

            Text vName = CreateText("Txt_TestVeh", hud, font, "ETHERIAL TEST SÜRÜŞÜ", 11, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, ColPink);
            SetRect(vName.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(130f, 13f), new Vector2(228f, 22f));
            refs.TxtTestVehicle = vName;

            Text timer = CreateText("Txt_TestTimer", hud, font, "Kalan Süre: 01:00", 16, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, Color.white);
            SetRect(timer.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(130f, -12f), new Vector2(228f, 24f));
            refs.TxtTestTimer = timer;

            Button btnFinish = CreateBadgeButton("Btn_FinishTest", hud, tex, font, "DENEMEYİ BİTİR  [F]", ColPink, ColDarkText, 12);
            SetRect(btnFinish.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-104f, 0f), new Vector2(176f, 38f));
            btnFinish.onClick.AddListener(() => onFinish?.Invoke());
        }

        private static void BuildToastBanner(Transform root, DealershipUIReferences refs, DealershipTextureFactory tex, object font)
        {
            RectTransform toast = CreateGlassCard("DealershipToast", root, tex, ColCharcoalPanel, ColMint);
            toast.anchorMin = new Vector2(0.5f, 1f);
            toast.anchorMax = new Vector2(0.5f, 1f);
            toast.pivot = new Vector2(0.5f, 1f);
            toast.anchoredPosition = new Vector2(0f, -96f);
            toast.sizeDelta = new Vector2(520f, 42f);
            refs.ToastBanner = toast.gameObject;

            Transform bTr = toast.Find("Border");
            if (bTr != null) refs.ImgToastBorder = bTr.GetComponent<Image>();

            Text txt = CreateText("Txt_Toast", toast, font, "", 13, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, Color.white);
            Stretch(txt.rectTransform, 12f);
            refs.TxtToast = txt;
        }

        private static RectTransform CreateBadgeBox(string name, Transform parent, DealershipTextureFactory tex, Color fillColor, Color? borderColor = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = tex.BadgeFill;
            img.type = Image.Type.Sliced;
            img.color = fillColor;
            img.raycastTarget = false;

            if (borderColor.HasValue)
            {
                GameObject border = new GameObject("Border", typeof(RectTransform), typeof(Image));
                border.transform.SetParent(go.transform, false);
                Stretch(border.GetComponent<RectTransform>());
                Image bImg = border.GetComponent<Image>();
                bImg.sprite = tex.BadgeBorder;
                bImg.type = Image.Type.Sliced;
                bImg.color = borderColor.Value;
                bImg.raycastTarget = false;
            }
            return go.GetComponent<RectTransform>();
        }

        private static RectTransform CreateGlassCard(string name, Transform parent, DealershipTextureFactory tex, Color bgColor, Color borderColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image bg = go.GetComponent<Image>();
            bg.sprite = tex.RoundedFill;
            bg.type = Image.Type.Sliced;
            bg.color = bgColor;

            GameObject border = new GameObject("Border", typeof(RectTransform), typeof(Image));
            border.transform.SetParent(go.transform, false);
            Stretch(border.GetComponent<RectTransform>());
            Image bImg = border.GetComponent<Image>();
            bImg.sprite = tex.RoundedBorder;
            bImg.type = Image.Type.Sliced;
            bImg.color = borderColor;
            bImg.raycastTarget = false;

            return go.GetComponent<RectTransform>();
        }

        private static Button CreateBadgeButton(string name, Transform parent, DealershipTextureFactory tex, object font, string label, Color bgColor, Color textColor, int fontSize, Color? borderColor = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = tex.BadgeFill;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            if (borderColor.HasValue)
            {
                GameObject border = new GameObject("Border", typeof(RectTransform), typeof(Image));
                border.transform.SetParent(go.transform, false);
                Stretch(border.GetComponent<RectTransform>());
                Image bImg = border.GetComponent<Image>();
                bImg.sprite = tex.BadgeBorder;
                bImg.type = Image.Type.Sliced;
                bImg.color = borderColor.Value;
                bImg.raycastTarget = false;
            }

            Button btn = go.GetComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };

            Text t = CreateText("Text", go.transform, font, label, fontSize, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, textColor);
            Stretch(t.rectTransform);
            return btn;
        }

        private static Text CreateText(string name, Transform parent, object font, string content, int size, DealerFontStyle style, DealerTextAnchor align, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.raycastTarget = false;
            DealershipReflectionHelper.ApplyTextStyle(t, font, style, align);
            return t;
        }

        private static void Stretch(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        private static void SetRect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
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

        public Button BtnBuy;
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
        private static readonly Color ColGlassDark = new Color(0.042f, 0.054f, 0.084f, 0.95f);
        private static readonly Color ColGlassCard = new Color(0.078f, 0.098f, 0.146f, 0.96f);
        private static readonly Color ColBorderHair = new Color(1f, 1f, 1f, 0.10f);
        private static readonly Color ColCyan = new Color(0.14f, 0.72f, 0.92f, 1f);
        private static readonly Color ColGold = new Color(0.95f, 0.74f, 0.24f, 1f);
        private static readonly Color ColGreen = new Color(0.14f, 0.74f, 0.45f, 1f);
        private static readonly Color ColCrimson = new Color(0.80f, 0.22f, 0.26f, 1f);
        private static readonly Color ColMuted = new Color(0.60f, 0.68f, 0.78f, 1f);

        public static DealershipUIReferences Build(
            DealershipTextureFactory tex,
            object font,
            Action onCloseMenu,
            Action onTestDriveClicked,
            Action onBuyClicked,
            Action onFinishTestClicked,
            Action<int> onSwatchClicked,
            Action<bool> onPlateModeChanged,
            Action onPlateInputChanged)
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
            BuildInspectPanel(root.transform, refs, tex, font, onCloseMenu, onTestDriveClicked, onBuyClicked, onSwatchClicked, onPlateModeChanged, onPlateInputChanged);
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
            RectTransform card = CreateGlassCard("DealershipPrompt", root, tex, ColGlassDark, new Color(0.95f, 0.74f, 0.24f, 0.45f));
            card.anchorMin = new Vector2(0.5f, 0f);
            card.anchorMax = new Vector2(0.5f, 0f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = new Vector2(0f, 120f);
            card.sizeDelta = new Vector2(460f, 66f);
            refs.PromptBanner = card.gameObject;

            RectTransform keyBadge = CreateRoundedBox("KeyBadge", card, tex, ColGold);
            SetRect(keyBadge, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(36f, 36f));
            Text keyTxt = CreateText("Txt_Key", keyBadge, font, "F", 16, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, new Color(0.05f, 0.06f, 0.09f));
            Stretch(keyTxt.rectTransform);

            Text title = CreateText("Txt_PromptTitle", card, font, "Araç Adı", 15, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, Color.white);
            SetRect(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(26f, 11f), new Vector2(-78f, 24f));
            refs.TxtPromptTitle = title;

            Text sub = CreateText("Txt_PromptSub", card, font, "ETHERIAL GALERİ  •  İncele, dene veya satın al [F]", 11, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, ColMuted);
            SetRect(sub.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(26f, -11f), new Vector2(-78f, 20f));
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
            Action onPlateInputChanged)
        {
            RectTransform panel = CreateGlassCard("DealershipInspectPanel", root, tex, ColGlassDark, new Color(0.95f, 0.74f, 0.24f, 0.28f));
            panel.anchorMin = new Vector2(1f, 0.5f);
            panel.anchorMax = new Vector2(1f, 0.5f);
            panel.pivot = new Vector2(1f, 0.5f);
            panel.anchoredPosition = new Vector2(-26f, 0f);
            panel.sizeDelta = new Vector2(436f, 648f);
            refs.InspectPanel = panel.gameObject;
            refs.InspectPanelRt = panel;

            // Üst Çift Renkli Lisans Şeridi (Altın + Camgöbeği)
            GameObject topBarLeft = new GameObject("TopAccentGold", typeof(RectTransform), typeof(Image));
            topBarLeft.transform.SetParent(panel, false);
            SetRect(topBarLeft.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-98f, -2f), new Vector2(196f, 3f));
            topBarLeft.GetComponent<Image>().color = ColGold;
            topBarLeft.GetComponent<Image>().raycastTarget = false;

            GameObject topBarRight = new GameObject("TopAccentCyan", typeof(RectTransform), typeof(Image));
            topBarRight.transform.SetParent(panel, false);
            SetRect(topBarRight.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(98f, -2f), new Vector2(196f, 3f));
            topBarRight.GetComponent<Image>().color = ColCyan;
            topBarRight.GetComponent<Image>().raycastTarget = false;

            // ETHERIAL Lisans Rozeti & Bakiye Satırı
            RectTransform ethBadge = CreateGlassCard("Badge_Etherial", panel, tex, new Color(0.95f, 0.74f, 0.24f, 0.16f), new Color(0.95f, 0.74f, 0.24f, 0.65f));
            SetRect(ethBadge, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, -28f), new Vector2(92f, 24f));
            Text ethTxt = CreateText("Txt_Eth", ethBadge, font, "ETHERIAL", 11, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, ColGold);
            Stretch(ethTxt.rectTransform);

            Text licLbl = CreateText("Txt_Licensed", panel, font, "LİSANSLI GALERİ", 10, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, ColMuted);
            SetRect(licLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(174f, -28f), new Vector2(108f, 22f));

            Text balTxt = CreateText("Txt_Bal", panel, font, "", 12, DealerFontStyle.Bold, DealerTextAnchor.MiddleRight, ColGold);
            SetRect(balTxt.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-130f, -28f), new Vector2(148f, 24f));
            refs.TxtBalance = balTxt;

            Button closeBtn = CreateRoundedButton("Btn_Close", panel, tex, font, "✕", new Color(0.45f, 0.14f, 0.18f, 0.92f), 13);
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -28f), new Vector2(30f, 26f));
            closeBtn.onClick.AddListener(() => onClose?.Invoke());

            // Araç Adı + Kategori Rozeti
            Text vName = CreateText("Txt_VehName", panel, font, "Araç Adı", 20, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, Color.white);
            SetRect(vName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(164f, -68f), new Vector2(284f, 34f));
            refs.TxtVehicleName = vName;

            RectTransform catBadge = CreateRoundedBox("Badge_Cat", panel, tex, new Color(0.14f, 0.72f, 0.92f, 0.22f));
            SetRect(catBadge, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-68f, -68f), new Vector2(92f, 24f));
            Text catTxt = CreateText("Txt_Cat", catBadge, font, "GALERİ", 10, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, ColCyan);
            Stretch(catTxt.rectTransform);
            refs.TxtCategoryBadge = catTxt;

            // 2x2 İstatistik Kartları
            refs.TxtPriceValue = CreateStatBox(panel, tex, font, "TOPLAM FİYAT", "$0", new Vector2(-98f, -130f), ColGold, out refs.TxtPriceLabel);
            refs.TxtSpeedValue = CreateStatBox(panel, tex, font, "MAKSİMUM HIZ", "0 km/h", new Vector2(98f, -130f), ColCyan, out _);
            refs.TxtSeatsValue = CreateStatBox(panel, tex, font, "KOLTUK", "2 Kişilik", new Vector2(-98f, -204f), Color.white, out _);
            refs.TxtFuelTrunkValue = CreateStatBox(panel, tex, font, "YAKIT & BAGAJ", "0 L • 0x0", new Vector2(98f, -204f), Color.white, out _);

            // Renk Seçimi Kartı
            RectTransform colorBox = CreateGlassCard("ColorSection", panel, tex, ColGlassCard, ColBorderHair);
            SetRect(colorBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(390f, 82f));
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
                SetRect(sw.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 26f), new Vector2(34f, 34f));

                Image fill = sw.GetComponent<Image>();
                fill.sprite = tex.RoundedFill;
                fill.type = Image.Type.Sliced;
                fill.color = Color.white;

                GameObject brd = new GameObject("SelBorder", typeof(RectTransform), typeof(Image));
                brd.transform.SetParent(sw.transform, false);
                Stretch(brd.GetComponent<RectTransform>(), -2f);
                Image bImg = brd.GetComponent<Image>();
                bImg.sprite = tex.RoundedBorder;
                bImg.type = Image.Type.Sliced;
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

            // Plaka Seçimi & Canlı TR Önizleme Kartı
            BuildPlateSection(panel, refs, tex, font, onPlateModeChanged, onPlateInputChanged);

            // Alt Bilgi & Butonlar
            Text info = CreateText("Txt_Hint", panel, font, "Test sürüşü 60 sn sürer, araç hasar almaz.\nSatın alımda araç dış teslimat alanına çıkarılır.", 10, DealerFontStyle.Normal, DealerTextAnchor.MiddleCenter, ColMuted);
            SetRect(info.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(390f, 32f));

            Button btnTest = CreateRoundedButton("Btn_TestDrive", panel, tex, font, "DENE (60 SN)", ColCyan, 13);
            SetRect(btnTest.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-98f, 62f), new Vector2(188f, 46f));
            btnTest.onClick.AddListener(() => onTest?.Invoke());

            Button btnBuy = CreateRoundedButton("Btn_Buy", panel, tex, font, "SATIN AL", ColGreen, 13);
            SetRect(btnBuy.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(98f, 62f), new Vector2(188f, 46f));
            btnBuy.onClick.AddListener(() => onBuy?.Invoke());
            refs.BtnBuy = btnBuy;
            refs.ImgBuyBg = btnBuy.GetComponent<Image>();
            refs.TxtBuyBtn = btnBuy.GetComponentInChildren<Text>();

            // Etherial Lisans Alt İmza Şeridi
            Text footer = CreateText("Txt_EtherialFooter", panel, font, "ETHERIAL ROLEPLAY  •  RESMİ LİSANSLI GALERİ", 10, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, new Color(0.95f, 0.74f, 0.24f, 0.72f));
            SetRect(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(390f, 18f));
        }

        private static void BuildPlateSection(
            Transform panel,
            DealershipUIReferences refs,
            DealershipTextureFactory tex,
            object font,
            Action<bool> onPlateModeChanged,
            Action onPlateInputChanged)
        {
            RectTransform box = CreateGlassCard("PlateSection", panel, tex, ColGlassCard, ColBorderHair);
            SetRect(box, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(390f, 158f));
            refs.PlateSectionObj = box.gameObject;

            Text lbl = CreateText("Txt_PlateLbl", box, font, "PLAKA TERCİHİ", 10, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, ColMuted);
            SetRect(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(72f, -20f), new Vector2(116f, 20f));

            Button btnAuto = CreateRoundedButton("Btn_PlateAuto", box, tex, font, "OTOMATİK", ColCyan, 10);
            SetRect(btnAuto.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -20f), new Vector2(88f, 24f));
            btnAuto.onClick.AddListener(() => onPlateModeChanged?.Invoke(false));
            refs.BtnPlateAuto = btnAuto;
            refs.ImgPlateAutoBg = btnAuto.GetComponent<Image>();
            refs.TxtPlateAuto = btnAuto.GetComponentInChildren<Text>();

            Button btnCustom = CreateRoundedButton("Btn_PlateCustom", box, tex, font, "ÖZEL PLAKA", new Color(0.14f, 0.18f, 0.26f, 1f), 10);
            SetRect(btnCustom.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-56f, -20f), new Vector2(90f, 24f));
            btnCustom.onClick.AddListener(() => onPlateModeChanged?.Invoke(true));
            refs.BtnPlateCustom = btnCustom;
            refs.ImgPlateCustomBg = btnCustom.GetComponent<Image>();
            refs.TxtPlateCustom = btnCustom.GetComponentInChildren<Text>();

            // Canlı Türk Plakası Önizlemesi
            RectTransform plateCard = CreateGlassCard("PlatePreviewCard", box, tex, new Color(0.94f, 0.96f, 0.98f, 1f), new Color(0.08f, 0.10f, 0.14f, 1f));
            SetRect(plateCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(228f, 38f));

            RectTransform trStrip = CreateRoundedBox("TR_Strip", plateCard, tex, new Color(0.06f, 0.30f, 0.64f, 1f));
            SetRect(trStrip, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(15f, 0f), new Vector2(24f, 32f));
            Text trTxt = CreateText("Txt_TR", trStrip, font, "TR", 9, DealerFontStyle.Bold, DealerTextAnchor.LowerCenter, Color.white);
            Stretch(trTxt.rectTransform, 3f);

            Text previewTxt = CreateText("Txt_PlatePreview", plateCard, font, "34 ??? ???", 18, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, new Color(0.07f, 0.09f, 0.13f, 1f));
            SetRect(previewTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(12f, 0f), new Vector2(190f, 32f));
            refs.TxtPlatePreview = previewTxt;

            // Otomatik Mod Yazısı
            GameObject autoHintObj = new GameObject("AutoPlateHint", typeof(RectTransform));
            autoHintObj.transform.SetParent(box, false);
            SetRect(autoHintObj.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(360f, 44f));
            Text autoHint = CreateText("Txt_AutoHint", autoHintObj.transform, font, "Satın alımda benzersiz 34 XXX 000 plaka ücretsiz atanır.\nÖzel harf ve 2-3 haneli rakam için 'ÖZEL PLAKA' seçin.", 11, DealerFontStyle.Normal, DealerTextAnchor.MiddleCenter, ColMuted);
            Stretch(autoHint.rectTransform);
            refs.AutoPlateHintObj = autoHintObj;

            // Özel Plaka Input Alanları
            GameObject customObj = new GameObject("CustomPlateInputs", typeof(RectTransform));
            customObj.transform.SetParent(box, false);
            SetRect(customObj.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(366f, 34f));
            refs.CustomPlateInputsObj = customObj;

            RectTransform fixedBox = CreateGlassCard("Box_FixedCity", customObj.transform, tex, new Color(0.045f, 0.06f, 0.09f, 0.95f), ColBorderHair);
            SetRect(fixedBox, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(48f, 32f));
            Text fixedCity = CreateText("Txt_CityCode", fixedBox, font, "34", 13, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, ColGold);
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

            Text feeInfo = CreateText("Txt_PlateFeeInfo", box, font, "", 11, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, ColGold);
            SetRect(feeInfo.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 13f), new Vector2(366f, 20f));
            refs.TxtPlateFeeInfo = feeInfo;

            customObj.SetActive(false);
            feeInfo.gameObject.SetActive(false);
        }

        private static InputField CreatePlateInput(string name, Transform parent, DealershipTextureFactory tex, object font, string placeholder, int charLimit, bool digitsOnly)
        {
            RectTransform rt = CreateGlassCard(name, parent, tex, new Color(0.05f, 0.068f, 0.105f, 0.98f), new Color(0.14f, 0.72f, 0.92f, 0.35f));
            InputField inp = rt.gameObject.AddComponent<InputField>();
            inp.navigation = new Navigation { mode = Navigation.Mode.None };
            inp.characterLimit = charLimit;
            if (digitsOnly) inp.contentType = InputField.ContentType.IntegerNumber;

            Text ph = CreateText("Placeholder", rt, font, placeholder, 11, DealerFontStyle.Normal, DealerTextAnchor.MiddleCenter, new Color(0.55f, 0.62f, 0.72f, 0.75f));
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
            RectTransform bar = CreateGlassCard("CameraHintBar", root, tex, ColGlassDark, ColBorderHair);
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
            RectTransform box = CreateGlassCard("Stat_" + label, parent, tex, ColGlassCard, ColBorderHair);
            SetRect(box, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), centerPos, new Vector2(188f, 66f));

            Text lbl = CreateText("Lbl", box, font, label, 10, DealerFontStyle.Bold, DealerTextAnchor.UpperLeft, ColMuted);
            SetRect(lbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -15f), new Vector2(162f, 18f));
            labelRef = lbl;

            Text val = CreateText("Val", box, font, defaultVal, 15, DealerFontStyle.Bold, DealerTextAnchor.LowerLeft, valColor);
            SetRect(val.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(162f, 24f));
            return val;
        }

        private static void BuildTestDriveHud(Transform root, DealershipUIReferences refs, DealershipTextureFactory tex, object font, Action onFinish)
        {
            RectTransform hud = CreateGlassCard("TestDriveHud", root, tex, ColGlassDark, new Color(0.95f, 0.74f, 0.24f, 0.55f));
            hud.anchorMin = new Vector2(0.5f, 1f);
            hud.anchorMax = new Vector2(0.5f, 1f);
            hud.pivot = new Vector2(0.5f, 1f);
            hud.anchoredPosition = new Vector2(0f, -18f);
            hud.sizeDelta = new Vector2(476f, 68f);
            refs.TestHudPanel = hud.gameObject;

            Text vName = CreateText("Txt_TestVeh", hud, font, "ETHERIAL TEST SÜRÜŞÜ", 11, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, ColGold);
            SetRect(vName.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(130f, 13f), new Vector2(228f, 22f));
            refs.TxtTestVehicle = vName;

            Text timer = CreateText("Txt_TestTimer", hud, font, "Kalan Süre: 01:00", 16, DealerFontStyle.Bold, DealerTextAnchor.MiddleLeft, Color.white);
            SetRect(timer.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(130f, -12f), new Vector2(228f, 24f));
            refs.TxtTestTimer = timer;

            Button btnFinish = CreateRoundedButton("Btn_FinishTest", hud, tex, font, "DENEMEYİ BİTİR  [F]", ColCrimson, 12);
            SetRect(btnFinish.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-104f, 0f), new Vector2(176f, 40f));
            btnFinish.onClick.AddListener(() => onFinish?.Invoke());
        }

        private static void BuildToastBanner(Transform root, DealershipUIReferences refs, DealershipTextureFactory tex, object font)
        {
            RectTransform toast = CreateGlassCard("DealershipToast", root, tex, ColGlassDark, ColGreen);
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

        private static RectTransform CreateRoundedBox(string name, Transform parent, DealershipTextureFactory tex, Color color)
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

        private static Button CreateRoundedButton(string name, Transform parent, DealershipTextureFactory tex, object font, string label, Color bgColor, int fontSize)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = tex.RoundedFill;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };

            Text t = CreateText("Text", go.transform, font, label, fontSize, DealerFontStyle.Bold, DealerTextAnchor.MiddleCenter, Color.white);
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
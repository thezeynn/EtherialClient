using System;
using AtelierClothingClient.RPSystem.Core;
using AtelierClothingClient.RPSystem.UI;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.RPSystem.Character
{
    public class CharCreatorUIReferences
    {
        public GameObject RootObj;
        public GameObject StudioBackdropObj;
        public RawImage StudioRawImage;
        public GameObject MainPanel;
        public RectTransform MainPanelRt;
        public GameObject RotateBar;
        public RectTransform ControlBarRt;
        public GameObject HintBar;

        public GameObject GoldBadgeObj;
        public readonly GameObject[] TabPanels = new GameObject[3];
        public readonly GameObject[] TabActiveLines = new GameObject[3];
        public readonly Image[] TabBgs = new Image[3];
        public readonly Text[] TabTexts = new Text[3];

        public InputField InputFirstName;
        public InputField InputLastName;
        public InputField InputAge;

        public Text TxtFaceVal;
        public Text TxtHairVal;
        public Text TxtBeardVal;

        public GameObject ColorTargetSkinActive;
        public GameObject ColorTargetHairActive;
        public Text TxtColorTargetActive;
        public readonly Button[] SwatchButtons = new Button[16];
        public readonly Image[] SwatchFills = new Image[16];
        public readonly Image[] SwatchBorders = new Image[16];

        public Text TxtSummaryName;
        public Text TxtSummaryMeta;
        public Text TxtSummaryAppearance;
        public Text TxtSummaryColors;

        public Text TxtRotateVal;
        public Text TxtZoomVal;
        public Image ImgClothesToggleBg;
        public Text TxtClothesToggle;
    }

    public static class CharCreatorUIBuilder
    {
        private static readonly Color ColBgPanel = new Color(0.068f, 0.080f, 0.112f, 0.95f);
        private static readonly Color ColCard = new Color(0.102f, 0.120f, 0.168f, 0.96f);
        private static readonly Color ColBtn = new Color(0.145f, 0.168f, 0.232f, 1.00f);
        private static readonly Color ColBorder = new Color(1f, 1f, 1f, 0.11f);
        private static readonly Color ColAccent = new Color(0.28f, 0.62f, 0.96f, 1.00f);
        private static readonly Color ColGreen = new Color(0.13f, 0.77f, 0.54f, 1.00f);
        private static readonly Color ColGold = new Color(0.95f, 0.73f, 0.22f, 1.00f);
        private static readonly Color ColMuted = new Color(0.58f, 0.65f, 0.76f, 1.00f);

        public static CharCreatorUIReferences Build(
            RpTextureFactory tex,
            object font,
            Action<int> onSwitchTab,
            Action<string> onFirstNameChanged,
            Action<string> onLastNameChanged,
            Action<string> onAgeChanged,
            Action<int> onStepFace,
            Action<int> onStepHair,
            Action<int> onStepBeard,
            Action<int> onSelectColorTarget,
            Action<int> onStepColor,
            Action<int> onSelectSwatch,
            Action<float> onRotateDelta,
            Action onRotateReset,
            Action<float> onSetZoomPreset,
            Action<float> onZoomDelta,
            Action onToggleClothes,
            Action onRandomize,
            Action onConfirm)
        {
            tex.EnsureBuilt();
            CharCreatorUIReferences refs = new CharCreatorUIReferences();

            GameObject root = new GameObject("_AtelierCharCreatorCanvas", typeof(RectTransform), typeof(CanvasScaler), typeof(GraphicRaycaster));
            UnityEngine.Object.DontDestroyOnLoad(root);
            refs.RootObj = root;
            RpUiReflectionHelper.ConfigureOverlayCanvas(root, 185);

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Tam ekran stüdyo RenderTexture katmanı (oyun haritasını tamamen kapatır)
            GameObject studioView = new GameObject("StudioFullscreenView", typeof(RectTransform), typeof(RawImage));
            studioView.transform.SetParent(root.transform, false);
            Stretch(studioView.GetComponent<RectTransform>());
            RawImage raw = studioView.GetComponent<RawImage>();
            raw.color = Color.white;
            raw.raycastTarget = false;
            refs.StudioBackdropObj = studioView;
            refs.StudioRawImage = raw;

            RectTransform panel = CreateCard("CreatorLeftPanel", root.transform, tex, ColBgPanel, ColBorder);
            panel.anchorMin = new Vector2(0f, 0.5f);
            panel.anchorMax = new Vector2(0f, 0.5f);
            panel.pivot = new Vector2(0f, 0.5f);
            panel.anchoredPosition = new Vector2(36f, 0f);
            panel.sizeDelta = new Vector2(468f, 760f);
            refs.MainPanel = panel.gameObject;
            refs.MainPanelRt = panel;

            GameObject topBar = new GameObject("TopAccent", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(panel, false);
            SetRect(topBar.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(420f, 2.5f));
            topBar.GetComponent<Image>().color = ColAccent;
            topBar.GetComponent<Image>().raycastTarget = false;

            Text title = CreateText("Txt_Header", panel, font, "KARAKTER STÜDYOSU", 18, RpFontStyle.Bold, RpTextAnchor.MiddleLeft, Color.white);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -34f), new Vector2(-48f, 28f));

            RectTransform goldBadge = CreateCard("Badge_Gold", panel, tex, new Color(0.28f, 0.21f, 0.08f, 1f), ColGold);
            SetRect(goldBadge, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-58f, -34f), new Vector2(68f, 24f));
            Text goldTxt = CreateText("Txt_Gold", goldBadge, font, "GOLD", 10, RpFontStyle.Bold, RpTextAnchor.MiddleCenter, ColGold);
            Stretch(goldTxt.rectTransform);
            goldBadge.gameObject.SetActive(false);
            refs.GoldBadgeObj = goldBadge.gameObject;

            Text sub = CreateText("Txt_Sub", panel, font, "Kimlik bilgilerini ve fiziksel görünümünü özelleştir", 11, RpFontStyle.Normal, RpTextAnchor.MiddleLeft, ColMuted);
            SetRect(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -56f), new Vector2(-48f, 18f));

            BuildTabButton(panel, refs, tex, font, 0, "KİMLİK", -142f, onSwitchTab);
            BuildTabButton(panel, refs, tex, font, 1, "GÖRÜNÜM", 0f, onSwitchTab);
            BuildTabButton(panel, refs, tex, font, 2, "RENKLER", 142f, onSwitchTab);

            BuildIdentityTab(panel, refs, tex, font, onFirstNameChanged, onLastNameChanged, onAgeChanged);
            BuildAppearanceTab(panel, refs, tex, font, onStepFace, onStepHair, onStepBeard);
            BuildColorsTab(panel, refs, tex, font, onSelectColorTarget, onStepColor, onSelectSwatch);

            RectTransform sumCard = CreateCard("SummaryCard", panel, tex, ColCard, ColBorder);
            SetRect(sumCard, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(424f, 128f));

            Text sumLbl = CreateText("Txt_SumLbl", sumCard, font, "KARAKTER ÖZETİ", 10, RpFontStyle.Bold, RpTextAnchor.MiddleLeft, ColAccent);
            SetRect(sumLbl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -18f), new Vector2(-32f, 18f));

            refs.TxtSummaryName = CreateText("Txt_Summary_Name", sumCard, font, "Ahmet Demir", 16, RpFontStyle.Bold, RpTextAnchor.MiddleLeft, Color.white);
            SetRect(refs.TxtSummaryName.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -44f), new Vector2(-32f, 24f));

            refs.TxtSummaryMeta = CreateText("Txt_Summary_Meta", sumCard, font, "24 Yaş", 12, RpFontStyle.Bold, RpTextAnchor.MiddleLeft, ColMuted);
            SetRect(refs.TxtSummaryMeta.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -68f), new Vector2(-32f, 18f));

            refs.TxtSummaryAppearance = CreateText("Txt_Summary_Appearance", sumCard, font, "Yüz #0 • Saç #1 • Sakal #0", 11, RpFontStyle.Normal, RpTextAnchor.MiddleLeft, ColMuted);
            SetRect(refs.TxtSummaryAppearance.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -90f), new Vector2(-32f, 18f));

            refs.TxtSummaryColors = CreateText("Txt_Summary_Colors", sumCard, font, "Ten: #E0B28F • Saç: #211915", 11, RpFontStyle.Normal, RpTextAnchor.MiddleLeft, ColMuted);
            SetRect(refs.TxtSummaryColors.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -110f), new Vector2(-32f, 18f));

            Button btnRand = CreateButton("Btn_Randomize", panel, tex, font, "RASTGELE", ColBtn, Color.white, 12, ColBorder);
            SetRect(btnRand.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-110f, 48f), new Vector2(204f, 46f));
            btnRand.onClick.AddListener(() => onRandomize?.Invoke());

            Button btnConfirm = CreateButton("Btn_ConfirmCharacter", panel, tex, font, "KARAKTERİ KAYDET", ColGreen, new Color(0.04f, 0.08f, 0.06f, 1f), 13, new Color(0.35f, 0.95f, 0.72f, 0.5f));
            SetRect(btnConfirm.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(110f, 48f), new Vector2(204f, 46f));
            btnConfirm.onClick.AddListener(() => onConfirm?.Invoke());

            // Sağ alt stüdyo kontrol çubuğu (Döndürme + Kamera + Kıyafet Önizleme)
            RectTransform rotBar = CreateCard("StudioControlBar", root.transform, tex, ColBgPanel, ColBorder);
            rotBar.anchorMin = new Vector2(0.63f, 0f);
            rotBar.anchorMax = new Vector2(0.63f, 0f);
            rotBar.pivot = new Vector2(0.5f, 0f);
            rotBar.anchoredPosition = new Vector2(0f, 24f);
            rotBar.sizeDelta = new Vector2(764f, 54f);
            refs.RotateBar = rotBar.gameObject;
            refs.ControlBarRt = rotBar;

            AddCtrlBtn(rotBar, "Btn_Rotate_L40", tex, font, "-40°", -342f, 50f, () => onRotateDelta?.Invoke(-40f));
            AddCtrlBtn(rotBar, "Btn_Rotate_L10", tex, font, "-10°", -286f, 50f, () => onRotateDelta?.Invoke(-10f));
            AddCtrlBtn(rotBar, "Btn_Rotate_Reset", tex, font, "SIFIRLA", -222f, 66f, onRotateReset);
            AddCtrlBtn(rotBar, "Btn_Rotate_R10", tex, font, "+10°", -158f, 50f, () => onRotateDelta?.Invoke(10f));
            AddCtrlBtn(rotBar, "Btn_Rotate_R40", tex, font, "+40°", -102f, 50f, () => onRotateDelta?.Invoke(40f));

            refs.TxtRotateVal = CreateText("Txt_Rotate_Val", rotBar, font, "0°", 12, RpFontStyle.Bold, RpTextAnchor.MiddleCenter, ColAccent);
            SetRect(refs.TxtRotateVal.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-50f, 0f), new Vector2(44f, 32f));

            AddDivider(rotBar, -18f);

            AddCtrlBtn(rotBar, "Btn_Zoom_Body", tex, font, "TAM BOY", 28f, 74f, () => onSetZoomPreset?.Invoke(3.55f));
            AddCtrlBtn(rotBar, "Btn_Zoom_Face", tex, font, "YÜZ", 98f, 54f, () => onSetZoomPreset?.Invoke(1.45f));
            AddCtrlBtn(rotBar, "Btn_Zoom_Out", tex, font, "-", 152f, 42f, () => onZoomDelta?.Invoke(0.32f));
            AddCtrlBtn(rotBar, "Btn_Zoom_In", tex, font, "+", 200f, 42f, () => onZoomDelta?.Invoke(-0.32f));

            refs.TxtZoomVal = CreateText("Txt_Zoom_Val", rotBar, font, "3.6m", 11, RpFontStyle.Bold, RpTextAnchor.MiddleCenter, ColMuted);
            SetRect(refs.TxtZoomVal.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(248f, 0f), new Vector2(46f, 32f));

            AddDivider(rotBar, 278f);

            Button btnClothes = CreateButton("Btn_Toggle_Clothes", rotBar, tex, font, "KIYAFET", ColAccent, new Color(0.05f, 0.08f, 0.14f, 1f), 11, ColBorder);
            SetRect(btnClothes.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(328f, 0f), new Vector2(82f, 34f));
            btnClothes.onClick.AddListener(() => onToggleClothes?.Invoke());
            refs.ImgClothesToggleBg = btnClothes.GetComponent<Image>();
            refs.TxtClothesToggle = btnClothes.GetComponentInChildren<Text>();

            RectTransform hintBar = CreateCard("StudioHintBar", root.transform, tex, ColBgPanel, ColBorder);
            hintBar.anchorMin = new Vector2(0.63f, 0f);
            hintBar.anchorMax = new Vector2(0.63f, 0f);
            hintBar.pivot = new Vector2(0.5f, 0f);
            hintBar.anchoredPosition = new Vector2(0f, 84f);
            hintBar.sizeDelta = new Vector2(470f, 28f);
            refs.HintBar = hintBar.gameObject;

            Text hintTxt = CreateText("Txt_Hint", hintBar, font, "Sürükle: Karakteri Döndür & Açı  •  Tekerlek: Yakınlaş / Uzaklaş", 11, RpFontStyle.Bold, RpTextAnchor.MiddleCenter, ColMuted);
            Stretch(hintTxt.rectTransform, 6f);

            refs.StudioBackdropObj.SetActive(false);
            refs.MainPanel.SetActive(false);
            refs.RotateBar.SetActive(false);
            refs.HintBar.SetActive(false);
            return refs;
        }

        private static void AddDivider(Transform parent, float xPos)
        {
            GameObject sep = new GameObject("ControlDivider", typeof(RectTransform), typeof(Image));
            sep.transform.SetParent(parent, false);
            SetRect(sep.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(xPos, 0f), new Vector2(1f, 28f));
            sep.GetComponent<Image>().color = ColBorder;
            sep.GetComponent<Image>().raycastTarget = false;
        }

        private static void BuildTabButton(Transform parent, CharCreatorUIReferences refs, RpTextureFactory tex, object font, int idx, string label, float offsetX, Action<int> onSwitchTab)
        {
            Button btn = CreateButton($"Tab_{idx}", parent, tex, font, label, idx == 0 ? ColAccent : ColCard, idx == 0 ? new Color(0.05f, 0.08f, 0.14f, 1f) : Color.white, 12, ColBorder);
            SetRect(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(offsetX, -98f), new Vector2(134f, 36f));
            int captured = idx;
            btn.onClick.AddListener(() => onSwitchTab?.Invoke(captured));

            RectTransform line = new GameObject("ActiveLine", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            line.SetParent(btn.transform, false);
            SetRect(line, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(96f, 2.5f));
            line.GetComponent<Image>().color = Color.white;
            line.GetComponent<Image>().raycastTarget = false;
            line.gameObject.SetActive(idx == 0);

            refs.TabBgs[idx] = btn.GetComponent<Image>();
            refs.TabTexts[idx] = btn.GetComponentInChildren<Text>();
            refs.TabActiveLines[idx] = line.gameObject;
        }

        private static void BuildIdentityTab(Transform parent, CharCreatorUIReferences refs, RpTextureFactory tex, object font,
            Action<string> onFirstChanged, Action<string> onLastChanged, Action<string> onAgeChanged)
        {
            RectTransform tab = CreateTabContainer("Panel_Tab_Identity", parent);
            refs.TabPanels[0] = tab.gameObject;

            Text l1 = CreateText("Lbl_First", tab, font, "İSİM", 11, RpFontStyle.Bold, RpTextAnchor.MiddleLeft, ColMuted);
            SetRect(l1.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(420f, 18f));
            refs.InputFirstName = CreateInput("Input_FirstName", tab, tex, font, "Adınız...", 20, false);
            SetRect(refs.InputFirstName.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(420f, 40f));
            refs.InputFirstName.onValueChanged.AddListener(v => onFirstChanged?.Invoke(v));

            Text l2 = CreateText("Lbl_Last", tab, font, "SOYİSİM", 11, RpFontStyle.Bold, RpTextAnchor.MiddleLeft, ColMuted);
            SetRect(l2.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(420f, 18f));
            refs.InputLastName = CreateInput("Input_LastName", tab, tex, font, "Soyadınız...", 20, false);
            SetRect(refs.InputLastName.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -126f), new Vector2(420f, 40f));
            refs.InputLastName.onValueChanged.AddListener(v => onLastChanged?.Invoke(v));

            Text l3 = CreateText("Lbl_Age", tab, font, "YAŞ (18 - 65)", 11, RpFontStyle.Bold, RpTextAnchor.MiddleLeft, ColMuted);
            SetRect(l3.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(420f, 18f));
            refs.InputAge = CreateInput("Input_Age", tab, tex, font, "24", 2, true);
            SetRect(refs.InputAge.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -204f), new Vector2(420f, 40f));
            refs.InputAge.onValueChanged.AddListener(v => onAgeChanged?.Invoke(v));

            RectTransform noteCard = CreateCard("IdentityNote", tab, tex, ColCard, ColBorder);
            SetRect(noteCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -278f), new Vector2(420f, 74f));
            Text note = CreateText("Txt_Note", noteCard, font, "Kimlik bilgileriniz polis kontrollerinde, banka hesabınızda ve resmi işlemlerde kullanılır. Sadece harf girilebilir.", 11, RpFontStyle.Normal, RpTextAnchor.MiddleLeft, ColMuted);
            Stretch(note.rectTransform, 14f);
        }

        private static void BuildAppearanceTab(Transform parent, CharCreatorUIReferences refs, RpTextureFactory tex, object font,
            Action<int> onStepFace, Action<int> onStepHair, Action<int> onStepBeard)
        {
            RectTransform tab = CreateTabContainer("Panel_Tab_Appearance", parent);
            refs.TabPanels[1] = tab.gameObject;
            tab.gameObject.SetActive(false);

            refs.TxtFaceVal = CreateStepperRow(tab, tex, font, "YÜZ İFADESİ", -44f, () => onStepFace?.Invoke(-1), () => onStepFace?.Invoke(1));
            refs.TxtHairVal = CreateStepperRow(tab, tex, font, "SAÇ STİLİ", -142f, () => onStepHair?.Invoke(-1), () => onStepHair?.Invoke(1));
            refs.TxtBeardVal = CreateStepperRow(tab, tex, font, "SAKAL / BIYIK", -240f, () => onStepBeard?.Invoke(-1), () => onStepBeard?.Invoke(1));
        }

        private static Text CreateStepperRow(Transform parent, RpTextureFactory tex, object font, string title, float yCenter, Action onPrev, Action onNext)
        {
            RectTransform card = CreateCard("Step_" + title, parent, tex, ColCard, ColBorder);
            SetRect(card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yCenter), new Vector2(420f, 80f));

            Text lbl = CreateText("Lbl", card, font, title, 10, RpFontStyle.Bold, RpTextAnchor.MiddleLeft, ColMuted);
            SetRect(lbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(388f, 16f));

            Button bPrev = CreateButton("Btn_Prev", card, tex, font, "<", ColBtn, Color.white, 16, ColBorder);
            SetRect(bPrev.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 28f), new Vector2(46f, 36f));
            bPrev.onClick.AddListener(() => onPrev?.Invoke());

            Text val = CreateText("Val", card, font, "#0", 14, RpFontStyle.Bold, RpTextAnchor.MiddleCenter, Color.white);
            SetRect(val.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(240f, 36f));

            Button bNext = CreateButton("Btn_Next", card, tex, font, ">", ColBtn, Color.white, 16, ColBorder);
            SetRect(bNext.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 28f), new Vector2(46f, 36f));
            bNext.onClick.AddListener(() => onNext?.Invoke());

            return val;
        }

        private static void BuildColorsTab(Transform parent, CharCreatorUIReferences refs, RpTextureFactory tex, object font,
            Action<int> onSelectTarget, Action<int> onStepColor, Action<int> onSelectSwatch)
        {
            RectTransform tab = CreateTabContainer("Panel_Tab_Colors", parent);
            refs.TabPanels[2] = tab.gameObject;
            tab.gameObject.SetActive(false);

            Button bSkin = CreateButton("Btn_ColorTarget_Skin", tab, tex, font, "TEN RENGİ", ColCard, Color.white, 12, ColBorder);
            SetRect(bSkin.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-106f, -26f), new Vector2(202f, 40f));
            bSkin.onClick.AddListener(() => onSelectTarget?.Invoke(0));
            refs.ColorTargetSkinActive = CreateBorderHighlight(bSkin.transform, tex, ColAccent, true);

            Button bHair = CreateButton("Btn_ColorTarget_Hair", tab, tex, font, "SAÇ & SAKAL", ColCard, Color.white, 12, ColBorder);
            SetRect(bHair.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(106f, -26f), new Vector2(202f, 40f));
            bHair.onClick.AddListener(() => onSelectTarget?.Invoke(1));
            refs.ColorTargetHairActive = CreateBorderHighlight(bHair.transform, tex, ColAccent, false);

            RectTransform stepCard = CreateCard("ColorStepCard", tab, tex, ColCard, ColBorder);
            SetRect(stepCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(420f, 68f));

            Button bPrev = CreateButton("Btn_Color_Prev", stepCard, tex, font, "<", ColBtn, Color.white, 16, ColBorder);
            SetRect(bPrev.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(44f, 36f));
            bPrev.onClick.AddListener(() => onStepColor?.Invoke(-1));

            refs.TxtColorTargetActive = CreateText("Txt_ColorTarget_Active", stepCard, font, "Ten Rengi (#E0B28F)", 13, RpFontStyle.Bold, RpTextAnchor.MiddleCenter, Color.white);
            SetRect(refs.TxtColorTargetActive.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(250f, 36f));

            Button bNext = CreateButton("Btn_Color_Next", stepCard, tex, font, ">", ColBtn, Color.white, 16, ColBorder);
            SetRect(bNext.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(44f, 36f));
            bNext.onClick.AddListener(() => onStepColor?.Invoke(1));

            RectTransform palCard = CreateCard("PaletteCard", tab, tex, ColCard, ColBorder);
            SetRect(palCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -236f), new Vector2(420f, 188f));

            Text palLbl = CreateText("Txt_PalLbl", palCard, font, "HIZLI PALET (TEN / SAÇ)", 10, RpFontStyle.Bold, RpTextAnchor.MiddleLeft, ColMuted);
            SetRect(palLbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(388f, 18f));

            for (int i = 0; i < 16; i++)
            {
                int col = i % 8;
                int row = i / 8;
                float x = -157.5f + col * 45f;
                float y = row == 0 ? 18f : -42f;

                GameObject sw = new GameObject($"Swatch_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                sw.transform.SetParent(palCard, false);
                SetRect(sw.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(34f, 34f));

                Image fill = sw.GetComponent<Image>();
                fill.sprite = tex.CircleFill;
                fill.color = Color.white;

                GameObject brd = new GameObject("Border", typeof(RectTransform), typeof(Image));
                brd.transform.SetParent(sw.transform, false);
                Stretch(brd.GetComponent<RectTransform>(), -2f);
                Image bImg = brd.GetComponent<Image>();
                bImg.sprite = tex.RoundedBorder;
                bImg.type = Image.Type.Sliced;
                bImg.color = ColBorder;
                bImg.raycastTarget = false;

                Button btn = sw.GetComponent<Button>();
                btn.targetGraphic = fill;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                int captured = i;
                btn.onClick.AddListener(() => onSelectSwatch?.Invoke(captured));

                refs.SwatchButtons[i] = btn;
                refs.SwatchFills[i] = fill;
                refs.SwatchBorders[i] = bImg;
            }
        }

        private static GameObject CreateBorderHighlight(Transform parent, RpTextureFactory tex, Color col, bool active)
        {
            GameObject go = new GameObject("Highlight", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            Image img = go.GetComponent<Image>();
            img.sprite = tex.RoundedBorder;
            img.type = Image.Type.Sliced;
            img.color = col;
            img.raycastTarget = false;
            go.SetActive(active);
            return go;
        }

        private static void AddCtrlBtn(Transform parent, string name, RpTextureFactory tex, object font, string label, float offsetX, float width, Action onClick)
        {
            Button btn = CreateButton(name, parent, tex, font, label, ColBtn, Color.white, 11, ColBorder);
            SetRect(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(offsetX, 0f), new Vector2(width, 34f));
            btn.onClick.AddListener(() => onClick?.Invoke());
        }

        private static RectTransform CreateTabContainer(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = new Vector2(16f, 232f);
            rt.offsetMax = new Vector2(-16f, -126f);
            return rt;
        }

        private static RectTransform CreateCard(string name, Transform parent, RpTextureFactory tex, Color bgCol, Color borderCol)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = tex.RoundedFill;
            img.type = Image.Type.Sliced;
            img.color = bgCol;

            GameObject border = new GameObject("Border", typeof(RectTransform), typeof(Image));
            border.transform.SetParent(go.transform, false);
            Stretch(border.GetComponent<RectTransform>());
            Image bImg = border.GetComponent<Image>();
            bImg.sprite = tex.RoundedBorder;
            bImg.type = Image.Type.Sliced;
            bImg.color = borderCol;
            bImg.raycastTarget = false;

            return go.GetComponent<RectTransform>();
        }

        private static Button CreateButton(string name, Transform parent, RpTextureFactory tex, object font, string label, Color bgCol, Color textCol, int size, Color borderCol)
        {
            RectTransform rt = CreateCard(name, parent, tex, bgCol, borderCol);
            Image bgImg = rt.GetComponent<Image>();
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            Text t = CreateText("Txt", rt, font, label, size, RpFontStyle.Bold, RpTextAnchor.MiddleCenter, textCol);
            Stretch(t.rectTransform, 4f);
            return btn;
        }

        private static InputField CreateInput(string name, Transform parent, RpTextureFactory tex, object font, string placeholder, int charLimit, bool digitsOnly)
        {
            RectTransform rt = CreateCard(name, parent, tex, new Color(0.055f, 0.065f, 0.092f, 0.98f), ColBorder);
            InputField inp = rt.gameObject.AddComponent<InputField>();
            inp.targetGraphic = rt.GetComponent<Image>();
            inp.navigation = new Navigation { mode = Navigation.Mode.None };
            inp.characterLimit = charLimit;
            if (digitsOnly) inp.contentType = InputField.ContentType.IntegerNumber;

            Text ph = CreateText("Placeholder", rt, font, placeholder, 12, RpFontStyle.Normal, RpTextAnchor.MiddleLeft, ColMuted);
            Stretch(ph.rectTransform, 12f);

            Text txt = CreateText("Text", rt, font, "", 13, RpFontStyle.Bold, RpTextAnchor.MiddleLeft, Color.white);
            txt.supportRichText = false;
            Stretch(txt.rectTransform, 12f);

            inp.placeholder = ph;
            inp.textComponent = txt;
            return inp;
        }

        private static Text CreateText(string name, Transform parent, object font, string content, int size, RpFontStyle style, RpTextAnchor align, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.raycastTarget = false;
            RpUiReflectionHelper.ApplyTextStyle(t, font, style, align, RpHorizWrap.Wrap, RpVertWrap.Overflow);
            return t;
        }

        private static void Stretch(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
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

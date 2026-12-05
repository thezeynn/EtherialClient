using System;
using AtelierClothingClient.RPSystem.Core;
using AtelierClothingClient.RPSystem.UI;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.RPSystem.Bank
{
    public class BankUIReferences
    {
        public GameObject RootObj;
        public GameObject PanelRoot;

        public Text TxtTopCash;
        public Text TxtTopBalance;
        public Text TxtSidebarOwner;
        public Text TxtSidebarIban;

        public readonly GameObject[] Pages = new GameObject[5];
        public readonly GameObject[] NavLines = new GameObject[5];
        public readonly Image[] NavBgs = new Image[5];
        public readonly Image[] NavIcons = new Image[5];
        public readonly Text[] NavTexts = new Text[5];

        // Genel Bakış
        public Text TxtHeroTitle;
        public Text TxtHeroSub;
        public Text TxtStatBank;
        public Text TxtStatBankSub;
        public Text TxtStatCash;
        public Text TxtStatCashSub;
        public Text TxtStatNetWorth;
        public Text TxtStatNetWorthSub;
        public Text TxtStatDebt;
        public Text TxtStatDebtSub;
        public Text TxtRecentLog;
        public Text TxtLimitsInfo;

        // Yatır & Çek
        public Text TxtTxBankVal;
        public Text TxtTxCashVal;
        public Text TxtTxSelectedAmount;
        public InputField InputAtmAmount;
        public Text TxtTxPreviewDetail;

        // Havale
        public InputField InputTransferTarget;
        public Text TxtTrSelectedTarget;
        public InputField InputTransferAmount;
        public InputField InputTransferNote;
        public Text TxtTrSelectedAmount;
        public Text TxtTrLimitInfo;
        public GameObject AliciBosKutusu;
        public Text TxtRecipientPage;
        public readonly GameObject[] RecipientSlots = new GameObject[5];
        public readonly Text[] RecipientNames = new Text[5];
        public readonly Text[] RecipientIbans = new Text[5];

        // Geçmiş
        public Text TxtHistSummary;
        public Text TxtHistPage;
        public GameObject GecmisBosKutusu;
        public readonly GameObject[] HistFilterActiveLines = new GameObject[3];
        public readonly GameObject[] HistSlots = new GameObject[7];
        public readonly Image[] HistBadgeBgs = new Image[7];
        public readonly Text[] HistBadgeTexts = new Text[7];
        public readonly Text[] HistTitles = new Text[7];
        public readonly Text[] HistDetails = new Text[7];
        public readonly Text[] HistDates = new Text[7];
        public readonly Text[] HistAmounts = new Text[7];
        public readonly Text[] HistBalances = new Text[7];

        // Kredi
        public Text TxtLoanMaxEligible;
        public Text TxtLoanInterestInfo;
        public Text TxtLoanCalcPreview;
        public Text TxtLoanActiveStatus;
        public Text TxtLoanCreditScore;
        public Text TxtLoanRemainingDebt;
        public Text TxtLoanInstallment;
        public readonly GameObject[] LoanActiveBorders = new GameObject[4];

        // Toast
        public GameObject ToastObj;
        public Image ToastBorder;
        public Image ToastIconBg;
        public Image ToastIcon;
        public Text TxtToast;
    }

    public static class BankUIBuilder
    {
        public static readonly Color RZemin = Hex("#11151D");
        public static readonly Color RKoyuPanel = Hex("#151A24");
        public static readonly Color RTopBar = Hex("#181E2A");
        public static readonly Color RSidebar = Hex("#161B26");
        public static readonly Color RNavPasif = Hex("#8A98AD");
        public static readonly Color RNavAktifBg = Hex("#222B3C");
        public static readonly Color RKart = Hex("#1B212E");
        public static readonly Color RKartKoyu = Hex("#222938");
        public static readonly Color RKenar = Hex("#2B3447");

        public static readonly Color RMavi = Hex("#4B89F5");
        public static readonly Color RMaviMetin = Hex("#6BA3FF");
        public static readonly Color RCyanKoyu = Hex("#1D2E47");

        public static readonly Color RTuruncuMetin = Hex("#FFC14E");
        public static readonly Color RTuruncuKoyu = Hex("#302516");

        public static readonly Color RYesil = Hex("#22C58B");
        public static readonly Color RYesilMetin = Hex("#4ADEA8");
        public static readonly Color RYesilKoyu = Hex("#153028");

        public static readonly Color RKirmizi = Hex("#EF5350");
        public static readonly Color RKirmiziMetin = Hex("#FF7B78");
        public static readonly Color RKirmiziKoyu = Hex("#331B21");

        public static readonly Color RGri = Hex("#9AA7B8");
        public static readonly Color RGriKoyu = Hex("#69778C");
        public static readonly Color RBeyaz = Hex("#F3F6FA");
        public static readonly Color RMetin = Hex("#E5EAF2");

        private static readonly float[] Kolonlar = { 0f, 0.255f, 0.51f, 0.765f };
        private const float KolonArasi = 0.235f;

        public static BankUIReferences Build(
            RpTextureFactory tex,
            object font,
            Action onClose,
            Action onRefresh,
            Action<int> onSwitchTab,
            Action<decimal> onAddTxAmount,
            Action onSetAllCash,
            Action onSetAllBank,
            Action onClearTxAmount,
            Action<string> onTxInputChanged,
            Action onDeposit,
            Action onWithdraw,
            Action<string> onTransferTargetChanged,
            Action<string> onTransferAmountChanged,
            Action<string> onTransferNoteChanged,
            Action<decimal> onAddTransferAmount,
            Action onClearTransferAmount,
            Action onSendTransfer,
            Action<int> onRecipientPageDelta,
            Action<int> onSelectRecipient,
            Action<int> onSetHistoryFilter,
            Action<int> onHistoryPageDelta,
            Action<int> onSelectLoanPkg,
            Action onApplyLoan,
            Action<bool> onPayLoan)
        {
            tex.EnsureBuilt();
            BankUIReferences refs = new BankUIReferences();

            GameObject root = new GameObject("_AtelierBankCanvas", typeof(RectTransform), typeof(CanvasScaler), typeof(GraphicRaycaster));
            UnityEngine.Object.DontDestroyOnLoad(root);
            refs.RootObj = root;
            RpUiReflectionHelper.ConfigureOverlayCanvas(root, 184);

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform kok = root.GetComponent<RectTransform>();
            Stretch(kok);

            RectTransform panel = Box(kok, "Panel", 0.09f, 0.09f, 0.91f, 0.93f, 0, 0, 0, 0);
            AddRoundedImage(panel.gameObject, tex, RKenar).raycastTarget = true;
            refs.PanelRoot = panel.gameObject;

            RectTransform zemin = Box(panel, "PanelZemin", 0, 0, 1, 1, 1, 1, -1, -1);
            AddRoundedImage(zemin.gameObject, tex, RKoyuPanel).raycastTarget = true;

            BuildTopBar(panel, refs, tex, font, onClose);
            BuildSidebar(panel, refs, tex, font, onSwitchTab);

            RectTransform icerik = Box(panel, "Icerik", 0, 0, 1, 1, 224, 1, -1, -69);
            RectTransform izemin = CornerBox(icerik, "IcerikZemin", 0, 0, 1, 1, RZemin, tex.RoundedBottomRightFill);
            RectTransform sayfaAlani = Box(izemin, "SayfaAlani", 0, 0, 1, 1, 24, 16, -24, -16);

            BuildOverviewPage(sayfaAlani, refs, tex, font, onRefresh, onSwitchTab);
            BuildTxPage(sayfaAlani, refs, tex, font, onAddTxAmount, onSetAllCash, onSetAllBank, onClearTxAmount, onTxInputChanged, onDeposit, onWithdraw);
            BuildTransferPage(sayfaAlani, refs, tex, font, onTransferTargetChanged, onTransferAmountChanged, onTransferNoteChanged, onAddTransferAmount, onClearTransferAmount, onSendTransfer, onRecipientPageDelta, onSelectRecipient);
            BuildHistoryPage(sayfaAlani, refs, tex, font, onSetHistoryFilter, onHistoryPageDelta);
            BuildLoanPage(sayfaAlani, refs, tex, font, onSelectLoanPkg, onApplyLoan, onPayLoan);

            BuildToast(kok, refs, tex, font);

            refs.PanelRoot.SetActive(false);
            refs.ToastObj.SetActive(false);
            return refs;
        }

        private static void BuildTopBar(Transform parent, BankUIReferences refs, RpTextureFactory tex, object font, Action onClose)
        {
            RectTransform bar = CornerBox(parent, "TopBar", 0, 1, 1, 1, RTopBar, tex.RoundedTopFill);
            bar.offsetMin = new Vector2(1, -69);
            bar.offsetMax = new Vector2(-1, -1);
            Line(bar, "TopBarCizgi", 0f, 0f, 1f, 0f, RKenar, 0, 0, 0, 1);

            RectTransform logo = Fixed(bar, "Logo", 0f, 0.5f, 20, -18, 56, 18);
            AddRoundedImage(logo.gameObject, tex, RCyanKoyu);
            AddBorder(logo, tex, new Color(RMavi.r, RMavi.g, RMavi.b, 0.40f));
            AddIcon(logo, "LogoIkon", tex.GetBankIcon(BankIconType.Banka), RMaviMetin, 8f);

            TextFixed(bar, "MarkaMetni", font, 0f, 0.5f, 68, -1, 320, 21, 16, RBeyaz, RpTextAnchor.MiddleLeft, "Merkez Bankası", true);
            TextFixed(bar, "MarkaAltMetni", font, 0f, 0.5f, 68, -21, 320, -3, 9, RGriKoyu, RpTextAnchor.MiddleLeft, "FİNANS & ATM SİSTEMİ", false);

            RectTransform nakitPill = Fixed(bar, "NakitPill", 1f, 0.5f, -516, -18, -304, 18);
            AddRoundedImage(nakitPill.gameObject, tex, RKartKoyu);
            AddBorder(nakitPill, tex, RKenar);
            AddIconFixed(nakitPill, "NakitPillIkon", 0f, 0.5f, 12, -8, 28, 8, tex.GetBankIcon(BankIconType.Nakit), RTuruncuMetin);
            refs.TxtTopCash = TextBox(nakitPill, "Txt_Bank_TopCash", font, 0, 0, 1, 1, 12, RBeyaz, RpTextAnchor.MiddleCenter, "Nakit: 0 $", true, new Vector2(26, 2));

            RectTransform bankaPill = Fixed(bar, "BankaPill", 1f, 0.5f, -292, -18, -66, 18);
            AddRoundedImage(bankaPill.gameObject, tex, RKartKoyu);
            AddBorder(bankaPill, tex, new Color(RYesil.r, RYesil.g, RYesil.b, 0.30f));
            AddIconFixed(bankaPill, "BankaPillIkon", 0f, 0.5f, 12, -8, 28, 8, tex.GetBankIcon(BankIconType.Cuzdan), RYesilMetin);
            refs.TxtTopBalance = TextBox(bankaPill, "Txt_Bank_TopBalance", font, 0, 0, 1, 1, 12, RBeyaz, RpTextAnchor.MiddleCenter, "Banka: 0 $", true, new Vector2(26, 2));

            RectTransform kapat = Fixed(bar, "Btn_Bank_Close", 1f, 0.5f, -54, -18, -18, 18);
            AddRoundedImage(kapat.gameObject, tex, RKirmiziKoyu);
            AddBorder(kapat, tex, new Color(RKirmizi.r, RKirmizi.g, RKirmizi.b, 0.35f));
            Button btnClose = kapat.gameObject.AddComponent<Button>();
            btnClose.navigation = new Navigation { mode = Navigation.Mode.None };
            btnClose.colors = ButtonColors();
            btnClose.onClick.AddListener(() => onClose?.Invoke());
            AddIcon(kapat, "KapatIkon", tex.GetBankIcon(BankIconType.Kapat), RKirmiziMetin, 10f);
        }

        private static void BuildSidebar(Transform parent, BankUIReferences refs, RpTextureFactory tex, object font, Action<int> onSwitchTab)
        {
            RectTransform sidebar = CornerBox(parent, "Sidebar", 0, 0, 0, 1, RSidebar, tex.RoundedBottomLeftFill);
            sidebar.offsetMin = new Vector2(1, 1);
            sidebar.offsetMax = new Vector2(224, -69);
            Line(sidebar, "SidebarCizgi", 1f, 0f, 1f, 1f, RKenar, -1, 0, 0, 0);

            TextFixed(sidebar, "MenuBaslik", font, 0f, 1f, 20, -30, 200, -14, 10, RGriKoyu, RpTextAnchor.MiddleLeft, "BANKACILIK", true);
            BuildNavBtn(sidebar, refs, tex, font, 0, "GENEL BAKIŞ", BankIconType.Panel, -38, onSwitchTab);
            BuildNavBtn(sidebar, refs, tex, font, 1, "YATIR & ÇEK", BankIconType.YatirCek, -86, onSwitchTab);
            BuildNavBtn(sidebar, refs, tex, font, 2, "HAVALE & EFT", BankIconType.Havale, -134, onSwitchTab);
            BuildNavBtn(sidebar, refs, tex, font, 3, "HESAP GEÇMİŞİ", BankIconType.Gecmis, -182, onSwitchTab);
            BuildNavBtn(sidebar, refs, tex, font, 4, "KREDİ & BORÇ", BankIconType.Kredi, -230, onSwitchTab);

            RectTransform hesapKart = Fixed(sidebar, "HesapBilgiKarti", 0f, 0f, 14, 14, 210, 168);
            AddRoundedImage(hesapKart.gameObject, tex, RKart);
            AddBorder(hesapKart, tex, RKenar);

            RectTransform nokta = Fixed(hesapKart, "HesapNokta", 0f, 1f, 14, -22, 22, -14);
            Image nImg = nokta.gameObject.AddComponent<Image>();
            nImg.sprite = tex.CircleFill;
            nImg.color = RYesil;
            nImg.raycastTarget = false;

            TextFixed(hesapKart, "HesapKartBaslik", font, 0f, 1f, 28, -29, 184, -7, 11, RBeyaz, RpTextAnchor.MiddleLeft, "HESAP BİLGİSİ", true);
            refs.TxtSidebarOwner = TextFixed(hesapKart, "Txt_Bank_SidebarOwner", font, 0f, 1f, 14, -56, 184, -36, 12, RMetin, RpTextAnchor.MiddleLeft, "-", true);
            refs.TxtSidebarIban = TextFixed(hesapKart, "Txt_Bank_SidebarIban", font, 0f, 1f, 14, -80, 184, -60, 12, RMaviMetin, RpTextAnchor.MiddleLeft, "TR-000000", true);
            TextFixed(hesapKart, "SidebarKisayol", font, 0f, 1f, 14, -120, 184, -84, 10, RGri, RpTextAnchor.UpperLeft,
                "• ESC : Bankayı Kapat\n• /iban : Hesap No Öğren", false);

            Line(hesapKart, "HesapAyirac", 0f, 0f, 1f, 0f, RKenar, 14, 28, -14, 29);
            TextFixed(hesapKart, "SurumMetni", font, 0f, 0f, 14, 6, 184, 22, 9, RGriKoyu, RpTextAnchor.MiddleLeft, "v1.0  •  MERKEZ BANKASI", false);
        }

        private static void BuildNavBtn(Transform sidebar, BankUIReferences refs, RpTextureFactory tex, object font, int idx, string label, BankIconType icon, float yTop, Action<int> onSwitchTab)
        {
            RectTransform btnRt = Fixed(sidebar, "Nav_" + idx, 0f, 1f, 12, yTop - 42, 212, yTop);
            Image bg = AddRoundedImage(btnRt.gameObject, tex, idx == 0 ? RNavAktifBg : new Color(0, 0, 0, 0));
            Button b = btnRt.gameObject.AddComponent<Button>();
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.colors = ButtonColors();
            b.targetGraphic = bg;
            int captured = idx;
            b.onClick.AddListener(() => onSwitchTab?.Invoke(captured));

            RectTransform cizgi = Fixed(btnRt, "NavCizgi", 0f, 0.5f, 4, -9, 7, 9);
            Image cimg = cizgi.gameObject.AddComponent<Image>();
            cimg.color = RMaviMetin;
            cimg.raycastTarget = false;
            cizgi.gameObject.SetActive(idx == 0);

            Image ic = AddIconFixed(btnRt, "NavIkon", 0f, 0.5f, 18, -8, 34, 8, tex.GetBankIcon(icon), idx == 0 ? RMaviMetin : RNavPasif);
            Text tx = TextFixed(btnRt, "NavMetin", font, 0f, 0.5f, 44, -12, 188, 12, 12, idx == 0 ? RBeyaz : RNavPasif, RpTextAnchor.MiddleLeft, label, true);

            refs.NavBgs[idx] = bg;
            refs.NavLines[idx] = cizgi.gameObject;
            refs.NavIcons[idx] = ic;
            refs.NavTexts[idx] = tx;
        }

        private static void BuildOverviewPage(Transform parent, BankUIReferences refs, RpTextureFactory tex, object font, Action onRefresh, Action<int> onSwitchTab)
        {
            RectTransform sayfa = Box(parent, "SayfaBankaOzet", 0, 0, 1, 1, 0, 0, 0, 0);
            refs.Pages[0] = sayfa.gameObject;

            RectTransform hero = Card(sayfa, "GenelHero", tex, 0f, 0.855f, 1f, 0.995f, RKart);
            RectTransform heroNokta = Fixed(hero, "HeroNokta", 0f, 0.5f, 18, -16, 50, 16);
            AddRoundedImage(heroNokta.gameObject, tex, RCyanKoyu);
            AddBorder(heroNokta, tex, new Color(RMavi.r, RMavi.g, RMavi.b, 0.30f));
            AddIcon(heroNokta, "HeroIkon", tex.GetBankIcon(BankIconType.Banka), RMaviMetin, 7f);

            refs.TxtHeroTitle = TextBox(hero, "Txt_Bank_HeroTitle", font, 0.055f, 0.48f, 0.72f, 0.88f, 15, RBeyaz, RpTextAnchor.MiddleLeft, "Hoş Geldin", true);
            refs.TxtHeroSub = TextBox(hero, "Txt_Bank_HeroSub", font, 0.055f, 0.12f, 0.78f, 0.48f, 11, RGri, RpTextAnchor.MiddleLeft, "-", false);
            IconBtn(hero, "Btn_Bank_Refresh", tex, font, 0.84f, 0.22f, 0.985f, 0.78f, RKartKoyu, RMetin, BankIconType.Yenile, "YENİLE", 11, true, onRefresh);

            CreateStatCard(sayfa, "StatBanka", tex, font, Kolonlar[0], Kolonlar[0] + KolonArasi, RYesilMetin, RYesilKoyu, BankIconType.Cuzdan,
                "BANKA BAKİYESİ", out refs.TxtStatBank, "0 $", out refs.TxtStatBankSub, "Vadesiz mevduat hesabı");
            CreateStatCard(sayfa, "StatNakit", tex, font, Kolonlar[1], Kolonlar[1] + KolonArasi, RTuruncuMetin, RTuruncuKoyu, BankIconType.Nakit,
                "ÜZERİNDEKİ NAKİT", out refs.TxtStatCash, "0 $", out refs.TxtStatCashSub, "Envanterinizdeki nakit para");
            CreateStatCard(sayfa, "StatNet", tex, font, Kolonlar[2], Kolonlar[2] + KolonArasi, RMaviMetin, RCyanKoyu, BankIconType.Panel,
                "TOPLAM VARLIK", out refs.TxtStatNetWorth, "0 $", out refs.TxtStatNetWorthSub, "Banka + Nakit - Borç");
            CreateStatCard(sayfa, "StatBorc", tex, font, Kolonlar[3], Kolonlar[3] + KolonArasi, RKirmiziMetin, RKirmiziKoyu, BankIconType.Kredi,
                "KREDİ BORCU", out refs.TxtStatDebt, "BORÇ YOK", out refs.TxtStatDebtSub, "Kredi Limiti: 0 $");

            RectTransform logKart = Card(sayfa, "OzetLogKart", tex, 0f, 0.00f, 0.56f, 0.555f, RKart);
            TextBox(logKart, "LogBaslik", font, 0.03f, 0.85f, 0.97f, 0.97f, 12, RBeyaz, RpTextAnchor.MiddleLeft, "SON HESAP HAREKETLERİ", true);
            Line(logKart, "LogAyirac", 0.03f, 0.84f, 0.97f, 0.843f, RKenar);
            Text logMetni = TextBox(logKart, "Txt_Bank_RecentLog", font, 0, 0, 1, 0.83f, 12, RMetin, RpTextAnchor.UpperLeft, "-", false, new Vector2(18, 12));
            logMetni.resizeTextForBestFit = false;
            logMetni.lineSpacing = 1.42f;
            refs.TxtRecentLog = logMetni;

            RectTransform hizliKart = Card(sayfa, "HizliKart", tex, 0.58f, 0.295f, 1f, 0.555f, RKart);
            TextBox(hizliKart, "HizliBaslik", font, 0.04f, 0.76f, 0.96f, 0.96f, 12, RBeyaz, RpTextAnchor.MiddleLeft, "HIZLI İŞLEMLER", true);
            Line(hizliKart, "HizliAyirac", 0.04f, 0.74f, 0.96f, 0.746f, RKenar);
            IconBtn(hizliKart, "Btn_QuickDeposit", tex, font, 0.04f, 0.41f, 0.485f, 0.68f, RYesilKoyu, RYesilMetin, BankIconType.YatirCek, "YATIR / ÇEK", 11, true, () => onSwitchTab?.Invoke(1));
            IconBtn(hizliKart, "Btn_QuickTransfer", tex, font, 0.515f, 0.41f, 0.96f, 0.68f, RCyanKoyu, RMaviMetin, BankIconType.Havale, "HAVALE YAP", 11, true, () => onSwitchTab?.Invoke(2));
            IconBtn(hizliKart, "Btn_QuickHistory", tex, font, 0.04f, 0.08f, 0.485f, 0.35f, RKartKoyu, RMetin, BankIconType.Gecmis, "GEÇMİŞ", 11, true, () => onSwitchTab?.Invoke(3));
            IconBtn(hizliKart, "Btn_QuickLoan", tex, font, 0.515f, 0.08f, 0.96f, 0.35f, RTuruncuKoyu, RTuruncuMetin, BankIconType.Kredi, "KREDİ ÇEK", 11, true, () => onSwitchTab?.Invoke(4));

            RectTransform limitKart = Card(sayfa, "LimitKart", tex, 0.58f, 0.00f, 1f, 0.270f, RKart);
            TextBox(limitKart, "LimitBaslik", font, 0.04f, 0.72f, 0.96f, 0.94f, 12, RBeyaz, RpTextAnchor.MiddleLeft, "HESAP LİMİTLERİ & BİLGİ", true);
            Line(limitKart, "LimitAyirac", 0.04f, 0.70f, 0.96f, 0.706f, RKenar);
            Text limitMetni = TextBox(limitKart, "Txt_Bank_LimitsInfo", font, 0, 0, 1, 0.68f, 11, RGri, RpTextAnchor.UpperLeft, "-", false, new Vector2(18, 10));
            limitMetni.resizeTextForBestFit = false;
            limitMetni.lineSpacing = 1.35f;
            refs.TxtLimitsInfo = limitMetni;
        }

        private static void CreateStatCard(Transform parent, string name, RpTextureFactory tex, object font, float x0, float x1, Color accent, Color iconBg, BankIconType icon,
            string label, out Text valText, string defVal, out Text subText, string defSub)
        {
            RectTransform kart = Card(parent, name, tex, x0, 0.585f, x1, 0.830f, RKart);
            TextBox(kart, name + "Lbl", font, 0.08f, 0.72f, 0.75f, 0.90f, 10, RGri, RpTextAnchor.MiddleLeft, label, true);

            RectTransform rozet = Fixed(kart, name + "Rozet", 1f, 1f, -46, -44, -14, -12);
            AddRoundedImage(rozet.gameObject, tex, iconBg);
            AddBorder(rozet, tex, new Color(accent.r, accent.g, accent.b, 0.25f));
            AddIcon(rozet, name + "Ikon", tex.GetBankIcon(icon), accent, 8f);

            valText = TextBox(kart, name + "Val", font, 0.08f, 0.30f, 0.92f, 0.68f, 28, RBeyaz, RpTextAnchor.MiddleLeft, defVal, true);
            Line(kart, name + "Cizgi", 0.08f, 0.24f, 0.92f, 0.245f, RKenar);
            subText = TextBox(kart, name + "Sub", font, 0.08f, 0.05f, 0.92f, 0.22f, 10, RGriKoyu, RpTextAnchor.MiddleLeft, defSub, false);
        }

        private static void BuildTxPage(
            Transform parent, BankUIReferences refs, RpTextureFactory tex, object font,
            Action<decimal> onAddTxAmount, Action onSetAllCash, Action onSetAllBank, Action onClearTxAmount,
            Action<string> onTxInputChanged, Action onDeposit, Action onWithdraw)
        {
            RectTransform sayfa = Box(parent, "SayfaBankaIslemler", 0, 0, 1, 1, 0, 0, 0, 0);
            sayfa.gameObject.SetActive(false);
            refs.Pages[1] = sayfa.gameObject;

            TextBox(sayfa, "IslemlerBaslik", font, 0f, 0.925f, 0.60f, 0.995f, 16, RBeyaz, RpTextAnchor.MiddleLeft, "NAKİT YATIRMA & ÇEKME TERMİNALİ", true);

            RectTransform sol = Card(sayfa, "IslemlerSolKart", tex, 0f, 0f, 0.56f, 0.90f, RKart);
            RectTransform bKutu = RBox(sol, "TxBankaPill", tex, 0.04f, 0.80f, 0.485f, 0.94f, RKoyuPanel);
            AddBorder(bKutu, tex, RKenar);
            TextBox(bKutu, "TxBankaLbl", font, 0.08f, 0.55f, 0.92f, 0.88f, 10, RGri, RpTextAnchor.MiddleLeft, "BANKA BAKİYESİ", true);
            refs.TxtTxBankVal = TextBox(bKutu, "Txt_Tx_BankVal", font, 0.08f, 0.10f, 0.92f, 0.55f, 18, RYesilMetin, RpTextAnchor.MiddleLeft, "0 $", true);

            RectTransform nKutu = RBox(sol, "TxNakitPill", tex, 0.515f, 0.80f, 0.96f, 0.94f, RKoyuPanel);
            AddBorder(nKutu, tex, RKenar);
            TextBox(nKutu, "TxNakitLbl", font, 0.08f, 0.55f, 0.92f, 0.88f, 10, RGri, RpTextAnchor.MiddleLeft, "ÜZERİNİZDEKİ NAKİT", true);
            refs.TxtTxCashVal = TextBox(nKutu, "Txt_Tx_CashVal", font, 0.08f, 0.10f, 0.92f, 0.55f, 18, RTuruncuMetin, RpTextAnchor.MiddleLeft, "0 $", true);

            TextBox(sol, "TxInputLbl", font, 0.04f, 0.69f, 0.50f, 0.76f, 10, RGri, RpTextAnchor.MiddleLeft, "İŞLEM TUTARI ($)", true);
            refs.TxtTxSelectedAmount = TextBox(sol, "Txt_Tx_SelectedAmount", font, 0.45f, 0.69f, 0.96f, 0.76f, 12, RMaviMetin, RpTextAnchor.MiddleRight, "Seçilen Tutar: 1.000 $", true);

            refs.InputAtmAmount = CreateInput(sol, "Input_AtmAmount", tex, font, 0.04f, 0.56f, 0.96f, 0.68f, "Tutar giriniz (Örn: 2500)...", true, 12);
            refs.InputAtmAmount.onValueChanged.AddListener(v => onTxInputChanged?.Invoke(v));

            FlatBtn(sol, "Btn_Amt_500", tex, font, 0.04f, 0.42f, 0.255f, 0.52f, RKartKoyu, "+500 $", 12, RMetin, () => onAddTxAmount?.Invoke(500m));
            FlatBtn(sol, "Btn_Amt_1000", tex, font, 0.275f, 0.42f, 0.49f, 0.52f, RKartKoyu, "+1.000 $", 12, RMetin, () => onAddTxAmount?.Invoke(1000m));
            FlatBtn(sol, "Btn_Amt_5000", tex, font, 0.51f, 0.42f, 0.725f, 0.52f, RKartKoyu, "+5.000 $", 12, RMetin, () => onAddTxAmount?.Invoke(5000m));
            FlatBtn(sol, "Btn_Amt_10000", tex, font, 0.745f, 0.42f, 0.96f, 0.52f, RKartKoyu, "+10.000 $", 12, RMetin, () => onAddTxAmount?.Invoke(10000m));

            FlatBtn(sol, "Btn_Amt_AllCash", tex, font, 0.04f, 0.29f, 0.34f, 0.39f, RCyanKoyu, "TÜM NAKİT", 11, RMaviMetin, onSetAllCash);
            FlatBtn(sol, "Btn_Amt_AllBank", tex, font, 0.36f, 0.29f, 0.66f, 0.39f, RCyanKoyu, "TÜM BANKA", 11, RMaviMetin, onSetAllBank);
            FlatBtn(sol, "Btn_Amt_Clear", tex, font, 0.68f, 0.29f, 0.96f, 0.39f, RKirmiziKoyu, "SIFIRLA", 11, RKirmiziMetin, onClearTxAmount);

            IconBtn(sol, "Btn_AtmDeposit", tex, font, 0.04f, 0.06f, 0.485f, 0.21f, RYesil, RBeyaz, BankIconType.Onay, "BANKAYA YATIR", 13, false, onDeposit);
            IconBtn(sol, "Btn_AtmWithdraw", tex, font, 0.515f, 0.06f, 0.96f, 0.21f, RMavi, RBeyaz, BankIconType.Nakit, "NAKİT ÇEK", 13, false, onWithdraw);

            RectTransform sag = Card(sayfa, "IslemlerSagKart", tex, 0.58f, 0f, 1f, 0.90f, RKart);
            TextBox(sag, "TxOnizlemeBaslik", font, 0.05f, 0.86f, 0.95f, 0.95f, 13, RBeyaz, RpTextAnchor.MiddleLeft, "İŞLEM ÖNİZLEME & GÜVENLİK", true);
            Line(sag, "TxOnizlemeCizgi", 0.05f, 0.84f, 0.95f, 0.845f, RKenar);

            Text prevMetin = TextBox(sag, "Txt_Tx_PreviewDetail", font, 0, 0, 1, 0.82f, 12, RMetin, RpTextAnchor.UpperLeft, "-", false, new Vector2(20, 18));
            prevMetin.resizeTextForBestFit = false;
            prevMetin.lineSpacing = 1.45f;
            refs.TxtTxPreviewDetail = prevMetin;
        }

        private static void BuildTransferPage(
            Transform parent, BankUIReferences refs, RpTextureFactory tex, object font,
            Action<string> onTargetChanged, Action<string> onAmtChanged, Action<string> onNoteChanged,
            Action<decimal> onAddTransferAmt, Action onClearTransferAmt, Action onSendTransfer,
            Action<int> onRecipientPageDelta, Action<int> onSelectRecipient)
        {
            RectTransform sayfa = Box(parent, "SayfaBankaHavale", 0, 0, 1, 1, 0, 0, 0, 0);
            sayfa.gameObject.SetActive(false);
            refs.Pages[2] = sayfa.gameObject;

            TextBox(sayfa, "HavaleBaslik", font, 0f, 0.925f, 0.60f, 0.995f, 16, RBeyaz, RpTextAnchor.MiddleLeft, "HAVALE & EFT TRANSFERİ", true);

            RectTransform sol = Card(sayfa, "HavaleSolKart", tex, 0f, 0f, 0.51f, 0.90f, RKart);
            TextBox(sol, "TrTargetLbl", font, 0.05f, 0.86f, 0.95f, 0.93f, 10, RGri, RpTextAnchor.MiddleLeft, "ALICI AD SOYAD VEYA HESAP NO (IBAN)", true);
            refs.InputTransferTarget = CreateInput(sol, "Input_TransferTarget", tex, font, 0.05f, 0.74f, 0.95f, 0.85f, "Örn: TR-123456 veya Mehmet Kaya...", false, 32);
            refs.InputTransferTarget.onValueChanged.AddListener(v => onTargetChanged?.Invoke(v));
            refs.TxtTrSelectedTarget = TextBox(sol, "Txt_Tr_SelectedTarget", font, 0.05f, 0.67f, 0.95f, 0.73f, 11, RMaviMetin, RpTextAnchor.MiddleLeft, "Alıcı: Seçilmedi", true);

            TextBox(sol, "TrAmountLbl", font, 0.05f, 0.59f, 0.95f, 0.65f, 10, RGri, RpTextAnchor.MiddleLeft, "TRANSFER TUTARI ($)", true);
            refs.InputTransferAmount = CreateInput(sol, "Input_TransferAmount", tex, font, 0.05f, 0.47f, 0.95f, 0.58f, "Gönderilecek tutar...", true, 12);
            refs.InputTransferAmount.onValueChanged.AddListener(v => onAmtChanged?.Invoke(v));

            FlatBtn(sol, "Btn_Tr_1000", tex, font, 0.05f, 0.36f, 0.26f, 0.44f, RKartKoyu, "+1.000 $", 11, RMetin, () => onAddTransferAmt?.Invoke(1000m));
            FlatBtn(sol, "Btn_Tr_5000", tex, font, 0.28f, 0.36f, 0.49f, 0.44f, RKartKoyu, "+5.000 $", 11, RMetin, () => onAddTransferAmt?.Invoke(5000m));
            FlatBtn(sol, "Btn_Tr_10000", tex, font, 0.51f, 0.36f, 0.72f, 0.44f, RKartKoyu, "+10.000 $", 11, RMetin, () => onAddTransferAmt?.Invoke(10000m));
            FlatBtn(sol, "Btn_Tr_Clear", tex, font, 0.74f, 0.36f, 0.95f, 0.44f, RKirmiziKoyu, "SIFIRLA", 11, RKirmiziMetin, onClearTransferAmt);

            TextBox(sol, "TrNoteLbl", font, 0.05f, 0.28f, 0.95f, 0.34f, 10, RGri, RpTextAnchor.MiddleLeft, "AÇIKLAMA (OPSİYONEL)", true);
            refs.InputTransferNote = CreateInput(sol, "Input_TransferNote", tex, font, 0.05f, 0.17f, 0.95f, 0.27f, "Örn: Araç satışı, kira ödemesi...", false, 40);
            refs.InputTransferNote.onValueChanged.AddListener(v => onNoteChanged?.Invoke(v));

            refs.TxtTrSelectedAmount = TextBox(sol, "Txt_Tr_SelectedAmount", font, 0.05f, 0.105f, 0.95f, 0.16f, 11, RGri, RpTextAnchor.MiddleLeft, "Tutar: 0 $  •  Komisyon: 0 $  •  Toplam: 0 $", true);
            IconBtn(sol, "Btn_AtmTransfer", tex, font, 0.05f, 0.02f, 0.95f, 0.10f, RMavi, RBeyaz, BankIconType.Havale, "HAVALE GÖNDER", 13, false, onSendTransfer);

            RectTransform sag = Card(sayfa, "HavaleSagKart", tex, 0.53f, 0f, 1f, 0.90f, RKart);
            TextBox(sag, "AliciListeBaslik", font, 0.05f, 0.88f, 0.95f, 0.96f, 12, RBeyaz, RpTextAnchor.MiddleLeft, "ÇEVRİMİÇİ VATANDAŞLAR (HIZLI SEÇ)", true);
            Line(sag, "AliciAyirac", 0.05f, 0.865f, 0.95f, 0.87f, RKenar);

            for (int i = 0; i < 5; i++)
            {
                float yMax = 0.84f - i * 0.132f;
                float yMin = yMax - 0.115f;
                RectTransform slot = RBox(sag, "AliciSlot_" + i, tex, 0.05f, yMin, 0.95f, yMax, RKoyuPanel);
                AddBorder(slot, tex, RKenar);
                refs.RecipientNames[i] = TextBox(slot, "AliciAd_" + i, font, 0.04f, 0.45f, 0.72f, 0.90f, 13, RBeyaz, RpTextAnchor.MiddleLeft, "-", true);
                refs.RecipientIbans[i] = TextBox(slot, "AliciIban_" + i, font, 0.04f, 0.08f, 0.72f, 0.45f, 10, RGri, RpTextAnchor.MiddleLeft, "-", false);
                int captured = i;
                FlatBtn(slot, "Btn_SelectRecipient_" + i, tex, font, 0.74f, 0.18f, 0.96f, 0.82f, RCyanKoyu, "SEÇ", 11, RMaviMetin, () => onSelectRecipient?.Invoke(captured));
                refs.RecipientSlots[i] = slot.gameObject;
            }

            refs.AliciBosKutusu = EmptyStateBox(sag, "AliciBosKutusu", tex, font, "Sunucuda çevrimiçi başka vatandaş bulunmuyor.", 0.30f, 0.70f);
            refs.TxtTrLimitInfo = TextBox(sag, "Txt_Tr_LimitInfo", font, 0.05f, 0.10f, 0.95f, 0.17f, 10, RGri, RpTextAnchor.MiddleLeft, "Günlük Kalan Limit: 50.000 / 50.000 $", false);
            FlatBtn(sag, "Btn_Recipient_Prev", tex, font, 0.05f, 0.02f, 0.25f, 0.09f, RKartKoyu, "< GERİ", 11, RMetin, () => onRecipientPageDelta?.Invoke(-1));
            refs.TxtRecipientPage = TextBox(sag, "Txt_Recipient_Page", font, 0.27f, 0.02f, 0.73f, 0.09f, 11, RGri, RpTextAnchor.MiddleCenter, "Sayfa 1/1", false);
            FlatBtn(sag, "Btn_Recipient_Next", tex, font, 0.75f, 0.02f, 0.95f, 0.09f, RKartKoyu, "İLERİ >", 11, RMetin, () => onRecipientPageDelta?.Invoke(1));
        }

        private static void BuildHistoryPage(Transform parent, BankUIReferences refs, RpTextureFactory tex, object font, Action<int> onSetFilter, Action<int> onPageDelta)
        {
            RectTransform sayfa = Box(parent, "SayfaBankaGecmis", 0, 0, 1, 1, 0, 0, 0, 0);
            sayfa.gameObject.SetActive(false);
            refs.Pages[3] = sayfa.gameObject;

            TextBox(sayfa, "GecmisBaslik", font, 0f, 0.925f, 0.50f, 0.995f, 16, RBeyaz, RpTextAnchor.MiddleLeft, "HESAP HAREKETLERİ", true);
            refs.TxtHistSummary = TextBox(sayfa, "Txt_Hist_Summary", font, 0.50f, 0.925f, 1f, 0.995f, 11, RGri, RpTextAnchor.MiddleRight, "Toplam 0 işlem", false);

            refs.HistFilterActiveLines[0] = FilterBtn(sayfa, "Btn_Hist_Filter_All", tex, font, 0f, 0.14f, "TÜMÜ", RMaviMetin, true, () => onSetFilter?.Invoke(0));
            refs.HistFilterActiveLines[1] = FilterBtn(sayfa, "Btn_Hist_Filter_In", tex, font, 0.155f, 0.305f, "GİRİŞ (+)", RYesilMetin, false, () => onSetFilter?.Invoke(1));
            refs.HistFilterActiveLines[2] = FilterBtn(sayfa, "Btn_Hist_Filter_Out", tex, font, 0.32f, 0.47f, "ÇIKIŞ (-)", RKirmiziMetin, false, () => onSetFilter?.Invoke(2));

            for (int i = 0; i < 7; i++)
            {
                float yMax = 0.835f - i * 0.106f;
                float yMin = yMax - 0.094f;
                RectTransform slot = RBox(sayfa, "GecmisSlot_" + i, tex, 0f, yMin, 1f, yMax, RKart);
                AddBorder(slot, tex, RKenar);

                RectTransform badge = RBox(slot, "GecmisTurBadge_" + i, tex, 0.015f, 0.22f, 0.125f, 0.78f, RYesilKoyu);
                refs.HistBadgeBgs[i] = badge.GetComponent<Image>();
                refs.HistBadgeTexts[i] = TextBox(badge, "GecmisTurText_" + i, font, 0, 0, 1, 1, 10, RYesilMetin, RpTextAnchor.MiddleCenter, "GİRİŞ", true);

                refs.HistTitles[i] = TextBox(slot, "GecmisBaslik_" + i, font, 0.145f, 0.48f, 0.62f, 0.88f, 13, RBeyaz, RpTextAnchor.MiddleLeft, "-", true);
                refs.HistDetails[i] = TextBox(slot, "GecmisDetay_" + i, font, 0.145f, 0.12f, 0.62f, 0.46f, 10, RGri, RpTextAnchor.MiddleLeft, "-", false);
                refs.HistDates[i] = TextBox(slot, "GecmisTarih_" + i, font, 0.63f, 0.20f, 0.78f, 0.80f, 11, RGriKoyu, RpTextAnchor.MiddleCenter, "-", false);
                refs.HistAmounts[i] = TextBox(slot, "GecmisTutar_" + i, font, 0.79f, 0.48f, 0.985f, 0.88f, 14, RBeyaz, RpTextAnchor.MiddleRight, "0 $", true);
                refs.HistBalances[i] = TextBox(slot, "GecmisBakiye_" + i, font, 0.79f, 0.12f, 0.985f, 0.46f, 10, RGriKoyu, RpTextAnchor.MiddleRight, "Bakiye: 0 $", false);
                refs.HistSlots[i] = slot.gameObject;
            }

            refs.GecmisBosKutusu = EmptyStateBox(sayfa, "GecmisBosKutusu", tex, font, "Seçili filtreye uygun işlem kaydı bulunamadı.", 0.30f, 0.68f);

            FlatBtn(sayfa, "Btn_Hist_Prev", tex, font, 0.32f, 0.01f, 0.42f, 0.075f, RKartKoyu, "< GERİ", 11, RMetin, () => onPageDelta?.Invoke(-1));
            refs.TxtHistPage = TextBox(sayfa, "Txt_Hist_Page", font, 0.43f, 0.01f, 0.57f, 0.075f, 12, RGri, RpTextAnchor.MiddleCenter, "Sayfa 1/1", false);
            FlatBtn(sayfa, "Btn_Hist_Next", tex, font, 0.58f, 0.01f, 0.68f, 0.075f, RKartKoyu, "İLERİ >", 11, RMetin, () => onPageDelta?.Invoke(1));
        }

        private static GameObject FilterBtn(Transform parent, string name, RpTextureFactory tex, object font, float x0, float x1, string label, Color col, bool active, Action onClick)
        {
            Button btn = FlatBtn(parent, name, tex, font, x0, 0.855f, x1, 0.91f, RKartKoyu, label, 11, col, onClick);
            RectTransform line = Line(btn.transform, name + "_Line", 0.10f, 0.04f, 0.90f, 0.14f, col);
            line.gameObject.SetActive(active);
            return line.gameObject;
        }

        private static void BuildLoanPage(Transform parent, BankUIReferences refs, RpTextureFactory tex, object font, Action<int> onSelectLoanPkg, Action onApplyLoan, Action<bool> onPayLoan)
        {
            RectTransform sayfa = Box(parent, "SayfaBankaKredi", 0, 0, 1, 1, 0, 0, 0, 0);
            sayfa.gameObject.SetActive(false);
            refs.Pages[4] = sayfa.gameObject;

            TextBox(sayfa, "KrediBaslik", font, 0f, 0.925f, 0.60f, 0.995f, 16, RBeyaz, RpTextAnchor.MiddleLeft, "BİREYSEL KREDİ & BORÇ YÖNETİMİ", true);

            RectTransform sol = Card(sayfa, "KrediSolKart", tex, 0f, 0f, 0.51f, 0.90f, RKart);
            refs.TxtLoanMaxEligible = TextBox(sol, "Txt_Loan_MaxEligible", font, 0.05f, 0.84f, 0.95f, 0.94f, 14, RMaviMetin, RpTextAnchor.MiddleLeft, "Maksimum Kredi Limiti: 25.000 $", true);
            refs.TxtLoanInterestInfo = TextBox(sol, "Txt_Loan_InterestInfo", font, 0.05f, 0.76f, 0.95f, 0.83f, 11, RGri, RpTextAnchor.MiddleLeft, "Faiz Oranı: %15  •  Vade: 5 Maaş Taksiti", false);

            refs.LoanActiveBorders[0] = LoanPkgBtn(sol, "Btn_Loan_5K", tex, font, 0.05f, 0.60f, 0.485f, 0.72f, "5.000 $", false, () => onSelectLoanPkg?.Invoke(0));
            refs.LoanActiveBorders[1] = LoanPkgBtn(sol, "Btn_Loan_10K", tex, font, 0.515f, 0.60f, 0.95f, 0.72f, "10.000 $", true, () => onSelectLoanPkg?.Invoke(1));
            refs.LoanActiveBorders[2] = LoanPkgBtn(sol, "Btn_Loan_25K", tex, font, 0.05f, 0.45f, 0.485f, 0.57f, "25.000 $", false, () => onSelectLoanPkg?.Invoke(2));
            refs.LoanActiveBorders[3] = LoanPkgBtn(sol, "Btn_Loan_50K", tex, font, 0.515f, 0.45f, 0.95f, 0.57f, "50.000 $", false, () => onSelectLoanPkg?.Invoke(3));

            RectTransform calcBox = RBox(sol, "LoanCalcBox", tex, 0.05f, 0.19f, 0.95f, 0.41f, RKoyuPanel);
            AddBorder(calcBox, tex, RKenar);
            Text calcMetin = TextBox(calcBox, "Txt_Loan_CalcPreview", font, 0, 0, 1, 1, 12, RMetin, RpTextAnchor.MiddleLeft, "-", false, new Vector2(16, 10));
            calcMetin.lineSpacing = 1.45f;
            refs.TxtLoanCalcPreview = calcMetin;

            IconBtn(sol, "Btn_Loan_Apply", tex, font, 0.05f, 0.04f, 0.95f, 0.15f, RYesil, RBeyaz, BankIconType.Onay, "KREDİ BAŞVURUSUNU ONAYLA", 13, false, onApplyLoan);

            RectTransform sag = Card(sayfa, "KrediSagKart", tex, 0.53f, 0f, 1f, 0.90f, RKart);
            refs.TxtLoanActiveStatus = TextBox(sag, "Txt_Loan_ActiveStatus", font, 0.05f, 0.84f, 0.95f, 0.94f, 13, RTuruncuMetin, RpTextAnchor.MiddleLeft, "DURUM: AKTİF BORÇ YOK", true);
            refs.TxtLoanCreditScore = TextBox(sag, "Txt_Loan_CreditScore", font, 0.05f, 0.76f, 0.95f, 0.83f, 12, RMaviMetin, RpTextAnchor.MiddleLeft, "Kredi Puanı: 700 / 1000", true);

            RectTransform borcKutu = RBox(sag, "LoanBorcKutu", tex, 0.05f, 0.46f, 0.95f, 0.72f, RKoyuPanel);
            AddBorder(borcKutu, tex, RKenar);
            TextBox(borcKutu, "LoanBorcLbl", font, 0.06f, 0.68f, 0.94f, 0.88f, 10, RGri, RpTextAnchor.MiddleLeft, "KALAN KREDİ BORCU", true);
            refs.TxtLoanRemainingDebt = TextBox(borcKutu, "Txt_Loan_RemainingDebt", font, 0.06f, 0.30f, 0.94f, 0.68f, 28, RBeyaz, RpTextAnchor.MiddleLeft, "0 $", true);
            refs.TxtLoanInstallment = TextBox(borcKutu, "Txt_Loan_Installment", font, 0.06f, 0.08f, 0.94f, 0.30f, 11, RGri, RpTextAnchor.MiddleLeft, "Kredi başvurusu yapabilirsiniz.", false);

            IconBtn(sag, "Btn_Loan_PayInstallment", tex, font, 0.05f, 0.21f, 0.95f, 0.34f, RCyanKoyu, RMaviMetin, BankIconType.Kredi, "1 TAKSİT ÖDE", 13, true, () => onPayLoan?.Invoke(false));
            IconBtn(sag, "Btn_Loan_PayFull", tex, font, 0.05f, 0.04f, 0.95f, 0.17f, RKirmiziKoyu, RKirmiziMetin, BankIconType.Onay, "TÜM BORCU KAPAT", 13, true, () => onPayLoan?.Invoke(true));
        }

        private static GameObject LoanPkgBtn(Transform parent, string name, RpTextureFactory tex, object font, float x0, float y0, float x1, float y1, string label, bool active, Action onClick)
        {
            Button btn = FlatBtn(parent, name, tex, font, x0, y0, x1, y1, RKartKoyu, label, 14, RBeyaz, onClick);
            Image kenar = AddBorder(btn.transform, tex, RMaviMetin, name + "_Sel");
            kenar.gameObject.SetActive(active);
            return kenar.gameObject;
        }

        private static void BuildToast(RectTransform parent, BankUIReferences refs, RpTextureFactory tex, object font)
        {
            RectTransform toast = Box(parent, "BankaToast", 0.36f, 0.882f, 0.64f, 0.918f, 0, 0, 0, 0);
            AddRoundedImage(toast.gameObject, tex, RKartKoyu).raycastTarget = false;
            refs.ToastBorder = AddBorder(toast, tex, new Color(RMavi.r, RMavi.g, RMavi.b, 0.45f), "ToastKenar");

            RectTransform iconBg = Fixed(toast, "ToastIconBg", 0f, 0.5f, 10, -11, 32, 11);
            Image bgImg = iconBg.gameObject.AddComponent<Image>();
            bgImg.sprite = tex.CircleFill;
            bgImg.color = RCyanKoyu;
            bgImg.raycastTarget = false;
            refs.ToastIconBg = bgImg;

            refs.ToastIcon = AddIcon(iconBg, "ToastIcon", tex.GetBankIcon(BankIconType.Bilgi), RMaviMetin, 4f);

            Text metin = TextBox(toast, "Txt_Bank_Toast", font, 0, 0, 1, 1, 12, RBeyaz, RpTextAnchor.MiddleLeft, "", true, new Vector2(42, 4));
            metin.rectTransform.offsetMax = new Vector2(-14, -4);
            refs.TxtToast = metin;
            refs.ToastObj = toast.gameObject;
        }

        // ---- UI YARDIMCILARI ----

        private static RectTransform Box(Transform parent, string name, float ax0, float ay0, float ax1, float ay1, float ox0, float oy0, float ox1, float oy1)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(ax0, ay0);
            rt.anchorMax = new Vector2(ax1, ay1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(ox0, oy0);
            rt.offsetMax = new Vector2(ox1, oy1);
            return rt;
        }

        private static RectTransform Fixed(Transform parent, string name, float ax, float ay, float x0, float y0, float x1, float y1)
        {
            RectTransform rt = Box(parent, name, ax, ay, ax, ay, 0, 0, 0, 0);
            rt.offsetMin = new Vector2(x0, y0);
            rt.offsetMax = new Vector2(x1, y1);
            return rt;
        }

        private static RectTransform CornerBox(Transform parent, string name, float ax0, float ay0, float ax1, float ay1, Color col, Sprite sp)
        {
            RectTransform rt = Box(parent, name, ax0, ay0, ax1, ay1, 0, 0, 0, 0);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.color = col;
            return rt;
        }

        private static RectTransform RBox(Transform parent, string name, RpTextureFactory tex, float ax0, float ay0, float ax1, float ay1, Color col)
        {
            RectTransform rt = Box(parent, name, ax0, ay0, ax1, ay1, 0, 0, 0, 0);
            AddRoundedImage(rt.gameObject, tex, col);
            return rt;
        }

        private static RectTransform Card(Transform parent, string name, RpTextureFactory tex, float ax0, float ay0, float ax1, float ay1, Color col)
        {
            RectTransform rt = RBox(parent, name, tex, ax0, ay0, ax1, ay1, col);
            AddBorder(rt, tex, RKenar);
            return rt;
        }

        private static Image AddRoundedImage(GameObject go, RpTextureFactory tex, Color col)
        {
            Image img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            img.sprite = tex.RoundedFill;
            img.type = Image.Type.Sliced;
            img.color = col;
            return img;
        }

        private static Image AddBorder(Transform parent, RpTextureFactory tex, Color col, string name = "Kenar")
        {
            RectTransform rt = Box(parent, name, 0, 0, 1, 1, 0, 0, 0, 0);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = tex.RoundedBorder;
            img.type = Image.Type.Sliced;
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private static RectTransform Line(Transform parent, string name, float ax0, float ay0, float ax1, float ay1, Color col, float ox0 = 0, float oy0 = 0, float ox1 = 0, float oy1 = 0)
        {
            RectTransform rt = Box(parent, name, ax0, ay0, ax1, ay1, ox0, oy0, ox1, oy1);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return rt;
        }

        private static Image AddIcon(Transform parent, string name, Sprite sp, Color col, float pad = 0f)
        {
            RectTransform rt = Box(parent, name, 0, 0, 1, 1, pad, pad, -pad, -pad);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.color = col;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Image AddIconFixed(Transform parent, string name, float ax, float ay, float x0, float y0, float x1, float y1, Sprite sp, Color col)
        {
            RectTransform rt = Fixed(parent, name, ax, ay, x0, y0, x1, y1);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.color = col;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Text TextBox(Transform parent, string name, object font, float ax0, float ay0, float ax1, float ay1, int size, Color col, RpTextAnchor align, string content, bool bold, Vector2? pad = null)
        {
            RectTransform rt = Box(parent, name, ax0, ay0, ax1, ay1, 0, 0, 0, 0);
            if (pad.HasValue)
            {
                rt.offsetMin = new Vector2(pad.Value.x, pad.Value.y);
                rt.offsetMax = new Vector2(-pad.Value.x, -pad.Value.y);
            }
            return ApplyText(rt, font, size, col, align, content, bold);
        }

        private static Text TextFixed(Transform parent, string name, object font, float ax, float ay, float x0, float y0, float x1, float y1, int size, Color col, RpTextAnchor align, string content, bool bold)
        {
            RectTransform rt = Fixed(parent, name, ax, ay, x0, y0, x1, y1);
            return ApplyText(rt, font, size, col, align, content, bold);
        }

        private static Text ApplyText(RectTransform rt, object font, int size, Color col, RpTextAnchor align, string content, bool bold)
        {
            Text t = rt.gameObject.AddComponent<Text>();
            t.fontSize = size;
            t.color = col;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 9;
            t.resizeTextMaxSize = size;
            t.raycastTarget = false;
            t.text = content;
            RpUiReflectionHelper.ApplyTextStyle(t, font, bold ? RpFontStyle.Bold : RpFontStyle.Normal, align, RpHorizWrap.Wrap, RpVertWrap.Truncate);
            return t;
        }

        private static Button FlatBtn(Transform parent, string name, RpTextureFactory tex, object font, float ax0, float ay0, float ax1, float ay1, Color bgCol, string label, int size, Color textCol, Action onClick)
        {
            RectTransform rt = RBox(parent, name, tex, ax0, ay0, ax1, ay1, bgCol);
            AddBorder(rt, tex, RKenar);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.colors = ButtonColors();
            btn.onClick.AddListener(() => onClick?.Invoke());
            TextBox(rt, name + "_Txt", font, 0, 0, 1, 1, size, textCol, RpTextAnchor.MiddleCenter, label, true, new Vector2(6, 2));
            return btn;
        }

        private static Button IconBtn(Transform parent, string name, RpTextureFactory tex, object font, float ax0, float ay0, float ax1, float ay1, Color bgCol, Color textCol, BankIconType icon, string label, int size, bool border, Action onClick)
        {
            RectTransform rt = RBox(parent, name, tex, ax0, ay0, ax1, ay1, bgCol);
            if (border) AddBorder(rt, tex, RKenar);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.colors = ButtonColors();
            btn.onClick.AddListener(() => onClick?.Invoke());
            AddIconFixed(rt, name + "_Icon", 0f, 0.5f, 16, -8, 32, 8, tex.GetBankIcon(icon), textCol);
            Text t = TextBox(rt, name + "_Txt", font, 0, 0, 1, 1, size, textCol, RpTextAnchor.MiddleLeft, label, true, new Vector2(40, 2));
            t.rectTransform.offsetMax = new Vector2(-10, -2);
            return btn;
        }

        private static InputField CreateInput(Transform parent, string name, RpTextureFactory tex, object font, float ax0, float ay0, float ax1, float ay1, string placeholder, bool digitsOnly, int charLimit)
        {
            RectTransform rt = RBox(parent, name, tex, ax0, ay0, ax1, ay1, RKartKoyu);
            AddBorder(rt, tex, RKenar);
            Image bg = rt.GetComponent<Image>();

            InputField inp = rt.gameObject.AddComponent<InputField>();
            inp.targetGraphic = bg;
            inp.navigation = new Navigation { mode = Navigation.Mode.None };
            inp.characterLimit = charLimit;
            if (digitsOnly) inp.contentType = InputField.ContentType.IntegerNumber;

            Text ph = TextBox(rt, "Placeholder", font, 0, 0, 1, 1, 12, RGriKoyu, RpTextAnchor.MiddleLeft, placeholder, false, new Vector2(12, 2));
            Text txt = TextBox(rt, "Text", font, 0, 0, 1, 1, 14, RMetin, RpTextAnchor.MiddleLeft, "", false, new Vector2(12, 2));
            txt.supportRichText = false;

            inp.placeholder = ph;
            inp.textComponent = txt;
            return inp;
        }

        private static GameObject EmptyStateBox(Transform parent, string name, RpTextureFactory tex, object font, string msg, float yMin, float yMax)
        {
            RectTransform kutu = RBox(parent, name, tex, 0.14f, yMin, 0.86f, yMax, RKart);
            AddBorder(kutu, tex, RKenar);

            RectTransform rozet = Fixed(kutu, name + "_Rozet", 0.5f, 0.74f, -22, -22, 22, 22);
            Image rImg = rozet.gameObject.AddComponent<Image>();
            rImg.sprite = tex.CircleFill;
            rImg.color = RKartKoyu;
            rImg.raycastTarget = false;
            AddIcon(rozet, name + "_Ikon", tex.GetBankIcon(BankIconType.Bilgi), RGri, 10f);

            TextBox(kutu, name + "_Txt", font, 0.06f, 0.10f, 0.94f, 0.58f, 13, RGri, RpTextAnchor.MiddleCenter, msg, false);
            kutu.gameObject.SetActive(false);
            return kutu.gameObject;
        }

        private static ColorBlock ButtonColors()
        {
            return new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(0.88f, 0.92f, 0.98f, 1f),
                pressedColor = new Color(0.75f, 0.82f, 0.90f, 1f),
                disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.35f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
using AtelierClothingClient.DealershipSystem.Core;
using AtelierClothingClient.MapSystem.Core;
using AtelierClothingClient.RPSystem.Bank;
using AtelierClothingClient.RPSystem.Character;
using AtelierClothingClient.RPSystem.Core;
using AtelierClothingClient.RPSystem.UI;
using SDG.Unturned;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.RPSystem.Identity
{
    public class IdentityClientController : MonoBehaviour
    {
        public static bool IsIdentityOpen { get; private set; }

        private RpVirtualBridge _bridge;
        private RpTextureFactory _tex;

        private GameObject _rootObj;
        private GameObject _cardObj;
        private Text _txtName;
        private Text _txtJob;
        private Text _txtCid;
        private Text _txtAge;
        private Text _txtPhone;
        private Text _txtIban;

        private void Awake()
        {
            _tex = new RpTextureFactory();
            _bridge = new RpVirtualBridge(25412, "_AtelierIdentityVirtualBridge", "Bridge_Identity_S2C", "Bridge_Identity_C2S", true, 1.60f);
            _bridge.OnPacketReceived += HandlePacket;
        }

        private void OnDisable()
        {
            CloseCard(notifyServer: false, restoreCursor: false);
        }

        private void OnDestroy()
        {
            CloseCard(notifyServer: false, restoreCursor: false);
            if (_rootObj != null)
            {
                Destroy(_rootObj);
                _rootObj = null;
            }
            _tex?.Dispose();
        }

        private void Update()
        {
            Player lp = Player.LocalPlayer;
            if (lp == null || !Level.isLoaded)
            {
                if (IsIdentityOpen) CloseCard(notifyServer: false, restoreCursor: false);
                _bridge.Reset();
                return;
            }

            if (lp.life != null && lp.life.isDead)
            {
                if (IsIdentityOpen) CloseCard(notifyServer: true, restoreCursor: true);
                return;
            }

            _bridge.Poll();

            if (!IsIdentityOpen) return;

            if (RpUiReflectionHelper.GetKeyDown(KeyCode.Escape))
            {
                CloseCard(notifyServer: true, restoreCursor: true);
                return;
            }

            RpUiReflectionHelper.SetModalFlags(lp, true);
            RpUiReflectionHelper.SetGameCursorShown(true);
        }

        private void LateUpdate()
        {
            if (IsIdentityOpen)
                RpUiReflectionHelper.SetGameCursorShown(true);
        }

        private void HandlePacket(string body)
        {
            if (string.IsNullOrEmpty(body)) return;

            if (body == "CLOSE")
            {
                CloseCard(notifyServer: false, restoreCursor: true);
                return;
            }

            if (body.StartsWith("OPEN|"))
            {
                string[] p = body.Split('|');
                if (p.Length < 4) return;

                string fullName = RpVirtualBridge.DecodeB64(p[1]);
                string job = RpVirtualBridge.DecodeB64(p[2]);
                string cid = RpVirtualBridge.DecodeB64(p[3]);
                string age = p.Length >= 5 ? p[4] : "-";
                string phone = p.Length >= 6 ? RpVirtualBridge.DecodeB64(p[5]) : "-";
                string iban = p.Length >= 7 ? RpVirtualBridge.DecodeB64(p[6]) : "-";

                OpenCard(fullName, job, cid, age, phone, iban);
            }
        }

        private void OpenCard(string fullName, string job, string cid, string age, string phone, string iban)
        {
            if (BankClientController.IsBankOpen)
                BankClientController.ForceCloseLocal();

            EnsureBuilt();
            IsIdentityOpen = true;

            _txtName.text = fullName;
            _txtJob.text = job;
            _txtCid.text = cid;
            _txtAge.text = $"{age} Yaş";
            _txtPhone.text = phone;
            _txtIban.text = iban;

            if (_cardObj != null) _cardObj.SetActive(true);

            Player lp = Player.LocalPlayer;
            if (lp != null) RpUiReflectionHelper.SetModalFlags(lp, true);
            RpUiReflectionHelper.SetGameCursorShown(true);
        }

        public static void ForceCloseLocal()
        {
            IdentityClientController inst = FindObjectOfType<IdentityClientController>();
            if (inst != null && IsIdentityOpen)
                inst.CloseCard(notifyServer: true, restoreCursor: true);
        }

        private void CloseCard(bool notifyServer, bool restoreCursor)
        {
            if (!IsIdentityOpen) return;
            IsIdentityOpen = false;

            if (_cardObj != null) _cardObj.SetActive(false);
            RpUiReflectionHelper.ClearUiSelection();

            if (notifyServer)
                _bridge.SendToServer("CLOSE");

            Player lp = Player.LocalPlayer;
            if (lp != null) RpUiReflectionHelper.SetModalFlags(lp, false);

            if (restoreCursor &&
                !MapClientController.IsMapOpen &&
                !AtelierShopClientController.IsShopSessionActive &&
                !DealershipClientController.IsMenuOpen &&
                !BankClientController.IsBankOpen &&
                !CharCreatorClientController.IsCreatorOpen &&
                !MapReflectionHelper.IsPauseMenuOpen() &&
                !MapReflectionHelper.IsChatting())
            {
                RpUiReflectionHelper.SetGameCursorShown(false);
            }
        }

        private void EnsureBuilt()
        {
            if (_rootObj != null) return;
            _tex.EnsureBuilt();
            object font = RpUiReflectionHelper.ResolveBuiltinFont();

            _rootObj = new GameObject("_AtelierIdentityCanvas", typeof(RectTransform), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(_rootObj);
            RpUiReflectionHelper.ConfigureOverlayCanvas(_rootObj, 186);

            CanvasScaler scaler = _rootObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Color bgCol = new Color(0.075f, 0.090f, 0.128f, 0.97f);
            Color cardCol = new Color(0.112f, 0.132f, 0.185f, 0.98f);
            Color accentCol = new Color(0.28f, 0.62f, 0.96f, 1.00f);
            Color borderCol = new Color(1f, 1f, 1f, 0.12f);
            Color mutedCol = new Color(0.58f, 0.65f, 0.76f, 1.00f);

            GameObject card = new GameObject("IdentityCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(_rootObj.transform, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(540f, 324f);
            Image bg = card.GetComponent<Image>();
            bg.sprite = _tex.RoundedFill;
            bg.type = Image.Type.Sliced;
            bg.color = bgCol;
            _cardObj = card;

            GameObject brd = new GameObject("Border", typeof(RectTransform), typeof(Image));
            brd.transform.SetParent(rt, false);
            Stretch(brd.GetComponent<RectTransform>());
            Image brdImg = brd.GetComponent<Image>();
            brdImg.sprite = _tex.RoundedBorder;
            brdImg.type = Image.Type.Sliced;
            brdImg.color = borderCol;
            brdImg.raycastTarget = false;

            GameObject topBar = new GameObject("TopStripe", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(rt, false);
            SetRect(topBar.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(500f, 3f));
            topBar.GetComponent<Image>().color = accentCol;
            topBar.GetComponent<Image>().raycastTarget = false;

            Text hdr = CreateText("Txt_Hdr", rt, font, "VATANDAŞ KİMLİK KARTI", 15, RpFontStyle.Bold, RpTextAnchor.MiddleLeft, Color.white);
            SetRect(hdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, -32f), new Vector2(-100f, 24f));

            Text sub = CreateText("Txt_Sub", rt, font, "RESMİ NÜFUS KAYIT BELGESİ", 10, RpFontStyle.Bold, RpTextAnchor.MiddleLeft, accentCol);
            SetRect(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, -52f), new Vector2(-100f, 16f));

            GameObject closeGo = new GameObject("Btn_Close", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(rt, false);
            SetRect(closeGo.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -34f), new Vector2(30f, 30f));
            Image cImg = closeGo.GetComponent<Image>();
            cImg.sprite = _tex.RoundedFill;
            cImg.type = Image.Type.Sliced;
            cImg.color = new Color(0.28f, 0.12f, 0.15f, 1f);
            Button cBtn = closeGo.GetComponent<Button>();
            cBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            cBtn.onClick.AddListener(() => CloseCard(notifyServer: true, restoreCursor: true));
            Text cTxt = CreateText("Txt_X", closeGo.transform, font, "✕", 12, RpFontStyle.Bold, RpTextAnchor.MiddleCenter, Color.white);
            Stretch(cTxt.rectTransform);

            _txtName = CreateField(rt, font, cardCol, borderCol, mutedCol, "AD SOYAD", new Vector2(-124f, 44f), new Vector2(236f, 62f), Color.white, 15);
            _txtCid = CreateField(rt, font, cardCol, borderCol, mutedCol, "KİMLİK NO", new Vector2(124f, 44f), new Vector2(236f, 62f), accentCol, 15);
            _txtJob = CreateField(rt, font, cardCol, borderCol, mutedCol, "MESLEK", new Vector2(-124f, -30f), new Vector2(236f, 62f), Color.white, 14);
            _txtAge = CreateField(rt, font, cardCol, borderCol, mutedCol, "YAŞ", new Vector2(124f, -30f), new Vector2(236f, 62f), Color.white, 14);
            _txtPhone = CreateField(rt, font, cardCol, borderCol, mutedCol, "TELEFON", new Vector2(-124f, -104f), new Vector2(236f, 62f), Color.white, 14);
            _txtIban = CreateField(rt, font, cardCol, borderCol, mutedCol, "BANKA HESAP NO", new Vector2(124f, -104f), new Vector2(236f, 62f), new Color(0.28f, 0.88f, 0.66f, 1f), 14);

            _cardObj.SetActive(false);
        }

        private Text CreateField(Transform parent, object font, Color bgCol, Color borderCol, Color mutedCol, string label, Vector2 pos, Vector2 size, Color valCol, int valSize)
        {
            GameObject box = new GameObject("Fld_" + label, typeof(RectTransform), typeof(Image));
            box.transform.SetParent(parent, false);
            RectTransform rt = box.GetComponent<RectTransform>();
            SetRect(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            Image bg = box.GetComponent<Image>();
            bg.sprite = _tex.RoundedFill;
            bg.type = Image.Type.Sliced;
            bg.color = bgCol;
            bg.raycastTarget = false;

            GameObject brd = new GameObject("Border", typeof(RectTransform), typeof(Image));
            brd.transform.SetParent(rt, false);
            Stretch(brd.GetComponent<RectTransform>());
            Image bImg = brd.GetComponent<Image>();
            bImg.sprite = _tex.RoundedBorder;
            bImg.type = Image.Type.Sliced;
            bImg.color = borderCol;
            bImg.raycastTarget = false;

            Text lbl = CreateText("Lbl", rt, font, label, 10, RpFontStyle.Bold, RpTextAnchor.UpperLeft, mutedCol);
            SetRect(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -16f), new Vector2(-28f, 16f));

            Text val = CreateText("Val", rt, font, "-", valSize, RpFontStyle.Bold, RpTextAnchor.LowerLeft, valCol);
            SetRect(val.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(14f, 18f), new Vector2(-28f, 24f));
            return val;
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
            RpUiReflectionHelper.ApplyTextStyle(t, font, style, align, RpHorizWrap.Wrap, RpVertWrap.Truncate);
            return t;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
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
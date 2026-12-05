using AtelierClothingClient.DealershipSystem.Core;
using AtelierClothingClient.MapSystem.Core;
using AtelierClothingClient.RPSystem.Bank;
using AtelierClothingClient.RPSystem.Character;
using AtelierClothingClient.RPSystem.Core;
using AtelierClothingClient.RPSystem.Identity;
using AtelierClothingClient.RPSystem.UI;
using SDG.Unturned;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.RPSystem.HUD
{
    public class RpHudClientController : MonoBehaviour
    {
        private const float GaugeSize = 72f;
        private const float GaugeSpacing = 10f;

        private RpVirtualBridge _bridge;
        private RpTextureFactory _tex;
        private GameObject _rootObj;
        private GameObject _containerObj;

        private class GaugeSlot
        {
            public GameObject Root;
            public Image FillImg;
            public RectTransform IconRt;
            public float SmoothVal;
            public int LastStep = -1;
        }

        private GaugeSlot _health;
        private GaugeSlot _food;
        private GaugeSlot _water;
        private GaugeSlot _stamina;
        private GaugeSlot _oxygen;

        private bool _serverHudEnabled;
        private bool _hasServerStatus;

        private void Awake()
        {
            _tex = new RpTextureFactory();
            _bridge = new RpVirtualBridge(25413, "_AtelierRpHudVirtualBridge", "Bridge_RpHud_S2C", "Bridge_RpHud_C2S", true, 0.70f);
            _bridge.OnPacketReceived += HandlePacket;
        }

        private void OnDestroy()
        {
            if (_rootObj != null)
            {
                Destroy(_rootObj);
                _rootObj = null;
            }
            _tex?.Dispose();
        }

        private void HandlePacket(string body)
        {
            if (body.StartsWith("HUD|"))
            {
                _hasServerStatus = true;
                _serverHudEnabled = body.Length > 4 && body[4] == '1';
                if (_serverHudEnabled)
                    SnapValuesToPlayer();
            }
        }

        private void SnapValuesToPlayer()
        {
            Player lp = Player.LocalPlayer;
            if (lp == null || lp.life == null) return;
            if (_health != null) { _health.SmoothVal = lp.life.health; _health.LastStep = -1; }
            if (_food != null) { _food.SmoothVal = lp.life.food; _food.LastStep = -1; }
            if (_water != null) { _water.SmoothVal = lp.life.water; _water.LastStep = -1; }
            if (_stamina != null) { _stamina.SmoothVal = lp.life.stamina; _stamina.LastStep = -1; }
            if (_oxygen != null) { _oxygen.SmoothVal = lp.life.oxygen; _oxygen.LastStep = -1; }
        }

        private void Update()
        {
            Player lp = Player.LocalPlayer;
            if (lp == null || lp.life == null || !Level.isLoaded)
            {
                _serverHudEnabled = false;
                _hasServerStatus = false;
                _bridge.Reset();
                SetVisible(false);
                return;
            }

            _bridge.Poll();

            bool blocked = lp.life.isDead
                        || !_hasServerStatus
                        || !_serverHudEnabled
                        || MapClientController.IsMapOpen
                        || AtelierShopClientController.IsShopSessionActive
                        || DealershipClientController.IsMenuOpen
                        || BankClientController.IsBankOpen
                        || CharCreatorClientController.IsCreatorOpen
                        || IdentityClientController.IsIdentityOpen
                        || MapReflectionHelper.IsPauseMenuOpen()
                        || MapReflectionHelper.IsVanillaDashboardActive();

            if (blocked)
            {
                SetVisible(false);
                return;
            }

            EnsureBuilt();
            SetVisible(true);

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.25f);
            float pulseScale = EvaluateHeartbeatScale(Time.unscaledTime);

            UpdateGauge(_health, lp.life.health, dt, pulseScale);
            UpdateGauge(_food, lp.life.food, dt, pulseScale);
            UpdateGauge(_water, lp.life.water, dt, pulseScale);
            UpdateGauge(_stamina, lp.life.stamina, dt, pulseScale);

            PlayerStance st = lp.stance;
            bool showOxy = (st != null && (st.isSubmerged || st.stance == EPlayerStance.SWIM))
                        || lp.life.oxygen < 100
                        || _oxygen.SmoothVal < 99.5f;

            if (_oxygen.Root.activeSelf != showOxy)
                _oxygen.Root.SetActive(showOxy);

            if (showOxy)
                UpdateGauge(_oxygen, lp.life.oxygen, dt, pulseScale);
        }

        private void UpdateGauge(GaugeSlot slot, byte targetVal, float dt, float pulseScale)
        {
            float target = targetVal;
            float diff = target - slot.SmoothVal;
            if (Mathf.Abs(diff) < 0.2f)
            {
                slot.SmoothVal = target;
            }
            else
            {
                float speed = Mathf.Clamp(Mathf.Abs(diff) * 8f, 20f, 55f);
                slot.SmoothVal = Mathf.MoveTowards(slot.SmoothVal, target, speed * dt);
            }

            int step = Mathf.Clamp(Mathf.RoundToInt(slot.SmoothVal), 0, 100);
            if (slot.SmoothVal > 0.1f && step == 0) step = 1;

            if (slot.LastStep != step)
            {
                slot.LastStep = step;
                if (step <= 0)
                {
                    if (slot.FillImg.enabled) slot.FillImg.enabled = false;
                }
                else
                {
                    if (!slot.FillImg.enabled) slot.FillImg.enabled = true;
                    slot.FillImg.sprite = _tex.HudArcSteps[step - 1];
                }
            }

            if (slot.SmoothVal <= 50f)
                slot.IconRt.localScale = new Vector3(pulseScale, pulseScale, 1f);
            else if (slot.IconRt.localScale.x != 1f)
                slot.IconRt.localScale = Vector3.one;
        }

        private static float EvaluateHeartbeatScale(float time)
        {
            float t = time % 1.05f;
            if (t < 0.12f) return Mathf.Lerp(1.00f, 1.38f, t / 0.12f);
            if (t < 0.24f) return Mathf.Lerp(1.38f, 1.02f, (t - 0.12f) / 0.12f);
            if (t < 0.36f) return Mathf.Lerp(1.02f, 1.24f, (t - 0.24f) / 0.12f);
            if (t < 0.52f) return Mathf.Lerp(1.24f, 1.00f, (t - 0.36f) / 0.16f);
            return 1.00f;
        }

        private void SetVisible(bool show)
        {
            if (_containerObj != null && _containerObj.activeSelf != show)
                _containerObj.SetActive(show);
        }

        private void EnsureBuilt()
        {
            if (_rootObj != null) return;
            _tex.EnsureHudBuilt();

            _rootObj = new GameObject("_AtelierRpHudCanvas", typeof(RectTransform), typeof(CanvasScaler));
            DontDestroyOnLoad(_rootObj);
            RpUiReflectionHelper.ConfigureOverlayCanvas(_rootObj, 170);

            CanvasScaler scaler = _rootObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            float totalW = 5f * GaugeSize + 4f * GaugeSpacing;
            _containerObj = new GameObject("HudContainer", typeof(RectTransform));
            _containerObj.transform.SetParent(_rootObj.transform, false);
            RectTransform cRt = _containerObj.GetComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.zero;
            cRt.pivot = Vector2.zero;
            cRt.anchoredPosition = new Vector2(32f, 16f);
            cRt.sizeDelta = new Vector2(totalW, GaugeSize);

            float x = 0f;
            _health = CreateGauge(cRt, "Health", HudIconType.Heart, new Color32(250, 78, 75, 255), x, true);
            x += GaugeSize + GaugeSpacing;
            _food = CreateGauge(cRt, "Food", HudIconType.Apple, new Color32(245, 158, 11, 255), x, true);
            x += GaugeSize + GaugeSpacing;
            _water = CreateGauge(cRt, "Water", HudIconType.Droplet, new Color32(56, 189, 248, 255), x, true);
            x += GaugeSize + GaugeSpacing;
            _stamina = CreateGauge(cRt, "Stamina", HudIconType.Bolt, new Color32(250, 204, 21, 255), x, true);
            x += GaugeSize + GaugeSpacing;
            _oxygen = CreateGauge(cRt, "Oxygen", HudIconType.Oxygen, new Color32(125, 211, 252, 255), x, false);

            SnapValuesToPlayer();
            _containerObj.SetActive(false);
        }

        private GaugeSlot CreateGauge(Transform parent, string name, HudIconType iconType, Color fillColor, float xPos, bool startActive)
        {
            GameObject root = new GameObject(name + "_Gauge", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(xPos, 0f);
            rt.sizeDelta = new Vector2(GaugeSize, GaugeSize);

            GameObject trackGo = new GameObject("Track", typeof(RectTransform), typeof(Image), typeof(Shadow));
            trackGo.transform.SetParent(rt, false);
            Stretch(trackGo.GetComponent<RectTransform>());
            Image trackImg = trackGo.GetComponent<Image>();
            trackImg.sprite = _tex.HudTrack;
            trackImg.color = new Color32(10, 11, 14, 215);
            trackImg.raycastTarget = false;

            Shadow trackShadow = trackGo.GetComponent<Shadow>();
            trackShadow.effectColor = new Color(0f, 0f, 0f, 0.50f);
            trackShadow.effectDistance = new Vector2(0f, -2.0f);

            GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(rt, false);
            Stretch(fillGo.GetComponent<RectTransform>());
            Image fillImg = fillGo.GetComponent<Image>();
            fillImg.sprite = _tex.HudArcSteps[99];
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;

            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(Shadow));
            iconGo.transform.SetParent(rt, false);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(0f, -1.5f);
            float iconSize = GaugeSize * 0.31f;
            iconRt.sizeDelta = new Vector2(iconSize, iconSize);

            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = _tex.GetHudIcon(iconType);
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;

            Shadow iconShadow = iconGo.GetComponent<Shadow>();
            iconShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            iconShadow.effectDistance = new Vector2(0f, -1.5f);

            root.SetActive(startActive);
            return new GaugeSlot
            {
                Root = root,
                FillImg = fillImg,
                IconRt = iconRt,
                SmoothVal = 100f,
                LastStep = -1
            };
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
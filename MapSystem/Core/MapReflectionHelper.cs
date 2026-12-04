using System;
using System.Collections;
using System.Reflection;
using SDG.Unturned;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AtelierClothingClient.MapSystem.Core
{
    public enum MapFontStyle
    {
        Normal = 0,
        Bold = 1
    }

    public enum MapTextAnchor
    {
        UpperLeft = 0,
        UpperCenter = 1,
        UpperRight = 2,
        MiddleLeft = 3,
        MiddleCenter = 4,
        MiddleRight = 5,
        LowerLeft = 6,
        LowerCenter = 7,
        LowerRight = 8
    }

    public static class MapReflectionHelper
    {
        private static bool _initialized;

        // Input
        private static MethodInfo _mGetKeyDown;
        private static MethodInfo _mGetKey;
        private static MethodInfo _mGetMouseBtn;
        private static MethodInfo _mGetMouseBtnDown;
        private static MethodInfo _mGetMouseBtnUp;
        private static PropertyInfo _pMousePos;
        private static PropertyInfo _pMouseScrollDelta;

        // ImageConversion
        private static MethodInfo _mImgConvLoadImage;
        private static MethodInfo _mTexLoadImage;

        // Canvas
        private static Type _tCanvas;
        private static PropertyInfo _pCanvasRenderMode;
        private static PropertyInfo _pCanvasSortingOrder;
        private static PropertyInfo _pCanvasOverrideSorting;
        private static PropertyInfo _pCanvasPixelPerfect;
        private static PropertyInfo _pCanvasScaleFactor;
        private static object _renderModeOverlayVal;

        // Unturned UI, Settings & Widget Flags
        private static MemberInfo _mControlsMap;
        private static MemberInfo _mDashboardActive;
        private static MethodInfo _mDashboardClose;
        private static MemberInfo _mInfoUiActive;
        private static MethodInfo _mInfoUiClose;
        private static MemberInfo _mInvUiActive;
        private static MethodInfo _mInvUiOpen;
        private static MemberInfo _mPauseActive;
        private static MethodInfo _mPauseClose;
        private static MethodInfo _mLifeOpen;
        private static MemberInfo _mLifeActive;
        private static MemberInfo _mPlayerUiWindow;
        private static MemberInfo _mShowCursor;
        private static MemberInfo _mChattingLife;
        private static MemberInfo _mChattingPlayerUi;

        private static MemberInfo _mPluginWidgetFlags;
        private static MethodInfo _mReceiveWidgetFlags;
        private static bool _addedModalFlag;
        private static bool _addedNoBlurFlag;

        // Water & Ground
        private static Func<Vector3, bool> _fnIsUnderwater;
        private static Func<Vector3, float> _fnGetGroundHeight;
        private static MethodInfo _mIsUnderwaterFallback;
        private static MethodInfo _mGetGroundHeightFallback;

        // Text / Font
        private static Type _tFont;
        private static Type _tFontStyle;
        private static Type _tTextAnchor;
        private static Type _tHorizWrap;
        private static Type _tVertWrap;
        private static MethodInfo _mCreateOsFont;
        private static PropertyInfo _pTextFont;
        private static PropertyInfo _pTextFontStyle;
        private static PropertyInfo _pTextAlignment;
        private static PropertyInfo _pTextHorizOverflow;
        private static PropertyInfo _pTextVertOverflow;

        // Vehicle Tracking
        private static MemberInfo _mVehicleList;
        private static MemberInfo _mVehIsLocked;
        private static MemberInfo _mVehLockedOwner;
        private static MemberInfo _mVehIsDead;
        private static MemberInfo _mVehIsExploded;
        private static MemberInfo _mVehIsDriver;
        private static MemberInfo _mVehPassengers;
        private static MemberInfo _mVehAsset;
        private static MemberInfo _mVehAssetName;
        private static MethodInfo _mGetVehicleSeat;
        private static MemberInfo _mPassPlayer;
        private static MemberInfo _mProviderClient;
        private static MemberInfo _mSteamPlayerId;
        private static MemberInfo _mPlayerIdSteamId;
        private static FieldInfo _fSteamIdUlong;

        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            BindingFlags pubStat = BindingFlags.Public | BindingFlags.Static;
            BindingFlags anyStat = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            BindingFlags anyInst = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

            Type tInput = FindType("UnityEngine.Input");
            if (tInput != null)
            {
                _mGetKeyDown = tInput.GetMethod("GetKeyDown", new[] { typeof(KeyCode) });
                _mGetKey = tInput.GetMethod("GetKey", new[] { typeof(KeyCode) });
                _mGetMouseBtn = tInput.GetMethod("GetMouseButton", new[] { typeof(int) });
                _mGetMouseBtnDown = tInput.GetMethod("GetMouseButtonDown", new[] { typeof(int) });
                _mGetMouseBtnUp = tInput.GetMethod("GetMouseButtonUp", new[] { typeof(int) });
                _pMousePos = tInput.GetProperty("mousePosition", pubStat);
                _pMouseScrollDelta = tInput.GetProperty("mouseScrollDelta", pubStat);
            }

            Type tImgConv = FindType("UnityEngine.ImageConversion");
            if (tImgConv != null)
                _mImgConvLoadImage = tImgConv.GetMethod("LoadImage", pubStat, null, new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) }, null)
                                  ?? tImgConv.GetMethod("LoadImage", pubStat, null, new[] { typeof(Texture2D), typeof(byte[]) }, null);

            _mTexLoadImage = typeof(Texture2D).GetMethod("LoadImage", anyInst, null, new[] { typeof(byte[]), typeof(bool) }, null)
                          ?? typeof(Texture2D).GetMethod("LoadImage", anyInst, null, new[] { typeof(byte[]) }, null);

            _tCanvas = FindType("UnityEngine.Canvas");
            if (_tCanvas != null)
            {
                _pCanvasRenderMode = _tCanvas.GetProperty("renderMode", anyInst);
                _pCanvasSortingOrder = _tCanvas.GetProperty("sortingOrder", anyInst);
                _pCanvasOverrideSorting = _tCanvas.GetProperty("overrideSorting", anyInst);
                _pCanvasPixelPerfect = _tCanvas.GetProperty("pixelPerfect", anyInst);
                _pCanvasScaleFactor = _tCanvas.GetProperty("scaleFactor", anyInst);

                Type tRenderMode = FindType("UnityEngine.RenderMode");
                if (tRenderMode != null)
                    _renderModeOverlayVal = Enum.ToObject(tRenderMode, 0);
            }

            _mControlsMap = GetMember(typeof(ControlsSettings), "map", anyStat);

            Type tDash = typeof(PlayerDashboardUI);
            _mDashboardActive = GetMember(tDash, "active", anyStat);
            _mDashboardClose = tDash.GetMethod("close", anyStat);

            Type tInfo = FindType("SDG.Unturned.PlayerDashboardInformationUI");
            if (tInfo != null)
            {
                _mInfoUiActive = GetMember(tInfo, "active", anyStat);
                _mInfoUiClose = tInfo.GetMethod("close", anyStat);
            }

            Type tInv = FindType("SDG.Unturned.PlayerDashboardInventoryUI");
            if (tInv != null)
            {
                _mInvUiActive = GetMember(tInv, "active", anyStat);
                _mInvUiOpen = tInv.GetMethod("open", anyStat);
            }

            Type tPause = FindType("SDG.Unturned.PlayerPauseUI");
            if (tPause != null)
            {
                _mPauseActive = GetMember(tPause, "active", anyStat);
                _mPauseClose = tPause.GetMethod("close", anyStat);
            }

            _mLifeOpen = typeof(PlayerLifeUI).GetMethod("open", anyStat);
            _mLifeActive = GetMember(typeof(PlayerLifeUI), "active", anyStat);
            _mPlayerUiWindow = GetMember(typeof(PlayerUI), "window", anyStat);
            _mChattingPlayerUi = GetMember(typeof(PlayerUI), "chatting", anyStat);
            _mChattingLife = GetMember(typeof(PlayerLifeUI), "chatting", anyStat);

            _mPluginWidgetFlags = (MemberInfo)typeof(Player).GetProperty("pluginWidgetFlags", anyInst)
                               ?? (MemberInfo)typeof(Player).GetField("_pluginWidgetFlags", anyInst)
                               ?? typeof(Player).GetField("pluginWidgetFlags", anyInst);
            _mReceiveWidgetFlags = typeof(Player).GetMethod("ReceivePluginWidgetFlags", anyInst, null, new[] { typeof(EPluginWidgetFlags) }, null)
                                ?? typeof(Player).GetMethod("ReceivePluginWidgetFlags", anyInst, null, new[] { typeof(uint) }, null);

            Type tWater = FindType("SDG.Framework.Water.WaterUtility") ?? FindType("SDG.Unturned.WaterUtility");
            if (tWater != null)
            {
                _mIsUnderwaterFallback = tWater.GetMethod("isPointUnderwater", pubStat, null, new[] { typeof(Vector3) }, null);
                if (_mIsUnderwaterFallback != null)
                    _fnIsUnderwater = Delegate.CreateDelegate(typeof(Func<Vector3, bool>), _mIsUnderwaterFallback, false) as Func<Vector3, bool>;
            }

            _mGetGroundHeightFallback = typeof(LevelGround).GetMethod("getHeight", pubStat, null, new[] { typeof(Vector3) }, null);
            if (_mGetGroundHeightFallback != null)
                _fnGetGroundHeight = Delegate.CreateDelegate(typeof(Func<Vector3, float>), _mGetGroundHeightFallback, false) as Func<Vector3, float>;

            _tFont = FindType("UnityEngine.Font");
            _tFontStyle = FindType("UnityEngine.FontStyle");
            _tTextAnchor = FindType("UnityEngine.TextAnchor");
            _tHorizWrap = FindType("UnityEngine.HorizontalWrapMode");
            _tVertWrap = FindType("UnityEngine.VerticalWrapMode");

            if (_tFont != null)
                _mCreateOsFont = _tFont.GetMethod("CreateDynamicFontFromOSFont", pubStat, null, new[] { typeof(string[]), typeof(int) }, null);

            _pTextFont = typeof(Text).GetProperty("font", anyInst);
            _pTextFontStyle = typeof(Text).GetProperty("fontStyle", anyInst);
            _pTextAlignment = typeof(Text).GetProperty("alignment", anyInst);
            _pTextHorizOverflow = typeof(Text).GetProperty("horizontalOverflow", anyInst);
            _pTextVertOverflow = typeof(Text).GetProperty("verticalOverflow", anyInst);

            // Araç Takibi Reflection
            _mProviderClient = GetMember(typeof(Provider), "client", anyStat);
            _mSteamPlayerId = GetMember(typeof(SteamPlayer), "playerID", anyInst);
            _mPlayerIdSteamId = GetMember(typeof(SteamPlayerID), "steamID", anyInst);
            _mGetVehicleSeat = typeof(PlayerMovement).GetMethod("getVehicleSeat", anyInst);

            Type tVehMgr = typeof(VehicleManager);
            _mVehicleList = GetMember(tVehMgr, "vehicles", anyStat);

            Type tVeh = typeof(InteractableVehicle);
            _mVehIsLocked = GetMember(tVeh, "isLocked", anyInst);
            _mVehLockedOwner = GetMember(tVeh, "lockedOwner", anyInst);
            _mVehIsDead = GetMember(tVeh, "isDead", anyInst);
            _mVehIsExploded = GetMember(tVeh, "isExploded", anyInst);
            _mVehIsDriver = GetMember(tVeh, "isDriver", anyInst);
            _mVehPassengers = GetMember(tVeh, "passengers", anyInst);
            _mVehAsset = GetMember(tVeh, "asset", anyInst);

            Type tVehAsset = FindType("SDG.Unturned.VehicleAsset");
            if (tVehAsset != null)
                _mVehAssetName = GetMember(tVehAsset, "vehicleName", anyInst) ?? GetMember(tVehAsset, "name", anyInst);

            Type tPass = FindType("SDG.Unturned.Passenger");
            if (tPass != null)
                _mPassPlayer = GetMember(tPass, "player", anyInst);
        }

        public static Type FindType(string fullName)
        {
            Type t = Type.GetType(fullName);
            if (t != null) return t;

            Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < asms.Length; i++)
            {
                t = asms[i].GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }

        public static MemberInfo GetMember(Type t, string name, BindingFlags flags)
        {
            if (t == null) return null;
            return (MemberInfo)t.GetProperty(name, flags) ?? t.GetField(name, flags);
        }

        public static object ReadMember(MemberInfo m, object instance = null)
        {
            if (m == null) return null;
            if (m is PropertyInfo pi) return pi.GetValue(instance, null);
            if (m is FieldInfo fi) return fi.GetValue(instance);
            return null;
        }

        public static void WriteMember(MemberInfo m, object instance, object val)
        {
            if (m == null) return;
            if (m is PropertyInfo pi && pi.CanWrite) pi.SetValue(instance, val, null);
            else if (m is FieldInfo fi) fi.SetValue(instance, val);
        }

        public static bool GetKeyDown(KeyCode key) => _mGetKeyDown != null && (bool)_mGetKeyDown.Invoke(null, new object[] { key });
        public static bool GetKey(KeyCode key) => _mGetKey != null && (bool)_mGetKey.Invoke(null, new object[] { key });
        public static bool GetMouseButton(int btn) => _mGetMouseBtn != null && (bool)_mGetMouseBtn.Invoke(null, new object[] { btn });
        public static bool GetMouseButtonDown(int btn) => _mGetMouseBtnDown != null && (bool)_mGetMouseBtnDown.Invoke(null, new object[] { btn });
        public static bool GetMouseButtonUp(int btn) => _mGetMouseBtnUp != null && (bool)_mGetMouseBtnUp.Invoke(null, new object[] { btn });
        public static Vector2 GetMousePosition() => _pMousePos != null ? (Vector3)_pMousePos.GetValue(null, null) : Vector3.zero;
        public static float GetMouseScrollDeltaY() => _pMouseScrollDelta != null ? ((Vector2)_pMouseScrollDelta.GetValue(null, null)).y : 0f;

        public static bool LoadImageIntoTexture(Texture2D tex, byte[] data, bool markNonReadable = false)
        {
            if (tex == null || data == null || data.Length == 0) return false;
            try
            {
                if (_mImgConvLoadImage != null)
                {
                    var parms = _mImgConvLoadImage.GetParameters();
                    if (parms.Length == 3) return (bool)_mImgConvLoadImage.Invoke(null, new object[] { tex, data, markNonReadable });
                    return (bool)_mImgConvLoadImage.Invoke(null, new object[] { tex, data });
                }
                if (_mTexLoadImage != null)
                {
                    var parms = _mTexLoadImage.GetParameters();
                    if (parms.Length == 2) return (bool)_mTexLoadImage.Invoke(tex, new object[] { data, markNonReadable });
                    return (bool)_mTexLoadImage.Invoke(tex, new object[] { data });
                }
            }
            catch { }
            return false;
        }

        public static Component ConfigureOverlayCanvas(GameObject go, int sortingOrder)
        {
            if (_tCanvas == null || go == null) return null;
            Component c = go.GetComponent(_tCanvas) ?? go.AddComponent(_tCanvas);
            try
            {
                if (_pCanvasRenderMode != null && _renderModeOverlayVal != null) _pCanvasRenderMode.SetValue(c, _renderModeOverlayVal, null);
                if (_pCanvasSortingOrder != null) _pCanvasSortingOrder.SetValue(c, sortingOrder, null);
                if (_pCanvasPixelPerfect != null) _pCanvasPixelPerfect.SetValue(c, false, null);
            }
            catch { }
            return c;
        }

        public static Component ConfigureOverrideCanvas(GameObject go, int sortingOrder)
        {
            if (_tCanvas == null || go == null) return null;
            Component c = go.GetComponent(_tCanvas) ?? go.AddComponent(_tCanvas);
            try
            {
                if (_pCanvasOverrideSorting != null) _pCanvasOverrideSorting.SetValue(c, true, null);
                if (_pCanvasSortingOrder != null) _pCanvasSortingOrder.SetValue(c, sortingOrder, null);
                if (_pCanvasPixelPerfect != null) _pCanvasPixelPerfect.SetValue(c, false, null);
            }
            catch { }
            return c;
        }

        public static float GetCanvasScaleFactor(Component canvas)
        {
            if (canvas == null || _pCanvasScaleFactor == null) return 1f;
            try { return Mathf.Max(0.01f, (float)_pCanvasScaleFactor.GetValue(canvas, null)); }
            catch { return 1f; }
        }

        public static KeyCode GetConfiguredMapKey()
        {
            try
            {
                object val = ReadMember(_mControlsMap);
                if (val is KeyCode kc && kc != KeyCode.None) return kc;
            }
            catch { }
            return KeyCode.M;
        }

        public static bool IsVanillaDashboardActive()
        {
            try { return ReadMember(_mDashboardActive) is bool b && b; }
            catch { return false; }
        }

        public static bool IsVanillaInfoTabActive()
        {
            try { return ReadMember(_mInfoUiActive) is bool b && b; }
            catch { return false; }
        }

        public static void EnsureLifeUiOpen()
        {
            try
            {
                if (ReadMember(_mLifeActive) is bool active && active) return;
                _mLifeOpen?.Invoke(null, null);
            }
            catch { }
        }

        public static void CloseVanillaDashboard()
        {
            try
            {
                _mDashboardClose?.Invoke(null, null);
                EnsureLifeUiOpen();
            }
            catch { }
        }

        public static void RedirectVanillaMapTabToInventory()
        {
            try
            {
                if (!IsVanillaInfoTabActive()) return;
                _mInfoUiClose?.Invoke(null, null);

                if (_mInvUiOpen != null)
                {
                    if (!(_mInvUiActive != null && ReadMember(_mInvUiActive) is bool invActive && invActive))
                        _mInvUiOpen.Invoke(null, null);
                }
                else
                {
                    CloseVanillaDashboard();
                }
            }
            catch { }
        }

        public static bool IsPauseMenuOpen()
        {
            try { return ReadMember(_mPauseActive) is bool b && b; }
            catch { return false; }
        }

        public static void ClosePauseMenu()
        {
            try
            {
                _mPauseClose?.Invoke(null, null);
                EnsureLifeUiOpen();
            }
            catch { }
        }

        public static bool IsChatting()
        {
            try
            {
                if (ReadMember(_mChattingLife) is bool b1 && b1) return true;
                if (ReadMember(_mChattingPlayerUi) is bool b2 && b2) return true;
            }
            catch { }
            return false;
        }

        public static bool IsUiInputFocused()
        {
            try
            {
                if (EventSystem.current == null) return false;
                GameObject sel = EventSystem.current.currentSelectedGameObject;
                if (sel == null) return false;
                InputField inp = sel.GetComponent<InputField>();
                return inp != null && inp.isFocused;
            }
            catch { return false; }
        }

        public static void ClearUiSelection()
        {
            try
            {
                if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
                    EventSystem.current.SetSelectedGameObject(null);
            }
            catch { }
        }

        public static void SetLocalMapModalFlags(Player player, bool enable)
        {
            if (player == null) return;
            try
            {
                if (enable)
                {
                    bool hadModal = player.isPluginWidgetFlagActive(EPluginWidgetFlags.Modal);
                    bool hadNoBlur = player.isPluginWidgetFlagActive(EPluginWidgetFlags.NoBlur);
                    if (hadModal && hadNoBlur) return;

                    if (!hadModal) _addedModalFlag = true;
                    if (!hadNoBlur) _addedNoBlurFlag = true;

                    EPluginWidgetFlags cur = ReadWidgetFlags(player);
                    ApplyWidgetFlagsLocally(player, cur | EPluginWidgetFlags.Modal | EPluginWidgetFlags.NoBlur);
                }
                else
                {
                    if (!_addedModalFlag && !_addedNoBlurFlag && !player.isPluginWidgetFlagActive(EPluginWidgetFlags.Modal))
                        return;

                    EPluginWidgetFlags cur = ReadWidgetFlags(player);
                    if (_addedModalFlag) cur &= ~EPluginWidgetFlags.Modal;
                    if (_addedNoBlurFlag) cur &= ~EPluginWidgetFlags.NoBlur;

                    _addedModalFlag = false;
                    _addedNoBlurFlag = false;
                    ApplyWidgetFlagsLocally(player, cur);
                }
            }
            catch { }
        }

        private static EPluginWidgetFlags ReadWidgetFlags(Player player)
        {
            try
            {
                object raw = ReadMember(_mPluginWidgetFlags, player);
                if (raw is EPluginWidgetFlags f) return f;
            }
            catch { }

            EPluginWidgetFlags fallback = 0;
            foreach (EPluginWidgetFlags val in Enum.GetValues(typeof(EPluginWidgetFlags)))
            {
                if (val != 0 && player.isPluginWidgetFlagActive(val))
                    fallback |= val;
            }
            return fallback;
        }

        private static void ApplyWidgetFlagsLocally(Player player, EPluginWidgetFlags flags)
        {
            if (_mReceiveWidgetFlags != null)
            {
                ParameterInfo[] p = _mReceiveWidgetFlags.GetParameters();
                object arg = p.Length > 0 && p[0].ParameterType == typeof(uint) ? (object)(uint)flags : flags;
                _mReceiveWidgetFlags.Invoke(player, new[] { arg });
                return;
            }

            if (_mPluginWidgetFlags != null)
                WriteMember(_mPluginWidgetFlags, player, flags);
        }

        public static void SetGameCursorShown(bool shown)
        {
            try
            {
                object win = ReadMember(_mPlayerUiWindow);
                if (win != null)
                {
                    if (_mShowCursor == null)
                        _mShowCursor = GetMember(win.GetType(), "showCursor", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                    object curObj = ReadMember(_mShowCursor, win);
                    if (!(curObj is bool cur) || cur != shown)
                        WriteMember(_mShowCursor, win, shown);
                }
            }
            catch { }

            if (shown && Cursor.lockState == CursorLockMode.Locked)
                Cursor.lockState = CursorLockMode.None;
        }

        public static bool IsWorldPointUnderwater(float x, float z)
        {
            try
            {
                Vector3 q = new Vector3(x, 0f, z);
                float h = _fnGetGroundHeight != null
                    ? _fnGetGroundHeight(q)
                    : (_mGetGroundHeightFallback != null ? (float)_mGetGroundHeightFallback.Invoke(null, new object[] { q }) : 0f);

                Vector3 p = new Vector3(x, h + 0.1f, z);
                if (_fnIsUnderwater != null) return _fnIsUnderwater(p);
                if (_mIsUnderwaterFallback != null) return (bool)_mIsUnderwaterFallback.Invoke(null, new object[] { p });
            }
            catch { }
            return false;
        }

        private static ulong ExtractSteamIdUlong(object cSteamIdObj)
        {
            if (cSteamIdObj == null) return 0UL;
            if (_fSteamIdUlong == null)
                _fSteamIdUlong = cSteamIdObj.GetType().GetField("m_SteamID", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (_fSteamIdUlong != null)
            {
                object val = _fSteamIdUlong.GetValue(cSteamIdObj);
                if (val is ulong u) return u;
            }
            return 0UL;
        }

        public static ulong GetLocalSteamIdUlong()
        {
            try
            {
                // Provider.client doğrudan CSteamID döndürür
                ulong direct = ExtractSteamIdUlong(ReadMember(_mProviderClient));
                if (direct != 0UL) return direct;

                // Yedek: Player.LocalPlayer.channel.owner.playerID.steamID
                Player lp = Player.LocalPlayer;
                if (lp != null && lp.channel != null && lp.channel.owner != null)
                {
                    object pid = ReadMember(_mSteamPlayerId, lp.channel.owner);
                    if (pid != null) return ExtractSteamIdUlong(ReadMember(_mPlayerIdSteamId, pid));
                }
            }
            catch { }
            return 0UL;
        }

        private static bool IsVehicleAlive(object vehObj)
        {
            if (!(vehObj is Component comp) || comp == null) return false;
            try
            {
                if (ReadMember(_mVehIsDead, vehObj) is bool d && d) return false;
                if (ReadMember(_mVehIsExploded, vehObj) is bool ex && ex) return false;
                return true;
            }
            catch { return false; }
        }

        private static bool IsLocalDriver(Player localPlayer, object vehObj, ulong localId)
        {
            try
            {
                if (ReadMember(_mVehIsDriver, vehObj) is bool drv && drv) return true;

                if (_mGetVehicleSeat != null && localPlayer.movement != null)
                {
                    object seatObj = _mGetVehicleSeat.Invoke(localPlayer.movement, null);
                    if (seatObj is byte seat && seat == 0) return true;
                }

                if (localId != 0UL)
                {
                    Array passArr = ReadMember(_mVehPassengers, vehObj) as Array;
                    if (passArr != null && passArr.Length > 0)
                    {
                        object driverSeat = passArr.GetValue(0);
                        if (driverSeat != null)
                        {
                            object sp = ReadMember(_mPassPlayer, driverSeat);
                            if (sp != null)
                            {
                                object pid = ReadMember(_mSteamPlayerId, sp);
                                if (pid != null && ExtractSteamIdUlong(ReadMember(_mPlayerIdSteamId, pid)) == localId)
                                    return true;
                            }
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        public static bool TryGetPersonalVehicle(
            Player localPlayer,
            ref object cachedVehicle,
            bool allowVehicleScan,
            out bool isCurrentlyInVehicle,
            out Vector2 worldXZ,
            out string vehicleName)
        {
            isCurrentlyInVehicle = false;
            worldXZ = Vector2.zero;
            vehicleName = "Kişisel Araç";
            if (localPlayer == null) return false;

            try
            {
                ulong localId = GetLocalSteamIdUlong();
                InteractableVehicle curVeh = localPlayer.movement != null ? localPlayer.movement.getVehicle() : null;
                if (curVeh != null)
                {
                    isCurrentlyInVehicle = true;
                    if (IsLocalDriver(localPlayer, curVeh, localId))
                        cachedVehicle = curVeh;
                    return false;
                }

                if (cachedVehicle != null)
                {
                    if (!IsVehicleAlive(cachedVehicle))
                    {
                        cachedVehicle = null;
                    }
                    else
                    {
                        bool locked = ReadMember(_mVehIsLocked, cachedVehicle) is bool l && l;
                        ulong owner = ExtractSteamIdUlong(ReadMember(_mVehLockedOwner, cachedVehicle));
                        if (!locked || owner == 0UL || (localId != 0UL && owner == localId))
                        {
                            Component c = cachedVehicle as Component;
                            Vector3 p = c.transform.position;
                            worldXZ = new Vector2(p.x, p.z);
                            vehicleName = ReadVehicleDisplayName(cachedVehicle);
                            return true;
                        }
                        cachedVehicle = null;
                    }
                }

                if (allowVehicleScan && localId != 0UL)
                {
                    IList list = ReadMember(_mVehicleList) as IList;
                    if (list != null)
                    {
                        for (int i = 0; i < list.Count; i++)
                        {
                            object v = list[i];
                            if (!IsVehicleAlive(v)) continue;
                            bool locked = ReadMember(_mVehIsLocked, v) is bool l && l;
                            if (!locked) continue;
                            ulong owner = ExtractSteamIdUlong(ReadMember(_mVehLockedOwner, v));
                            if (owner == localId)
                            {
                                cachedVehicle = v;
                                Component c = v as Component;
                                Vector3 p = c.transform.position;
                                worldXZ = new Vector2(p.x, p.z);
                                vehicleName = ReadVehicleDisplayName(v);
                                return true;
                            }
                        }
                    }
                }
            }
            catch { }

            return false;
        }

        private static string ReadVehicleDisplayName(object vehObj)
        {
            try
            {
                object asset = ReadMember(_mVehAsset, vehObj);
                string n = ReadMember(_mVehAssetName, asset) as string;
                if (!string.IsNullOrWhiteSpace(n)) return n;
            }
            catch { }
            return "Kişisel Aracım";
        }

        public static object ResolveBuiltinFont()
        {
            EnsureInitialized();
            object f = null;
            if (_tFont != null)
            {
                try { f = Resources.GetBuiltinResource(_tFont, "LegacyRuntime.ttf"); } catch { }
                if (f == null) { try { f = Resources.GetBuiltinResource(_tFont, "Arial.ttf"); } catch { } }
                if (f == null && _mCreateOsFont != null)
                {
                    try { f = _mCreateOsFont.Invoke(null, new object[] { new[] { "Segoe UI", "Arial", "Liberation Sans" }, 16 }); } catch { }
                }
            }

            if (f == null && _pTextFont != null)
            {
#pragma warning disable CS0618
                Text anyText = UnityEngine.Object.FindObjectOfType<Text>();
#pragma warning restore CS0618
                if (anyText != null)
                {
                    try { f = _pTextFont.GetValue(anyText, null); } catch { }
                }
            }
            return f;
        }

        public static void ApplyTextStyle(Text t, object fontObj, MapFontStyle style, MapTextAnchor align)
        {
            if (t == null) return;
            EnsureInitialized();
            try
            {
                if (fontObj != null && _pTextFont != null && _pTextFont.CanWrite)
                    _pTextFont.SetValue(t, fontObj, null);
                if (_pTextFontStyle != null && _tFontStyle != null && _pTextFontStyle.CanWrite)
                    _pTextFontStyle.SetValue(t, Enum.ToObject(_tFontStyle, (int)style), null);
                if (_pTextAlignment != null && _tTextAnchor != null && _pTextAlignment.CanWrite)
                    _pTextAlignment.SetValue(t, Enum.ToObject(_tTextAnchor, (int)align), null);
                if (_pTextHorizOverflow != null && _tHorizWrap != null && _pTextHorizOverflow.CanWrite)
                    _pTextHorizOverflow.SetValue(t, Enum.ToObject(_tHorizWrap, 0), null);
                if (_pTextVertOverflow != null && _tVertWrap != null && _pTextVertOverflow.CanWrite)
                    _pTextVertOverflow.SetValue(t, Enum.ToObject(_tVertWrap, 1), null);
            }
            catch { }
        }
    }
}
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using SDG.Unturned;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AtelierClothingClient.RPSystem.Core
{
    public enum RpFontStyle { Normal = 0, Bold = 1 }

    public enum RpTextAnchor
    {
        UpperLeft = 0, UpperCenter = 1, UpperRight = 2,
        MiddleLeft = 3, MiddleCenter = 4, MiddleRight = 5,
        LowerLeft = 6, LowerCenter = 7, LowerRight = 8
    }

    public enum RpHorizWrap { Wrap = 0, Overflow = 1 }
    public enum RpVertWrap { Truncate = 0, Overflow = 1 }

    public static class RpUiReflectionHelper
    {
        private static bool _initialized;

        private static Func<KeyCode, bool> _fnGetKeyDown;
        private static Func<int, bool> _fnGetMouseBtn;
        private static Func<int, bool> _fnGetMouseBtnDown;
        private static MethodInfo _mGetKeyDown;
        private static MethodInfo _mGetMouseBtn;
        private static MethodInfo _mGetMouseBtnDown;
        private static MethodInfo _mGetAxis;
        private static PropertyInfo _pMousePos;
        private static PropertyInfo _pMouseScrollDelta;

        private static MethodInfo _mImgConvLoadImage;
        private static MethodInfo _mTexLoadImage;

        private static Type _tCanvas;
        private static PropertyInfo _pCanvasRenderMode;
        private static PropertyInfo _pCanvasSortingOrder;
        private static PropertyInfo _pCanvasPixelPerfect;
        private static object _renderModeOverlayVal;

        private static FieldInfo _fIndexedUiEffects;
        private static bool _indexedEffectsResolved;
        private static MethodInfo _mSendEffectTextDirect;
        private static object _serverMethodEffectText;
        private static MethodInfo _mInvokeEffectText;
        private static object _reliableVal;
        private static bool _effectRpcResolved;

        private static MemberInfo _mPlayerUiWindow;
        private static MemberInfo _mShowCursor;
        private static MemberInfo _mLifeUiContainer;
        private static PropertyInfo _pContainerVisible;
        private static MemberInfo _mPluginWidgetFlags;
        private static MethodInfo _mReceiveWidgetFlags;
        private static bool _addedModalFlag;
        private static bool _addedNoBlurFlag;

        private static MethodInfo _mSetPerspective;
        private static MethodInfo _mSetActivePerspective;
        private static MethodInfo _mPerspectiveUpdated;
        private static FieldInfo _fPerspective;
        private static PropertyInfo _pPitch;
        private static FieldInfo _fPitch;
        private static PropertyInfo _pYaw;
        private static FieldInfo _fYaw;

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

        private static MemberInfo _mSteamPlayerId;
        private static MemberInfo _mPlayerIdSteamId;
        private static FieldInfo _fSteamIdUlong;

        private static Type _tAnimation;
        private static PropertyInfo _pAnimEnabled;
        private static PropertyInfo _pAnimWrapMode;
        private static PropertyInfo _pAnimCullingType;
        private static PropertyInfo _pAnimIsPlaying;
        private static MethodInfo _mAnimPlay;
        private static MethodInfo _mAnimSample;
        private static MethodInfo _mAnimGetClip;
        private static object _wrapModeLoopVal;
        private static object _cullingAlwaysAnimateVal;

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
                if (_mGetKeyDown != null)
                    _fnGetKeyDown = Delegate.CreateDelegate(typeof(Func<KeyCode, bool>), _mGetKeyDown, false) as Func<KeyCode, bool>;

                _mGetMouseBtn = tInput.GetMethod("GetMouseButton", new[] { typeof(int) });
                if (_mGetMouseBtn != null)
                    _fnGetMouseBtn = Delegate.CreateDelegate(typeof(Func<int, bool>), _mGetMouseBtn, false) as Func<int, bool>;

                _mGetMouseBtnDown = tInput.GetMethod("GetMouseButtonDown", new[] { typeof(int) });
                if (_mGetMouseBtnDown != null)
                    _fnGetMouseBtnDown = Delegate.CreateDelegate(typeof(Func<int, bool>), _mGetMouseBtnDown, false) as Func<int, bool>;

                _mGetAxis = tInput.GetMethod("GetAxis", new[] { typeof(string) });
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
                _pCanvasPixelPerfect = _tCanvas.GetProperty("pixelPerfect", anyInst);
                Type tRenderMode = FindType("UnityEngine.RenderMode");
                if (tRenderMode != null) _renderModeOverlayVal = Enum.ToObject(tRenderMode, 0);
            }

            _mPlayerUiWindow = GetMember(typeof(PlayerUI), "window", anyStat);
            _mLifeUiContainer = GetMember(typeof(PlayerLifeUI), "container", anyStat);
            _mPluginWidgetFlags = (MemberInfo)typeof(Player).GetProperty("pluginWidgetFlags", anyInst)
                               ?? (MemberInfo)typeof(Player).GetField("_pluginWidgetFlags", anyInst)
                               ?? typeof(Player).GetField("pluginWidgetFlags", anyInst);
            _mReceiveWidgetFlags = typeof(Player).GetMethod("ReceivePluginWidgetFlags", anyInst, null, new[] { typeof(EPluginWidgetFlags) }, null)
                                ?? typeof(Player).GetMethod("ReceivePluginWidgetFlags", anyInst, null, new[] { typeof(uint) }, null);

            _mSetPerspective = typeof(PlayerLook).GetMethod("setPerspective", anyInst, null, new[] { typeof(EPlayerPerspective) }, null);
            _mSetActivePerspective = typeof(PlayerLook).GetMethod("setActivePerspective", anyInst, null, new[] { typeof(EPlayerPerspective) }, null);
            _fPerspective = typeof(PlayerLook).GetField("_perspective", anyInst);
            _mPerspectiveUpdated = typeof(Player).GetMethod("onPerspectiveUpdated", anyInst, null, new[] { typeof(EPlayerPerspective) }, null);
            _pPitch = typeof(PlayerLook).GetProperty("pitch", anyInst);
            _fPitch = typeof(PlayerLook).GetField("_pitch", anyInst);
            _pYaw = typeof(PlayerLook).GetProperty("yaw", anyInst);
            _fYaw = typeof(PlayerLook).GetField("_yaw", anyInst);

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

            _mSteamPlayerId = GetMember(typeof(SteamPlayer), "playerID", anyInst);
            _mPlayerIdSteamId = GetMember(typeof(SteamPlayerID), "steamID", anyInst);

            _tAnimation = FindType("UnityEngine.Animation");
            if (_tAnimation != null)
            {
                _pAnimEnabled = _tAnimation.GetProperty("enabled", anyInst);
                _pAnimWrapMode = _tAnimation.GetProperty("wrapMode", anyInst);
                _pAnimCullingType = _tAnimation.GetProperty("cullingType", anyInst);
                _pAnimIsPlaying = _tAnimation.GetProperty("isPlaying", anyInst);
                _mAnimPlay = _tAnimation.GetMethod("Play", new[] { typeof(string) });
                _mAnimSample = _tAnimation.GetMethod("Sample", Type.EmptyTypes);
                _mAnimGetClip = _tAnimation.GetMethod("GetClip", new[] { typeof(string) });

                Type tWrap = FindType("UnityEngine.WrapMode");
                if (tWrap != null) _wrapModeLoopVal = Enum.ToObject(tWrap, 2);

                Type tCulling = FindType("UnityEngine.AnimationCullingType");
                if (tCulling != null)
                {
                    try { _cullingAlwaysAnimateVal = Enum.Parse(tCulling, "AlwaysAnimate"); }
                    catch { _cullingAlwaysAnimateVal = Enum.ToObject(tCulling, 0); }
                }
            }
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

        private static MemberInfo GetMember(Type t, string name, BindingFlags flags)
        {
            if (t == null) return null;
            return (MemberInfo)t.GetProperty(name, flags) ?? t.GetField(name, flags);
        }

        private static object ReadMember(MemberInfo m, object instance = null)
        {
            if (m == null) return null;
            if (m is PropertyInfo pi) return pi.GetValue(instance, null);
            if (m is FieldInfo fi) return fi.GetValue(instance);
            return null;
        }

        private static void WriteMember(MemberInfo m, object instance, object val)
        {
            if (m == null) return;
            if (m is PropertyInfo pi && pi.CanWrite) pi.SetValue(instance, val, null);
            else if (m is FieldInfo fi) fi.SetValue(instance, val);
        }

        public static bool LoadImageIntoTexture(Texture2D tex, byte[] data, bool markNonReadable = false)
        {
            if (tex == null || data == null || data.Length == 0) return false;
            EnsureInitialized();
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

        public static void EnsureCharacterIdlePlaying(Transform thirdRoot)
        {
            if (thirdRoot == null) return;
            EnsureInitialized();
            if (_tAnimation == null || _pAnimIsPlaying == null) return;
            try
            {
                Component anim = thirdRoot.GetComponentInChildren(_tAnimation, true);
                if (anim == null) return;
                if (_pAnimCullingType != null && _cullingAlwaysAnimateVal != null && _pAnimCullingType.CanWrite)
                    _pAnimCullingType.SetValue(anim, _cullingAlwaysAnimateVal, null);

                bool playing = (bool)_pAnimIsPlaying.GetValue(anim, null);
                if (!playing) PlayCharacterIdleAnimation(thirdRoot);
            }
            catch { }
        }

        public static void PlayCharacterIdleAnimation(Transform thirdRoot)
        {
            if (thirdRoot == null) return;
            EnsureInitialized();
            if (_tAnimation == null || _mAnimPlay == null) return;

            try
            {
                Component anim = thirdRoot.GetComponentInChildren(_tAnimation, true);
                if (anim == null) return;

                if (_pAnimEnabled != null && _pAnimEnabled.CanWrite)
                    _pAnimEnabled.SetValue(anim, true, null);
                if (_pAnimWrapMode != null && _wrapModeLoopVal != null && _pAnimWrapMode.CanWrite)
                    _pAnimWrapMode.SetValue(anim, _wrapModeLoopVal, null);
                if (_pAnimCullingType != null && _cullingAlwaysAnimateVal != null && _pAnimCullingType.CanWrite)
                    _pAnimCullingType.SetValue(anim, _cullingAlwaysAnimateVal, null);

                string chosenClip = null;
                if (_mAnimGetClip != null)
                {
                    if (_mAnimGetClip.Invoke(anim, new object[] { "Idle_Stand" }) != null)
                        chosenClip = "Idle_Stand";
                    else if (_mAnimGetClip.Invoke(anim, new object[] { "Idle" }) != null)
                        chosenClip = "Idle";
                }

                if (anim is IEnumerable animEnum)
                {
                    PropertyInfo pName = null;
                    PropertyInfo pStateWrap = null;
                    foreach (object state in animEnum)
                    {
                        if (state == null) continue;
                        if (pName == null) pName = state.GetType().GetProperty("name");
                        if (pStateWrap == null) pStateWrap = state.GetType().GetProperty("wrapMode");

                        string cname = pName?.GetValue(state, null) as string;
                        if (string.IsNullOrEmpty(cname)) continue;

                        if (cname.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            cname.IndexOf("Stand", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            if (pStateWrap != null && _wrapModeLoopVal != null && pStateWrap.CanWrite)
                                pStateWrap.SetValue(state, _wrapModeLoopVal, null);
                            if (string.IsNullOrEmpty(chosenClip))
                                chosenClip = cname;
                        }
                    }
                }

                if (!string.IsNullOrEmpty(chosenClip))
                {
                    _mAnimPlay.Invoke(anim, new object[] { chosenClip });
                    _mAnimSample?.Invoke(anim, null);
                }
            }
            catch { }
        }

        public static ulong GetSteamIdUlong(SteamPlayer sp)
        {
            if (sp == null) return 0UL;
            EnsureInitialized();
            try
            {
                object pid = ReadMember(_mSteamPlayerId, sp);
                if (pid == null) return 0UL;
                object csid = ReadMember(_mPlayerIdSteamId, pid);
                if (csid == null) return 0UL;
                if (_fSteamIdUlong == null)
                    _fSteamIdUlong = csid.GetType().GetField("m_SteamID", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (_fSteamIdUlong != null && _fSteamIdUlong.GetValue(csid) is ulong u)
                    return u;
            }
            catch { }
            return 0UL;
        }

        public static bool GetKeyDown(KeyCode key)
        {
            EnsureInitialized();
            if (_fnGetKeyDown != null) return _fnGetKeyDown(key);
            return _mGetKeyDown != null && (bool)_mGetKeyDown.Invoke(null, new object[] { key });
        }

        public static bool GetMouseButton(int btn)
        {
            EnsureInitialized();
            if (_fnGetMouseBtn != null) return _fnGetMouseBtn(btn);
            return _mGetMouseBtn != null && (bool)_mGetMouseBtn.Invoke(null, new object[] { btn });
        }

        public static bool GetMouseButtonDown(int btn)
        {
            EnsureInitialized();
            if (_fnGetMouseBtnDown != null) return _fnGetMouseBtnDown(btn);
            return _mGetMouseBtnDown != null && (bool)_mGetMouseBtnDown.Invoke(null, new object[] { btn });
        }

        public static float GetAxis(string axis)
        {
            EnsureInitialized();
            return _mGetAxis != null ? (float)_mGetAxis.Invoke(null, new object[] { axis }) : 0f;
        }

        public static Vector3 GetMousePosition()
        {
            EnsureInitialized();
            return _pMousePos != null ? (Vector3)_pMousePos.GetValue(null, null) : Vector3.zero;
        }

        public static float GetMouseScrollDeltaY()
        {
            EnsureInitialized();
            return _pMouseScrollDelta != null ? ((Vector2)_pMouseScrollDelta.GetValue(null, null)).y : 0f;
        }

        public static void ConfigureOverlayCanvas(GameObject go, int sortingOrder)
        {
            EnsureInitialized();
            if (_tCanvas == null || go == null) return;
            Component c = go.GetComponent(_tCanvas) ?? go.AddComponent(_tCanvas);
            try
            {
                if (_pCanvasRenderMode != null && _renderModeOverlayVal != null) _pCanvasRenderMode.SetValue(c, _renderModeOverlayVal, null);
                if (_pCanvasSortingOrder != null) _pCanvasSortingOrder.SetValue(c, sortingOrder, null);
                if (_pCanvasPixelPerfect != null) _pCanvasPixelPerfect.SetValue(c, false, null);
            }
            catch { }
        }

        public static bool RegisterVirtualUiEffect(short key, GameObject rootObj)
        {
            if (rootObj == null) return false;
            if (!_indexedEffectsResolved)
            {
                _indexedEffectsResolved = true;
                BindingFlags anyStat = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
                Type tEm = typeof(EffectManager);
                _fIndexedUiEffects = tEm.GetField("indexedUIEffects", anyStat)
                                  ?? tEm.GetField("_indexedUIEffects", anyStat);

                if (_fIndexedUiEffects == null)
                {
                    FieldInfo[] fields = tEm.GetFields(anyStat);
                    for (int i = 0; i < fields.Length; i++)
                    {
                        if (typeof(IDictionary<short, GameObject>).IsAssignableFrom(fields[i].FieldType))
                        {
                            _fIndexedUiEffects = fields[i];
                            break;
                        }
                    }
                }
            }

            if (_fIndexedUiEffects == null) return false;
            try
            {
                IDictionary<short, GameObject> dict = _fIndexedUiEffects.GetValue(null) as IDictionary<short, GameObject>;
                if (dict == null) return false;
                if (!dict.TryGetValue(key, out GameObject existing) || existing == null)
                    dict[key] = rootObj;
                return true;
            }
            catch { return false; }
        }

        public static bool TrySendEffectText(string buttonName, string text)
        {
            if (!_effectRpcResolved)
            {
                _effectRpcResolved = true;
                Type tEm = typeof(EffectManager);
                BindingFlags anyStat = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

                _mSendEffectTextDirect = tEm.GetMethod("sendEffectTextCommitted", anyStat, null, new[] { typeof(string), typeof(string) }, null)
                                      ?? tEm.GetMethod("askEffectTextCommitted", anyStat, null, new[] { typeof(string), typeof(string) }, null);

                if (_mSendEffectTextDirect == null)
                {
                    Type tRel = FindType("SDG.NetTransport.ENetReliability");
                    if (tRel != null)
                    {
                        _reliableVal = Enum.ToObject(tRel, 0);
                        FieldInfo[] fields = tEm.GetFields(anyStat);
                        for (int i = 0; i < fields.Length; i++)
                        {
                            FieldInfo fi = fields[i];
                            if (fi.Name.IndexOf("EffectText", StringComparison.OrdinalIgnoreCase) < 0 &&
                                fi.Name.IndexOf("TextCommitted", StringComparison.OrdinalIgnoreCase) < 0)
                                continue;

                            object val = fi.GetValue(null);
                            if (val == null) continue;

                            MethodInfo inv = val.GetType().GetMethod("Invoke", BindingFlags.Public | BindingFlags.Instance, null, new[] { tRel, typeof(string), typeof(string) }, null);
                            if (inv != null)
                            {
                                _serverMethodEffectText = val;
                                _mInvokeEffectText = inv;
                                break;
                            }
                        }
                    }
                }
            }

            try
            {
                if (_mSendEffectTextDirect != null)
                {
                    _mSendEffectTextDirect.Invoke(null, new object[] { buttonName, text });
                    return true;
                }
                if (_serverMethodEffectText != null && _mInvokeEffectText != null)
                {
                    _mInvokeEffectText.Invoke(_serverMethodEffectText, new object[] { _reliableVal, buttonName, text });
                    return true;
                }
            }
            catch { }
            return false;
        }

        public static void SetVanillaHudVisible(bool visible)
        {
            EnsureInitialized();
            try
            {
                object container = ReadMember(_mLifeUiContainer);
                if (container == null) return;
                if (_pContainerVisible == null)
                {
                    BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                    _pContainerVisible = container.GetType().GetProperty("IsVisible", f) ?? container.GetType().GetProperty("isVisible", f);
                }
                if (_pContainerVisible != null && _pContainerVisible.CanWrite)
                {
                    bool cur = _pContainerVisible.CanRead ? (bool)_pContainerVisible.GetValue(container, null) : !visible;
                    if (cur != visible) _pContainerVisible.SetValue(container, visible, null);
                }
            }
            catch { }
        }

        public static void SetPlayerLookAngles(PlayerLook look, float yawVal, float pitchVal)
        {
            EnsureInitialized();
            if (look == null) return;
            try
            {
                WriteMember(_pYaw, look, yawVal);
                WriteMember(_fYaw, look, yawVal);
                WriteMember(_pPitch, look, pitchVal);
                WriteMember(_fPitch, look, pitchVal);
                look.transform.rotation = Quaternion.Euler(0f, yawVal, 0f);
                if (look.aim != null) look.aim.localRotation = Quaternion.Euler(pitchVal - 90f, 0f, 0f);
            }
            catch { }
        }

        public static void SetPerspectiveRaw(Player localPlayer, EPlayerPerspective p)
        {
            EnsureInitialized();
            if (localPlayer == null || localPlayer.look == null) return;
            if (localPlayer.look.perspective == p) return;

            bool invoked = false;
            try
            {
                if (_mSetPerspective != null)
                {
                    _mSetPerspective.Invoke(localPlayer.look, new object[] { p });
                    invoked = true;
                }
            }
            catch { }

            if (!invoked || localPlayer.look.perspective != p)
            {
                try
                {
                    if (_mSetActivePerspective != null)
                        _mSetActivePerspective.Invoke(localPlayer.look, new object[] { p });
                }
                catch { }
            }

            if (localPlayer.look.perspective != p)
            {
                try
                {
                    if (_fPerspective != null) _fPerspective.SetValue(localPlayer.look, p);
                    if (_mPerspectiveUpdated != null) _mPerspectiveUpdated.Invoke(localPlayer, new object[] { p });
                    if (localPlayer.first != null) localPlayer.first.gameObject.SetActive(p == EPlayerPerspective.FIRST);
                    if (localPlayer.third != null) localPlayer.third.gameObject.SetActive(p == EPlayerPerspective.THIRD);
                }
                catch { }
            }
        }

        public static void SetModalFlags(Player player, bool enable)
        {
            EnsureInitialized();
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
                    if (!_addedModalFlag && !_addedNoBlurFlag) return;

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
                if (val != 0 && player.isPluginWidgetFlagActive(val)) fallback |= val;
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
            EnsureInitialized();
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

        public static void ClearUiSelection()
        {
            try
            {
                if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
                    EventSystem.current.SetSelectedGameObject(null);
            }
            catch { }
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
                if (anyText != null) { try { f = _pTextFont.GetValue(anyText, null); } catch { } }
            }
            return f;
        }

        public static void ApplyTextStyle(
            Text t,
            object fontObj,
            RpFontStyle style,
            RpTextAnchor align,
            RpHorizWrap hWrap = RpHorizWrap.Wrap,
            RpVertWrap vWrap = RpVertWrap.Truncate)
        {
            if (t == null) return;
            EnsureInitialized();
            try
            {
                if (fontObj != null && _pTextFont != null && _pTextFont.CanWrite) _pTextFont.SetValue(t, fontObj, null);
                if (_pTextFontStyle != null && _tFontStyle != null && _pTextFontStyle.CanWrite) _pTextFontStyle.SetValue(t, Enum.ToObject(_tFontStyle, (int)style), null);
                if (_pTextAlignment != null && _tTextAnchor != null && _pTextAlignment.CanWrite) _pTextAlignment.SetValue(t, Enum.ToObject(_tTextAnchor, (int)align), null);
                if (_pTextHorizOverflow != null && _tHorizWrap != null && _pTextHorizOverflow.CanWrite) _pTextHorizOverflow.SetValue(t, Enum.ToObject(_tHorizWrap, (int)hWrap), null);
                if (_pTextVertOverflow != null && _tVertWrap != null && _pTextVertOverflow.CanWrite) _pTextVertOverflow.SetValue(t, Enum.ToObject(_tVertWrap, (int)vWrap), null);
            }
            catch { }
        }
    }
}
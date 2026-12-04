using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using SDG.Unturned;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.DealershipSystem.Core
{
    public enum DealerFontStyle { Normal = 0, Bold = 1 }

    public enum DealerTextAnchor
    {
        UpperLeft = 0, UpperCenter = 1, UpperRight = 2,
        MiddleLeft = 3, MiddleCenter = 4, MiddleRight = 5,
        LowerLeft = 6, LowerCenter = 7, LowerRight = 8
    }

    public static class DealershipReflectionHelper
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

        private static MethodInfo _mRaycastAll;
        private static PropertyInfo _pHitTransform;
        private static Type _tCollider;
        private static PropertyInfo _pColliderEnabled;
        private static MemberInfo _mInteractable;
        private static MemberInfo _mHintBox;
        private static PropertyInfo _pHintVisible;
        private static PropertyInfo _pHintScaleX;
        private static PropertyInfo _pHintScaleY;

        private static MethodInfo _mSendEffectTextDirect;
        private static object _serverMethodEffectText;
        private static MethodInfo _mInvokeEffectText;
        private static object _reliableVal;
        private static bool _effectRpcResolved;
        private static FieldInfo _fIndexedUiEffects;
        private static bool _indexedEffectsResolved;

        private static Type _tCanvas;
        private static PropertyInfo _pCanvasRenderMode;
        private static PropertyInfo _pCanvasSortingOrder;
        private static PropertyInfo _pCanvasPixelPerfect;
        private static object _renderModeOverlayVal;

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

        private static MemberInfo _mVehLockedOwner;
        private static FieldInfo _fSteamIdUlong;
        private static MemberInfo _mSpeedMax;
        private static MemberInfo _mFuelMax;
        private static MemberInfo _mTrunkX;
        private static MemberInfo _mTrunkY;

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

            Type tPhys = FindType("UnityEngine.Physics");
            if (tPhys != null)
                _mRaycastAll = tPhys.GetMethod("RaycastAll", new[] { typeof(Vector3), typeof(Vector3), typeof(float), typeof(int) });

            Type tHit = FindType("UnityEngine.RaycastHit");
            if (tHit != null)
                _pHitTransform = tHit.GetProperty("transform");

            _tCollider = FindType("UnityEngine.Collider");
            if (_tCollider != null)
                _pColliderEnabled = _tCollider.GetProperty("enabled", anyInst);

            _mInteractable = GetMember(typeof(PlayerInteract), "interactable", anyStat)
                          ?? GetMember(typeof(PlayerInteract), "_interactable", anyStat);
            _mHintBox = GetMember(typeof(PlayerUI), "hintBox", anyStat);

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

            _mVehLockedOwner = GetMember(typeof(InteractableVehicle), "lockedOwner", anyInst);

            Type tVa = FindType("SDG.Unturned.VehicleAsset");
            if (tVa != null)
            {
                _mSpeedMax = GetMember(tVa, "speedMax", anyInst) ?? GetMember(tVa, "TargetForwardVelocity", anyInst);
                _mFuelMax = GetMember(tVa, "fuel", anyInst);
                _mTrunkX = GetMember(tVa, "trunkStorage_X", anyInst);
                _mTrunkY = GetMember(tVa, "trunkStorage_Y", anyInst);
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

        public static bool GetKeyDown(KeyCode key) => _fnGetKeyDown != null ? _fnGetKeyDown(key) : (_mGetKeyDown != null && (bool)_mGetKeyDown.Invoke(null, new object[] { key }));
        public static bool GetMouseButton(int btn) => _fnGetMouseBtn != null ? _fnGetMouseBtn(btn) : (_mGetMouseBtn != null && (bool)_mGetMouseBtn.Invoke(null, new object[] { btn }));
        public static bool GetMouseButtonDown(int btn) => _fnGetMouseBtnDown != null ? _fnGetMouseBtnDown(btn) : (_mGetMouseBtnDown != null && (bool)_mGetMouseBtnDown.Invoke(null, new object[] { btn }));
        public static float GetAxis(string axis) => _mGetAxis != null ? (float)_mGetAxis.Invoke(null, new object[] { axis }) : 0f;
        public static Vector3 GetMousePosition() => _pMousePos != null ? (Vector3)_pMousePos.GetValue(null, null) : Vector3.zero;
        public static float GetMouseScrollDeltaY() => _pMouseScrollDelta != null ? ((Vector2)_pMouseScrollDelta.GetValue(null, null)).y : 0f;

        public static void DisablePlateCollidersOnVehicle(InteractableVehicle veh, ushort plateItemId)
        {
            if (veh == null || plateItemId == 0) return;
            EnsureInitialized();
            if (_tCollider == null || _pColliderEnabled == null) return;

            try
            {
                InteractableSign[] signs = veh.GetComponentsInChildren<InteractableSign>(true);
                if (signs == null || signs.Length == 0) return;

                for (int i = 0; i < signs.Length; i++)
                {
                    InteractableSign sign = signs[i];
                    if (sign == null) continue;

                    BarricadeDrop drop = null;
                    Transform cur = sign.transform;
                    while (cur != null && cur != veh.transform)
                    {
                        drop = BarricadeManager.FindBarricadeByRootTransform(cur);
                        if (drop != null) break;
                        cur = cur.parent;
                    }
                    if (drop == null || drop.asset == null || drop.asset.id != plateItemId) continue;

                    Transform root = drop.model != null ? drop.model : sign.transform;
                    Component[] cols = root.GetComponentsInChildren(_tCollider, true);
                    for (int c = 0; c < cols.Length; c++)
                    {
                        Component col = cols[c];
                        if (col != null && (bool)_pColliderEnabled.GetValue(col, null))
                            _pColliderEnabled.SetValue(col, false, null);
                    }
                }
            }
            catch { }
        }

        public static void CenterVehicleVanillaHint()
        {
            EnsureInitialized();
            if (_mInteractable == null || _mHintBox == null) return;

            try
            {
                InteractableVehicle veh = ReadMember(_mInteractable) as InteractableVehicle;
                if (veh == null || veh.isDead || veh.isExploded) return;

                object hintBox = ReadMember(_mHintBox);
                if (hintBox == null) return;

                if (_pHintVisible == null)
                {
                    Type ht = hintBox.GetType();
                    BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                    _pHintVisible = ht.GetProperty("IsVisible", f) ?? ht.GetProperty("isVisible", f);
                    _pHintScaleX = ht.GetProperty("PositionScale_X", f) ?? ht.GetProperty("positionScale_X", f);
                    _pHintScaleY = ht.GetProperty("PositionScale_Y", f) ?? ht.GetProperty("positionScale_Y", f);
                }

                if (_pHintVisible != null && !((bool)_pHintVisible.GetValue(hintBox, null))) return;
                if (_pHintScaleX == null || _pHintScaleY == null) return;

                Camera cam = MainCamera.instance != null ? MainCamera.instance : Camera.main;
                if (cam == null) return;

                Bounds b = GetVehicleBounds(veh);
                Vector3 vp = cam.WorldToViewportPoint(b.center);
                if (vp.z <= 0.1f) return;

                _pHintScaleX.SetValue(hintBox, Mathf.Clamp(vp.x, 0.10f, 0.90f), null);
                _pHintScaleY.SetValue(hintBox, Mathf.Clamp(1f - vp.y, 0.10f, 0.90f), null);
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

        public static InteractableVehicle RaycastAimedVehicle(Player player, float maxDist)
        {
            if (player == null || player.look == null || player.look.aim == null || _mRaycastAll == null || _pHitTransform == null)
                return null;
            try
            {
                Transform aim = player.look.aim;
                Array hits = _mRaycastAll.Invoke(null, new object[] { aim.position, aim.forward, maxDist, RayMasks.VEHICLE }) as Array;
                if (hits == null || hits.Length == 0) return null;

                for (int i = 0; i < hits.Length; i++)
                {
                    Transform tr = _pHitTransform.GetValue(hits.GetValue(i), null) as Transform;
                    if (tr == null) continue;
                    InteractableVehicle veh = tr.GetComponentInParent<InteractableVehicle>();
                    if (veh != null && !veh.isDead && !veh.isExploded)
                        return veh;
                }
            }
            catch { }
            return null;
        }

        public static bool IsShowroomCandidate(InteractableVehicle veh)
        {
            if (veh == null || veh.isDead || veh.isExploded || !veh.isLocked) return false;
            try
            {
                object ownerObj = ReadMember(_mVehLockedOwner, veh);
                if (ownerObj == null) return true;
                if (_fSteamIdUlong == null)
                    _fSteamIdUlong = ownerObj.GetType().GetField("m_SteamID", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (_fSteamIdUlong != null && _fSteamIdUlong.GetValue(ownerObj) is ulong u)
                    return u == 0UL;
            }
            catch { }
            return false;
        }

        public static void ReadVehicleAssetMetrics(VehicleAsset asset, out float maxSpeedKmh, out ushort fuelMax, out byte trunkCols, out byte trunkRows)
        {
            maxSpeedKmh = 0f; fuelMax = 0; trunkCols = 0; trunkRows = 0;
            if (asset == null) return;
            try
            {
                object sp = ReadMember(_mSpeedMax, asset);
                if (sp != null) maxSpeedKmh = Mathf.Round(Mathf.Abs(Convert.ToSingle(sp)) * 3.6f);
                object fl = ReadMember(_mFuelMax, asset);
                if (fl != null) fuelMax = Convert.ToUInt16(fl);
                object tx = ReadMember(_mTrunkX, asset);
                if (tx != null) trunkCols = Convert.ToByte(tx);
                object ty = ReadMember(_mTrunkY, asset);
                if (ty != null) trunkRows = Convert.ToByte(ty);
            }
            catch { }
        }

        public static bool IsVehiclePaintable(InteractableVehicle veh)
        {
            if (veh == null) return false;
            try
            {
                Renderer[] rends = veh.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rends.Length; i++)
                {
                    if (rends[i] == null) continue;
                    Material[] mats = rends[i].sharedMaterials;
                    if (mats == null) continue;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        if (mats[m] != null && mats[m].HasProperty("_PaintColor"))
                            return true;
                    }
                }
            }
            catch { }
            return false;
        }

        public static void SnapshotPaintMaterials(InteractableVehicle veh, Dictionary<Material, Color> snapshot)
        {
            snapshot.Clear();
            if (veh == null) return;
            try
            {
                Renderer[] rends = veh.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rends.Length; i++)
                {
                    if (rends[i] == null) continue;
                    Material[] mats = rends[i].materials;
                    if (mats == null) continue;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Material mat = mats[m];
                        if (mat != null && mat.HasProperty("_PaintColor") && !snapshot.ContainsKey(mat))
                            snapshot[mat] = mat.GetColor("_PaintColor");
                    }
                }
            }
            catch { }
        }

        public static void PreviewPaintColor(Dictionary<Material, Color> snapshot, Color32 color)
        {
            Color c = color;
            foreach (var kv in snapshot)
            {
                if (kv.Key != null)
                    kv.Key.SetColor("_PaintColor", c);
            }
        }

        public static void RestorePaintColors(Dictionary<Material, Color> snapshot)
        {
            foreach (var kv in snapshot)
            {
                if (kv.Key != null)
                    kv.Key.SetColor("_PaintColor", kv.Value);
            }
            snapshot.Clear();
        }

        public static bool TryParseHexColor(string hex, out Color32 color)
        {
            color = new Color32(255, 255, 255, 255);
            if (string.IsNullOrWhiteSpace(hex) || hex == "-") return false;
            string s = hex.Trim();
            if (s.StartsWith("#")) s = s.Substring(1);
            if (s.Length != 6) return false;

            if (byte.TryParse(s.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r) &&
                byte.TryParse(s.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g) &&
                byte.TryParse(s.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b))
            {
                color = new Color32(r, g, b, 255);
                return true;
            }
            return false;
        }

        public static Bounds GetVehicleBounds(InteractableVehicle veh)
        {
            if (veh == null) return new Bounds(Vector3.zero, Vector3.one * 3f);
            Bounds b = new Bounds(veh.transform.position + Vector3.up * 1.0f, Vector3.zero);
            bool hasAny = false;
            try
            {
                Renderer[] rends = veh.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rends.Length; i++)
                {
                    Renderer r = rends[i];
                    if (r == null || !r.enabled || r.GetType().Name == "ParticleSystemRenderer") continue;
                    if (r.GetComponentInParent<InteractableSign>() != null) continue;
                    if (!hasAny) { b = r.bounds; hasAny = true; }
                    else b.Encapsulate(r.bounds);
                }
            }
            catch { }
            if (!hasAny) b = new Bounds(veh.transform.position + Vector3.up * 1.0f, new Vector3(3f, 2f, 4.5f));
            return b;
        }

        public static void ConfigureOverlayCanvas(GameObject go, int sortingOrder)
        {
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

        public static void SetVanillaHudVisible(bool visible)
        {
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

        private static PropertyInfo _pIsNighttime;
        private static PropertyInfo _pIsDaytime;
        private static bool _lightingResolved;

        public static bool IsNighttime()
        {
            if (!_lightingResolved)
            {
                _lightingResolved = true;
                BindingFlags stat = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
                Type tLm = typeof(LightingManager);
                _pIsNighttime = tLm.GetProperty("isNighttime", stat);
                _pIsDaytime = tLm.GetProperty("isDaytime", stat);
            }
            try
            {
                if (_pIsNighttime != null) return (bool)_pIsNighttime.GetValue(null, null);
                if (_pIsDaytime != null) return !(bool)_pIsDaytime.GetValue(null, null);
            }
            catch { }
            return false;
        }

        public static void ApplyTextStyle(Text t, object fontObj, DealerFontStyle style, DealerTextAnchor align)
        {
            if (t == null) return;
            EnsureInitialized();
            try
            {
                if (fontObj != null && _pTextFont != null && _pTextFont.CanWrite) _pTextFont.SetValue(t, fontObj, null);
                if (_pTextFontStyle != null && _tFontStyle != null && _pTextFontStyle.CanWrite) _pTextFontStyle.SetValue(t, Enum.ToObject(_tFontStyle, (int)style), null);
                if (_pTextAlignment != null && _tTextAnchor != null && _pTextAlignment.CanWrite) _pTextAlignment.SetValue(t, Enum.ToObject(_tTextAnchor, (int)align), null);
                if (_pTextHorizOverflow != null && _tHorizWrap != null && _pTextHorizOverflow.CanWrite) _pTextHorizOverflow.SetValue(t, Enum.ToObject(_tHorizWrap, 0), null);
                if (_pTextVertOverflow != null && _tVertWrap != null && _pTextVertOverflow.CanWrite) _pTextVertOverflow.SetValue(t, Enum.ToObject(_tVertWrap, 1), null);
            }
            catch { }
        }
    }
}
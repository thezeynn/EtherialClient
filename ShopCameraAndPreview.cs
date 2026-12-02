using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SDG.Unturned;
using UnityEngine;

namespace AtelierClothingClient
{
    public partial class AtelierShopClientController
    {
        private readonly Dictionary<ClothingCategory, ushort> originalClothingIds = new Dictionary<ClothingCategory, ushort>();
        private readonly Dictionary<MemberInfo, object> thirdClothesSnapshot = new Dictionary<MemberInfo, object>();
        private bool hasModifiedVisualClothes = false;
        private bool boughtThisSession = false;

        // Kabindeyken gizlenen diğer oyuncuların bileşenleri
        private readonly List<Renderer> hiddenOtherRenderers = new List<Renderer>();
        private readonly List<object> hiddenOtherColliders = new List<object>();
        private float nextOtherPlayerSweepAt = 0f;

        private EPlayerPerspective savedPerspective = EPlayerPerspective.FIRST;
        private float savedYaw = 0f;
        private float savedPitch = 90f;
        private bool hasSavedCamTransform = false;
        private Transform savedCamTransform;
        private Vector3 savedCamLocalPos;
        private Quaternion savedCamLocalRot;
        private bool wasFirstActive = false;
        private bool wasThirdActive = false;

        private Vector3 baseForward = Vector3.forward;
        private float targetOrbitYaw = 0f;
        private float currentOrbitYaw = 0f;
        private float targetDistance = 2.35f;
        private float currentDistance = 2.35f;
        private bool isCloseZoom = false;
        private bool isOrbitDragging = false;
        private float lastDragMouseX = 0f;

        private readonly Vector3[] panelCorners = new Vector3[4];

        private static Type inputType;
        private static MethodInfo getMouseButtonMethod;
        private static MethodInfo getMouseButtonDownMethod;
        private static MethodInfo getKeyDownMethod;
        private static MethodInfo getAxisMethod;
        private static PropertyInfo mousePosProp;
        private static PropertyInfo mouseScrollDeltaProp;

        private static MethodInfo setPerspectiveMethod;
        private static MethodInfo setActivePerspectiveMethod;
        private static MethodInfo playerPerspectiveUpdatedMethod;
        private static FieldInfo perspectiveField;
        private static PropertyInfo pitchProp;
        private static FieldInfo pitchField;
        private static PropertyInfo yawProp;
        private static FieldInfo yawField;

        private static MemberInfo playerUIWindowMember;
        private static MemberInfo showCursorMember;
        private static MemberInfo lifeUIContainerMember;
        private static PropertyInfo containerVisibleProp;
        private static MemberInfo thirdClothesMember;

        private static Type colliderType;
        private static PropertyInfo colliderEnabledProp;

        private void InitReflectionCache()
        {
            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (inputType == null) inputType = asm.GetType("UnityEngine.Input");
                if (colliderType == null) colliderType = asm.GetType("UnityEngine.Collider");
            }

            if (inputType != null)
            {
                getMouseButtonMethod = inputType.GetMethod("GetMouseButton", new[] { typeof(int) });
                getMouseButtonDownMethod = inputType.GetMethod("GetMouseButtonDown", new[] { typeof(int) });
                getKeyDownMethod = inputType.GetMethod("GetKeyDown", new[] { typeof(KeyCode) });
                getAxisMethod = inputType.GetMethod("GetAxis", new[] { typeof(string) });
                mousePosProp = inputType.GetProperty("mousePosition", BindingFlags.Public | BindingFlags.Static);
                mouseScrollDeltaProp = inputType.GetProperty("mouseScrollDelta", BindingFlags.Public | BindingFlags.Static);
            }

            if (colliderType != null)
                colliderEnabledProp = colliderType.GetProperty("enabled", flags);

            setPerspectiveMethod = typeof(PlayerLook).GetMethod("setPerspective", flags, null, new[] { typeof(EPlayerPerspective) }, null);
            setActivePerspectiveMethod = typeof(PlayerLook).GetMethod("setActivePerspective", flags, null, new[] { typeof(EPlayerPerspective) }, null);
            perspectiveField = typeof(PlayerLook).GetField("_perspective", flags);
            playerPerspectiveUpdatedMethod = typeof(Player).GetMethod("onPerspectiveUpdated", flags, null, new[] { typeof(EPlayerPerspective) }, null);

            pitchProp = typeof(PlayerLook).GetProperty("pitch", flags);
            pitchField = typeof(PlayerLook).GetField("_pitch", flags);
            yawProp = typeof(PlayerLook).GetProperty("yaw", flags);
            yawField = typeof(PlayerLook).GetField("_yaw", flags);

            BindingFlags staticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            playerUIWindowMember = (MemberInfo)typeof(PlayerUI).GetProperty("window", staticFlags) ?? typeof(PlayerUI).GetField("window", staticFlags);
            lifeUIContainerMember = (MemberInfo)typeof(PlayerLifeUI).GetProperty("container", staticFlags) ?? typeof(PlayerLifeUI).GetField("container", staticFlags);
            thirdClothesMember = (MemberInfo)typeof(PlayerClothing).GetProperty("thirdClothes", flags) ?? typeof(PlayerClothing).GetField("thirdClothes", flags);

            InitPhysicsReflection();
        }

        private void UpdateCameraInput(Player localPlayer)
        {
            SetVanillaHudVisible(false);

            if (Time.unscaledTime >= nextOtherPlayerSweepAt)
            {
                nextOtherPlayerSweepAt = Time.unscaledTime + 0.35f;
                HideOtherPlayersLocally(localPlayer);
            }

            if (localPlayer.look.perspective != EPlayerPerspective.THIRD)
                SetPerspectiveRaw(localPlayer, EPlayerPerspective.THIRD);

            Vector3 mousePos = GetMousePosition();
            bool cursorOverPanel = IsCursorOverAnyPanel(mousePos);

            if (GetMouseButtonDown(1) && !cursorOverPanel)
            {
                isOrbitDragging = true;
                lastDragMouseX = mousePos.x;
            }
            if (!GetMouseButton(1)) isOrbitDragging = false;

            if (isOrbitDragging)
            {
                float dx = mousePos.x - lastDragMouseX;
                lastDragMouseX = mousePos.x;
                targetOrbitYaw += Mathf.Abs(dx) > 0.01f ? dx * 0.45f : GetAxis("Mouse X") * 4.5f;
            }

            if (!cursorOverPanel)
            {
                float scrollDelta = GetMouseScrollDeltaY();
                if (Mathf.Abs(scrollDelta) > 0.001f)
                {
                    targetDistance = Mathf.Clamp(targetDistance - scrollDelta * 0.22f, 1.10f, 3.50f);
                    isCloseZoom = targetDistance < 1.75f;
                }
                else
                {
                    float axisScroll = GetAxis("Mouse ScrollWheel");
                    if (Mathf.Abs(axisScroll) > 0.001f)
                    {
                        targetDistance = Mathf.Clamp(targetDistance - axisScroll * 1.5f, 1.10f, 3.50f);
                        isCloseZoom = targetDistance < 1.75f;
                    }
                }
            }

            currentOrbitYaw = Mathf.LerpAngle(currentOrbitYaw, targetOrbitYaw, Time.unscaledDeltaTime * 14f);
            currentDistance = Mathf.Lerp(currentDistance, targetDistance, Time.unscaledDeltaTime * 12f);
        }

        private void BeginSession(bool mannequinMode)
        {
            Player localPlayer = Player.LocalPlayer;
            if (localPlayer == null || localPlayer.look == null) return;

            if (!isSessionActive)
            {
                isSessionActive = true;
                hasModifiedVisualClothes = false;
                boughtThisSession = false;

                savedPerspective = localPlayer.look.perspective;
                savedYaw = localPlayer.look.yaw;
                savedPitch = localPlayer.look.pitch;
                wasFirstActive = localPlayer.first != null && localPlayer.first.gameObject.activeSelf;
                wasThirdActive = localPlayer.third != null && localPlayer.third.gameObject.activeSelf;

                Camera cam = GetTargetCamera();
                if (cam != null)
                {
                    savedCamTransform = cam.transform;
                    savedCamLocalPos = cam.transform.localPosition;
                    savedCamLocalRot = cam.transform.localRotation;
                    hasSavedCamTransform = true;
                }
                else hasSavedCamTransform = false;

                baseForward = Quaternion.Euler(0f, savedYaw, 0f) * Vector3.forward;
                baseForward.y = 0f;
                if (baseForward.sqrMagnitude < 0.01f) baseForward = Vector3.forward;
                baseForward.Normalize();

                targetOrbitYaw = 0f; currentOrbitYaw = 0f;
                targetDistance = 2.35f; currentDistance = 2.35f; isCloseZoom = false;

                previewOutfit.Clear();
                SnapshotOriginalVisualClothes(localPlayer);
                SetPlayerLookAngles(localPlayer.look, savedYaw, 90f);
                SetPerspectiveRaw(localPlayer, EPlayerPerspective.THIRD);
                SetVanillaHudVisible(false);
                SetGameCursorShown(true);
                HideOtherPlayersLocally(localPlayer);
                SetMarkersVisible(false);
            }

            if (fittingPanel != null) fittingPanel.SetActive(!mannequinMode);
            if (mannequinPanel != null) mannequinPanel.SetActive(mannequinMode);
            if (adminPanel != null) adminPanel.SetActive(false);

            ShowToast("Sağ tık sürükle ile döndür, scroll ile yakınlaştır.");
        }

        private void EndSession(bool restore)
        {
            if (!isSessionActive) return;
            isSessionActive = false;
            IsShopSessionActive = false;
            isOrbitDragging = false;
            previewOutfit.Clear();

            if (fittingPanel != null) fittingPanel.SetActive(false);
            if (mannequinPanel != null) mannequinPanel.SetActive(false);
            if (adminPanel != null) adminPanel.SetActive(false);
            if (toastBanner != null) toastBanner.SetActive(false);

            RestoreHiddenOtherPlayers();

            Player localPlayer = Player.LocalPlayer;
            if (restore && localPlayer != null)
            {
                if (hasModifiedVisualClothes) { RestoreLocalVisualClothes(localPlayer); hasModifiedVisualClothes = false; }

                if (localPlayer.look != null)
                {
                    SetPerspectiveRaw(localPlayer, savedPerspective);
                    SetPlayerLookAngles(localPlayer.look, savedYaw, savedPitch);
                }

                if (localPlayer.first != null) localPlayer.first.gameObject.SetActive(wasFirstActive);
                if (localPlayer.third != null) localPlayer.third.gameObject.SetActive(wasThirdActive);

                if (hasSavedCamTransform && savedCamTransform != null)
                {
                    savedCamTransform.localPosition = savedCamLocalPos;
                    savedCamTransform.localRotation = savedCamLocalRot;
                }
                SetVanillaHudVisible(true);
                SetGameCursorShown(false);
            }

            boughtThisSession = false;
            hasSavedCamTransform = false;
            savedCamTransform = null;
        }

        private void HideOtherPlayersLocally(Player localPlayer)
        {
            if (Provider.clients == null) return;
            foreach (SteamPlayer sp in Provider.clients)
            {
                if (sp == null || sp.player == null || sp.player == localPlayer) continue;

                Renderer[] rends = sp.player.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rends.Length; i++)
                {
                    Renderer r = rends[i];
                    if (r != null && r.enabled)
                    {
                        r.enabled = false;
                        hiddenOtherRenderers.Add(r);
                    }
                }

                if (colliderType != null && colliderEnabledProp != null)
                {
                    Component[] cols = sp.player.GetComponentsInChildren(colliderType, true);
                    for (int i = 0; i < cols.Length; i++)
                    {
                        Component c = cols[i];
                        if (c == null) continue;
                        try
                        {
                            if ((bool)colliderEnabledProp.GetValue(c, null))
                            {
                                colliderEnabledProp.SetValue(c, false, null);
                                hiddenOtherColliders.Add(c);
                            }
                        }
                        catch { }
                    }
                }
            }
        }

        private void RestoreHiddenOtherPlayers()
        {
            for (int i = 0; i < hiddenOtherRenderers.Count; i++)
            {
                Renderer r = hiddenOtherRenderers[i];
                if (r != null) r.enabled = true;
            }
            hiddenOtherRenderers.Clear();

            if (colliderEnabledProp != null)
            {
                for (int i = 0; i < hiddenOtherColliders.Count; i++)
                {
                    UnityEngine.Object c = hiddenOtherColliders[i] as UnityEngine.Object;
                    if (c != null)
                    {
                        try { colliderEnabledProp.SetValue(c, true, null); } catch { }
                    }
                }
            }
            hiddenOtherColliders.Clear();
        }

        private void SetVanillaHudVisible(bool visible)
        {
            try
            {
                if (lifeUIContainerMember == null) return;
                object container = lifeUIContainerMember is PropertyInfo pi
                    ? pi.GetValue(null, null)
                    : (lifeUIContainerMember is FieldInfo fi ? fi.GetValue(null) : null);
                if (container == null) return;

                if (containerVisibleProp == null)
                {
                    BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                    containerVisibleProp = container.GetType().GetProperty("IsVisible", f)
                                        ?? container.GetType().GetProperty("isVisible", f);
                }

                if (containerVisibleProp != null && containerVisibleProp.CanWrite)
                {
                    bool cur = containerVisibleProp.CanRead ? (bool)containerVisibleProp.GetValue(container, null) : !visible;
                    if (cur != visible) containerVisibleProp.SetValue(container, visible, null);
                }
            }
            catch { }
        }

        private void SnapshotOriginalVisualClothes(Player localPlayer)
        {
            originalClothingIds.Clear(); thirdClothesSnapshot.Clear();
            PlayerClothing c = localPlayer.clothing;
            if (c == null) return;

            originalClothingIds[ClothingCategory.Hat] = c.hat;
            originalClothingIds[ClothingCategory.Glasses] = c.glasses;
            originalClothingIds[ClothingCategory.Mask] = c.mask;
            originalClothingIds[ClothingCategory.Shirt] = c.shirt;
            originalClothingIds[ClothingCategory.Pants] = c.pants;
            originalClothingIds[ClothingCategory.Vest] = c.vest;
            originalClothingIds[ClothingCategory.Backpack] = c.backpack;

            object thirdClothes = GetThirdClothes(c);
            if (thirdClothes == null) return;

            Type t = thirdClothes.GetType();
            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            ClothingCategory[] cats = { ClothingCategory.Hat, ClothingCategory.Glasses, ClothingCategory.Mask, ClothingCategory.Shirt, ClothingCategory.Pants, ClothingCategory.Vest, ClothingCategory.Backpack };
            foreach (ClothingCategory cat in cats)
            {
                string lower = cat.ToString().ToLowerInvariant(), cap = cat.ToString();
                string[] names = { lower + "Asset", "_" + lower + "Asset", lower, "_" + lower, "visual" + cap, "_visual" + cap };
                foreach (string n in names)
                {
                    PropertyInfo pi = t.GetProperty(n, flags);
                    if (pi != null && pi.CanRead && pi.CanWrite && !thirdClothesSnapshot.ContainsKey(pi))
                        try { thirdClothesSnapshot[pi] = pi.GetValue(thirdClothes, null); } catch { }
                    FieldInfo fi = t.GetField(n, flags);
                    if (fi != null && !thirdClothesSnapshot.ContainsKey(fi))
                        try { thirdClothesSnapshot[fi] = fi.GetValue(thirdClothes); } catch { }
                }
            }
        }

        private void ApplyLocalVisualPreview()
        {
            Player localPlayer = Player.LocalPlayer;
            if (localPlayer == null || localPlayer.clothing == null) return;
            object thirdClothes = GetThirdClothes(localPlayer.clothing);
            if (thirdClothes == null) return;
            hasModifiedVisualClothes = true;

            try
            {
                RestoreSnapshotToHumanClothes(thirdClothes);
                foreach (var kvp in previewOutfit) SetHumanClothesSlot(thirdClothes, kvp.Key, kvp.Value.ItemId, true);
                InvokeHumanClothesApply(thirdClothes);
            }
            catch (Exception ex) { ModuleEntry.LogDebug("ApplyLocalVisualPreview hata: " + ex.Message); }
        }

        private void RestoreLocalVisualClothes(Player localPlayer)
        {
            if (localPlayer == null || localPlayer.clothing == null) return;
            object thirdClothes = GetThirdClothes(localPlayer.clothing);
            if (thirdClothes == null) return;

            try
            {
                PlayerClothing c = localPlayer.clothing;
                RestoreSnapshotToHumanClothes(thirdClothes);
                if (boughtThisSession)
                {
                    ApplySlotIfChanged(thirdClothes, ClothingCategory.Hat, c.hat);
                    ApplySlotIfChanged(thirdClothes, ClothingCategory.Glasses, c.glasses);
                    ApplySlotIfChanged(thirdClothes, ClothingCategory.Mask, c.mask);
                    ApplySlotIfChanged(thirdClothes, ClothingCategory.Shirt, c.shirt);
                    ApplySlotIfChanged(thirdClothes, ClothingCategory.Pants, c.pants);
                    ApplySlotIfChanged(thirdClothes, ClothingCategory.Vest, c.vest);
                    ApplySlotIfChanged(thirdClothes, ClothingCategory.Backpack, c.backpack);
                }
                InvokeHumanClothesApply(thirdClothes);
            }
            catch { }
        }

        private void ApplySlotIfChanged(object tc, ClothingCategory cat, ushort cur)
        {
            ushort orig = originalClothingIds.ContainsKey(cat) ? originalClothingIds[cat] : (ushort)0;
            if (cur != orig) SetHumanClothesSlot(tc, cat, cur, false);
        }

        private void RestoreSnapshotToHumanClothes(object tc)
        {
            foreach (var kvp in thirdClothesSnapshot)
            {
                try
                {
                    if (kvp.Key is PropertyInfo pi) pi.SetValue(tc, kvp.Value, null);
                    else if (kvp.Key is FieldInfo fi) fi.SetValue(tc, kvp.Value);
                }
                catch { }
            }
        }

        private void InvokeHumanClothesApply(object tc)
        {
            MethodInfo m = tc.GetType().GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .FirstOrDefault(x => x.Name == "apply" && x.GetParameters().Length == 0);
            if (m != null) m.Invoke(tc, null);
        }

        private object GetThirdClothes(PlayerClothing c) =>
            thirdClothesMember is PropertyInfo pi ? pi.GetValue(c, null) : (thirdClothesMember is FieldInfo fi ? fi.GetValue(c) : null);

        private void SetHumanClothesSlot(object hc, ClothingCategory cat, ushort itemId, bool clearVis)
        {
            Type t = hc.GetType();
            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            string lower = cat.ToString().ToLowerInvariant(), cap = cat.ToString();
            ItemAsset asset = itemId != 0 ? Assets.find(EAssetType.ITEM, itemId) as ItemAsset : null;

            foreach (string a in new[] { lower + "Asset", "_" + lower + "Asset" })
            {
                PropertyInfo ap = t.GetProperty(a, flags);
                if (ap != null && ap.CanWrite) ap.SetValue(hc, asset != null && ap.PropertyType.IsInstanceOfType(asset) ? asset : null, null);
                FieldInfo af = t.GetField(a, flags);
                if (af != null) af.SetValue(hc, asset != null && af.FieldType.IsInstanceOfType(asset) ? asset : null);
            }

            foreach (string i in new[] { lower, "_" + lower })
            {
                PropertyInfo ip = t.GetProperty(i, flags);
                if (ip != null && ip.CanWrite && ip.PropertyType == typeof(ushort)) ip.SetValue(hc, itemId, null);
                FieldInfo idf = t.GetField(i, flags);
                if (idf != null && idf.FieldType == typeof(ushort)) idf.SetValue(hc, itemId);
            }

            if (clearVis)
            {
                foreach (string v in new[] { "visual" + cap, "_visual" + cap })
                {
                    PropertyInfo vp = t.GetProperty(v, flags);
                    if (vp != null && vp.CanWrite && vp.PropertyType == typeof(int)) vp.SetValue(hc, 0, null);
                    FieldInfo vf = t.GetField(v, flags);
                    if (vf != null && vf.FieldType == typeof(int)) vf.SetValue(hc, 0);
                }
            }
        }

        private bool IsGameCursorShown()
        {
            try
            {
                object win = playerUIWindowMember is PropertyInfo wpi ? wpi.GetValue(null, null) : (playerUIWindowMember is FieldInfo wfi ? wfi.GetValue(null) : null);
                if (win == null) return false;
                if (showCursorMember == null)
                {
                    BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                    showCursorMember = (MemberInfo)win.GetType().GetProperty("showCursor", f) ?? win.GetType().GetField("showCursor", f);
                }
                if (showCursorMember is PropertyInfo spi && spi.CanRead) return (bool)spi.GetValue(win, null);
                if (showCursorMember is FieldInfo sfi) return (bool)sfi.GetValue(win);
            }
            catch { }
            return false;
        }

        private void SetGameCursorShown(bool shown)
        {
            try
            {
                object win = playerUIWindowMember is PropertyInfo wpi ? wpi.GetValue(null, null) : (playerUIWindowMember is FieldInfo wfi ? wfi.GetValue(null) : null);
                if (win != null)
                {
                    if (showCursorMember == null)
                    {
                        BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                        showCursorMember = (MemberInfo)win.GetType().GetProperty("showCursor", f) ?? win.GetType().GetField("showCursor", f);
                    }
                    bool cur = IsGameCursorShown();
                    if (cur != shown)
                    {
                        if (showCursorMember is PropertyInfo spi && spi.CanWrite) spi.SetValue(win, shown, null);
                        else if (showCursorMember is FieldInfo sfi) sfi.SetValue(win, shown);
                    }
                }
            }
            catch { }
            if (shown && Cursor.lockState == CursorLockMode.Locked) Cursor.lockState = CursorLockMode.None;
        }

        private void SetPlayerLookAngles(PlayerLook look, float yawVal, float pitchVal)
        {
            if (look == null) return;
            try
            {
                if (yawProp != null && yawProp.CanWrite) yawProp.SetValue(look, yawVal, null);
                if (yawField != null) yawField.SetValue(look, yawVal);
                if (pitchProp != null && pitchProp.CanWrite) pitchProp.SetValue(look, pitchVal, null);
                if (pitchField != null) pitchField.SetValue(look, pitchVal);
                look.transform.rotation = Quaternion.Euler(0f, yawVal, 0f);
                if (look.aim != null) look.aim.localRotation = Quaternion.Euler(pitchVal - 90f, 0f, 0f);
            }
            catch { }
        }

        private Camera GetTargetCamera()
        {
            if (MainCamera.instance != null) return MainCamera.instance;
            if (Player.LocalPlayer != null && Player.LocalPlayer.look != null && Player.LocalPlayer.look.characterCamera != null)
                return Player.LocalPlayer.look.characterCamera;
            return Camera.main;
        }

        private void ApplyCameraTransform(Camera cam)
        {
            Player localPlayer = Player.LocalPlayer;
            if (localPlayer == null || cam == null) return;

            Vector3 pPos = localPlayer.transform.position;
            float zoomT = Mathf.InverseLerp(2.35f, 1.35f, currentDistance);
            Vector3 focusPoint = pPos + Vector3.up * Mathf.Lerp(1.02f, 1.46f, zoomT);
            Vector3 camDir = Quaternion.Euler(7f, currentOrbitYaw, 0f) * baseForward;
            cam.transform.position = focusPoint + camDir.normalized * currentDistance;
            cam.transform.LookAt(focusPoint);
        }

        private void SetPerspectiveRaw(Player localPlayer, EPlayerPerspective p)
        {
            if (localPlayer == null || localPlayer.look == null) return;
            try { if (setActivePerspectiveMethod != null && localPlayer.look.perspective != p) setActivePerspectiveMethod.Invoke(localPlayer.look, new object[] { p }); } catch { }
            try { if (setPerspectiveMethod != null && localPlayer.look.perspective != p) setPerspectiveMethod.Invoke(localPlayer.look, new object[] { p }); } catch { }
            try
            {
                if (localPlayer.look.perspective != p)
                {
                    if (perspectiveField != null) perspectiveField.SetValue(localPlayer.look, p);
                    if (playerPerspectiveUpdatedMethod != null) playerPerspectiveUpdatedMethod.Invoke(localPlayer, new object[] { p });
                }
                if (localPlayer.first != null) localPlayer.first.gameObject.SetActive(p == EPlayerPerspective.FIRST);
                if (localPlayer.third != null) localPlayer.third.gameObject.SetActive(p == EPlayerPerspective.THIRD);
            }
            catch { }
        }

        private bool IsMouseInsideRect(RectTransform rt, Vector3 mousePos)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) return false;
            rt.GetWorldCorners(panelCorners);
            return mousePos.x >= panelCorners[0].x && mousePos.x <= panelCorners[2].x &&
                   mousePos.y >= panelCorners[0].y && mousePos.y <= panelCorners[2].y;
        }

        private bool IsCursorOverAnyPanel(Vector3 mousePos)
        {
            if (fittingPanel != null && fittingPanel.activeInHierarchy)
            {
                if (IsMouseInsideRect(catalogPanelRt, mousePos) || IsMouseInsideRect(cartPanelRt, mousePos)) return true;
            }
            if (adminPanel != null && adminPanel.activeInHierarchy && IsMouseInsideRect(adminPanelRt, mousePos)) return true;
            if (mannequinPanel != null && mannequinPanel.activeInHierarchy && IsMouseInsideRect(mannequinPanelRt, mousePos)) return true;
            return false;
        }

        private bool GetMouseButton(int btn) => getMouseButtonMethod != null && (bool)getMouseButtonMethod.Invoke(null, new object[] { btn });
        private bool GetMouseButtonDown(int btn) => getMouseButtonDownMethod != null && (bool)getMouseButtonDownMethod.Invoke(null, new object[] { btn });
        private bool GetKeyDown(KeyCode key) => getKeyDownMethod != null && (bool)getKeyDownMethod.Invoke(null, new object[] { key });
        private float GetAxis(string axis) => getAxisMethod != null ? (float)getAxisMethod.Invoke(null, new object[] { axis }) : 0f;
        private Vector3 GetMousePosition() => mousePosProp != null ? (Vector3)mousePosProp.GetValue(null, null) : Vector3.zero;
        private float GetMouseScrollDeltaY() => mouseScrollDeltaProp != null ? ((Vector2)mouseScrollDeltaProp.GetValue(null, null)).y : 0f;
    }
}
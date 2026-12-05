using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using SDG.Unturned;
using UnityEngine;

namespace AtelierClothingClient.RPSystem.Character
{
    public class CharCreatorClothesBridge
    {
        private static readonly string[] StaleChildNames =
        {
            "Hat", "Glasses", "Mask", "Hair", "Beard", "Vest", "Backpack"
        };

        private readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();
        private readonly List<Renderer> _rendererCache = new List<Renderer>();
        private readonly List<Renderer> _attachRendererCache = new List<Renderer>();
        private readonly List<Transform> _transformCache = new List<Transform>();
        private MethodInfo _applyMethod;
        private int _lastHairId = -1;
        private int _lastBeardId = -1;
        private bool _loggedLayout;
        private bool _loggedMissingHair;
        private bool _loggedMissingBeard;
        private bool _loggedHairDiag;
        private bool _loggedBeardDiag;

        public GameObject CreateStudioCharacter(Player sourcePlayer, Transform studioParent, Quaternion baseLocalRot)
        {
            if (sourcePlayer == null || sourcePlayer.third == null) return null;

            GameObject clone = UnityEngine.Object.Instantiate(sourcePlayer.third.gameObject, studioParent, false);
            clone.name = "_StudioCharacterPreview";
            clone.transform.localPosition = Vector3.zero;
            clone.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * baseLocalRot;
            clone.transform.localScale = Vector3.one;

            if (!clone.activeSelf)
                clone.SetActive(true);

            ActivateHierarchy(clone.transform);

            object cloneClothes = GetClothesComponent(clone);
            if (cloneClothes == null)
            {
                ModuleEntry.LogDebug("CharCreator HATA: Studio klonunda HumanClothes bileseni bulunamadi!");
                UnityEngine.Object.Destroy(clone);
                return null;
            }

            Type t = cloneClothes.GetType();
            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

            if (!_loggedLayout)
            {
                _loggedLayout = true;
                LogHumanClothesLayout(t, cloneClothes, flags);
            }

            CleanStaleAttachments(clone.transform, t, cloneClothes, flags);
            SetLayerAndRenderersRecursive(clone.transform);
            _lastHairId = -1;
            _lastBeardId = -1;
            _loggedHairDiag = false;
            _loggedBeardDiag = false;
            return clone;
        }

        public void DestroyStudioCharacter(GameObject studioChar)
        {
            _lastHairId = -1;
            _lastBeardId = -1;
            if (studioChar != null)
                UnityEngine.Object.Destroy(studioChar);
        }

        public void ApplyPreview(
            GameObject studioChar,
            byte faceId,
            byte hairId,
            byte beardId,
            Color skinColor,
            Color hairColor,
            bool showStarterClothes,
            ushort starterShirtId,
            ushort starterPantsId)
        {
            if (studioChar == null) return;
            object tc = GetClothesComponent(studioChar);
            if (tc == null) return;

            ActivateHierarchy(studioChar.transform);

            Type t = tc.GetType();
            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

            SetBoolMember(t, tc, flags, "isMine", false);
            SetBoolMember(t, tc, flags, "isView", false);
            SetBoolMember(t, tc, flags, "isVisual", false);
            SetBoolMember(t, tc, flags, "isMythic", false);
            SetBoolMember(t, tc, flags, "hand", false);
            SetBoolMember(t, tc, flags, "hasHair", true);
            SetBoolMember(t, tc, flags, "hasBeard", true);
            SetBoolMember(t, tc, flags, "canWearPro", true);
            SetBoolMember(t, tc, flags, "ShouldHairOverridesUseFallbackColor", true);

            SetClothingSlot(t, tc, flags, "hat", 0);
            SetClothingSlot(t, tc, flags, "glasses", 0);
            SetClothingSlot(t, tc, flags, "mask", 0);
            SetClothingSlot(t, tc, flags, "vest", 0);
            SetClothingSlot(t, tc, flags, "backpack", 0);

            ushort shirtToWear = 0;
            ushort pantsToWear = 0;
            if (showStarterClothes)
            {
                if (starterShirtId != 0 && Assets.find(EAssetType.ITEM, starterShirtId) is ItemShirtAsset)
                    shirtToWear = starterShirtId;
                if (starterPantsId != 0 && Assets.find(EAssetType.ITEM, starterPantsId) is ItemPantsAsset)
                    pantsToWear = starterPantsId;
            }

            SetClothingSlot(t, tc, flags, "shirt", shirtToWear);
            SetClothingSlot(t, tc, flags, "pants", pantsToWear);

            bool needHairRebuild = _lastHairId != hairId ||
                (hairId > 0 && ExtractTransform(ReadMemberAny(t, tc, flags, "hairModel")) == null);
            bool needBeardRebuild = _lastBeardId != beardId ||
                (beardId > 0 && ExtractTransform(ReadMemberAny(t, tc, flags, "beardModel")) == null);

            SetByteMember(t, tc, flags, "face", faceId);
            SetByteMember(t, tc, flags, "hair", hairId);
            SetByteMember(t, tc, flags, "beard", beardId);

            SetColorMember(t, tc, flags, "skin", skinColor);
            SetColorMember(t, tc, flags, "skinColor", skinColor);
            SetColorMember(t, tc, flags, "color", hairColor);
            SetColorMember(t, tc, flags, "hairColor", hairColor);
            SetColorMember(t, tc, flags, "BeardColor", hairColor);
            SetColorMember(t, tc, flags, "beardColor", hairColor);

            SetBoolMember(t, tc, flags, "faceDirty", true);
            SetBoolMember(t, tc, flags, "skinColorDirty", true);
            SetBoolMember(t, tc, flags, "shirtDirty", true);
            SetBoolMember(t, tc, flags, "pantsDirty", true);
            SetBoolMember(t, tc, flags, "hatDirty", true);
            SetBoolMember(t, tc, flags, "glassesDirty", true);
            SetBoolMember(t, tc, flags, "maskDirty", true);
            SetBoolMember(t, tc, flags, "vestDirty", true);
            SetBoolMember(t, tc, flags, "backpackDirty", true);

            if (needHairRebuild)
                SetBoolMember(t, tc, flags, "hairDirty", true);
            if (needBeardRebuild)
                SetBoolMember(t, tc, flags, "beardDirty", true);

            InvokeApply(t, tc);

            _lastHairId = hairId;
            _lastBeardId = beardId;

            HideDuplicateSkullAttachments(t, tc, flags, studioChar.transform, "hairModel", "Hair", hairId > 0);
            HideDuplicateSkullAttachments(t, tc, flags, studioChar.transform, "beardModel", "Beard", beardId > 0);

            ApplyModelPresentation(t, tc, flags, studioChar.transform, "hairModel", "Hair", hairId > 0, hairColor, ref _loggedMissingHair, ref _loggedHairDiag);
            ApplyModelPresentation(t, tc, flags, studioChar.transform, "beardModel", "Beard", beardId > 0, hairColor, ref _loggedMissingBeard, ref _loggedBeardDiag);

            SetLayerAndRenderersRecursive(studioChar.transform);
        }

        public void ApplyLivePlayerAppearance(
            SteamPlayer sp,
            byte faceId,
            byte hairId,
            byte beardId,
            Color skinColor,
            Color hairColor,
            string fullName)
        {
            if (ReferenceEquals(sp, null)) return;

            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            int step = 0;

            try
            {
                step = 1;
                if (!string.IsNullOrEmpty(fullName))
                {
                    object pid = ReadMemberAny(sp.GetType(), sp, flags, "playerID");
                    if (pid != null)
                    {
                        step = 2;
                        Type pidType = pid.GetType();
                        PropertyInfo pName = pidType.GetProperty("characterName", flags);
                        if (pName != null && pName.CanWrite)
                            pName.SetValue(pid, fullName, null);
                        else
                        {
                            FieldInfo fName = pidType.GetField("characterName", flags) ?? pidType.GetField("_characterName", flags);
                            if (fName != null) fName.SetValue(pid, fullName);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ModuleEntry.LogDebug($"ApplyLivePlayerAppearance[step={step}] isim uyarisi: {ex.Message}");
            }

            try
            {
                step = 3;
                Type spType = sp.GetType();
                SetByteMember(spType, sp, flags, "face", faceId);
                SetByteMember(spType, sp, flags, "hair", hairId);
                SetByteMember(spType, sp, flags, "beard", beardId);
                SetColorMember(spType, sp, flags, "skin", skinColor);
                SetColorMember(spType, sp, flags, "color", hairColor);
                SetColorMember(spType, sp, flags, "beardColor", hairColor);
            }
            catch (Exception ex)
            {
                ModuleEntry.LogDebug($"ApplyLivePlayerAppearance[step={step}] SteamPlayer uyarisi: {ex.Message}");
            }

            try
            {
                step = 4;
                Player targetPlayer = ReadMemberAny(sp.GetType(), sp, flags, "player") as Player;
                if (targetPlayer == null && Player.LocalPlayer != null && Player.LocalPlayer.channel != null && ReferenceEquals(Player.LocalPlayer.channel.owner, sp))
                    targetPlayer = Player.LocalPlayer;

                if (targetPlayer == null || targetPlayer.clothing == null)
                {
                    ModuleEntry.LogDebug($"ApplyLivePlayerAppearance uyari: targetPlayer={(targetPlayer != null)}, clothing={(targetPlayer != null && targetPlayer.clothing != null)}");
                    return;
                }

                step = 5;
                object thirdClothes = GetClothesObject(targetPlayer.clothing, "thirdClothes", flags);
                object charClothes = GetClothesObject(targetPlayer.clothing, "characterClothes", flags);
                object firstClothes = GetClothesObject(targetPlayer.clothing, "firstClothes", flags);

                step = 6;
                ApplyLiveHumanClothes(thirdClothes, faceId, hairId, beardId, skinColor, hairColor, includeHead: true, flags);
                step = 7;
                ApplyLiveHumanClothes(charClothes, faceId, hairId, beardId, skinColor, hairColor, includeHead: true, flags);
                step = 8;
                ApplyLiveHumanClothes(firstClothes, faceId, hairId, beardId, skinColor, hairColor, includeHead: false, flags);

                ModuleEntry.LogDebug($"Canli gorunum uygulandi: third={(thirdClothes != null)}, char={(charClothes != null)}, first={(firstClothes != null)}, face={faceId}, hair={hairId}, beard={beardId}");
            }
            catch (Exception ex)
            {
                ModuleEntry.LogDebug($"ApplyLivePlayerAppearance[step={step}] HATA: {ex}");
            }
        }

        private void ApplyLiveHumanClothes(
            object hc,
            byte faceId,
            byte hairId,
            byte beardId,
            Color skinColor,
            Color hairColor,
            bool includeHead,
            BindingFlags flags)
        {
            if (hc == null) return;
            Type t = hc.GetType();

            SetColorMember(t, hc, flags, "skin", skinColor);
            SetColorMember(t, hc, flags, "skinColor", skinColor);
            SetBoolMember(t, hc, flags, "skinColorDirty", true);

            if (includeHead)
            {
                bool allowHair = AllowsHairOrBeard(t, hc, flags, "hairVisible");
                bool allowBeard = AllowsHairOrBeard(t, hc, flags, "beardVisible");

                SetBoolMember(t, hc, flags, "hasHair", allowHair);
                SetBoolMember(t, hc, flags, "hasBeard", allowBeard);

                SetByteMember(t, hc, flags, "face", faceId);
                SetByteMember(t, hc, flags, "hair", hairId);
                SetByteMember(t, hc, flags, "beard", beardId);

                SetColorMember(t, hc, flags, "color", hairColor);
                SetColorMember(t, hc, flags, "hairColor", hairColor);
                SetColorMember(t, hc, flags, "BeardColor", hairColor);
                SetColorMember(t, hc, flags, "beardColor", hairColor);

                SetBoolMember(t, hc, flags, "faceDirty", true);
                SetBoolMember(t, hc, flags, "hairDirty", true);
                SetBoolMember(t, hc, flags, "beardDirty", true);
            }

            InvokeApply(t, hc);
        }

        private static bool AllowsHairOrBeard(Type clothesType, object hc, BindingFlags flags, string flagProp)
        {
            try
            {
                string[] slots = { "hatAsset", "glassesAsset", "maskAsset" };
                for (int i = 0; i < slots.Length; i++)
                {
                    object asset = ReadMemberAny(clothesType, hc, flags, slots[i]);
                    if (asset == null) continue;
                    PropertyInfo p = asset.GetType().GetProperty(flagProp, flags | BindingFlags.IgnoreCase);
                    if (p != null && p.PropertyType == typeof(bool) && !(bool)p.GetValue(asset, null))
                        return false;
                }
            }
            catch { }
            return true;
        }

        public bool VerifyStudioIntegrity(GameObject studioChar, byte hairId, byte beardId)
        {
            if (studioChar == null) return false;
            object tc = GetClothesComponent(studioChar);
            if (tc == null) return false;

            _rendererCache.Clear();
            studioChar.GetComponentsInChildren(true, _rendererCache);
            for (int i = 0; i < _rendererCache.Count; i++)
            {
                Renderer r = _rendererCache[i];
                if (r == null) continue;
                if (r.gameObject.layer != CharStudioRenderer.StudioLayer || !r.enabled)
                    return false;
                if (r is SkinnedMeshRenderer smr && !smr.updateWhenOffscreen)
                    return false;
            }

            Type t = tc.GetType();
            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

            if (hairId > 0)
            {
                Transform hairTr = ResolveAttachmentTransform(t, tc, flags, studioChar.transform, "hairModel", "Hair");
                if (!HasVisibleRenderer(hairTr)) return false;
            }

            if (beardId > 0)
            {
                Transform beardTr = ResolveAttachmentTransform(t, tc, flags, studioChar.transform, "beardModel", "Beard");
                if (!HasVisibleRenderer(beardTr)) return false;
            }

            return true;
        }

        private bool HasVisibleRenderer(Transform model)
        {
            if (model == null || !model.gameObject.activeInHierarchy) return false;
            _attachRendererCache.Clear();
            model.GetComponentsInChildren(true, _attachRendererCache);
            for (int i = 0; i < _attachRendererCache.Count; i++)
            {
                Renderer r = _attachRendererCache[i];
                if (r != null && r.enabled && r.gameObject.activeInHierarchy && r.gameObject.layer == CharStudioRenderer.StudioLayer)
                    return true;
            }
            return false;
        }

        private static void HideDuplicateSkullAttachments(
            Type t,
            object tc,
            BindingFlags flags,
            Transform studioRoot,
            string memberName,
            string childName,
            bool shouldHaveActive)
        {
            Transform activeModel = shouldHaveActive
                ? ExtractTransform(ReadMemberAny(t, tc, flags, memberName))
                : null;

            Transform skull = studioRoot.Find("Skeleton/Spine/Skull") ?? FindChildRecursive(studioRoot, "Skull");
            if (skull == null) return;

            for (int i = 0; i < skull.childCount; i++)
            {
                Transform c = skull.GetChild(i);
                if (c == null) continue;
                if (!string.Equals(c.name, childName, StringComparison.OrdinalIgnoreCase)) continue;
                if (c != activeModel && c.gameObject.activeSelf)
                    c.gameObject.SetActive(false);
            }
        }

        private void ApplyModelPresentation(
            Type t,
            object tc,
            BindingFlags flags,
            Transform studioRoot,
            string propName,
            string fallbackChildName,
            bool expectedVisible,
            Color col,
            ref bool loggedMissing,
            ref bool loggedDiag)
        {
            try
            {
                Transform model = ResolveAttachmentTransform(t, tc, flags, studioRoot, propName, fallbackChildName);

                if (model == null)
                {
                    if (expectedVisible && !loggedMissing)
                    {
                        loggedMissing = true;
                        ModuleEntry.LogDebug($"CharCreator uyari: {propName} ({fallbackChildName}) bulunamadi!");
                        LogPostApplyDiagnostics(t, tc, flags, studioRoot);
                    }
                    return;
                }

                loggedMissing = false;

                if (expectedVisible)
                {
                    Transform cur = model;
                    while (cur != null)
                    {
                        if (!cur.gameObject.activeSelf) cur.gameObject.SetActive(true);
                        if (cur == studioRoot) break;
                        cur = cur.parent;
                    }
                }
                else
                {
                    if (model.gameObject.activeSelf) model.gameObject.SetActive(false);
                    return;
                }

                _transformCache.Clear();
                model.GetComponentsInChildren(true, _transformCache);
                for (int i = 0; i < _transformCache.Count; i++)
                {
                    _transformCache[i].gameObject.layer = CharStudioRenderer.StudioLayer;
                    if (!_transformCache[i].gameObject.activeSelf)
                        _transformCache[i].gameObject.SetActive(true);
                }

                _attachRendererCache.Clear();
                model.GetComponentsInChildren(true, _attachRendererCache);
                for (int i = 0; i < _attachRendererCache.Count; i++)
                {
                    Renderer r = _attachRendererCache[i];
                    if (r == null) continue;
                    r.gameObject.layer = CharStudioRenderer.StudioLayer;
                    if (!r.enabled) r.enabled = true;
                    if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;

                    _mpb.Clear();
                    _mpb.SetColor("_Color", col);
                    r.SetPropertyBlock(_mpb);

                    if (r.sharedMaterial != null)
                    {
                        r.sharedMaterial.color = col;
                        if (r.sharedMaterial.HasProperty("_Color"))
                            r.sharedMaterial.SetColor("_Color", col);
                    }
                }

                if (!loggedDiag)
                {
                    loggedDiag = true;
                    LogModelDiagnostics(propName, model, _attachRendererCache);
                }
            }
            catch (Exception ex)
            {
                ModuleEntry.LogDebug($"ApplyModelPresentation({propName}) hata: {ex.Message}");
            }
        }

        private static void LogModelDiagnostics(string label, Transform model, List<Renderer> rends)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append($"CharCreator ModelDiag[{label}]: activeSelf={model.gameObject.activeSelf}, activeHier={model.gameObject.activeInHierarchy}, ");
                sb.Append($"parent={(model.parent != null ? model.parent.name : "null")}, pos={model.position}, localPos={model.localPosition}, lossyScale={model.lossyScale}, layer={model.gameObject.layer}, rendCount={rends.Count}");
                for (int i = 0; i < rends.Count; i++)
                {
                    Renderer r = rends[i];
                    if (r == null) continue;
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    int verts = mf != null && mf.sharedMesh != null ? mf.sharedMesh.vertexCount : -1;
                    string matName = r.sharedMaterial != null ? r.sharedMaterial.name : "null";
                    string shaderName = r.sharedMaterial != null && r.sharedMaterial.shader != null ? r.sharedMaterial.shader.name : "null";
                    sb.Append($" | R[{i}]: {r.GetType().Name} en={r.enabled} act={r.gameObject.activeInHierarchy} lyr={r.gameObject.layer} mat={matName} sh={shaderName} verts={verts} bounds={r.bounds}");
                }
                ModuleEntry.LogDebug(sb.ToString());
            }
            catch { }
        }

        private static void LogPostApplyDiagnostics(Type t, object tc, BindingFlags flags, Transform studioRoot)
        {
            try
            {
                object skullVal = ReadMemberAny(t, tc, flags, "skull");
                object hasHairVal = ReadMemberAny(t, tc, flags, "hasHair");
                object hasBeardVal = ReadMemberAny(t, tc, flags, "hasBeard");
                object hairVal = ReadMemberAny(t, tc, flags, "hair");
                object beardVal = ReadMemberAny(t, tc, flags, "beard");
                object isMineVal = ReadMemberAny(t, tc, flags, "isMine");
                object canProVal = ReadMemberAny(t, tc, flags, "canWearPro");
                object hairModelVal = ReadMemberAny(t, tc, flags, "hairModel");
                object beardModelVal = ReadMemberAny(t, tc, flags, "beardModel");

                Transform skull = studioRoot.Find("Skeleton/Spine/Skull") ?? FindChildRecursive(studioRoot, "Skull");
                int skullChildren = skull != null ? skull.childCount : -1;

                ModuleEntry.LogDebug(
                    $"CharCreator Diag -> hair={hairVal}, beard={beardVal}, hasHair={hasHairVal}, hasBeard={hasBeardVal}, " +
                    $"isMine={isMineVal}, canWearPro={canProVal}, skull={skullVal}, skullChildren={skullChildren}, " +
                    $"hairModel={hairModelVal}, beardModel={beardModelVal}");
            }
            catch { }
        }

        private static object ReadMemberAny(Type t, object obj, BindingFlags flags, string name)
        {
            BindingFlags ci = flags | BindingFlags.IgnoreCase;
            foreach (string cand in new[] { name, "_" + name })
            {
                PropertyInfo p = t.GetProperty(cand, ci);
                if (p != null && p.CanRead) return p.GetValue(obj, null);
                FieldInfo f = t.GetField(cand, ci);
                if (f != null) return f.GetValue(obj);
            }
            return null;
        }

        private static object GetClothesObject(PlayerClothing clothing, string name, BindingFlags flags)
        {
            if (clothing == null) return null;
            Type t = typeof(PlayerClothing);
            PropertyInfo pi = t.GetProperty(name, flags);
            if (pi != null) return pi.GetValue(clothing, null);
            FieldInfo fi = t.GetField(name, flags);
            return fi != null ? fi.GetValue(clothing) : null;
        }

        private static Transform ResolveAttachmentTransform(Type t, object tc, BindingFlags flags, Transform studioRoot, string memberName, string fallbackChildName)
        {
            Transform direct = ExtractTransform(ReadMemberAny(t, tc, flags, memberName));
            if (direct != null) return direct;
            return FindSkullAttachmentByName(studioRoot, fallbackChildName);
        }

        private static Transform ExtractTransform(object obj)
        {
            if (obj == null) return null;
            if (obj is Transform tr) return tr;
            if (obj is GameObject go) return go.transform;
            if (obj is Component comp) return comp.transform;
            return null;
        }

        private static Transform FindSkullAttachmentByName(Transform root, string name)
        {
            if (root == null) return null;
            Transform skull = root.Find("Skeleton/Spine/Skull") ?? FindChildRecursive(root, "Skull");
            if (skull != null)
            {
                for (int i = skull.childCount - 1; i >= 0; i--)
                {
                    Transform c = skull.GetChild(i);
                    if (c != null && c.gameObject.activeSelf && string.Equals(c.name, name, StringComparison.OrdinalIgnoreCase))
                        return c;
                }
            }
            return FindChildRecursive(root, name);
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i);
                if (c == null) continue;
                if (c.gameObject.activeSelf && string.Equals(c.name, targetName, StringComparison.OrdinalIgnoreCase))
                    return c;
                Transform nested = FindChildRecursive(c, targetName);
                if (nested != null) return nested;
            }
            return null;
        }

        private static void ActivateHierarchy(Transform root)
        {
            if (root == null) return;
            Transform skel = root.Find("Skeleton");
            if (skel != null) skel.gameObject.SetActive(true);
            Transform spine = root.Find("Skeleton/Spine") ?? FindChildRecursive(root, "Spine");
            if (spine != null) spine.gameObject.SetActive(true);
            Transform skull = root.Find("Skeleton/Spine/Skull") ?? FindChildRecursive(root, "Skull");
            if (skull != null) skull.gameObject.SetActive(true);
        }

        private void SetLayerAndRenderersRecursive(Transform root)
        {
            if (root == null) return;
            _transformCache.Clear();
            root.GetComponentsInChildren(true, _transformCache);
            for (int i = 0; i < _transformCache.Count; i++)
            {
                if (_transformCache[i] != null)
                    _transformCache[i].gameObject.layer = CharStudioRenderer.StudioLayer;
            }

            _rendererCache.Clear();
            root.GetComponentsInChildren(true, _rendererCache);
            for (int i = 0; i < _rendererCache.Count; i++)
            {
                Renderer r = _rendererCache[i];
                if (r == null) continue;
                if (!r.enabled) r.enabled = true;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }
        }

        private static void CleanStaleAttachments(Transform cloneRoot, Type t, object cloneClothes, BindingFlags flags)
        {
            string[] modelMembers = { "hatModel", "glassesModel", "maskModel", "hairModel", "beardModel", "vestModel", "backpackModel" };
            for (int i = 0; i < modelMembers.Length; i++)
            {
                PropertyInfo p = t.GetProperty(modelMembers[i], flags);
                if (p != null && p.CanWrite && typeof(UnityEngine.Object).IsAssignableFrom(p.PropertyType))
                {
                    try { p.SetValue(cloneClothes, null, null); } catch { }
                }
                FieldInfo f = t.GetField(modelMembers[i], flags) ?? t.GetField("_" + modelMembers[i], flags);
                if (f != null && typeof(UnityEngine.Object).IsAssignableFrom(f.FieldType))
                {
                    try { f.SetValue(cloneClothes, null); } catch { }
                }
            }

            Transform skull = cloneRoot.Find("Skeleton/Spine/Skull") ?? FindChildRecursive(cloneRoot, "Skull");
            Transform spine = cloneRoot.Find("Skeleton/Spine") ?? FindChildRecursive(cloneRoot, "Spine");
            DestroyMatchingChildren(skull);
            DestroyMatchingChildren(spine);
        }

        private static void DestroyMatchingChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform tr = parent.GetChild(i);
                if (tr == null) continue;
                for (int j = 0; j < StaleChildNames.Length; j++)
                {
                    if (string.Equals(tr.name, StaleChildNames[j], StringComparison.OrdinalIgnoreCase))
                    {
                        UnityEngine.Object.DestroyImmediate(tr.gameObject);
                        break;
                    }
                }
            }
        }

        private static object GetClothesComponent(GameObject root)
        {
            if (root == null) return null;
            Component[] comps = root.GetComponents<Component>();
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] != null && comps[i].GetType().Name == "HumanClothes")
                    return comps[i];
            }
            return null;
        }

        private static void LogHumanClothesLayout(Type t, object tc, BindingFlags flags)
        {
            try
            {
                StringBuilder sb = new StringBuilder("HumanClothes tum alanlar: ");
                FieldInfo[] fields = t.GetFields(flags);
                for (int i = 0; i < fields.Length; i++)
                {
                    FieldInfo f = fields[i];
                    object v = null;
                    try { v = f.GetValue(tc); } catch { }
                    sb.Append($"{f.Name}({f.FieldType.Name})={v}; ");
                }
                ModuleEntry.LogDebug(sb.ToString());
            }
            catch { }
        }

        private static void SetClothingSlot(Type t, object tc, BindingFlags flags, string lower, ushort itemId)
        {
            string cap = char.ToUpperInvariant(lower[0]) + lower.Substring(1);
            ItemAsset asset = itemId != 0 ? Assets.find(EAssetType.ITEM, itemId) as ItemAsset : null;

            SetAssetMember(t, tc, flags, lower + "Asset", asset);
            SetUshortMember(t, tc, flags, lower, itemId);
            SetIntMember(t, tc, flags, "visual" + cap, 0);
        }

        private static void SetAssetMember(Type t, object tc, BindingFlags flags, string name, ItemAsset asset)
        {
            foreach (string n in new[] { name, "_" + name })
            {
                PropertyInfo ap = t.GetProperty(n, flags);
                if (ap != null && ap.CanWrite)
                {
                    try { ap.SetValue(tc, asset != null && ap.PropertyType.IsInstanceOfType(asset) ? asset : null, null); } catch { }
                    return;
                }
                FieldInfo af = t.GetField(n, flags);
                if (af != null)
                {
                    try { af.SetValue(tc, asset != null && af.FieldType.IsInstanceOfType(asset) ? asset : null); } catch { }
                    return;
                }
            }
        }

        private static void SetUshortMember(Type t, object tc, BindingFlags flags, string name, ushort val)
        {
            foreach (string n in new[] { name, "_" + name })
            {
                PropertyInfo ip = t.GetProperty(n, flags);
                if (ip != null && ip.CanWrite && ip.PropertyType == typeof(ushort))
                {
                    try { ip.SetValue(tc, val, null); } catch { }
                    return;
                }
                FieldInfo idf = t.GetField(n, flags);
                if (idf != null && idf.FieldType == typeof(ushort))
                {
                    try { idf.SetValue(tc, val); } catch { }
                    return;
                }
            }
        }

        private static void SetIntMember(Type t, object tc, BindingFlags flags, string name, int val)
        {
            foreach (string n in new[] { name, "_" + name })
            {
                PropertyInfo vp = t.GetProperty(n, flags);
                if (vp != null && vp.CanWrite && vp.PropertyType == typeof(int))
                {
                    try { vp.SetValue(tc, val, null); } catch { }
                    return;
                }
                FieldInfo vf = t.GetField(n, flags);
                if (vf != null && vf.FieldType == typeof(int))
                {
                    try { vf.SetValue(tc, val); } catch { }
                    return;
                }
            }
        }

        private static void SetBoolMember(Type t, object tc, BindingFlags flags, string name, bool val)
        {
            foreach (string n in new[] { name, "_" + name })
            {
                PropertyInfo bp = t.GetProperty(n, flags);
                if (bp != null && bp.CanWrite && bp.PropertyType == typeof(bool))
                {
                    try { bp.SetValue(tc, val, null); } catch { }
                }
                FieldInfo bf = t.GetField(n, flags);
                if (bf != null && bf.FieldType == typeof(bool))
                {
                    try { bf.SetValue(tc, val); } catch { }
                }
            }
        }

        private static void SetByteMember(Type t, object tc, BindingFlags flags, string name, byte val)
        {
            foreach (string n in new[] { name, "_" + name })
            {
                PropertyInfo pi = t.GetProperty(n, flags);
                if (pi != null && pi.CanWrite && pi.PropertyType == typeof(byte))
                {
                    try { pi.SetValue(tc, val, null); } catch { }
                    return;
                }
                FieldInfo fi = t.GetField(n, flags);
                if (fi != null && fi.FieldType == typeof(byte))
                {
                    try { fi.SetValue(tc, val); } catch { }
                    return;
                }
            }
        }

        private static void SetColorMember(Type t, object tc, BindingFlags flags, string name, Color col)
        {
            BindingFlags ciFlags = flags | BindingFlags.IgnoreCase;
            foreach (string n in new[] { name, "_" + name })
            {
                PropertyInfo pi = t.GetProperty(n, ciFlags);
                if (pi != null && pi.CanWrite)
                {
                    try
                    {
                        if (pi.PropertyType == typeof(Color)) { pi.SetValue(tc, col, null); return; }
                        if (pi.PropertyType == typeof(Color32)) { pi.SetValue(tc, (Color32)col, null); return; }
                    }
                    catch { }
                }

                FieldInfo fi = t.GetField(n, ciFlags);
                if (fi != null)
                {
                    try
                    {
                        if (fi.FieldType == typeof(Color)) { fi.SetValue(tc, col); return; }
                        if (fi.FieldType == typeof(Color32)) { fi.SetValue(tc, (Color32)col); return; }
                    }
                    catch { }
                }
            }
        }

        private void InvokeApply(Type t, object tc)
        {
            try
            {
                if (_applyMethod == null || _applyMethod.DeclaringType != t)
                {
                    _applyMethod = t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                        .FirstOrDefault(m => m.Name == "apply" && m.GetParameters().Length == 0);
                }
                _applyMethod?.Invoke(tc, null);
            }
            catch (Exception ex)
            {
                ModuleEntry.LogDebug("HumanClothes.apply hata: " + ex.Message);
            }
        }
    }
}
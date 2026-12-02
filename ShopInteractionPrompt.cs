using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using SDG.Unturned;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient
{
    public struct ClientMarkerPoint
    {
        public Vector3 Position;
        public float Radius;
    }

    public partial class AtelierShopClientController
    {
        private const ushort PromptEffectId = 25401;

        private readonly List<ClientMarkerPoint> clientMarkers = new List<ClientMarkerPoint>();
        private readonly Queue<string> markerQueue = new Queue<string>();

        private Text bridgeMarkersText;
        private GameObject zonePromptBannerObj;
        private Text zonePromptLabelText;
        private int lastMarkerSeq = -1;

        private GameObject localMannequinPromptObj;
        private Text localMannequinPromptText;

        private bool isAimingMannequin = false;
        private bool isInsideMarkerZone = false;
        private float nextMarkerBridgeScanAt = 0f;
        private float nextMarkerSyncRequestAt = 0f;
        private int markerSyncAttempts = 0;
        private float nextPromptScanAt = 0f;
        private float nextPromptCmdAt = 0f;

        private static MethodInfo physicsRaycastAllMethod;
        private static PropertyInfo hitTransformProp;
        private static PropertyInfo effectPrefabProp;
        private static FieldInfo effectPrefabField;

        private void InitPhysicsReflection()
        {
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type physicsType = asm.GetType("UnityEngine.Physics");
                if (physicsType != null)
                {
                    physicsRaycastAllMethod = physicsType.GetMethod("RaycastAll",
                        new[] { typeof(Vector3), typeof(Vector3), typeof(float), typeof(int) });
                }

                Type hitType = asm.GetType("UnityEngine.RaycastHit");
                if (hitType != null)
                    hitTransformProp = hitType.GetProperty("transform");

                if (physicsRaycastAllMethod != null && hitTransformProp != null) break;
            }

            BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            effectPrefabProp = typeof(EffectAsset).GetProperty("effect", f);
            effectPrefabField = typeof(EffectAsset).GetField("effect", f);
        }

        private void UpdateMarkerBridgeSync()
        {
            if (bridgeMarkersText == null)
            {
                if (Time.unscaledTime >= nextMarkerBridgeScanAt)
                {
                    nextMarkerBridgeScanAt = Time.unscaledTime + 0.30f;
                    GameObject mbGo = GameObject.Find("Bridge_Markers");
                    if (mbGo != null)
                    {
                        bridgeMarkersText = mbGo.GetComponent<Text>();
                        Transform canvasTr = mbGo.transform.parent;
                        if (canvasTr != null)
                        {
                            Transform zb = canvasTr.Find("ZonePromptBanner");
                            if (zb != null)
                            {
                                zonePromptBannerObj = zb.gameObject;
                                Transform lbl = zb.Find("Txt_PromptLabel");
                                if (lbl != null) zonePromptLabelText = lbl.GetComponent<Text>();
                            }
                        }

                        if (bridgeMarkersText != null)
                        {
                            lastMarkerSeq = -1;
                            markerSyncAttempts = 0;
                            bridgeMarkersText.RegisterDirtyVerticesCallback(OnMarkersBridgeDirty);
                            if (!string.IsNullOrEmpty(bridgeMarkersText.text))
                                markerQueue.Enqueue(bridgeMarkersText.text);
                            ModuleEntry.LogDebug("Bridge_Markers baglandi.");
                        }
                    }
                    else
                    {
                        // Oyuncu haritaya doğduktan 1.5s sonra köprü hâlâ yoksa sunucudan sessizce iste
                        if (nextMarkerSyncRequestAt <= 0f)
                            nextMarkerSyncRequestAt = Time.unscaledTime + 1.5f;

                        if (markerSyncAttempts < 4 && Time.unscaledTime >= nextMarkerSyncRequestAt)
                        {
                            markerSyncAttempts++;
                            nextMarkerSyncRequestAt = Time.unscaledTime + 3.5f;
                            ChatManager.sendChat(EChatMode.GLOBAL, "/kabinsync");
                            ModuleEntry.LogDebug($"Bridge_Markers bekleniyor -> /kabinsync gonderildi (#{markerSyncAttempts}).");
                        }
                    }
                }
                return;
            }

            while (markerQueue.Count > 0)
            {
                string raw = markerQueue.Dequeue();
                if (string.IsNullOrEmpty(raw)) continue;

                int sep = raw.IndexOf('|');
                if (sep <= 0) continue;

                int seq;
                if (!int.TryParse(raw.Substring(0, sep), out seq)) continue;
                if (seq <= lastMarkerSeq) continue;
                lastMarkerSeq = seq;

                ParseMarkersPayload(raw.Substring(sep + 1));
                RebuildWorldMarkers();
            }
        }

        private void OnMarkersBridgeDirty()
        {
            if (bridgeMarkersText != null && !string.IsNullOrEmpty(bridgeMarkersText.text))
                markerQueue.Enqueue(bridgeMarkersText.text);
        }

        private void ParseMarkersPayload(string data)
        {
            clientMarkers.Clear();
            if (string.IsNullOrWhiteSpace(data)) return;

            string[] items = data.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string item in items)
            {
                string[] c = item.Split(',');
                if (c.Length < 4) continue;

                float x, y, z, r;
                if (float.TryParse(c[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) &&
                    float.TryParse(c[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y) &&
                    float.TryParse(c[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z) &&
                    float.TryParse(c[3], NumberStyles.Float, CultureInfo.InvariantCulture, out r))
                {
                    clientMarkers.Add(new ClientMarkerPoint { Position = new Vector3(x, y, z), Radius = r });
                }
            }
        }

        private void ResetPromptBridgeState()
        {
            bridgeMarkersText = null;
            zonePromptBannerObj = null;
            zonePromptLabelText = null;
            lastMarkerSeq = -1;
            markerSyncAttempts = 0;
            nextMarkerSyncRequestAt = 0f;
            markerQueue.Clear();
            isInsideMarkerZone = false;
            isAimingMannequin = false;
        }

        private void DestroyLocalMannequinPrompt()
        {
            if (localMannequinPromptObj != null)
            {
                UnityEngine.Object.Destroy(localMannequinPromptObj);
                localMannequinPromptObj = null;
                localMannequinPromptText = null;
            }
        }

        private void UpdateInteractionPrompt(Player localPlayer)
        {
            if (AtelierClothingClient.MapSystem.Core.MapClientController.IsMapOpen)
            {
            isInsideMarkerZone = false;
            isAimingMannequin = false;
            SetPromptBannerState(false, null);
            return;
            }

            if (localPlayer.life == null || localPlayer.life.isDead || localPlayer.movement?.getVehicle() != null)
            {
                isInsideMarkerZone = false;
                isAimingMannequin = false;
                SetPromptBannerState(false, null);
                return;
            }

            if (Time.unscaledTime >= nextPromptScanAt)
            {
                nextPromptScanAt = Time.unscaledTime + 0.12f;

                isAimingMannequin = CheckAimingAtMannequin(localPlayer);
                isInsideMarkerZone = CheckInsideAnyMarker(localPlayer.transform.position);

                if (isAimingMannequin)
                    SetPromptBannerState(true, "Vitrin Kombinini İncele");
                else if (isInsideMarkerZone)
                    SetPromptBannerState(true, "Deneme Kabinini Aç");
                else
                    SetPromptBannerState(false, null);
            }

            if ((isAimingMannequin || isInsideMarkerZone) &&
                !IsGameCursorShown() &&
                Time.unscaledTime >= nextPromptCmdAt &&
                GetKeyDown(KeyCode.F))
            {
                nextPromptCmdAt = Time.unscaledTime + 0.85f;
                ChatManager.sendChat(EChatMode.GLOBAL, isAimingMannequin ? "/manken" : "/kabin");
            }
        }

        private bool CheckInsideAnyMarker(Vector3 playerPos)
        {
            for (int i = 0; i < clientMarkers.Count; i++)
            {
                if (Vector3.Distance(playerPos, clientMarkers[i].Position) <= clientMarkers[i].Radius)
                    return true;
            }
            return false;
        }

        private void SetPromptBannerState(bool show, string label)
        {
            if (zonePromptBannerObj != null)
            {
                if (show && zonePromptLabelText != null && !string.IsNullOrEmpty(label))
                    zonePromptLabelText.text = label;
                if (zonePromptBannerObj.activeSelf != show)
                    zonePromptBannerObj.SetActive(show);

                if (localMannequinPromptObj != null && localMannequinPromptObj.activeSelf)
                    localMannequinPromptObj.SetActive(false);
                return;
            }

            if (show) ShowLocalMannequinPrompt(label);
            else if (localMannequinPromptObj != null && localMannequinPromptObj.activeSelf)
                localMannequinPromptObj.SetActive(false);
        }

        private bool CheckAimingAtMannequin(Player localPlayer)
        {
            if (physicsRaycastAllMethod == null || hitTransformProp == null) return false;
            Transform aim = localPlayer.look != null ? localPlayer.look.aim : null;
            if (aim == null) return false;

            try
            {
                object hitsObj = physicsRaycastAllMethod.Invoke(null, new object[] { aim.position, aim.forward, 5f, RayMasks.BARRICADE_INTERACT });
                Array hits = hitsObj as Array;
                if (hits == null || hits.Length == 0) return false;

                for (int i = 0; i < hits.Length; i++)
                {
                    Transform tr = hitTransformProp.GetValue(hits.GetValue(i), null) as Transform;
                    if (tr != null && tr.GetComponentInParent<InteractableMannequin>() != null)
                        return true;
                }
            }
            catch { }
            return false;
        }

        private void ShowLocalMannequinPrompt(string label)
        {
            if (localMannequinPromptObj == null)
            {
                EffectAsset ea = Assets.find(EAssetType.EFFECT, PromptEffectId) as EffectAsset;
                if (ea == null) return;

                GameObject prefab = (effectPrefabProp != null ? effectPrefabProp.GetValue(ea, null) : effectPrefabField?.GetValue(ea)) as GameObject;
                if (prefab == null) return;

                localMannequinPromptObj = UnityEngine.Object.Instantiate(prefab);
                UnityEngine.Object.DontDestroyOnLoad(localMannequinPromptObj);

                // Sunucu köprüsüyle isim çakışmasın diye kopyadaki Bridge_Markers'ı kaldır
                Transform localMb = localMannequinPromptObj.transform.Find("Canvas/Bridge_Markers");
                if (localMb != null) UnityEngine.Object.Destroy(localMb.gameObject);

                Transform canvasTr = localMannequinPromptObj.transform.Find("Canvas");
                if (canvasTr != null)
                {
                    Component canvasComp = canvasTr.GetComponent("Canvas");
                    if (canvasComp != null)
                    {
                        PropertyInfo sortProp = canvasComp.GetType().GetProperty("sortingOrder", BindingFlags.Public | BindingFlags.Instance);
                        if (sortProp != null && sortProp.CanWrite)
                            sortProp.SetValue(canvasComp, 16, null);
                    }
                }

                Transform zBanner = localMannequinPromptObj.transform.Find("Canvas/ZonePromptBanner");
                if (zBanner != null)
                {
                    zBanner.name = "LocalMannequinPromptBanner";
                    Transform txtTr = zBanner.Find("Txt_PromptLabel");
                    if (txtTr != null) localMannequinPromptText = txtTr.GetComponent<Text>();
                }
            }

            if (localMannequinPromptText != null && !string.IsNullOrEmpty(label))
                localMannequinPromptText.text = label;
            if (!localMannequinPromptObj.activeSelf)
                localMannequinPromptObj.SetActive(true);
        }
    }
}
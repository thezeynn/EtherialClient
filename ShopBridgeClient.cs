using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SDG.Unturned;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient
{
    public partial class AtelierShopClientController
    {
        private GameObject effectRootObj;
        private Text bridgeS2C;
        private InputField bridgeC2S;

        private readonly Queue<string> incomingQueue = new Queue<string>();
        private int lastProcessedS2CSeq = -1;
        private int c2sSeq = 0;
        private string[] catChunks;
        private int catChunksReceived = 0;
        private float nextBridgeScanAt = 0f;

        private void TryAttachToEffectBridge()
        {
            GameObject s2cGo = GameObject.Find("Bridge_S2C");
            if (s2cGo == null) return;

            Transform canvasTr = s2cGo.transform.parent != null ? s2cGo.transform.parent.parent : null;
            if (canvasTr == null) return;

            effectRootObj = canvasTr.parent != null ? canvasTr.parent.gameObject : canvasTr.gameObject;
            bridgeS2C = s2cGo.GetComponent<Text>();

            Transform c2sTr = canvasTr.Find("BridgeLayer/Bridge_C2S");
            if (c2sTr != null) bridgeC2S = c2sTr.GetComponent<InputField>();

            if (bridgeS2C == null || bridgeC2S == null) return;

            BindUIElements(canvasTr);

            if (fittingPanel != null) fittingPanel.SetActive(false);
            if (mannequinPanel != null) mannequinPanel.SetActive(false);
            if (adminPanel != null) adminPanel.SetActive(false);
            if (toastBanner != null) toastBanner.SetActive(false);

            incomingQueue.Clear();
            lastProcessedS2CSeq = -1;
            isBridgeReady = true;

            bridgeS2C.RegisterDirtyVerticesCallback(OnBridgeS2CDirty);
            if (!string.IsNullOrEmpty(bridgeS2C.text))
                incomingQueue.Enqueue(bridgeS2C.text);

            SendToServer("READY");
        }

        private void OnBridgeS2CDirty()
        {
            if (bridgeS2C != null && !string.IsNullOrEmpty(bridgeS2C.text))
                incomingQueue.Enqueue(bridgeS2C.text);
        }

        private void DrainIncomingMessages()
        {
            while (incomingQueue.Count > 0)
            {
                string raw = incomingQueue.Dequeue();
                if (string.IsNullOrEmpty(raw)) continue;

                int firstSep = raw.IndexOf('|');
                if (firstSep <= 0) continue;

                int seq;
                if (!int.TryParse(raw.Substring(0, firstSep), out seq)) continue;
                if (seq <= lastProcessedS2CSeq) continue;
                lastProcessedS2CSeq = seq;

                HandleServerMessage(raw.Substring(firstSep + 1));
            }
        }

        private void SendToServer(string payload)
        {
            if (!isBridgeReady || bridgeC2S == null) return;
            c2sSeq++;
            string packet = $"{c2sSeq}|{payload}";
            bridgeC2S.text = packet;
            bridgeC2S.onEndEdit.Invoke(packet);
        }

        private void HandleServerMessage(string msg)
        {
            string[] parts = msg.Split('|');
            if (parts.Length == 0) return;

            string cmd = parts[0];
            if (cmd == "INIT" && parts.Length >= 9)
            {
                decimal.TryParse(parts[1], out playerBalance);
                isAdmin = parts[2] == "1";
                hasLicense = parts[3] == "1";
                bool mannequinMode = parts[4] == "1";
                currencySymbol = DecodeB64(parts[5]);
                int.TryParse(parts[6], out comboMinItems);
                int.TryParse(parts[7], out comboDiscountPct);
                int.TryParse(parts[8], out mannequinDiscountPct);

                if (openAdminBtn != null) openAdminBtn.gameObject.SetActive(isAdmin);
                BeginSession(mannequinMode);
            }
            else if (cmd == "CAT" && parts.Length >= 4)
            {
                int idx, total;
                if (!int.TryParse(parts[1], out idx) || !int.TryParse(parts[2], out total) || total <= 0) return;

                if (catChunks == null || catChunks.Length != total)
                {
                    catChunks = new string[total];
                    catChunksReceived = 0;
                }

                if (idx >= 0 && idx < total && catChunks[idx] == null)
                {
                    catChunks[idx] = parts[3];
                    catChunksReceived++;
                }

                if (catChunksReceived >= total)
                {
                    string joined = string.Concat(catChunks);
                    catChunks = null;
                    catChunksReceived = 0;
                    ParseCatalogPayload(joined);
                    UpdateCategoryTabVisuals();
                    RebuildCatalogCards();
                    RefreshCartSummary();
                }
            }
            else if (cmd == "MAN" && parts.Length >= 2)
            {
                mannequinItems.Clear();
                string[] idStrs = parts[1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string s in idStrs)
                {
                    ushort id;
                    if (!ushort.TryParse(s, out id)) continue;
                    ShopItemDto found = catalog.FirstOrDefault(x => x.ItemId == id);
                    if (found != null) mannequinItems.Add(found);
                    else
                    {
                        ItemAsset asset = Assets.find(EAssetType.ITEM, id) as ItemAsset;
                        if (asset != null)
                        {
                            mannequinItems.Add(new ShopItemDto
                            {
                                ItemId = id, Name = asset.itemName, Category = DetectCategory(asset), Price = 1000
                            });
                        }
                    }
                }
                RefreshMannequinUI();
            }
            else if (cmd == "BAL" && parts.Length >= 2)
            {
                decimal.TryParse(parts[1], out playerBalance);
                RefreshCartSummary();
            }
            else if (cmd == "TOAST" && parts.Length >= 2)
            {
                ShowToast(DecodeB64(parts[1]));
            }
            else if (cmd == "CLOSE")
            {
                EndSession(true);
            }
        }

        private void ParseCatalogPayload(string data)
        {
            catalog.Clear();
            if (string.IsNullOrEmpty(data)) return;

            string[] lines = data.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                string[] f = line.Split(';');
                if (f.Length < 6) continue;

                ushort id;
                int catInt, price;
                if (!ushort.TryParse(f[0], out id)) continue;
                int.TryParse(f[2], out catInt);
                int.TryParse(f[3], out price);

                catalog.Add(new ShopItemDto
                {
                    ItemId = id,
                    Name = DecodeB64(f[1]),
                    Category = (ClothingCategory)catInt,
                    Price = price,
                    RequiresLicense = f[4] == "1",
                    ImageUrl = DecodeB64(f[5])
                });
            }
        }

        private void ResetBridgeState()
        {
            effectRootObj = null;
            bridgeS2C = null;
            bridgeC2S = null;
            isBridgeReady = false;
            incomingQueue.Clear();
            spawnedCards.Clear();
            categoryButtons.Clear();
            slotValueTexts.Clear();
            slotPriceTexts.Clear();
            slotRemoveBtns.Clear();
            catChunks = null;
            catChunksReceived = 0;
        }

        private static string EncodeB64(string text) => string.IsNullOrEmpty(text) ? "" : Convert.ToBase64String(Encoding.UTF8.GetBytes(text));

        private static string DecodeB64(string b64)
        {
            if (string.IsNullOrEmpty(b64)) return "";
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(b64)); }
            catch { return ""; }
        }
    }
}
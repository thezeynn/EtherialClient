using System;
using System.Collections.Generic;
using System.Linq;
using SDG.Unturned;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient
{
    public partial class AtelierShopClientController
    {
        private static readonly Color UiGoldAccent    = new Color(0.92f, 0.70f, 0.28f, 1.00f);
        private static readonly Color UiCardBg        = new Color(0.095f, 0.112f, 0.160f, 0.96f);
        private static readonly Color UiCardHover     = new Color(0.155f, 0.180f, 0.250f, 1.00f);
        private static readonly Color UiCrimson       = new Color(0.78f, 0.22f, 0.26f, 1.00f);
        private static readonly Color UiBorderSubtle  = new Color(1.00f, 1.00f, 1.00f, 0.09f);
        private static readonly Color UiTextMain      = new Color(0.95f, 0.96f, 0.98f, 1.00f);
        private static readonly Color UiTextDark      = new Color(0.05f, 0.06f, 0.09f, 1.00f);

        private GameObject fittingPanel;
        private GameObject mannequinPanel;
        private GameObject adminPanel;
        private GameObject toastBanner;
        private GameObject emptyCartHintObj;
        private Text toastText;

        private RectTransform catalogPanelRt;
        private RectTransform cartPanelRt;
        private RectTransform adminPanelRt;
        private RectTransform mannequinPanelRt;

        private Text balanceText;
        private Text catalogCountText;
        private InputField searchInput;
        private Transform gridContent;
        private GameObject cardTemplate;

        private Text subtotalText;
        private Text discountText;
        private Text totalPriceText;
        private Button openAdminBtn;

        private InputField adminIdInput;
        private InputField adminNameInput;
        private InputField adminPriceInput;
        private InputField adminUrlInput;
        private Text adminLicenseBtnText;

        private ClothingCategory activeCategory = ClothingCategory.All;
        private string searchQuery = "";
        private ClothingCategory adminSelectedCat = ClothingCategory.Shirt;
        private bool adminRequiresLicense = false;
        private float toastHideAt = 0f;

        private readonly Dictionary<ClothingCategory, Button> categoryButtons = new Dictionary<ClothingCategory, Button>();
        private readonly Dictionary<ClothingCategory, GameObject> slotRows = new Dictionary<ClothingCategory, GameObject>();
        private readonly Dictionary<ClothingCategory, Text> slotValueTexts = new Dictionary<ClothingCategory, Text>();
        private readonly Dictionary<ClothingCategory, Text> slotPriceTexts = new Dictionary<ClothingCategory, Text>();
        private readonly Dictionary<ClothingCategory, Button> slotRemoveBtns = new Dictionary<ClothingCategory, Button>();
        private readonly List<GameObject> spawnedCards = new List<GameObject>();

        private void BindUIElements(Transform canvas)
        {
            fittingPanel = canvas.Find("FittingRoomPanel").gameObject;
            mannequinPanel = canvas.Find("MannequinPanel").gameObject;
            adminPanel = canvas.Find("AdminPanel").gameObject;
            toastBanner = canvas.Find("ToastBanner").gameObject;
            toastText = toastBanner.transform.Find("Txt_ToastMessage").GetComponent<Text>();

            catalogPanelRt = fittingPanel.transform.Find("CatalogPanel").GetComponent<RectTransform>();
            cartPanelRt = fittingPanel.transform.Find("CartSummaryPanel").GetComponent<RectTransform>();
            adminPanelRt = adminPanel.GetComponent<RectTransform>();
            mannequinPanelRt = mannequinPanel.GetComponent<RectTransform>();

            Transform header = fittingPanel.transform.Find("TopHeader");
            balanceText = header.Find("Fitting_BalanceText").GetComponent<Text>();
            openAdminBtn = header.Find("Btn_OpenAdminPanel").GetComponent<Button>();
            openAdminBtn.onClick.RemoveAllListeners();
            openAdminBtn.onClick.AddListener(() =>
            {
                adminPanel.SetActive(!adminPanel.activeSelf);
                SetGameCursorShown(true);
            });

            BindBtn(header, "Btn_CloseFittingRoom", RequestCloseShop);

            searchInput = catalogPanelRt.Find("SearchRow/Input_SearchClothing").GetComponent<InputField>();
            searchInput.onValueChanged.RemoveAllListeners();
            searchInput.onValueChanged.AddListener(val => { searchQuery = val ?? ""; RebuildCatalogCards(); });

            catalogCountText = catalogPanelRt.Find("Txt_CatalogCount").GetComponent<Text>();

            categoryButtons.Clear();
            Transform tabs = catalogPanelRt.Find("CategoryTabs");
            BindCatBtn(tabs, "Btn_Cat_All", ClothingCategory.All);
            BindCatBtn(tabs, "Btn_Cat_Hat", ClothingCategory.Hat);
            BindCatBtn(tabs, "Btn_Cat_Glasses", ClothingCategory.Glasses);
            BindCatBtn(tabs, "Btn_Cat_Mask", ClothingCategory.Mask);
            BindCatBtn(tabs, "Btn_Cat_Shirt", ClothingCategory.Shirt);
            BindCatBtn(tabs, "Btn_Cat_Pants", ClothingCategory.Pants);
            BindCatBtn(tabs, "Btn_Cat_Vest", ClothingCategory.Vest);
            BindCatBtn(tabs, "Btn_Cat_Backpack", ClothingCategory.Backpack);

            gridContent = catalogPanelRt.Find("CatalogScrollView/Viewport/Content");
            cardTemplate = gridContent.Find("ItemCard_Template").gameObject;

            Transform mirrorBar = fittingPanel.transform.Find("MirrorOverlayBar");
            BindBtn(mirrorBar, "Btn_RotateLeft", () => targetOrbitYaw -= 45f);
            BindBtn(mirrorBar, "Btn_RotateRight", () => targetOrbitYaw += 45f);
            BindBtn(mirrorBar, "Btn_ToggleCamAngle", () => { isCloseZoom = !isCloseZoom; targetDistance = isCloseZoom ? 1.35f : 2.35f; });
            BindBtn(mirrorBar, "Btn_ResetOutfit", () =>
            {
                previewOutfit.Clear();
                targetOrbitYaw = 0f; targetDistance = 2.35f; isCloseZoom = false;
                ApplyLocalVisualPreview(); RebuildCatalogCards(); RefreshCartSummary();
                ShowToast("Deneme kombini sıfırlandı.");
            });

            Transform slotsContainer = cartPanelRt.Find("SlotsContainer");
            Transform hintTr = slotsContainer.Find("Txt_EmptyCartHint");
            emptyCartHintObj = hintTr != null ? hintTr.gameObject : null;

            slotRows.Clear(); slotValueTexts.Clear(); slotPriceTexts.Clear(); slotRemoveBtns.Clear();

            ClothingCategory[] slotOrder = {
                ClothingCategory.Hat, ClothingCategory.Glasses, ClothingCategory.Mask,
                ClothingCategory.Shirt, ClothingCategory.Pants, ClothingCategory.Vest, ClothingCategory.Backpack
            };
            foreach (ClothingCategory cat in slotOrder)
            {
                Transform row = slotsContainer.Find($"SlotRow_{cat}");
                slotRows[cat] = row.gameObject;
                slotValueTexts[cat] = row.Find($"SlotInfoCol_{cat}/Txt_SlotValue_{cat}").GetComponent<Text>();
                slotPriceTexts[cat] = row.Find($"Txt_SlotPrice_{cat}").GetComponent<Text>();
                Button remBtn = row.Find($"SlotRemoveHolder_{cat}/Btn_RemoveSlot_{cat}").GetComponent<Button>();
                slotRemoveBtns[cat] = remBtn;

                ClothingCategory captured = cat;
                remBtn.onClick.RemoveAllListeners();
                remBtn.onClick.AddListener(() =>
                {
                    previewOutfit.Remove(captured);
                    ApplyLocalVisualPreview(); RebuildCatalogCards(); RefreshCartSummary();
                });
            }

            Transform totals = cartPanelRt.Find("TotalsBox");
            subtotalText = totals.Find("Txt_Subtotal").GetComponent<Text>();
            discountText = totals.Find("Txt_Discount").GetComponent<Text>();
            totalPriceText = totals.Find("Txt_TotalPrice").GetComponent<Text>();

            BindBtn(cartPanelRt, "ActionsRow/Btn_BuyOutfit", OnBuyOutfitClicked);

            BindBtn(mannequinPanel.transform, "MannequinHeader/Btn_CloseMannequin", RequestCloseShop);
            BindBtn(mannequinPanel.transform, "MannequinActions/Btn_MannequinTryAll", () =>
            {
                foreach (ShopItemDto item in mannequinItems) previewOutfit[item.Category] = item;
                mannequinPanel.SetActive(false); fittingPanel.SetActive(true);
                SetGameCursorShown(true);
                ApplyLocalVisualPreview(); RebuildCatalogCards(); RefreshCartSummary();
                ShowToast("Vitrin kombini karakterine giydirildi!");
            });
            BindBtn(mannequinPanel.transform, "MannequinActions/Btn_MannequinBuyAll", () =>
            {
                if (mannequinItems.Count == 0) return;
                boughtThisSession = true;
                SendToServer("BUY|1|" + string.Join(",", mannequinItems.Select(x => x.ItemId.ToString()).ToArray()));
            });

            adminIdInput = adminPanel.transform.Find("Input_AdminItemId").GetComponent<InputField>();
            adminNameInput = adminPanel.transform.Find("Input_AdminItemName").GetComponent<InputField>();
            adminPriceInput = adminPanel.transform.Find("Input_AdminPrice").GetComponent<InputField>();
            adminUrlInput = adminPanel.transform.Find("Input_AdminImageUrl").GetComponent<InputField>();

            Transform adminCats = adminPanel.transform.Find("AdminCategoryGrid");
            BindAdminCatBtn(adminCats, "Btn_AdminCat_Hat", ClothingCategory.Hat);
            BindAdminCatBtn(adminCats, "Btn_AdminCat_Glasses", ClothingCategory.Glasses);
            BindAdminCatBtn(adminCats, "Btn_AdminCat_Mask", ClothingCategory.Mask);
            BindAdminCatBtn(adminCats, "Btn_AdminCat_Shirt", ClothingCategory.Shirt);
            BindAdminCatBtn(adminCats, "Btn_AdminCat_Pants", ClothingCategory.Pants);
            BindAdminCatBtn(adminCats, "Btn_AdminCat_Vest", ClothingCategory.Vest);
            BindAdminCatBtn(adminCats, "Btn_AdminCat_Backpack", ClothingCategory.Backpack);

            Button licBtn = adminPanel.transform.Find("Btn_AdminToggleLicense").GetComponent<Button>();
            adminLicenseBtnText = licBtn.transform.Find("Txt_Btn_AdminToggleLicense").GetComponent<Text>();
            licBtn.onClick.RemoveAllListeners();
            licBtn.onClick.AddListener(() =>
            {
                adminRequiresLicense = !adminRequiresLicense;
                adminLicenseBtnText.text = adminRequiresLicense ? "Ruhsat Şartı: EVET (Güvenlik/İllegal)" : "Ruhsat Şartı: HAYIR (Herkese Açık)";
            });

            BindBtn(adminPanel.transform, "AdminHeader/Btn_CloseAdminPanel", () => { adminPanel.SetActive(false); SetGameCursorShown(true); });
            BindBtn(adminPanel.transform, "AdminActionsRow/Btn_AdminAddItem", OnAdminAddClicked);
            BindBtn(adminPanel.transform, "AdminActionsRow/Btn_AdminRemoveItem", OnAdminRemoveClicked);
        }

        private void UpdateCategoryTabVisuals()
        {
            foreach (var kvp in categoryButtons)
            {
                bool active = kvp.Key == activeCategory;
                Button btn = kvp.Value;
                if (btn == null) continue;

                Image bg = btn.GetComponent<Image>();
                if (bg != null) bg.color = active ? UiGoldAccent : UiCardBg;

                Transform borderTr = btn.transform.Find("_Border");
                if (borderTr != null)
                {
                    Image bImg = borderTr.GetComponent<Image>();
                    if (bImg != null) bImg.color = active ? new Color(1f, 0.90f, 0.55f, 0.9f) : UiBorderSubtle;
                }

                Text lbl = btn.GetComponentInChildren<Text>();
                if (lbl != null) lbl.color = active ? UiTextDark : UiTextMain;
            }
        }

        private void RebuildCatalogCards()
        {
            if (gridContent == null || cardTemplate == null) return;

            for (int i = 0; i < spawnedCards.Count; i++)
            {
                if (spawnedCards[i] != null) UnityEngine.Object.Destroy(spawnedCards[i]);
            }
            spawnedCards.Clear();

            List<ShopItemDto> filtered = catalog.Where(item =>
            {
                bool catOk = activeCategory == ClothingCategory.All || item.Category == activeCategory;
                bool searchOk = string.IsNullOrWhiteSpace(searchQuery) ||
                                item.Name.IndexOf(searchQuery, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                item.ItemId.ToString().Contains(searchQuery);
                return catOk && searchOk;
            }).ToList();

            if (catalogCountText != null)
                catalogCountText.text = $"{filtered.Count} Ürün Listeleniyor";

            foreach (ShopItemDto item in filtered)
            {
                GameObject card = UnityEngine.Object.Instantiate(cardTemplate, gridContent);
                card.name = $"Card_{item.ItemId}";
                card.SetActive(true);
                spawnedCards.Add(card);

                card.transform.Find("CardTop/CardInfoCol/Txt_ItemName").GetComponent<Text>().text = item.Name;
                card.transform.Find("CardTop/CardInfoCol/Txt_ItemMeta").GetComponent<Text>().text =
                    $"ID: {item.ItemId} • {(item.RequiresLicense ? "Ruhsatlı" : item.Category.ToString())}";
                card.transform.Find("CardBot/Txt_ItemPrice").GetComponent<Text>().text = $"{currencySymbol}{item.Price:N0}";

                bool isEquipped = previewOutfit.TryGetValue(item.Category, out ShopItemDto eq) && eq.ItemId == item.ItemId;

                Transform cardBorder = card.transform.Find("_Border");
                if (cardBorder != null)
                {
                    Image cbImg = cardBorder.GetComponent<Image>();
                    if (cbImg != null) cbImg.color = isEquipped ? new Color(0.14f, 0.75f, 0.48f, 0.85f) : UiBorderSubtle;
                }

                Button tryBtn = card.transform.Find("CardBot/Btn_TryItem").GetComponent<Button>();
                Image btnBg = tryBtn.GetComponent<Image>();
                if (btnBg != null) btnBg.color = isEquipped ? UiCrimson : UiCardHover;
                Text btnTxt = tryBtn.GetComponentInChildren<Text>();
                if (btnTxt != null) btnTxt.text = isEquipped ? "ÇIKAR" : "DENE";

                Image iconImg = card.transform.Find("CardTop/Img_ItemIconFrame/Img_ItemIcon").GetComponent<Image>();
                LoadItemIcon(item, iconImg);

                ShopItemDto capturedItem = item;
                tryBtn.onClick.RemoveAllListeners();
                tryBtn.onClick.AddListener(() => OnTryItemClicked(capturedItem));
            }
        }

        private void LoadItemIcon(ShopItemDto item, Image target)
        {
            if (target == null) return;
            if (iconCache.TryGetValue(item.ItemId, out Sprite cached) && cached != null)
            {
                target.sprite = cached; target.color = Color.white; return;
            }

            try
            {
                ItemTool.getIcon(item.ItemId, 100, new byte[0], (handle, tex) =>
                {
                    if (tex == null) return;
                    Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                    iconCache[item.ItemId] = sp;
                    if (target != null) { target.sprite = sp; target.color = Color.white; }
                });
            }
            catch { }
        }

        private void RefreshCartSummary()
        {
            if (balanceText != null) balanceText.text = $"Bakiye: {currencySymbol}{playerBalance:N0}";

            int subtotal = 0;
            foreach (var kvp in slotRows)
            {
                ClothingCategory cat = kvp.Key;
                if (previewOutfit.TryGetValue(cat, out ShopItemDto item))
                {
                    kvp.Value.SetActive(true);
                    slotValueTexts[cat].text = item.Name;
                    slotValueTexts[cat].color = Color.white;
                    slotPriceTexts[cat].text = $"{currencySymbol}{item.Price:N0}";
                    slotRemoveBtns[cat].gameObject.SetActive(true);
                    subtotal += item.Price;
                }
                else
                {
                    kvp.Value.SetActive(false);
                }
            }

            if (emptyCartHintObj != null)
                emptyCartHintObj.SetActive(previewOutfit.Count == 0);

            bool hasDiscount = previewOutfit.Count >= comboMinItems;
            int discount = hasDiscount ? Mathf.RoundToInt(subtotal * (comboDiscountPct / 100f)) : 0;
            int total = subtotal - discount;

            if (subtotalText != null) subtotalText.text = $"Ara Toplam: {currencySymbol}{subtotal:N0}";
            if (discountText != null)
            {
                discountText.text = hasDiscount
                    ? $"Kombin İndirimi (%{comboDiscountPct}): -{currencySymbol}{discount:N0}"
                    : $"Kombin İndirimi ({comboMinItems}+ Parça): {currencySymbol}0";
            }
            if (totalPriceText != null) totalPriceText.text = $"TOPLAM: {currencySymbol}{total:N0}";
        }

        private void RefreshMannequinUI()
        {
            if (mannequinPanel == null) return;
            Transform listRoot = mannequinPanel.transform.Find("MannequinItemsList");
            int rawTotal = 0;
            for (int i = 0; i < 7; i++)
            {
                Transform row = listRoot.Find($"MannequinItem_{i}");
                if (i < mannequinItems.Count)
                {
                    row.gameObject.SetActive(true);
                    row.Find($"Txt_MannequinItemName_{i}").GetComponent<Text>().text = mannequinItems[i].Name;
                    row.Find($"Txt_MannequinItemPrice_{i}").GetComponent<Text>().text = $"{currencySymbol}{mannequinItems[i].Price:N0}";
                    rawTotal += mannequinItems[i].Price;
                }
                else row.gameObject.SetActive(false);
            }

            int bundleTotal = rawTotal - Mathf.RoundToInt(rawTotal * (mannequinDiscountPct / 100f));
            mannequinPanel.transform.Find("Txt_MannequinOriginalPrice").GetComponent<Text>().text = $"Tekil Toplam: {currencySymbol}{rawTotal:N0}";
            mannequinPanel.transform.Find("Txt_MannequinBundlePrice").GetComponent<Text>().text = $"VİTRİN SETİ (%{mannequinDiscountPct} İNDİRİM): {currencySymbol}{bundleTotal:N0}";
        }

        private void OnTryItemClicked(ShopItemDto item)
        {
            if (previewOutfit.TryGetValue(item.Category, out ShopItemDto cur) && cur.ItemId == item.ItemId)
            {
                previewOutfit.Remove(item.Category);
                ShowToast($"{item.Name} çıkarıldı.");
            }
            else
            {
                if (item.RequiresLicense && !isAdmin && !hasLicense)
                {
                    ShowToast("Bu ürün için Güvenlik/Silah Ruhsatı gerekiyor!");
                    return;
                }
                previewOutfit[item.Category] = item;
                ShowToast($"{item.Name} deneniyor.");
            }
            ApplyLocalVisualPreview(); RebuildCatalogCards(); RefreshCartSummary();
        }

        private void OnBuyOutfitClicked()
        {
            if (previewOutfit.Count == 0) { ShowToast("Satın almak için en az bir kıyafet dene!"); return; }
            boughtThisSession = true;
            SendToServer("BUY|0|" + string.Join(",", previewOutfit.Values.Select(x => x.ItemId.ToString()).ToArray()));
        }

        private void OnAdminAddClicked()
        {
            if (!ushort.TryParse(adminIdInput.text, out ushort itemId) || itemId == 0) { ShowToast("Geçerli bir Item ID girin!"); return; }
            if (!int.TryParse(adminPriceInput.text, out int price) || price < 0) { ShowToast("Geçerli bir Fiyat girin!"); return; }

            SendToServer($"ADMIN_ADD|{itemId}|{EncodeB64(adminNameInput.text ?? "")}|{(int)adminSelectedCat}|{price}|{(adminRequiresLicense ? 1 : 0)}|{EncodeB64(adminUrlInput.text ?? "")}");
            adminPanel.SetActive(false);
            SetGameCursorShown(true);
        }

        private void OnAdminRemoveClicked()
        {
            if (!ushort.TryParse(adminIdInput.text, out ushort itemId) || itemId == 0) { ShowToast("Silmek için geçerli Item ID girin!"); return; }
            SendToServer($"ADMIN_DEL|{itemId}");
            adminPanel.SetActive(false);
            SetGameCursorShown(true);
        }

        private void RequestCloseShop()
        {
            boughtThisSession = false;
            SendToServer("CLOSE");
            EndSession(true);
        }

        private void BindCatBtn(Transform parent, string name, ClothingCategory cat)
        {
            Transform tr = parent.Find(name);
            if (tr == null) return;
            Button btn = tr.GetComponent<Button>();
            if (btn == null) return;
            categoryButtons[cat] = btn;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => { activeCategory = cat; UpdateCategoryTabVisuals(); RebuildCatalogCards(); });
        }

        private void BindAdminCatBtn(Transform parent, string name, ClothingCategory cat)
        {
            BindBtn(parent, name, () => { adminSelectedCat = cat; ShowToast($"Seçili Kategori: {cat}"); });
        }

        private void BindBtn(Transform root, string path, UnityEngine.Events.UnityAction action)
        {
            Transform tr = root.Find(path);
            if (tr == null) return;
            Button btn = tr.GetComponent<Button>();
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }

        private void ShowToast(string msg)
        {
            if (toastBanner == null || toastText == null) return;
            toastText.text = msg;
            toastBanner.SetActive(true);
            toastHideAt = Time.unscaledTime + 3.5f;
        }

        private void UpdateToastTimer()
        {
            if (toastHideAt > 0f && Time.unscaledTime >= toastHideAt)
            {
                toastHideAt = 0f;
                if (toastBanner != null) toastBanner.SetActive(false);
            }
        }

        private ClothingCategory DetectCategory(ItemAsset asset)
        {
            switch (asset.type)
            {
                case EItemType.HAT: return ClothingCategory.Hat;
                case EItemType.GLASSES: return ClothingCategory.Glasses;
                case EItemType.MASK: return ClothingCategory.Mask;
                case EItemType.SHIRT: return ClothingCategory.Shirt;
                case EItemType.PANTS: return ClothingCategory.Pants;
                case EItemType.VEST: return ClothingCategory.Vest;
                case EItemType.BACKPACK: return ClothingCategory.Backpack;
                default: return ClothingCategory.Shirt;
            }
        }
    }
}
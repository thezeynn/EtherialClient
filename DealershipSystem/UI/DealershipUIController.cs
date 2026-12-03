using System.Collections.Generic;
using System.Text;
using AtelierClothingClient.DealershipSystem.Core;
using UnityEngine;

namespace AtelierClothingClient.DealershipSystem.UI
{
    public class DealershipUIController
    {
        private static readonly Color ColPink     = new Color(1.00f, 0.48f, 0.76f, 1f);
        private static readonly Color ColMint     = new Color(0.18f, 0.88f, 0.66f, 1f);
        private static readonly Color ColIdleBtn  = new Color(0.155f, 0.160f, 0.192f, 1f);
        private static readonly Color ColDarkText = new Color(0.07f, 0.07f, 0.09f, 1f);
        private static readonly Color ColMuted    = new Color(0.54f, 0.56f, 0.63f, 1f);

        private readonly DealershipClientController _controller;
        private readonly DealershipDataService _data;
        private readonly DealershipTextureFactory _tex;

        private DealershipUIReferences _ui;
        private ShowroomVehicleDto _currentDto;
        private bool _useCustomPlate;
        private bool _isSyncingInputs;
        private float _toastHideAt;

        public bool IsBuilt => _ui != null && _ui.RootObj != null;
        public RectTransform InspectPanelRt => _ui?.InspectPanelRt;

        public DealershipUIController(DealershipClientController controller, DealershipDataService data, DealershipTextureFactory tex)
        {
            _controller = controller;
            _data = data;
            _tex = tex;
        }

        public void EnsureBuilt()
        {
            if (IsBuilt) return;
            object font = DealershipReflectionHelper.ResolveBuiltinFont();
            _ui = DealershipUIBuilder.Build(
                _tex,
                font,
                onCloseMenu: () => _controller.CloseInspectMenu(restoreCursor: true),
                onTestDriveClicked: () => _controller.RequestTestDrive(),
                onBuyClicked: () => _controller.RequestBuyVehicle(),
                onFinishTestClicked: () => _controller.RequestFinishTestDrive(),
                onSwatchClicked: idx => _controller.SelectColorSwatch(idx),
                onPlateModeChanged: SetCustomPlateMode,
                onPlateInputChanged: OnCustomPlateInputChanged);
        }

        public void SetPromptVisible(bool visible, ShowroomVehicleDto dto)
        {
            if (!visible)
            {
                if (IsBuilt && _ui.PromptBanner.activeSelf)
                    _ui.PromptBanner.SetActive(false);
                return;
            }

            EnsureBuilt();
            string priceStr = dto.HasServerPrice
                ? $"{_data.CurrencySymbol}{dto.Price:N0}"
                : "Fiyat için incele";
            _ui.TxtPromptTitle.text = $"{dto.Name}  •  {priceStr}";

            if (!_ui.PromptBanner.activeSelf)
                _ui.PromptBanner.SetActive(true);
        }

        public void ResetCustomPlateSelection()
        {
            _useCustomPlate = false;
            if (!IsBuilt) return;
            _isSyncingInputs = true;
            if (_ui.InputPlateLetters != null) _ui.InputPlateLetters.text = "";
            if (_ui.InputPlateDigits != null) _ui.InputPlateDigits.text = "";
            _isSyncingInputs = false;
        }

        public void ShowInspectPanel(ShowroomVehicleDto dto, List<ColorSwatchOption> swatches, int selectedSwatchIdx)
        {
            EnsureBuilt();
            _currentDto = dto;

            if (!_data.AllowCustomPlates)
                _useCustomPlate = false;

            _ui.TxtCategoryBadge.text = string.IsNullOrWhiteSpace(dto.Category) ? "GALERİ" : dto.Category.ToUpperInvariant();
            _ui.TxtVehicleName.text = dto.Name;
            if (_ui.TxtBalance != null)
                _ui.TxtBalance.text = _data.HasServerBalance ? $"Bakiye: {_data.CurrencySymbol}{_data.PlayerBalance:N0}" : "";

            _ui.TxtSpeedValue.text = dto.MaxSpeedKmh > 1f ? $"~{dto.MaxSpeedKmh:F0} km/h" : "Standart";
            _ui.TxtSeatsValue.text = $"{dto.SeatCount} Kişilik";
            _ui.TxtFuelTrunkValue.text = $"{dto.FuelMax} L  •  {dto.TrunkCols}x{dto.TrunkRows}";

            if (_ui.PlateSectionObj != null)
                _ui.PlateSectionObj.SetActive(true);
            if (_ui.BtnPlateCustom != null)
                _ui.BtnPlateCustom.gameObject.SetActive(_data.AllowCustomPlates);

            RefreshPlateAndPriceUI();
            UpdateSelectedSwatch(swatches, selectedSwatchIdx);

            if (!_ui.InspectPanel.activeSelf) _ui.InspectPanel.SetActive(true);
            if (!_ui.CameraHintBar.activeSelf) _ui.CameraHintBar.SetActive(true);
        }

        private void SetCustomPlateMode(bool custom)
        {
            if (custom && !_data.AllowCustomPlates) return;
            _useCustomPlate = custom;
            RefreshPlateAndPriceUI();
        }

        private void OnCustomPlateInputChanged()
        {
            if (_isSyncingInputs || !IsBuilt) return;
            _isSyncingInputs = true;

            if (_ui.InputPlateLetters != null)
            {
                string rawL = _ui.InputPlateLetters.text ?? "";
                StringBuilder sbL = new StringBuilder(3);
                for (int i = 0; i < rawL.Length && sbL.Length < 3; i++)
                {
                    char c = char.ToUpperInvariant(rawL[i]);
                    if (c >= 'A' && c <= 'Z') sbL.Append(c);
                }
                string cleanL = sbL.ToString();
                if (_ui.InputPlateLetters.text != cleanL)
                    _ui.InputPlateLetters.text = cleanL;
            }

            if (_ui.InputPlateDigits != null)
            {
                string rawD = _ui.InputPlateDigits.text ?? "";
                StringBuilder sbD = new StringBuilder(3);
                for (int i = 0; i < rawD.Length && sbD.Length < 3; i++)
                {
                    char c = rawD[i];
                    if (c >= '0' && c <= '9') sbD.Append(c);
                }
                string cleanD = sbD.ToString();
                if (_ui.InputPlateDigits.text != cleanD)
                    _ui.InputPlateDigits.text = cleanD;
            }

            _isSyncingInputs = false;
            RefreshPlateAndPriceUI();
        }

        private void RefreshPlateAndPriceUI()
        {
            if (!IsBuilt) return;

            string city = string.IsNullOrWhiteSpace(_data.CityPlateCode) ? "34" : _data.CityPlateCode;
            if (_ui.TxtPlateCityFixed != null) _ui.TxtPlateCityFixed.text = city;

            if (_ui.ImgPlateAutoBg != null) _ui.ImgPlateAutoBg.color = _useCustomPlate ? ColIdleBtn : ColPink;
            if (_ui.TxtPlateAuto != null) _ui.TxtPlateAuto.color = _useCustomPlate ? Color.white : ColDarkText;
            if (_ui.ImgPlateCustomBg != null) _ui.ImgPlateCustomBg.color = _useCustomPlate ? ColPink : ColIdleBtn;
            if (_ui.TxtPlateCustom != null) _ui.TxtPlateCustom.color = _useCustomPlate ? ColDarkText : Color.white;

            if (_ui.CustomPlateInputsObj != null) _ui.CustomPlateInputsObj.SetActive(_useCustomPlate);
            if (_ui.AutoPlateHintObj != null) _ui.AutoPlateHintObj.SetActive(!_useCustomPlate);
            if (_ui.TxtPlateFeeInfo != null) _ui.TxtPlateFeeInfo.gameObject.SetActive(_useCustomPlate);

            decimal plateFee = 0m;
            if (_useCustomPlate)
            {
                string letters = _ui.InputPlateLetters != null ? _ui.InputPlateLetters.text.Trim().ToUpperInvariant() : "";
                string digits = _ui.InputPlateDigits != null ? _ui.InputPlateDigits.text.Trim() : "";

                string showL = string.IsNullOrEmpty(letters) ? "ETH" : letters;
                string showD = string.IsNullOrEmpty(digits) ? "01" : digits;
                _ui.TxtPlatePreview.text = $"{city} {showL} {showD}";

                if (digits.Length == 2)
                {
                    plateFee = _data.CustomPlatePrice2Digit;
                    _ui.TxtPlateFeeInfo.text = $"2 Haneli VIP Özel Plaka: +{_data.CurrencySymbol}{plateFee:N0}";
                    _ui.TxtPlateFeeInfo.color = ColPink;
                }
                else if (digits.Length == 3)
                {
                    plateFee = _data.CustomPlatePrice3Digit;
                    _ui.TxtPlateFeeInfo.text = $"3 Haneli Özel Plaka: +{_data.CurrencySymbol}{plateFee:N0}";
                    _ui.TxtPlateFeeInfo.color = ColMint;
                }
                else
                {
                    plateFee = _data.CustomPlatePrice3Digit;
                    _ui.TxtPlateFeeInfo.text = $"2 Haneli: +{_data.CurrencySymbol}{_data.CustomPlatePrice2Digit:N0}  •  3 Haneli: +{_data.CurrencySymbol}{_data.CustomPlatePrice3Digit:N0}";
                    _ui.TxtPlateFeeInfo.color = ColMuted;
                }
            }
            else
            {
                _ui.TxtPlatePreview.text = $"{city} ??? ???";
            }

            if (_currentDto != null)
            {
                decimal total = _currentDto.Price + plateFee;
                if (_ui.TxtPriceLabel != null)
                    _ui.TxtPriceLabel.text = _useCustomPlate ? "TOPLAM (PLAKA DAHİL)" : "SATIŞ FİYATI";

                _ui.TxtPriceValue.text = _currentDto.HasServerPrice
                    ? $"{_data.CurrencySymbol}{total:N0}"
                    : "Sunucu Fiyatı";

                bool canAfford = !_data.HasServerBalance || !_currentDto.HasServerPrice || _data.PlayerBalance >= total;
                _ui.ImgBuyBg.color = canAfford ? ColPink : new Color(0.28f, 0.12f, 0.16f, 0.96f);
                _ui.TxtBuyBtn.color = canAfford ? ColDarkText : new Color(0.95f, 0.55f, 0.60f, 1f);
                _ui.TxtBuyBtn.text = canAfford ? "SATIN AL" : "BAKİYE YETERSİZ";
            }
        }

        public bool TryGetCustomPlateSelection(out bool useCustom, out string plateToken, out string error)
        {
            useCustom = _useCustomPlate && _data.AllowCustomPlates;
            plateToken = "";
            error = null;
            if (!useCustom || !IsBuilt) return true;

            string letters = _ui.InputPlateLetters != null ? _ui.InputPlateLetters.text.Trim().ToUpperInvariant() : "";
            string digits = _ui.InputPlateDigits != null ? _ui.InputPlateDigits.text.Trim() : "";

            if (letters.Length < 1 || letters.Length > 3)
            {
                error = "Özel plaka için ortadaki harf kısmına 1-3 harf yazın!";
                return false;
            }
            if (digits.Length < 2 || digits.Length > 3)
            {
                error = "Özel plaka için sondaki rakam kısmına 2 veya 3 rakam yazın!";
                return false;
            }
            if (int.TryParse(digits, out int n) && n == 0)
            {
                error = "Plaka rakamı 00 veya 000 olamaz!";
                return false;
            }

            plateToken = $"{letters}-{digits}";
            return true;
        }

        public void UpdateSelectedSwatch(List<ColorSwatchOption> swatches, int selectedIdx)
        {
            if (!IsBuilt) return;
            bool hasSwatches = swatches != null && swatches.Count > 0;
            if (_ui.ColorSectionObj.activeSelf != hasSwatches)
                _ui.ColorSectionObj.SetActive(hasSwatches);
            if (!hasSwatches) return;

            for (int i = 0; i < _ui.SwatchButtons.Length; i++)
            {
                bool active = i < swatches.Count;
                if (_ui.SwatchButtons[i].gameObject.activeSelf != active)
                    _ui.SwatchButtons[i].gameObject.SetActive(active);
                if (!active) continue;

                _ui.SwatchFills[i].color = swatches[i].SwatchColor;
                bool sel = i == selectedIdx;
                _ui.SwatchBorders[i].color = sel
                    ? ColPink
                    : new Color(1f, 1f, 1f, 0.28f);
                _ui.SwatchButtons[i].transform.localScale = sel ? new Vector3(1.10f, 1.10f, 1f) : Vector3.one;
            }

            if (selectedIdx >= 0 && selectedIdx < swatches.Count)
                _ui.TxtColorName.text = swatches[selectedIdx].Label;
        }

        public void HideInspectPanel()
        {
            if (!IsBuilt) return;
            if (_ui.InspectPanel.activeSelf) _ui.InspectPanel.SetActive(false);
            if (_ui.CameraHintBar.activeSelf) _ui.CameraHintBar.SetActive(false);
        }

        public void SetTestHudVisible(bool visible)
        {
            if (!visible)
            {
                if (IsBuilt && _ui.TestHudPanel.activeSelf)
                    _ui.TestHudPanel.SetActive(false);
                return;
            }
            EnsureBuilt();
            if (!_ui.TestHudPanel.activeSelf)
                _ui.TestHudPanel.SetActive(true);
        }

        public void UpdateTestHud(string vehicleName, int remainingSec)
        {
            EnsureBuilt();
            _ui.TxtTestVehicle.text = $"ETHERIAL TEST: {vehicleName.ToUpperInvariant()}";

            int m = remainingSec / 60;
            int s = remainingSec % 60;
            _ui.TxtTestTimer.text = $"Kalan Süre: {m:00}:{s:00}";
            _ui.TxtTestTimer.color = remainingSec <= 10
                ? new Color(0.98f, 0.35f, 0.42f, 1f)
                : Color.white;
        }

        public void ShowToast(bool isError, string msg)
        {
            EnsureBuilt();
            _ui.TxtToast.text = msg;
            if (_ui.ImgToastBorder != null)
            {
                _ui.ImgToastBorder.color = isError
                    ? new Color(0.94f, 0.28f, 0.36f, 1f)
                    : ColMint;
            }
            _ui.ToastBanner.SetActive(true);
            _toastHideAt = Time.unscaledTime + 3.5f;
        }

        public void TickToast()
        {
            if (_toastHideAt > 0f && Time.unscaledTime >= _toastHideAt)
            {
                _toastHideAt = 0f;
                if (IsBuilt && _ui.ToastBanner.activeSelf)
                    _ui.ToastBanner.SetActive(false);
            }
        }

        public void HideAllHud()
        {
            if (!IsBuilt) return;
            _ui.PromptBanner.SetActive(false);
            _ui.InspectPanel.SetActive(false);
            _ui.CameraHintBar.SetActive(false);
            _ui.TestHudPanel.SetActive(false);
            _ui.ToastBanner.SetActive(false);
        }

        public void Dispose()
        {
            if (_ui != null && _ui.RootObj != null)
            {
                Object.Destroy(_ui.RootObj);
                _ui = null;
            }
        }
    }
}
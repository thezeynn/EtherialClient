using System;
using System.Collections.Generic;
using System.Globalization;
using AtelierClothingClient.DealershipSystem.Core;
using AtelierClothingClient.MapSystem.Core;
using AtelierClothingClient.RPSystem.Character;
using AtelierClothingClient.RPSystem.Core;
using AtelierClothingClient.RPSystem.Identity;
using AtelierClothingClient.RPSystem.UI;
using SDG.Unturned;
using UnityEngine;

namespace AtelierClothingClient.RPSystem.Bank
{
    public class BankClientController : MonoBehaviour
    {
        public static bool IsBankOpen { get; private set; }

        private const int HistoryPageSize = 7;
        private const int RecipientPageSize = 5;
        private static readonly decimal[] LoanPackages = { 5000m, 10000m, 25000m, 50000m };

        private RpVirtualBridge _bridge;
        private RpTextureFactory _tex;
        private BankUIReferences _ui;
        private readonly BankAccountSnapshot _snap = new BankAccountSnapshot();

        private int _activeTab;
        private decimal _txAmount = 1000m;
        private string _transferTargetQuery = "";
        private string _transferTargetLabel = "Seçilmedi";
        private decimal _transferAmount;
        private string _transferNote = "";
        private int _historyFilter;
        private int _historyPage;
        private int _recipientPage;
        private int _selectedLoanPkg = 1;

        private bool _syncingInputs;
        private float _toastHideAt;
        private float _nextActionAt;

        private void Awake()
        {
            _tex = new RpTextureFactory();
            _bridge = new RpVirtualBridge(25410, "_AtelierBankVirtualBridge", "Bridge_Bank_S2C", "Bridge_Bank_C2S", true, 1.15f);
            _bridge.OnPacketReceived += HandleServerPacket;
        }

        private void OnDisable()
        {
            CloseBank(notifyServer: false, restoreCursor: false);
        }

        private void OnDestroy()
        {
            CloseBank(notifyServer: false, restoreCursor: false);
            if (_ui != null && _ui.RootObj != null)
            {
                Destroy(_ui.RootObj);
                _ui = null;
            }
            _tex?.Dispose();
        }

        private void Update()
        {
            Player lp = Player.LocalPlayer;
            if (lp == null || !Level.isLoaded)
            {
                if (IsBankOpen) CloseBank(notifyServer: false, restoreCursor: false);
                _bridge.Reset();
                return;
            }

            if (lp.life != null && lp.life.isDead)
            {
                if (IsBankOpen) CloseBank(notifyServer: true, restoreCursor: true);
                return;
            }

            _bridge.Poll();

            if (!IsBankOpen) return;

            if (_toastHideAt > 0f && Time.unscaledTime >= _toastHideAt)
            {
                _toastHideAt = 0f;
                if (_ui != null && _ui.ToastObj != null)
                    _ui.ToastObj.SetActive(false);
            }

            if (RpUiReflectionHelper.GetKeyDown(KeyCode.Escape))
            {
                CloseBank(notifyServer: true, restoreCursor: true);
                return;
            }

            RpUiReflectionHelper.SetModalFlags(lp, true);
            RpUiReflectionHelper.SetGameCursorShown(true);
        }

        private void LateUpdate()
        {
            if (IsBankOpen)
                RpUiReflectionHelper.SetGameCursorShown(true);
        }

        private void HandleServerPacket(string body)
        {
            if (string.IsNullOrEmpty(body)) return;

            if (body == "CLOSE")
            {
                CloseBank(notifyServer: false, restoreCursor: true);
                return;
            }

            if (body == "TR_OK")
            {
                _transferAmount = 0m;
                _transferNote = "";
                _syncingInputs = true;
                if (_ui != null)
                {
                    if (_ui.InputTransferAmount != null) _ui.InputTransferAmount.text = "";
                    if (_ui.InputTransferNote != null) _ui.InputTransferNote.text = "";
                }
                _syncingInputs = false;
                if (IsBankOpen) RefreshTransferTab();
                return;
            }

            if (body.StartsWith("TOAST|"))
            {
                string[] p = body.Split('|');
                if (p.Length >= 3)
                {
                    int.TryParse(p[1], out int lvl);
                    ShowToast(RpVirtualBridge.DecodeB64(p[2]), lvl);
                }
                return;
            }

            if (body.StartsWith("OPEN\n") || body.StartsWith("SYNC\n"))
            {
                bool isOpenPacket = body.StartsWith("OPEN\n");
                ParseSnapshot(body);

                if (isOpenPacket)
                    OpenBank();
                else if (IsBankOpen)
                    RefreshAllViews();
            }
        }

        private void ParseSnapshot(string payload)
        {
            _snap.OnlineRecipients.Clear();
            _snap.Transactions.Clear();

            string[] lines = payload.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string[] p = lines[i].Split('|');
                if (p.Length == 0) continue;

                if (p[0] == "ACC" && p.Length >= 17)
                {
                    _snap.FullName = RpVirtualBridge.DecodeB64(p[1]);
                    _snap.Iban = RpVirtualBridge.DecodeB64(p[2]);
                    _snap.Job = RpVirtualBridge.DecodeB64(p[3]);
                    decimal.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out _snap.Bank);
                    decimal.TryParse(p[5], NumberStyles.Float, CultureInfo.InvariantCulture, out _snap.Cash);
                    int.TryParse(p[6], out _snap.CreditScore);
                    decimal.TryParse(p[7], NumberStyles.Float, CultureInfo.InvariantCulture, out _snap.DailyTransferUsed);
                    decimal.TryParse(p[8], NumberStyles.Float, CultureInfo.InvariantCulture, out _snap.DailyTransferLimit);
                    decimal.TryParse(p[9], NumberStyles.Float, CultureInfo.InvariantCulture, out _snap.TransferFeeRate);
                    decimal.TryParse(p[10], NumberStyles.Float, CultureInfo.InvariantCulture, out _snap.Salary);
                    int.TryParse(p[11], out _snap.PaydayMinutes);
                    decimal.TryParse(p[12], NumberStyles.Float, CultureInfo.InvariantCulture, out _snap.MinNote);
                    decimal.TryParse(p[13], NumberStyles.Float, CultureInfo.InvariantCulture, out _snap.BaseMaxLoan);
                    decimal.TryParse(p[14], NumberStyles.Float, CultureInfo.InvariantCulture, out _snap.LoanInterestRate);
                    int.TryParse(p[15], out _snap.LoanInstallments);
                    decimal.TryParse(p[16], NumberStyles.Float, CultureInfo.InvariantCulture, out _snap.MaxEligibleLoan);
                }
                else if (p[0] == "LOAN" && p.Length >= 5)
                {
                    _snap.HasActiveLoan = p[1] == "1";
                    decimal.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out _snap.LoanRemainingDebt);
                    decimal.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out _snap.LoanInstallmentAmount);
                    int.TryParse(p[4], out _snap.LoanRemainingInstallments);
                }
                else if (p[0] == "REC" && p.Length >= 5)
                {
                    if (ulong.TryParse(p[1], out ulong sid))
                    {
                        _snap.OnlineRecipients.Add(new BankRecipientDto
                        {
                            SteamId = sid,
                            FullName = RpVirtualBridge.DecodeB64(p[2]),
                            Iban = RpVirtualBridge.DecodeB64(p[3]),
                            Job = RpVirtualBridge.DecodeB64(p[4])
                        });
                    }
                }
                else if (p[0] == "TX" && p.Length >= 7)
                {
                    int.TryParse(p[1], out int type);
                    decimal.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out decimal amt);
                    decimal.TryParse(p[5], NumberStyles.Float, CultureInfo.InvariantCulture, out decimal balAfter);
                    _snap.Transactions.Add(new BankTransactionDto
                    {
                        Type = type,
                        Title = RpVirtualBridge.DecodeB64(p[2]),
                        Description = RpVirtualBridge.DecodeB64(p[3]),
                        Amount = amt,
                        BalanceAfter = balAfter,
                        Timestamp = RpVirtualBridge.DecodeB64(p[6])
                    });
                }
            }
        }

        private void EnsureBuilt()
        {
            if (_ui != null && _ui.RootObj != null) return;
            object font = RpUiReflectionHelper.ResolveBuiltinFont();

            _ui = BankUIBuilder.Build(
                _tex,
                font,
                onClose: () => CloseBank(notifyServer: true, restoreCursor: true),
                onRefresh: () =>
                {
                    if (Time.unscaledTime < _nextActionAt) return;
                    _nextActionAt = Time.unscaledTime + 0.35f;
                    _bridge.SendToServer("REFRESH");
                    ShowToast("Hesap verileri güncellendi.", 0);
                },
                onSwitchTab: SwitchTab,
                onAddTxAmount: amt =>
                {
                    _txAmount = Math.Floor(_txAmount + amt);
                    SyncTxInputText();
                    RefreshTxTab();
                },
                onSetAllCash: () =>
                {
                    _txAmount = Math.Floor(_snap.Cash);
                    SyncTxInputText();
                    RefreshTxTab();
                },
                onSetAllBank: () =>
                {
                    _txAmount = Math.Floor(_snap.Bank);
                    SyncTxInputText();
                    RefreshTxTab();
                },
                onClearTxAmount: () =>
                {
                    _txAmount = 0m;
                    SyncTxInputText();
                    RefreshTxTab();
                },
                onTxInputChanged: raw =>
                {
                    if (_syncingInputs) return;
                    if (decimal.TryParse((raw ?? "").Trim(), out decimal v) && v >= 0m) _txAmount = Math.Floor(v);
                    else if (string.IsNullOrWhiteSpace(raw)) _txAmount = 0m;
                    RefreshTxTab();
                },
                onDeposit: () =>
                {
                    if (Time.unscaledTime < _nextActionAt) return;
                    _nextActionAt = Time.unscaledTime + 0.30f;
                    _bridge.SendToServer($"DEPOSIT|{Math.Floor(_txAmount).ToString(CultureInfo.InvariantCulture)}");
                },
                onWithdraw: () =>
                {
                    if (Time.unscaledTime < _nextActionAt) return;
                    _nextActionAt = Time.unscaledTime + 0.30f;
                    _bridge.SendToServer($"WITHDRAW|{Math.Floor(_txAmount).ToString(CultureInfo.InvariantCulture)}");
                },
                onTransferTargetChanged: raw =>
                {
                    if (_syncingInputs) return;
                    _transferTargetQuery = (raw ?? "").Trim();
                    _transferTargetLabel = string.IsNullOrEmpty(_transferTargetQuery) ? "Seçilmedi" : _transferTargetQuery;
                    RefreshTransferTab();
                },
                onTransferAmountChanged: raw =>
                {
                    if (_syncingInputs) return;
                    if (decimal.TryParse((raw ?? "").Trim(), out decimal v) && v >= 0m) _transferAmount = Math.Floor(v);
                    else if (string.IsNullOrWhiteSpace(raw)) _transferAmount = 0m;
                    RefreshTransferTab();
                },
                onTransferNoteChanged: raw =>
                {
                    if (_syncingInputs) return;
                    string s = (raw ?? "").Trim();
                    _transferNote = s.Length > 40 ? s.Substring(0, 40) : s;
                },
                onAddTransferAmount: amt =>
                {
                    _transferAmount = Math.Floor(_transferAmount + amt);
                    SyncTransferInputs();
                    RefreshTransferTab();
                },
                onClearTransferAmount: () =>
                {
                    _transferAmount = 0m;
                    SyncTransferInputs();
                    RefreshTransferTab();
                },
                onSendTransfer: () =>
                {
                    if (Time.unscaledTime < _nextActionAt) return;
                    _nextActionAt = Time.unscaledTime + 0.35f;
                    _bridge.SendToServer($"TRANSFER|{RpVirtualBridge.EncodeB64(_transferTargetQuery)}|{Math.Floor(_transferAmount).ToString(CultureInfo.InvariantCulture)}|{RpVirtualBridge.EncodeB64(_transferNote)}");
                },
                onRecipientPageDelta: delta =>
                {
                    _recipientPage = Mathf.Max(0, _recipientPage + delta);
                    RefreshTransferTab();
                },
                onSelectRecipient: slotIdx =>
                {
                    int actualIdx = _recipientPage * RecipientPageSize + slotIdx;
                    if (actualIdx >= 0 && actualIdx < _snap.OnlineRecipients.Count)
                    {
                        BankRecipientDto r = _snap.OnlineRecipients[actualIdx];
                        _transferTargetQuery = r.Iban;
                        _transferTargetLabel = $"{r.FullName} ({r.Iban})";
                        _syncingInputs = true;
                        if (_ui.InputTransferTarget != null) _ui.InputTransferTarget.text = r.Iban;
                        _syncingInputs = false;
                        RefreshTransferTab();
                        ShowToast($"Alıcı seçildi: {r.FullName}", 0);
                    }
                },
                onSetHistoryFilter: filter =>
                {
                    _historyFilter = filter;
                    _historyPage = 0;
                    RefreshHistoryTab();
                },
                onHistoryPageDelta: delta =>
                {
                    _historyPage = Mathf.Max(0, _historyPage + delta);
                    RefreshHistoryTab();
                },
                onSelectLoanPkg: idx =>
                {
                    _selectedLoanPkg = Mathf.Clamp(idx, 0, LoanPackages.Length - 1);
                    RefreshLoanTab();
                },
                onApplyLoan: () =>
                {
                    if (Time.unscaledTime < _nextActionAt) return;
                    _nextActionAt = Time.unscaledTime + 0.40f;
                    _bridge.SendToServer($"LOAN_APPLY|{_selectedLoanPkg}");
                },
                onPayLoan: fullPay =>
                {
                    if (Time.unscaledTime < _nextActionAt) return;
                    _nextActionAt = Time.unscaledTime + 0.40f;
                    _bridge.SendToServer($"LOAN_PAY|{(fullPay ? 1 : 0)}");
                });
        }

        private void OpenBank()
        {
            if (IdentityClientController.IsIdentityOpen)
                IdentityClientController.ForceCloseLocal();

            EnsureBuilt();
            IsBankOpen = true;
            _activeTab = 0;
            _txAmount = 1000m;
            _transferAmount = 0m;
            _transferTargetQuery = "";
            _transferTargetLabel = "Seçilmedi";
            _transferNote = "";
            _historyFilter = 0;
            _historyPage = 0;
            _recipientPage = 0;
            _selectedLoanPkg = 1;

            _syncingInputs = true;
            if (_ui.InputAtmAmount != null) _ui.InputAtmAmount.text = "1000";
            if (_ui.InputTransferTarget != null) _ui.InputTransferTarget.text = "";
            if (_ui.InputTransferAmount != null) _ui.InputTransferAmount.text = "";
            if (_ui.InputTransferNote != null) _ui.InputTransferNote.text = "";
            _syncingInputs = false;

            if (_ui.ToastObj != null) _ui.ToastObj.SetActive(false);
            if (_ui.PanelRoot != null) _ui.PanelRoot.SetActive(true);

            SwitchTab(0);
            RefreshAllViews();

            Player lp = Player.LocalPlayer;
            if (lp != null) RpUiReflectionHelper.SetModalFlags(lp, true);
            RpUiReflectionHelper.SetGameCursorShown(true);
        }

        public static void ForceCloseLocal()
        {
            BankClientController inst = FindObjectOfType<BankClientController>();
            if (inst != null && IsBankOpen)
                inst.CloseBank(notifyServer: true, restoreCursor: true);
        }

        private void CloseBank(bool notifyServer, bool restoreCursor)
        {
            if (!IsBankOpen) return;
            IsBankOpen = false;
            _toastHideAt = 0f;

            if (_ui != null)
            {
                if (_ui.PanelRoot != null) _ui.PanelRoot.SetActive(false);
                if (_ui.ToastObj != null) _ui.ToastObj.SetActive(false);
            }

            RpUiReflectionHelper.ClearUiSelection();

            if (notifyServer)
                _bridge.SendToServer("CLOSE");

            Player lp = Player.LocalPlayer;
            if (lp != null)
                RpUiReflectionHelper.SetModalFlags(lp, false);

            if (restoreCursor &&
                !MapClientController.IsMapOpen &&
                !AtelierShopClientController.IsShopSessionActive &&
                !DealershipClientController.IsMenuOpen &&
                !CharCreatorClientController.IsCreatorOpen &&
                !IdentityClientController.IsIdentityOpen &&
                !MapReflectionHelper.IsPauseMenuOpen() &&
                !MapReflectionHelper.IsChatting())
            {
                RpUiReflectionHelper.SetGameCursorShown(false);
            }
        }

        private void SwitchTab(int tab)
        {
            _activeTab = Mathf.Clamp(tab, 0, 4);
            if (_ui == null) return;

            for (int i = 0; i < 5; i++)
            {
                bool active = i == _activeTab;
                if (_ui.Pages[i] != null) _ui.Pages[i].SetActive(active);
                if (_ui.NavLines[i] != null) _ui.NavLines[i].SetActive(active);
                if (_ui.NavBgs[i] != null) _ui.NavBgs[i].color = active ? BankUIBuilder.RNavAktifBg : new Color(0f, 0f, 0f, 0f);
                if (_ui.NavIcons[i] != null) _ui.NavIcons[i].color = active ? BankUIBuilder.RMaviMetin : BankUIBuilder.RNavPasif;
                if (_ui.NavTexts[i] != null) _ui.NavTexts[i].color = active ? BankUIBuilder.RBeyaz : BankUIBuilder.RNavPasif;
            }
        }

        private void SyncTxInputText()
        {
            if (_ui == null || _ui.InputAtmAmount == null) return;
            _syncingInputs = true;
            _ui.InputAtmAmount.text = _txAmount > 0m ? _txAmount.ToString("F0", CultureInfo.InvariantCulture) : "";
            _syncingInputs = false;
        }

        private void SyncTransferInputs()
        {
            if (_ui == null || _ui.InputTransferAmount == null) return;
            _syncingInputs = true;
            _ui.InputTransferAmount.text = _transferAmount > 0m ? _transferAmount.ToString("F0", CultureInfo.InvariantCulture) : "";
            _syncingInputs = false;
        }

        private void RefreshAllViews()
        {
            if (_ui == null) return;

            _ui.TxtTopBalance.text = $"Banka: {_snap.Bank:N0} $";
            _ui.TxtTopCash.text = $"Nakit: {_snap.Cash:N0} $";
            _ui.TxtSidebarOwner.text = _snap.FullName;
            _ui.TxtSidebarIban.text = _snap.Iban;

            RefreshOverviewTab();
            RefreshTxTab();
            RefreshTransferTab();
            RefreshHistoryTab();
            RefreshLoanTab();
        }

        private void RefreshOverviewTab()
        {
            decimal debt = _snap.HasActiveLoan ? _snap.LoanRemainingDebt : 0m;
            decimal netWorth = _snap.Bank + _snap.Cash - debt;

            _ui.TxtHeroTitle.text = $"Hoş Geldin, {_snap.FullName}";
            _ui.TxtHeroSub.text = $"Hesap No: {_snap.Iban}  •  Meslek: {_snap.Job}  •  Kredi Puanı: {_snap.CreditScore}/1000";

            _ui.TxtStatBank.text = $"{_snap.Bank:N0} $";
            _ui.TxtStatBankSub.text = "Vadesiz mevduat hesabı";
            _ui.TxtStatCash.text = $"{_snap.Cash:N0} $";
            _ui.TxtStatCashSub.text = "Envanterinizdeki nakit para";
            _ui.TxtStatNetWorth.text = $"{netWorth:N0} $";
            _ui.TxtStatNetWorthSub.text = "Banka + Nakit - Borç";
            _ui.TxtStatDebt.text = debt > 0m ? $"{debt:N0} $" : "BORÇ YOK";
            _ui.TxtStatDebtSub.text = debt > 0m
                ? $"{_snap.LoanRemainingInstallments} taksit kaldı"
                : $"Kredi Limiti: {_snap.MaxEligibleLoan:N0} $";

            if (_snap.Transactions.Count == 0)
            {
                _ui.TxtRecentLog.text = "• Henüz hesap hareketiniz bulunmuyor.\n• Para yatırarak veya havale yaparak işlem başlatabilirsiniz.";
            }
            else
            {
                int count = Math.Min(6, _snap.Transactions.Count);
                string[] lines = new string[count];
                for (int i = 0; i < count; i++)
                {
                    BankTransactionDto t = _snap.Transactions[i];
                    string sign = t.Amount >= 0m ? "+" : "";
                    lines[i] = $"• [{t.Timestamp}] {t.Title}  ({sign}{t.Amount:N0} $)";
                }
                _ui.TxtRecentLog.text = string.Join("\n", lines);
            }

            decimal remainingLimit = Math.Max(0m, _snap.DailyTransferLimit - _snap.DailyTransferUsed);
            _ui.TxtLimitsInfo.text =
                $"• Günlük Havale Limiti: {remainingLimit:N0} / {_snap.DailyTransferLimit:N0} $\n" +
                $"• Havale Komisyon Oranı: %{_snap.TransferFeeRate * 100m:0.#}\n" +
                $"• Periyodik Maaş: {_snap.Salary:N0} $ (Her {_snap.PaydayMinutes} dk)";
        }

        private void RefreshTxTab()
        {
            if (_ui == null) return;

            _ui.TxtTxBankVal.text = $"{_snap.Bank:N0} $";
            _ui.TxtTxCashVal.text = $"{_snap.Cash:N0} $";
            _ui.TxtTxSelectedAmount.text = $"Seçilen Tutar: {_txAmount:N0} $";

            decimal amt = _txAmount;
            _ui.TxtTxPreviewDetail.text = amt <= 0m
                ? "• Yatırmak veya çekmek istediğiniz tutarı sol taraftan seçin ya da kutucuğa yazın.\n• Hızlı butonlar mevcut tutarın üzerine ekleme yapar."
                : $"• Yatırırsanız -> Banka: {(_snap.Bank + amt):N0} $  |  Nakit: {Math.Max(0m, _snap.Cash - amt):N0} $\n" +
                  $"• Çekerseniz -> Banka: {Math.Max(0m, _snap.Bank - amt):N0} $  |  Nakit: {(_snap.Cash + amt):N0} $\n" +
                  $"• İşlem durumu: {(_snap.Cash >= amt ? "Yatırılabilir" : "Nakit yetersiz")} / {(_snap.Bank >= amt ? "Çekilebilir" : "Banka yetersiz")}\n" +
                  $"• En küçük banknot birimi: {_snap.MinNote:N0} $";
        }

        private void RefreshTransferTab()
        {
            if (_ui == null) return;

            decimal fee = _transferAmount > 0m ? Math.Ceiling(_transferAmount * _snap.TransferFeeRate) : 0m;
            decimal remainingLimit = Math.Max(0m, _snap.DailyTransferLimit - _snap.DailyTransferUsed);

            _ui.TxtTrSelectedTarget.text = $"Alıcı: {_transferTargetLabel}";
            _ui.TxtTrSelectedAmount.text = $"Tutar: {_transferAmount:N0} $  •  Komisyon: {fee:N0} $  •  Toplam: {(_transferAmount + fee):N0} $";
            _ui.TxtTrLimitInfo.text = $"Günlük Kalan Limit: {remainingLimit:N0} / {_snap.DailyTransferLimit:N0} $  •  Komisyon: %{_snap.TransferFeeRate * 100m:0.#}";

            int totalRecs = _snap.OnlineRecipients.Count;
            int totalPages = Math.Max(1, Mathf.CeilToInt(totalRecs / (float)RecipientPageSize));
            _recipientPage = Mathf.Clamp(_recipientPage, 0, totalPages - 1);

            _ui.AliciBosKutusu.SetActive(totalRecs == 0);
            _ui.TxtRecipientPage.text = $"Sayfa {_recipientPage + 1}/{totalPages}";

            for (int i = 0; i < RecipientPageSize; i++)
            {
                int idx = _recipientPage * RecipientPageSize + i;
                bool active = idx < totalRecs;
                _ui.RecipientSlots[i].SetActive(active);
                if (active)
                {
                    BankRecipientDto r = _snap.OnlineRecipients[idx];
                    _ui.RecipientNames[i].text = r.FullName;
                    _ui.RecipientIbans[i].text = $"{r.Iban} • {r.Job}";
                }
            }
        }

        private void RefreshHistoryTab()
        {
            if (_ui == null) return;

            for (int i = 0; i < 3; i++)
            {
                if (_ui.HistFilterActiveLines[i] != null)
                    _ui.HistFilterActiveLines[i].SetActive(i == _historyFilter);
            }

            List<BankTransactionDto> filtered = new List<BankTransactionDto>();
            for (int i = 0; i < _snap.Transactions.Count; i++)
            {
                BankTransactionDto tx = _snap.Transactions[i];
                if (_historyFilter == 1 && tx.Amount < 0m) continue;
                if (_historyFilter == 2 && tx.Amount >= 0m) continue;
                filtered.Add(tx);
            }

            int totalPages = Math.Max(1, Mathf.CeilToInt(filtered.Count / (float)HistoryPageSize));
            _historyPage = Mathf.Clamp(_historyPage, 0, totalPages - 1);

            _ui.TxtHistSummary.text = $"Toplam {filtered.Count} işlem";
            _ui.TxtHistPage.text = $"Sayfa {_historyPage + 1}/{totalPages}";
            _ui.GecmisBosKutusu.SetActive(filtered.Count == 0);

            for (int i = 0; i < HistoryPageSize; i++)
            {
                int idx = _historyPage * HistoryPageSize + i;
                bool active = idx < filtered.Count;
                _ui.HistSlots[i].SetActive(active);
                if (!active) continue;

                BankTransactionDto tx = filtered[idx];
                bool isIncome = tx.Amount >= 0m;

                _ui.HistBadgeBgs[i].color = isIncome ? BankUIBuilder.RYesilKoyu : BankUIBuilder.RKirmiziKoyu;
                _ui.HistBadgeTexts[i].color = isIncome ? BankUIBuilder.RYesilMetin : BankUIBuilder.RKirmiziMetin;
                _ui.HistBadgeTexts[i].text = GetTxTypeLabel(tx.Type);

                _ui.HistTitles[i].text = tx.Title;
                _ui.HistDetails[i].text = tx.Description;
                _ui.HistDates[i].text = tx.Timestamp;
                _ui.HistAmounts[i].color = isIncome ? BankUIBuilder.RYesilMetin : BankUIBuilder.RKirmiziMetin;
                _ui.HistAmounts[i].text = isIncome ? $"+{tx.Amount:N0} $" : $"{tx.Amount:N0} $";
                _ui.HistBalances[i].text = $"Bakiye: {tx.BalanceAfter:N0} $";
            }
        }

        private void RefreshLoanTab()
        {
            if (_ui == null) return;

            for (int i = 0; i < LoanPackages.Length; i++)
            {
                if (_ui.LoanActiveBorders[i] != null)
                    _ui.LoanActiveBorders[i].SetActive(i == _selectedLoanPkg);
            }

            decimal pkg = LoanPackages[_selectedLoanPkg];
            decimal interest = Math.Ceiling(pkg * _snap.LoanInterestRate);
            decimal total = pkg + interest;
            int installments = Math.Max(1, _snap.LoanInstallments);
            decimal installment = Math.Ceiling(total / installments);

            _ui.TxtLoanMaxEligible.text = $"Maksimum Kredi Limiti: {_snap.MaxEligibleLoan:N0} $";
            _ui.TxtLoanInterestInfo.text = $"Faiz Oranı: %{_snap.LoanInterestRate * 100m:0.#}  •  Vade: {installments} Maaş Taksiti";
            _ui.TxtLoanCalcPreview.text =
                $"Seçilen Kredi: {pkg:N0} $\n" +
                $"Faiz Tutarı: +{interest:N0} $  |  Toplam Geri Ödeme: {total:N0} $\n" +
                $"Taksit Planı: {installments} x {installment:N0} $ (Maaşta otomatik kesilir)";

            bool hasLoan = _snap.HasActiveLoan && _snap.LoanRemainingDebt > 0m;
            _ui.TxtLoanActiveStatus.text = hasLoan ? "DURUM: AKTİF KREDİ BORCU VAR" : "DURUM: AKTİF BORÇ YOK";
            _ui.TxtLoanCreditScore.text = $"Kredi Puanı: {_snap.CreditScore} / 1000";
            _ui.TxtLoanRemainingDebt.text = hasLoan ? $"{_snap.LoanRemainingDebt:N0} $" : "0 $";
            _ui.TxtLoanInstallment.text = hasLoan
                ? $"Taksit: {_snap.LoanInstallmentAmount:N0} $  •  Kalan Taksit: {_snap.LoanRemainingInstallments}"
                : "Kredi başvurusu yapabilirsiniz.";
        }

        private void ShowToast(string message, int level)
        {
            if (_ui == null || _ui.ToastObj == null) return;

            Color bgCol;
            Color fgCol;
            BankIconType iconType;
            if (level == 1)
            {
                bgCol = BankUIBuilder.RYesilKoyu;
                fgCol = BankUIBuilder.RYesilMetin;
                iconType = BankIconType.Onay;
            }
            else if (level == 2)
            {
                bgCol = BankUIBuilder.RKirmiziKoyu;
                fgCol = BankUIBuilder.RKirmiziMetin;
                iconType = BankIconType.Kapat;
            }
            else
            {
                bgCol = BankUIBuilder.RCyanKoyu;
                fgCol = BankUIBuilder.RMaviMetin;
                iconType = BankIconType.Bilgi;
            }

            _ui.ToastIconBg.color = bgCol;
            _ui.ToastIcon.sprite = _tex.GetBankIcon(iconType);
            _ui.ToastIcon.color = fgCol;
            _ui.ToastBorder.color = new Color(fgCol.r, fgCol.g, fgCol.b, 0.45f);
            _ui.TxtToast.text = message;

            _ui.ToastObj.SetActive(true);
            _ui.ToastObj.transform.SetAsLastSibling();
            _toastHideAt = Time.unscaledTime + 3.2f;
        }

        private static string GetTxTypeLabel(int type)
        {
            switch (type)
            {
                case 0: return "YATIRMA";
                case 1: return "ÇEKME";
                case 2: return "GELEN";
                case 3: return "HAVALE";
                case 4: return "MAAŞ";
                case 5: return "CEZA";
                case 6: return "KREDİ";
                case 7: return "EMLAK";
                default: return "SİSTEM";
            }
        }
    }
}
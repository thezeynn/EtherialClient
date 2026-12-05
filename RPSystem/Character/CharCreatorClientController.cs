using System;
using System.Text;
using AtelierClothingClient.DealershipSystem.Core;
using AtelierClothingClient.MapSystem.Core;
using AtelierClothingClient.RPSystem.Bank;
using AtelierClothingClient.RPSystem.Core;
using AtelierClothingClient.RPSystem.Identity;
using AtelierClothingClient.RPSystem.UI;
using SDG.Unturned;
using UnityEngine;

namespace AtelierClothingClient.RPSystem.Character
{
    public class CharCreatorClientController : MonoBehaviour
    {
        public static bool IsCreatorOpen { get; private set; }

        private const float DefaultCameraDistance = 3.55f;
        private const float MinCameraDistance = 1.15f;
        private const float MaxCameraDistance = 4.40f;

        private static readonly string[] DefaultQuickPaletteHex =
        {
            "#FAE0CC", "#F0C9AB", "#E0B28F", "#CC9970",
            "#AD7A57", "#8C5E40", "#6B452E", "#472E1F",
            "#141417", "#211915", "#2E2018", "#3D281D",
            "#4F3323", "#613F2B", "#754D34", "#8A5C3E"
        };

        private RpVirtualBridge _bridge;
        private RpTextureFactory _tex;
        private CharStudioRenderer _studioRenderer;
        private CharCreatorClothesBridge _clothesBridge;
        private CharCreatorUIReferences _ui;
        private readonly CharCreatorSessionData _data = new CharCreatorSessionData();

        private GameObject _studioChar;
        private Quaternion _savedThirdLocalRot = Quaternion.identity;
        private int _activeTab;
        private int _activeColorTarget;
        private bool _showStarterClothes = true;
        private bool _syncingInputs;
        private float _nextActionAt;
        private float _nextIntegrityCheckAt;
        private float _nextIntegrityRepairAt;
        private int _consecutiveRepairs;
        private float _savedYaw;

        private float _targetYawOffset;
        private float _currentYawOffset;
        private float _targetDistance = DefaultCameraDistance;
        private float _currentDistance = DefaultCameraDistance;
        private float _targetPitch = 5f;
        private float _currentPitch = 5f;
        private bool _isDraggingPreview;
        private Vector2 _lastMousePos;

        private readonly Vector3[] _panelCorners = new Vector3[4];

        private void Awake()
        {
            _tex = new RpTextureFactory();
            _studioRenderer = new CharStudioRenderer();
            _clothesBridge = new CharCreatorClothesBridge();
            _bridge = new RpVirtualBridge(25411, "_AtelierCharCreatorVirtualBridge", "Bridge_CharCreator_S2C", "Bridge_CharCreator_C2S", true, 0.25f);
            _bridge.OnPacketReceived += HandlePacket;
        }

        private void OnDisable()
        {
            CloseCreator(restoreCursor: false);
        }

        private void OnDestroy()
        {
            CloseCreator(restoreCursor: false);
            _studioRenderer?.Dispose();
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
                if (IsCreatorOpen) CloseCreator(restoreCursor: false);
                _bridge.Reset();
                return;
            }

            _bridge.Poll();

            if (!IsCreatorOpen) return;

            RpUiReflectionHelper.SetVanillaHudVisible(false);
            RpUiReflectionHelper.SetGameCursorShown(true);
            RpUiReflectionHelper.SetPlayerLookAngles(lp.look, _savedYaw, 90f);

            UpdateStudioInput();
        }

        private void LateUpdate()
        {
            if (!IsCreatorOpen) return;

            RpUiReflectionHelper.SetGameCursorShown(true);
            Player lp = Player.LocalPlayer;
            if (lp == null) return;

            if (lp.look != null)
                RpUiReflectionHelper.SetPlayerLookAngles(lp.look, _savedYaw, 90f);

            KeepStudioCharacterSynced(lp);

            if (_studioChar != null && _studioRenderer.IsReady)
            {
                _studioRenderer.EnsureInitialized();
                if (_ui != null && _ui.StudioRawImage != null)
                    _ui.StudioRawImage.texture = _studioRenderer.OutputTexture;

                _studioRenderer.RenderFrame(_currentDistance, _currentPitch);
            }
        }

        private void KeepStudioCharacterSynced(Player lp)
        {
            if (_studioChar == null && lp != null && lp.third != null && _studioRenderer.SceneRoot != null)
            {
                _savedThirdLocalRot = lp.third.localRotation;
                _studioChar = _clothesBridge.CreateStudioCharacter(lp, _studioRenderer.SceneRoot, _savedThirdLocalRot);
                ApplyLocalCharacterAppearance();
            }

            if (_studioChar == null) return;

            if (!_studioChar.activeSelf)
                _studioChar.SetActive(true);

            if (Time.unscaledTime >= _nextIntegrityCheckAt)
            {
                _nextIntegrityCheckAt = Time.unscaledTime + 0.25f;
                if (!_clothesBridge.VerifyStudioIntegrity(_studioChar, _data.HairId, _data.BeardId))
                {
                    if (_consecutiveRepairs < 4 && Time.unscaledTime >= _nextIntegrityRepairAt)
                    {
                        _consecutiveRepairs++;
                        _nextIntegrityRepairAt = Time.unscaledTime + 0.35f;
                        ApplyLocalCharacterAppearance();
                    }
                }
                else
                {
                    _consecutiveRepairs = 0;
                }
            }

            RpUiReflectionHelper.EnsureCharacterIdlePlaying(_studioChar.transform);

            _studioChar.transform.position = CharStudioRenderer.StudioOrigin;
            _studioChar.transform.rotation = Quaternion.Euler(0f, 180f + _currentYawOffset, 0f) * _savedThirdLocalRot;
        }

        private void HandlePacket(string body)
        {
            if (string.IsNullOrEmpty(body)) return;

            ModuleEntry.LogDebug("CharCreator paket alindi: " + (body.Length > 36 ? body.Substring(0, 36) : body));

            if (body == "CLOSE")
            {
                CloseCreator(restoreCursor: true);
                return;
            }

            if (body.StartsWith("CLOSE_APPEAR|"))
            {
                CloseCreator(restoreCursor: true);
                ApplyLiveAppearancePacket(body);
                return;
            }

            if (body.StartsWith("APPEAR|"))
            {
                ApplyLiveAppearancePacket(body);
                return;
            }

            if (body.StartsWith("OPEN|"))
            {
                string[] p = body.Split('|');
                if (p.Length < 15)
                {
                    ModuleEntry.LogDebug($"CharCreator OPEN paket alani eksik: {p.Length}");
                    return;
                }

                _bridge.SendToServer("ACK_OPEN");

                if (IsCreatorOpen) return;

                _data.FirstName = FormatDisplayName(RpVirtualBridge.DecodeB64(p[1]), "Ahmet");
                _data.LastName = FormatDisplayName(RpVirtualBridge.DecodeB64(p[2]), "Demir");
                if (int.TryParse(p[3], out int age)) _data.Age = Mathf.Clamp(age, 18, 65);
                if (byte.TryParse(p[4], out byte face)) _data.FaceId = face;
                if (byte.TryParse(p[5], out byte hair)) _data.HairId = hair;
                if (byte.TryParse(p[6], out byte beard)) _data.BeardId = beard;
                if (!string.IsNullOrEmpty(p[7])) _data.SkinHex = p[7];
                if (!string.IsNullOrEmpty(p[8])) _data.HairHex = p[8];
                if (int.TryParse(p[9], out int maxF)) _data.MaxFace = Mathf.Max(1, maxF);
                if (int.TryParse(p[10], out int maxH)) _data.MaxHair = Mathf.Max(1, maxH);
                if (int.TryParse(p[11], out int maxB)) _data.MaxBeard = Mathf.Max(1, maxB);

                _data.FaceId = (byte)Mathf.Clamp(_data.FaceId, 0, Mathf.Max(0, _data.MaxFace - 1));
                _data.HairId = (byte)Mathf.Clamp(_data.HairId, 0, Mathf.Max(0, _data.MaxHair - 1));
                _data.BeardId = (byte)Mathf.Clamp(_data.BeardId, 0, Mathf.Max(0, _data.MaxBeard - 1));

                _data.SkinPalette.Clear();
                if (!string.IsNullOrEmpty(p[13]))
                {
                    string[] sp = p[13].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    for (int i = 0; i < sp.Length; i++) _data.SkinPalette.Add(sp[i]);
                }

                _data.HairPalette.Clear();
                if (!string.IsNullOrEmpty(p[14]))
                {
                    string[] hp = p[14].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    for (int i = 0; i < hp.Length; i++) _data.HairPalette.Add(hp[i]);
                }

                _data.IsGold = p.Length >= 16 && p[15] == "1";
                if (p.Length >= 17 && ushort.TryParse(p[16], out ushort shirtId)) _data.StarterShirtId = shirtId;
                if (p.Length >= 18 && ushort.TryParse(p[17], out ushort pantsId)) _data.StarterPantsId = pantsId;

                OpenCreator();
            }
        }

        private void ApplyLiveAppearancePacket(string body)
        {
            try
            {
                string[] p = body.Split('|');
                if (p.Length < 8)
                {
                    ModuleEntry.LogDebug($"APPEAR iptal: p.Length={p.Length}, body={body}");
                    return;
                }
                if (!ulong.TryParse(p[1], out ulong targetSteamId))
                {
                    ModuleEntry.LogDebug($"APPEAR iptal: steamId parse edilemedi ({p[1]})");
                    return;
                }
                if (!byte.TryParse(p[2], out byte faceId) ||
                    !byte.TryParse(p[3], out byte hairId) ||
                    !byte.TryParse(p[4], out byte beardId))
                {
                    ModuleEntry.LogDebug($"APPEAR iptal: face/hair/beard parse hatasi ({p[2]}|{p[3]}|{p[4]})");
                    return;
                }

                if (!ColorUtility.TryParseHtmlString(p[5], out Color skinCol))
                    skinCol = new Color(0.88f, 0.70f, 0.56f, 1f);
                if (!ColorUtility.TryParseHtmlString(p[6], out Color hairCol))
                    hairCol = new Color(0.13f, 0.10f, 0.08f, 1f);

                string fullName = RpVirtualBridge.DecodeB64(p[7]);
                bool matched = false;
                int clientCount = Provider.clients != null ? Provider.clients.Count : -1;

                if (Provider.clients != null)
                {
                    for (int i = 0; i < Provider.clients.Count; i++)
                    {
                        SteamPlayer sp = Provider.clients[i];
                        if (ReferenceEquals(sp, null)) continue;
                        if (RpUiReflectionHelper.GetSteamIdUlong(sp) == targetSteamId)
                        {
                            matched = true;
                            _clothesBridge.ApplyLivePlayerAppearance(sp, faceId, hairId, beardId, skinCol, hairCol, fullName);
                            break;
                        }
                    }
                }

                if (!matched && Player.LocalPlayer != null && Player.LocalPlayer.channel != null && !ReferenceEquals(Player.LocalPlayer.channel.owner, null))
                {
                    SteamPlayer localSp = Player.LocalPlayer.channel.owner;
                    if (RpUiReflectionHelper.GetSteamIdUlong(localSp) == targetSteamId)
                    {
                        matched = true;
                        _clothesBridge.ApplyLivePlayerAppearance(localSp, faceId, hairId, beardId, skinCol, hairCol, fullName);
                    }
                }

                ModuleEntry.LogDebug($"APPEAR paketi islendi: target={targetSteamId}, matched={matched}, clients={clientCount}");
            }
            catch (Exception ex)
            {
                ModuleEntry.LogDebug("ApplyLiveAppearancePacket HATA: " + ex);
            }
        }

        private void EnsureBuilt()
        {
            if (_ui != null && _ui.RootObj != null) return;
            object font = RpUiReflectionHelper.ResolveBuiltinFont();

            _ui = CharCreatorUIBuilder.Build(
                _tex,
                font,
                onSwitchTab: SwitchTab,
                onFirstNameChanged: raw =>
                {
                    if (_syncingInputs) return;
                    string clean = FilterLettersOnly(raw);
                    if (clean != raw && _ui.InputFirstName != null)
                    {
                        _syncingInputs = true;
                        _ui.InputFirstName.text = clean;
                        _syncingInputs = false;
                    }
                    _data.FirstName = string.IsNullOrEmpty(clean) ? "Ahmet" : CapitalizeWords(clean);
                    RefreshSummary();
                },
                onLastNameChanged: raw =>
                {
                    if (_syncingInputs) return;
                    string clean = FilterLettersOnly(raw);
                    if (clean != raw && _ui.InputLastName != null)
                    {
                        _syncingInputs = true;
                        _ui.InputLastName.text = clean;
                        _syncingInputs = false;
                    }
                    _data.LastName = string.IsNullOrEmpty(clean) ? "Demir" : CapitalizeWords(clean);
                    RefreshSummary();
                },
                onAgeChanged: raw =>
                {
                    if (_syncingInputs) return;
                    if (int.TryParse(raw, out int parsed))
                        _data.Age = Mathf.Clamp(parsed, 18, 65);
                    RefreshSummary();
                },
                onStepFace: dir =>
                {
                    _data.FaceId = (byte)((_data.FaceId + _data.MaxFace + dir) % _data.MaxFace);
                    _consecutiveRepairs = 0;
                    ApplyLocalCharacterAppearance();
                    RefreshAppearanceAndColors();
                },
                onStepHair: dir =>
                {
                    _data.HairId = (byte)((_data.HairId + _data.MaxHair + dir) % _data.MaxHair);
                    _consecutiveRepairs = 0;
                    ApplyLocalCharacterAppearance();
                    RefreshAppearanceAndColors();
                },
                onStepBeard: dir =>
                {
                    _data.BeardId = (byte)((_data.BeardId + _data.MaxBeard + dir) % _data.MaxBeard);
                    _consecutiveRepairs = 0;
                    ApplyLocalCharacterAppearance();
                    RefreshAppearanceAndColors();
                },
                onSelectColorTarget: target =>
                {
                    _activeColorTarget = target;
                    RefreshAppearanceAndColors();
                },
                onStepColor: dir =>
                {
                    StepActiveColor(dir);
                    _consecutiveRepairs = 0;
                    ApplyLocalCharacterAppearance();
                    RefreshAppearanceAndColors();
                },
                onSelectSwatch: idx =>
                {
                    if (idx < 0 || idx >= 16) return;
                    if (idx < 8)
                    {
                        _activeColorTarget = 0;
                        _data.SkinHex = GetSwatchHex(idx);
                    }
                    else
                    {
                        _activeColorTarget = 1;
                        _data.HairHex = GetSwatchHex(idx);
                    }
                    _consecutiveRepairs = 0;
                    ApplyLocalCharacterAppearance();
                    RefreshAppearanceAndColors();
                },
                onRotateDelta: delta =>
                {
                    _targetYawOffset += delta;
                    RefreshRotateLabel();
                    RpUiReflectionHelper.ClearUiSelection();
                },
                onRotateReset: () =>
                {
                    _targetYawOffset = 0f;
                    _targetDistance = DefaultCameraDistance;
                    _targetPitch = 5f;
                    RefreshRotateLabel();
                    RefreshZoomLabel();
                    RpUiReflectionHelper.ClearUiSelection();
                },
                onSetZoomPreset: dist =>
                {
                    _targetDistance = Mathf.Clamp(dist, MinCameraDistance, MaxCameraDistance);
                    _targetPitch = dist < 1.8f ? 0f : 6f;
                    RefreshZoomLabel();
                    RpUiReflectionHelper.ClearUiSelection();
                },
                onZoomDelta: delta =>
                {
                    _targetDistance = Mathf.Clamp(_targetDistance + delta, MinCameraDistance, MaxCameraDistance);
                    RefreshZoomLabel();
                    RpUiReflectionHelper.ClearUiSelection();
                },
                onToggleClothes: () =>
                {
                    _showStarterClothes = !_showStarterClothes;
                    _consecutiveRepairs = 0;
                    RefreshClothesToggleVisual();
                    ApplyLocalCharacterAppearance();
                    RpUiReflectionHelper.ClearUiSelection();
                },
                onRandomize: () =>
                {
                    RandomizeLocal();
                    _consecutiveRepairs = 0;
                    ApplyLocalCharacterAppearance();
                    RefreshAppearanceAndColors();
                },
                onConfirm: () =>
                {
                    if (Time.unscaledTime < _nextActionAt) return;
                    _nextActionAt = Time.unscaledTime + 0.75f;

                    string fn = FormatDisplayName(_ui.InputFirstName != null ? _ui.InputFirstName.text : _data.FirstName, "Ahmet");
                    string ln = FormatDisplayName(_ui.InputLastName != null ? _ui.InputLastName.text : _data.LastName, "Demir");
                    int age = _data.Age;
                    if (_ui.InputAge != null && int.TryParse(_ui.InputAge.text, out int parsedAge))
                        age = Mathf.Clamp(parsedAge, 18, 65);

                    _data.FirstName = fn;
                    _data.LastName = ln;
                    _data.Age = age;

                    _bridge.SendToServer(
                        $"CONFIRM|{RpVirtualBridge.EncodeB64(fn)}|{RpVirtualBridge.EncodeB64(ln)}|{age}|{_data.FaceId}|{_data.HairId}|{_data.BeardId}|{_data.SkinHex}|{_data.HairHex}");
                });
        }

        private void OpenCreator()
        {
            try
            {
                Player lp = Player.LocalPlayer;
                if (lp == null || lp.look == null) return;

                EnsureBuilt();
                _studioRenderer.EnsureInitialized();

                IsCreatorOpen = true;
                _activeColorTarget = 0;
                _showStarterClothes = true;
                _isDraggingPreview = false;
                _consecutiveRepairs = 0;
                _nextIntegrityCheckAt = 0f;
                _nextIntegrityRepairAt = 0f;
                _savedYaw = lp.look.yaw;
                _savedThirdLocalRot = lp.third != null ? lp.third.localRotation : Quaternion.identity;

                _clothesBridge.DestroyStudioCharacter(_studioChar);
                _studioChar = _clothesBridge.CreateStudioCharacter(lp, _studioRenderer.SceneRoot, _savedThirdLocalRot);

                RpUiReflectionHelper.SetPlayerLookAngles(lp.look, _savedYaw, 90f);
                RpUiReflectionHelper.SetVanillaHudVisible(false);

                _targetYawOffset = 0f;
                _currentYawOffset = 0f;
                _targetDistance = DefaultCameraDistance;
                _currentDistance = DefaultCameraDistance;
                _targetPitch = 5f;
                _currentPitch = 5f;

                _syncingInputs = true;
                if (_ui.InputFirstName != null) _ui.InputFirstName.text = _data.FirstName;
                if (_ui.InputLastName != null) _ui.InputLastName.text = _data.LastName;
                if (_ui.InputAge != null) _ui.InputAge.text = _data.Age.ToString();
                _syncingInputs = false;

                if (_ui.GoldBadgeObj != null) _ui.GoldBadgeObj.SetActive(_data.IsGold);
                if (_ui.StudioRawImage != null) _ui.StudioRawImage.texture = _studioRenderer.OutputTexture;

                ApplyLocalCharacterAppearance();
                KeepStudioCharacterSynced(lp);
                if (_studioChar != null)
                    RpUiReflectionHelper.PlayCharacterIdleAnimation(_studioChar.transform);

                RefreshSwatches();
                SwitchTab(0);
                RefreshAppearanceAndColors();
                RefreshRotateLabel();
                RefreshZoomLabel();
                RefreshClothesToggleVisual();

                if (_ui.StudioBackdropObj != null) _ui.StudioBackdropObj.SetActive(true);
                if (_ui.MainPanel != null) _ui.MainPanel.SetActive(true);
                if (_ui.RotateBar != null) _ui.RotateBar.SetActive(true);
                if (_ui.HintBar != null) _ui.HintBar.SetActive(true);

                RpUiReflectionHelper.SetGameCursorShown(true);
            }
            catch (Exception ex)
            {
                ModuleEntry.LogDebug("CharCreator OpenCreator HATA: " + ex);
            }
        }

        private void CloseCreator(bool restoreCursor)
        {
            if (!IsCreatorOpen) return;
            IsCreatorOpen = false;
            _isDraggingPreview = false;

            if (_ui != null)
            {
                if (_ui.StudioBackdropObj != null) _ui.StudioBackdropObj.SetActive(false);
                if (_ui.MainPanel != null) _ui.MainPanel.SetActive(false);
                if (_ui.RotateBar != null) _ui.RotateBar.SetActive(false);
                if (_ui.HintBar != null) _ui.HintBar.SetActive(false);
                if (_ui.StudioRawImage != null) _ui.StudioRawImage.texture = null;
            }

            _clothesBridge?.DestroyStudioCharacter(_studioChar);
            _studioChar = null;
            _studioRenderer?.ReleaseRenderTarget();

            RpUiReflectionHelper.ClearUiSelection();

            Player lp = Player.LocalPlayer;
            if (lp != null && restoreCursor)
            {
                RpUiReflectionHelper.SetVanillaHudVisible(true);

                if (!MapClientController.IsMapOpen &&
                    !AtelierShopClientController.IsShopSessionActive &&
                    !DealershipClientController.IsMenuOpen &&
                    !BankClientController.IsBankOpen &&
                    !IdentityClientController.IsIdentityOpen &&
                    !MapReflectionHelper.IsPauseMenuOpen() &&
                    !MapReflectionHelper.IsChatting())
                {
                    RpUiReflectionHelper.SetGameCursorShown(false);
                }
            }
        }

        private void ApplyLocalCharacterAppearance()
        {
            if (_studioChar == null) return;

            if (!ColorUtility.TryParseHtmlString(_data.SkinHex, out Color skinCol))
                skinCol = new Color(0.88f, 0.70f, 0.56f, 1f);
            if (!ColorUtility.TryParseHtmlString(_data.HairHex, out Color hairCol))
                hairCol = new Color(0.13f, 0.10f, 0.08f, 1f);

            _clothesBridge.ApplyPreview(
                _studioChar,
                _data.FaceId,
                _data.HairId,
                _data.BeardId,
                skinCol,
                hairCol,
                _showStarterClothes,
                _data.StarterShirtId,
                _data.StarterPantsId);
        }

        private void UpdateStudioInput()
        {
            Vector3 mousePos = RpUiReflectionHelper.GetMousePosition();
            bool overUi = IsCursorOverAnyPanel(mousePos);

            if ((RpUiReflectionHelper.GetMouseButtonDown(0) || RpUiReflectionHelper.GetMouseButtonDown(1)) && !overUi)
            {
                _isDraggingPreview = true;
                _lastMousePos = mousePos;
                RpUiReflectionHelper.ClearUiSelection();
            }

            if (!(RpUiReflectionHelper.GetMouseButton(0) || RpUiReflectionHelper.GetMouseButton(1)))
                _isDraggingPreview = false;

            if (_isDraggingPreview)
            {
                float dx = mousePos.x - _lastMousePos.x;
                float dy = mousePos.y - _lastMousePos.y;
                _lastMousePos = mousePos;

                if (Mathf.Abs(dx) > 0.01f)
                {
                    _targetYawOffset -= dx * 0.45f;
                    RefreshRotateLabel();
                }

                if (Mathf.Abs(dy) > 0.01f)
                    _targetPitch = Mathf.Clamp(_targetPitch - dy * 0.14f, -8f, 22f);
            }

            if (!overUi)
            {
                float scroll = RpUiReflectionHelper.GetMouseScrollDeltaY();
                if (Mathf.Abs(scroll) > 0.001f)
                {
                    _targetDistance = Mathf.Clamp(_targetDistance - scroll * 0.25f, MinCameraDistance, MaxCameraDistance);
                    RefreshZoomLabel();
                }
                else
                {
                    float axisScroll = RpUiReflectionHelper.GetAxis("Mouse ScrollWheel");
                    if (Mathf.Abs(axisScroll) > 0.001f)
                    {
                        _targetDistance = Mathf.Clamp(_targetDistance - axisScroll * 1.4f, MinCameraDistance, MaxCameraDistance);
                        RefreshZoomLabel();
                    }
                }
            }

            float dt = Time.unscaledDeltaTime;
            _currentYawOffset = Mathf.LerpAngle(_currentYawOffset, _targetYawOffset, dt * 15f);
            _currentDistance = Mathf.Lerp(_currentDistance, _targetDistance, dt * 12f);
            _currentPitch = Mathf.Lerp(_currentPitch, _targetPitch, dt * 12f);
        }

        private bool IsCursorOverAnyPanel(Vector3 mousePos)
        {
            return IsMouseInsideRect(_ui?.MainPanelRt, mousePos) ||
                   IsMouseInsideRect(_ui?.ControlBarRt, mousePos);
        }

        private bool IsMouseInsideRect(RectTransform rt, Vector3 mousePos)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) return false;
            rt.GetWorldCorners(_panelCorners);
            return mousePos.x >= _panelCorners[0].x && mousePos.x <= _panelCorners[2].x &&
                   mousePos.y >= _panelCorners[0].y && mousePos.y <= _panelCorners[2].y;
        }

        private void SwitchTab(int tab)
        {
            _activeTab = Mathf.Clamp(tab, 0, 2);
            if (_ui == null) return;

            for (int i = 0; i < 3; i++)
            {
                bool active = i == _activeTab;
                if (_ui.TabPanels[i] != null) _ui.TabPanels[i].SetActive(active);
                if (_ui.TabActiveLines[i] != null) _ui.TabActiveLines[i].SetActive(active);
                if (_ui.TabBgs[i] != null) _ui.TabBgs[i].color = active ? new Color(0.28f, 0.62f, 0.96f, 1f) : new Color(0.102f, 0.120f, 0.168f, 0.96f);
                if (_ui.TabTexts[i] != null) _ui.TabTexts[i].color = active ? new Color(0.05f, 0.08f, 0.14f, 1f) : Color.white;
            }
        }

        private void RefreshSwatches()
        {
            if (_ui == null) return;
            for (int i = 0; i < 16; i++)
            {
                string hex = GetSwatchHex(i);
                ColorUtility.TryParseHtmlString(hex, out Color col);
                if (_ui.SwatchFills[i] != null) _ui.SwatchFills[i].color = col;
            }
        }

        private string GetSwatchHex(int idx)
        {
            if (idx < 8 && _data.SkinPalette.Count > 0)
                return _data.SkinPalette[Mathf.Clamp(idx, 0, _data.SkinPalette.Count - 1)];

            if (idx >= 8 && _data.HairPalette.Count > 0)
            {
                int hIdx = (idx - 8) % _data.HairPalette.Count;
                return _data.HairPalette[hIdx];
            }

            return DefaultQuickPaletteHex[idx];
        }

        private void RefreshAppearanceAndColors()
        {
            if (_ui == null) return;

            _ui.TxtFaceVal.text = $"Yüz #{_data.FaceId}";
            _ui.TxtHairVal.text = _data.HairId == 0 ? "Saç Yok (#0)" : $"Saç #{_data.HairId}";
            _ui.TxtBeardVal.text = _data.BeardId == 0 ? "Sakal Yok (#0)" : $"Sakal #{_data.BeardId}";

            if (_ui.ColorTargetSkinActive != null) _ui.ColorTargetSkinActive.SetActive(_activeColorTarget == 0);
            if (_ui.ColorTargetHairActive != null) _ui.ColorTargetHairActive.SetActive(_activeColorTarget == 1);

            string activeHex = _activeColorTarget == 0 ? _data.SkinHex : _data.HairHex;
            string title = _activeColorTarget == 0 ? "Ten Rengi" : "Saç & Sakal";
            _ui.TxtColorTargetActive.text = $"{title} ({activeHex})";

            for (int i = 0; i < 16; i++)
            {
                string hex = GetSwatchHex(i);
                bool sel = (i < 8 && string.Equals(hex, _data.SkinHex, StringComparison.OrdinalIgnoreCase)) ||
                           (i >= 8 && string.Equals(hex, _data.HairHex, StringComparison.OrdinalIgnoreCase));
                if (_ui.SwatchBorders[i] != null)
                {
                    _ui.SwatchBorders[i].color = sel
                        ? new Color(0.28f, 0.62f, 0.96f, 1f)
                        : new Color(1f, 1f, 1f, 0.14f);
                }
            }

            RefreshSummary();
        }

        private void RefreshSummary()
        {
            if (_ui == null) return;
            _ui.TxtSummaryName.text = $"{_data.FirstName} {_data.LastName}";
            _ui.TxtSummaryMeta.text = $"{_data.Age} Yaş";
            _ui.TxtSummaryAppearance.text = $"Yüz #{_data.FaceId} • Saç #{_data.HairId} • Sakal #{_data.BeardId}";
            _ui.TxtSummaryColors.text = $"Ten: {_data.SkinHex} • Saç: {_data.HairHex}";
        }

        private void RefreshRotateLabel()
        {
            if (_ui != null && _ui.TxtRotateVal != null)
                _ui.TxtRotateVal.text = $"{Mathf.RoundToInt(Mathf.Repeat(_targetYawOffset, 360f))}°";
        }

        private void RefreshZoomLabel()
        {
            if (_ui != null && _ui.TxtZoomVal != null)
                _ui.TxtZoomVal.text = $"{_targetDistance:0.0}m";
        }

        private void RefreshClothesToggleVisual()
        {
            if (_ui == null) return;
            if (_ui.ImgClothesToggleBg != null)
                _ui.ImgClothesToggleBg.color = _showStarterClothes ? new Color(0.28f, 0.62f, 0.96f, 1f) : new Color(0.145f, 0.168f, 0.232f, 1f);
            if (_ui.TxtClothesToggle != null)
            {
                _ui.TxtClothesToggle.color = _showStarterClothes ? new Color(0.05f, 0.08f, 0.14f, 1f) : Color.white;
                _ui.TxtClothesToggle.text = _showStarterClothes ? "KIYAFET: AÇIK" : "KIYAFET: YOK";
            }
        }

        private void StepActiveColor(int direction)
        {
            var pal = _activeColorTarget == 0 ? _data.SkinPalette : _data.HairPalette;
            if (pal.Count == 0)
            {
                int start = _activeColorTarget == 0 ? 0 : 8;
                int cur = 0;
                string curHex = _activeColorTarget == 0 ? _data.SkinHex : _data.HairHex;
                for (int i = 0; i < 8; i++)
                {
                    if (string.Equals(DefaultQuickPaletteHex[start + i], curHex, StringComparison.OrdinalIgnoreCase))
                    { cur = i; break; }
                }
                int next = (cur + direction + 8) % 8;
                if (_activeColorTarget == 0) _data.SkinHex = DefaultQuickPaletteHex[next];
                else _data.HairHex = DefaultQuickPaletteHex[8 + next];
                return;
            }

            string currentHex = _activeColorTarget == 0 ? _data.SkinHex : _data.HairHex;
            int idx = pal.FindIndex(x => string.Equals(x, currentHex, StringComparison.OrdinalIgnoreCase));
            if (idx < 0) idx = 0;
            int nextIdx = (idx + direction + pal.Count) % pal.Count;
            if (_activeColorTarget == 0) _data.SkinHex = pal[nextIdx];
            else _data.HairHex = pal[nextIdx];
        }

        private void RandomizeLocal()
        {
            _data.FaceId = (byte)UnityEngine.Random.Range(0, _data.MaxFace);
            _data.HairId = (byte)UnityEngine.Random.Range(0, _data.MaxHair);
            _data.BeardId = (byte)UnityEngine.Random.Range(0, _data.MaxBeard);

            if (_data.SkinPalette.Count > 0)
                _data.SkinHex = _data.SkinPalette[UnityEngine.Random.Range(0, _data.SkinPalette.Count)];
            else
                _data.SkinHex = DefaultQuickPaletteHex[UnityEngine.Random.Range(0, 8)];

            if (_data.HairPalette.Count > 0)
                _data.HairHex = _data.HairPalette[UnityEngine.Random.Range(0, _data.HairPalette.Count)];
            else
                _data.HairHex = DefaultQuickPaletteHex[UnityEngine.Random.Range(8, 16)];
        }

        private static string FilterLettersOnly(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            StringBuilder sb = new StringBuilder(input.Length);
            bool lastSpace = false;

            string trimmed = input.TrimStart();
            for (int i = 0; i < trimmed.Length; i++)
            {
                char ch = trimmed[i];
                if (char.IsLetter(ch))
                {
                    sb.Append(ch);
                    lastSpace = false;
                }
                else if (ch == ' ' && !lastSpace && sb.Length > 0)
                {
                    sb.Append(' ');
                    lastSpace = true;
                }
            }
            string res = sb.ToString();
            return res.Length > 20 ? res.Substring(0, 20) : res;
        }

        private static string CapitalizeWords(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            string[] parts = raw.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string w = parts[i];
                if (w.Length == 1) parts[i] = w.ToUpper();
                else parts[i] = char.ToUpper(w[0]) + w.Substring(1).ToLower();
            }
            return string.Join(" ", parts);
        }

        private static string FormatDisplayName(string input, string fallback)
        {
            string clean = FilterLettersOnly(input).Trim();
            return string.IsNullOrEmpty(clean) ? fallback : CapitalizeWords(clean);
        }
    }
}
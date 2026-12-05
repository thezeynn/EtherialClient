using System.Collections.Generic;
using System.Globalization;
using AtelierClothingClient.DealershipSystem.UI;
using AtelierClothingClient.MapSystem.Core;
using AtelierClothingClient.RPSystem.Bank;
using AtelierClothingClient.RPSystem.Character;
using AtelierClothingClient.RPSystem.Identity;
using SDG.Unturned;
using UnityEngine;

namespace AtelierClothingClient.DealershipSystem.Core
{
    public class DealershipClientController : MonoBehaviour
    {
        public static bool IsMenuOpen { get; private set; }
        public static bool IsTesting { get; private set; }

        private DealershipDataService _dataService;
        private DealershipTextureFactory _texFactory;
        private DealershipUIController _uiController;

        private ShowroomVehicleDto _focusedVehicle;
        private ShowroomVehicleDto _activeMenuVehicle;
        private readonly List<ColorSwatchOption> _activeSwatches = new List<ColorSwatchOption>();
        private int _selectedSwatchIdx;
        private readonly Dictionary<Material, Color> _paintSnapshot = new Dictionary<Material, Color>();

        // 360° Kamera Durumu
        private EPlayerPerspective _savedPerspective = EPlayerPerspective.FIRST;
        private float _savedYaw;
        private float _savedPitch = 90f;
        private bool _hasSavedCam;
        private Transform _savedCamTr;
        private Vector3 _savedCamLocalPos;
        private Quaternion _savedCamLocalRot;

        private Vector3 _orbitFocusPoint;
        private float _targetOrbitYaw = 35f;
        private float _currentOrbitYaw = 35f;
        private float _targetOrbitPitch = 16f;
        private float _currentOrbitPitch = 16f;
        private float _targetDistance = 5.2f;
        private float _currentDistance = 5.2f;
        private bool _isDraggingOrbit;
        private Vector2 _lastMousePos;
        private readonly Vector3[] _panelCorners = new Vector3[4];

        // Test Sürüşü Durumu
        private bool _awaitingTestStart;
        private float _awaitingTestUntil;
        private float _testStartedAt;
        private string _testingVehicleName = "Test Aracı";
        private float _localTestEndsAt;
        private int _lastShownSec = -1;
        private float _outOfTestCarSince = -1f;

        // Teslimat Parlayan Halka İşareti
        private GameObject _deliveryMarkerObj;
        private Material _deliveryMarkerMat;
        private Mesh _sharedCubeMesh;
        private Vector3 _deliveryMarkerPos;
        private float _deliveryMarkerExpiresAt;

        private float _nextScanAt;
        private float _nextPlateSweepAt;
        private float _nextActionCmdAt;
        private bool _lastMenuNightClosed;

        private void Awake()
        {
            DealershipReflectionHelper.EnsureInitialized();
            _texFactory = new DealershipTextureFactory();
            _dataService = new DealershipDataService();
            _uiController = new DealershipUIController(this, _dataService, _texFactory);

            _dataService.OnVehiclesUpdated += HandleVehiclesUpdated;
            _dataService.OnBalanceUpdated += HandleBalanceUpdated;
            _dataService.OnListingsUpdated += HandleListingsUpdated;
            _dataService.OnTestStarted += HandleServerTestStarted;
            _dataService.OnTestTick += HandleServerTestTick;
            _dataService.OnTestEnded += HandleServerTestEnded;
            _dataService.OnToastReceived += HandleServerToast;
            _dataService.OnVehiclePurchased += HandleVehiclePurchased;
        }

        private void OnEnable()
        {
            Camera.onPreCull += OnCameraPreCull;
            Application.onBeforeRender += OnBeforeRender;
        }

        private void OnDisable()
        {
            Camera.onPreCull -= OnCameraPreCull;
            Application.onBeforeRender -= OnBeforeRender;
            DestroyDeliveryMarker();
            CloseInspectMenu(restoreCursor: false);
            IsMenuOpen = false;
            IsTesting = false;
        }

        private void OnDestroy()
        {
            DestroyDeliveryMarker();
            if (_sharedCubeMesh != null) { Destroy(_sharedCubeMesh); _sharedCubeMesh = null; }
            CloseInspectMenu(restoreCursor: false);
            _uiController?.Dispose();
            _texFactory?.Dispose();
        }

        private void Update()
        {
            Player lp = Player.LocalPlayer;
            if (lp == null || !Level.isLoaded)
            {
                if (IsMenuOpen) CloseInspectMenu(restoreCursor: false);
                if (IsTesting) EndLocalTestState();
                DestroyDeliveryMarker();
                _dataService.Reset();
                _uiController?.HideAllHud();
                return;
            }

            if (lp.life != null && lp.life.isDead)
            {
                if (IsMenuOpen) CloseInspectMenu(restoreCursor: true);
                if (IsTesting) EndLocalTestState();
                _uiController?.HideAllHud();
                return;
            }

            _dataService.PollServerBridge();
            _uiController.TickToast();
            UpdateDeliveryMarker(lp);

            if (Time.unscaledTime >= _nextPlateSweepAt)
            {
                _nextPlateSweepAt = Time.unscaledTime + 0.55f;
                SweepNearbyVehiclePlateColliders(lp);
            }

            bool otherUiBlocking = MapClientController.IsMapOpen
                                || AtelierShopClientController.IsShopSessionActive
                                || BankClientController.IsBankOpen
                                || CharCreatorClientController.IsCreatorOpen
                                || IdentityClientController.IsIdentityOpen
                                || MapReflectionHelper.IsPauseMenuOpen()
                                || MapReflectionHelper.IsVanillaDashboardActive();

            if (otherUiBlocking)
            {
                if (IsMenuOpen) CloseInspectMenu(restoreCursor: false);
                _uiController.SetPromptVisible(false, null);
                _uiController.SetTestHudVisible(false);
                return;
            }

            InteractableVehicle currentVeh = lp.movement != null ? lp.movement.getVehicle() : null;

            if (_awaitingTestStart && !IsTesting)
            {
                if (currentVeh != null)
                {
                    IsTesting = true;
                    _awaitingTestStart = false;
                    _testStartedAt = Time.unscaledTime;
                    _localTestEndsAt = Time.realtimeSinceStartup + _dataService.TestDriveDurationSeconds;
                    _lastShownSec = -1;
                }
                else if (Time.unscaledTime > _awaitingTestUntil)
                {
                    _awaitingTestStart = false;
                }
            }

            if (IsTesting)
            {
                _uiController.SetPromptVisible(false, null);
                if (IsMenuOpen) CloseInspectMenu(restoreCursor: true);

                bool inCar = currentVeh != null;
                _uiController.SetTestHudVisible(inCar);

                if (inCar)
                {
                    _outOfTestCarSince = -1f;
                    int remSec = Mathf.Max(0, Mathf.CeilToInt(_localTestEndsAt - Time.realtimeSinceStartup));
                    if (remSec != _lastShownSec)
                    {
                        _lastShownSec = remSec;
                        _uiController.UpdateTestHud(_testingVehicleName, remSec);
                    }

                    if (!MapReflectionHelper.IsChatting() &&
                        !MapReflectionHelper.IsUiInputFocused() &&
                        Time.unscaledTime >= _testStartedAt + 0.6f &&
                        Time.unscaledTime >= _nextActionCmdAt &&
                        DealershipReflectionHelper.GetKeyDown(KeyCode.F))
                    {
                        RequestFinishTestDrive();
                    }
                }
                else
                {
                    if (_outOfTestCarSince < 0f) _outOfTestCarSince = Time.unscaledTime;
                    if (Time.unscaledTime - _outOfTestCarSince >= 2.0f || Time.realtimeSinceStartup > _localTestEndsAt + 1.5f)
                        EndLocalTestState();
                }
                return;
            }

            _uiController.SetTestHudVisible(false);

            if (IsMenuOpen)
            {
                if (DealershipReflectionHelper.GetKeyDown(KeyCode.Escape))
                {
                    CloseInspectMenu(restoreCursor: true);
                    return;
                }

                DealershipReflectionHelper.SetVanillaHudVisible(false);
                DealershipReflectionHelper.SetModalFlags(lp, true);
                DealershipReflectionHelper.SetGameCursorShown(true);
                DealershipReflectionHelper.SetPlayerLookAngles(lp.look, _savedYaw, 90f);

                if (_activeMenuVehicle != null && !_activeMenuVehicle.IsP2PMode)
                {
                    bool closedNow = _dataService.CloseAtNight && DealershipReflectionHelper.IsNighttime();
                    if (closedNow != _lastMenuNightClosed)
                    {
                        _lastMenuNightClosed = closedNow;
                        _uiController.ShowInspectPanel(_activeMenuVehicle, _activeSwatches, _selectedSwatchIdx);
                    }
                }

                UpdateCameraInput(lp);
                return;
            }

            if (currentVeh != null || MapReflectionHelper.IsChatting())
            {
                _uiController.SetPromptVisible(false, null);
                return;
            }

            if (Time.unscaledTime >= _nextScanAt)
            {
                _nextScanAt = Time.unscaledTime + 0.12f;

                ShowroomVehicleDto target = null;
                if (!_dataService.HasBridgeConnected || _dataService.IsInDealershipZone)
                    target = FindTargetShowroomVehicle(lp);

                if (target == null)
                    target = FindTargetP2PVehicle(lp);

                _focusedVehicle = target;
                _uiController.SetPromptVisible(_focusedVehicle != null, _focusedVehicle);
            }

            if (_focusedVehicle != null && Time.unscaledTime >= _nextActionCmdAt)
            {
                if (!_focusedVehicle.IsP2PMode && DealershipReflectionHelper.GetKeyDown(KeyCode.F))
                    OpenInspectMenu(_focusedVehicle);
                else if (_focusedVehicle.IsP2PMode && DealershipReflectionHelper.GetKeyDown(KeyCode.K))
                    OpenInspectMenu(_focusedVehicle);
            }
        }

        private void LateUpdate()
        {
            if (!IsMenuOpen)
            {
                if (!IsTesting &&
                    !MapClientController.IsMapOpen &&
                    !AtelierShopClientController.IsShopSessionActive &&
                    !BankClientController.IsBankOpen &&
                    !CharCreatorClientController.IsCreatorOpen &&
                    !IdentityClientController.IsIdentityOpen)
                {
                    DealershipReflectionHelper.CenterVehicleVanillaHint();
                }
                return;
            }

            DealershipReflectionHelper.SetGameCursorShown(true);
            Player lp = Player.LocalPlayer;
            if (lp != null && lp.look != null)
                DealershipReflectionHelper.SetPlayerLookAngles(lp.look, _savedYaw, 90f);

            Camera cam = GetTargetCamera();
            if (cam != null) ApplyCameraTransform(cam);
        }

        private void OnBeforeRender()
        {
            if (!IsMenuOpen) return;
            Camera cam = GetTargetCamera();
            if (cam != null) ApplyCameraTransform(cam);
        }

        private void OnCameraPreCull(Camera cam)
        {
            if (!IsMenuOpen) return;
            Camera mainCam = GetTargetCamera();
            if (mainCam != null && cam == mainCam)
                ApplyCameraTransform(cam);
        }

        private void SweepNearbyVehiclePlateColliders(Player lp)
        {
            ushort plateId = _dataService.LicensePlateItemId;
            if (plateId == 0 || VehicleManager.vehicles == null) return;

            Vector3 pPos = lp.transform.position;
            const float maxSq = 24f * 24f;
            List<InteractableVehicle> list = VehicleManager.vehicles;

            for (int i = 0; i < list.Count; i++)
            {
                InteractableVehicle v = list[i];
                if (v == null || v.isDead || v.isExploded) continue;
                if ((v.transform.position - pPos).sqrMagnitude <= maxSq)
                    DealershipReflectionHelper.DisablePlateCollidersOnVehicle(v, plateId);
            }
        }

        private void UpdateCameraInput(Player lp)
        {
            if (lp.look != null && lp.look.perspective != EPlayerPerspective.THIRD)
                DealershipReflectionHelper.SetPerspectiveRaw(lp, EPlayerPerspective.THIRD);

            Vector3 mousePos = DealershipReflectionHelper.GetMousePosition();
            bool overPanel = IsCursorOverInspectPanel(mousePos);

            if (DealershipReflectionHelper.GetMouseButtonDown(1) && !overPanel)
            {
                _isDraggingOrbit = true;
                _lastMousePos = mousePos;
            }
            if (!DealershipReflectionHelper.GetMouseButton(1))
                _isDraggingOrbit = false;

            if (_isDraggingOrbit)
            {
                float dx = mousePos.x - _lastMousePos.x;
                float dy = mousePos.y - _lastMousePos.y;
                _lastMousePos = mousePos;

                _targetOrbitYaw += Mathf.Abs(dx) > 0.01f ? dx * 0.42f : DealershipReflectionHelper.GetAxis("Mouse X") * 4.5f;
                _targetOrbitPitch = Mathf.Clamp(_targetOrbitPitch - (Mathf.Abs(dy) > 0.01f ? dy * 0.28f : 0f), 6f, 44f);
            }

            if (!overPanel)
            {
                float scroll = DealershipReflectionHelper.GetMouseScrollDeltaY();
                if (Mathf.Abs(scroll) > 0.001f)
                    _targetDistance = Mathf.Clamp(_targetDistance - scroll * 0.45f, 2.5f, 9.5f);
            }

            float dt = Time.unscaledDeltaTime;
            _currentOrbitYaw = Mathf.LerpAngle(_currentOrbitYaw, _targetOrbitYaw, dt * 13f);
            _currentOrbitPitch = Mathf.Lerp(_currentOrbitPitch, _targetOrbitPitch, dt * 13f);
            _currentDistance = Mathf.Lerp(_currentDistance, _targetDistance, dt * 12f);
        }

        private void ApplyCameraTransform(Camera cam)
        {
            if (cam == null) return;
            Quaternion rot = Quaternion.Euler(_currentOrbitPitch, _currentOrbitYaw, 0f);
            Vector3 camOffset = rot * new Vector3(0f, 0f, -_currentDistance);
            cam.transform.position = _orbitFocusPoint + camOffset;
            cam.transform.LookAt(_orbitFocusPoint);
        }

        private bool IsCursorOverInspectPanel(Vector3 mousePos)
        {
            RectTransform rt = _uiController?.InspectPanelRt;
            if (rt == null || !rt.gameObject.activeInHierarchy) return false;
            rt.GetWorldCorners(_panelCorners);
            return mousePos.x >= _panelCorners[0].x && mousePos.x <= _panelCorners[2].x &&
                   mousePos.y >= _panelCorners[0].y && mousePos.y <= _panelCorners[2].y;
        }

        private Camera GetTargetCamera()
        {
            if (MainCamera.instance != null) return MainCamera.instance;
            if (Player.LocalPlayer != null && Player.LocalPlayer.look != null && Player.LocalPlayer.look.characterCamera != null)
                return Player.LocalPlayer.look.characterCamera;
            return Camera.main;
        }

        private ShowroomVehicleDto FindTargetShowroomVehicle(Player lp)
        {
            InteractableVehicle aimed = DealershipReflectionHelper.RaycastAimedVehicle(lp, 7.5f);
            if (aimed != null)
            {
                ShowroomVehicleDto dto = MatchOrBuildShowroomDto(aimed);
                if (dto != null) return dto;
            }

            Vector3 pPos = lp.transform.position;
            ShowroomVehicleDto best = null;
            float bestSq = 3.6f * 3.6f;

            if (_dataService.VehiclesByInstance.Count > 0)
            {
                foreach (var kv in _dataService.VehiclesByInstance)
                {
                    float sq = (kv.Value.Position - pPos).sqrMagnitude;
                    if (sq < bestSq)
                    {
                        bestSq = sq;
                        best = kv.Value;
                    }
                }
                if (best != null && best.LiveVehicle == null)
                    best.LiveVehicle = FindLiveVehicleByInstance(best.InstanceId);
                return best;
            }

            List<InteractableVehicle> list = VehicleManager.vehicles;
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    InteractableVehicle v = list[i];
                    if (!DealershipReflectionHelper.IsShowroomCandidate(v)) continue;
                    float sq = (v.transform.position - pPos).sqrMagnitude;
                    if (sq < bestSq)
                    {
                        bestSq = sq;
                        best = BuildLocalDto(v);
                    }
                }
            }

            return best;
        }

        private ShowroomVehicleDto FindTargetP2PVehicle(Player lp)
        {
            if (_dataService.MyOwnedVehicleIds.Count == 0 && _dataService.ForSaleByInstance.Count == 0)
                return null;

            InteractableVehicle aimed = DealershipReflectionHelper.RaycastAimedVehicle(lp, 7.5f);
            if (aimed != null)
            {
                ShowroomVehicleDto dto = TryBuildP2PDto(aimed);
                if (dto != null) return dto;
            }

            Vector3 pPos = lp.transform.position;
            InteractableVehicle bestVeh = null;
            float bestSq = 4.0f * 4.0f;

            List<InteractableVehicle> list = VehicleManager.vehicles;
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    InteractableVehicle v = list[i];
                    if (v == null || v.isDead || v.isExploded) continue;
                    if (!_dataService.MyOwnedVehicleIds.Contains(v.instanceID) && !_dataService.ForSaleByInstance.ContainsKey(v.instanceID))
                        continue;

                    float sq = (v.transform.position - pPos).sqrMagnitude;
                    if (sq < bestSq)
                    {
                        bestSq = sq;
                        bestVeh = v;
                    }
                }
            }

            return bestVeh != null ? TryBuildP2PDto(bestVeh) : null;
        }

        private ShowroomVehicleDto TryBuildP2PDto(InteractableVehicle v)
        {
            if (v == null || v.isDead || v.isExploded) return null;
            bool isMine = _dataService.MyOwnedVehicleIds.Contains(v.instanceID);
            bool isListed = _dataService.ForSaleByInstance.TryGetValue(v.instanceID, out PlayerSaleListingDto listing);
            if (!isMine && !isListed) return null;

            DealershipReflectionHelper.ReadVehicleAssetMetrics(v.asset, out float spd, out ushort fuel, out byte tx, out byte ty);
            string plate = isListed && !string.IsNullOrWhiteSpace(listing.LicensePlate)
                ? listing.LicensePlate
                : ReadVehiclePlateText(v);

            return new ShowroomVehicleDto
            {
                InstanceId = v.instanceID,
                VehicleId = v.asset != null ? v.asset.id : (ushort)0,
                Name = v.asset != null ? v.asset.vehicleName : $"Araç #{v.instanceID}",
                Category = isMine ? "ARACIM" : "2. EL SATILIK",
                Price = isListed ? listing.Price : 0m,
                HasServerPrice = isListed,
                MaxSpeedKmh = spd,
                FuelMax = fuel,
                SeatCount = v.passengers != null ? (byte)v.passengers.Length : (byte)1,
                TrunkCols = tx,
                TrunkRows = ty,
                Position = v.transform.position,
                LiveVehicle = v,
                IsP2PMode = true,
                IsP2PSellerOwned = isMine,
                IsP2PListed = isListed,
                P2PSellerName = isListed ? listing.SellerName : "",
                P2PLicensePlate = plate
            };
        }

        private string ReadVehiclePlateText(InteractableVehicle v)
        {
            try
            {
                InteractableSign[] signs = v.GetComponentsInChildren<InteractableSign>(true);
                if (signs != null)
                {
                    for (int i = 0; i < signs.Length; i++)
                    {
                        if (signs[i] != null && !string.IsNullOrWhiteSpace(signs[i].text))
                            return signs[i].text.Trim();
                    }
                }
            }
            catch { }
            return "TESCİLLİ";
        }

        private static InteractableVehicle FindLiveVehicleByInstance(uint instId)
        {
            List<InteractableVehicle> list = VehicleManager.vehicles;
            if (list == null) return null;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && list[i].instanceID == instId) return list[i];
            return null;
        }

        private ShowroomVehicleDto MatchOrBuildShowroomDto(InteractableVehicle veh)
        {
            if (veh == null) return null;
            if (_dataService.VehiclesByInstance.TryGetValue(veh.instanceID, out ShowroomVehicleDto dto))
            {
                dto.LiveVehicle = veh;
                return dto;
            }
            if (!_dataService.HasBridgeConnected && DealershipReflectionHelper.IsShowroomCandidate(veh))
                return BuildLocalDto(veh);
            return null;
        }

        private static ShowroomVehicleDto BuildLocalDto(InteractableVehicle v)
        {
            DealershipReflectionHelper.ReadVehicleAssetMetrics(v.asset, out float spd, out ushort fuel, out byte tx, out byte ty);
            return new ShowroomVehicleDto
            {
                InstanceId = v.instanceID,
                VehicleId = v.asset != null ? v.asset.id : (ushort)0,
                Name = v.asset != null ? v.asset.vehicleName : $"Araç #{v.instanceID}",
                Category = "Vitrin",
                Price = 0m,
                HasServerPrice = false,
                MaxSpeedKmh = spd,
                FuelMax = fuel,
                SeatCount = v.passengers != null ? (byte)v.passengers.Length : (byte)1,
                TrunkCols = tx,
                TrunkRows = ty,
                Position = v.transform.position,
                LiveVehicle = v
            };
        }

        public void OpenInspectMenu(ShowroomVehicleDto dto)
        {
            Player lp = Player.LocalPlayer;
            if (dto == null || lp == null || lp.look == null) return;

            if (dto.LiveVehicle == null)
                dto.LiveVehicle = FindLiveVehicleByInstance(dto.InstanceId);

            _activeMenuVehicle = dto;
            if (dto.IsP2PMode) _activeSwatches.Clear();
            else BuildSwatchesForVehicle(dto);
            _selectedSwatchIdx = 0;

            if (!IsMenuOpen)
            {
                IsMenuOpen = true;
                _savedPerspective = lp.look.perspective;
                _savedYaw = lp.look.yaw;
                _savedPitch = lp.look.pitch;

                DealershipReflectionHelper.SetPlayerLookAngles(lp.look, _savedYaw, 90f);
                DealershipReflectionHelper.SetPerspectiveRaw(lp, EPlayerPerspective.THIRD);
                DealershipReflectionHelper.SetVanillaHudVisible(false);

                Camera cam = GetTargetCamera();
                if (cam != null)
                {
                    _savedCamTr = cam.transform;
                    _savedCamLocalPos = cam.transform.localPosition;
                    _savedCamLocalRot = cam.transform.localRotation;
                    _hasSavedCam = true;
                }
                else _hasSavedCam = false;
            }

            if (dto.LiveVehicle != null)
            {
                Bounds b = DealershipReflectionHelper.GetVehicleBounds(dto.LiveVehicle);
                _orbitFocusPoint = b.center + Vector3.up * 0.15f;
                float radius = Mathf.Max(1.6f, b.extents.magnitude);
                _targetDistance = Mathf.Clamp(radius * 2.15f, 4.0f, 7.5f);
                _currentDistance = _targetDistance;

                float vehYaw = dto.LiveVehicle.transform.eulerAngles.y;
                _targetOrbitYaw = vehYaw + 145f;
                _currentOrbitYaw = _targetOrbitYaw;
                _targetOrbitPitch = 16f;
                _currentOrbitPitch = 16f;

                if (!dto.IsP2PMode)
                    DealershipReflectionHelper.SnapshotPaintMaterials(dto.LiveVehicle, _paintSnapshot);
                else
                    _paintSnapshot.Clear();
            }
            else
            {
                _orbitFocusPoint = dto.Position + Vector3.up * 1.0f;
            }

            _lastMenuNightClosed = _dataService.CloseAtNight && DealershipReflectionHelper.IsNighttime();
            _uiController.EnsureBuilt();
            _uiController.ResetCustomPlateSelection();
            _uiController.SetPromptVisible(false, null);
            _uiController.ShowInspectPanel(dto, _activeSwatches, _selectedSwatchIdx);

            DealershipReflectionHelper.SetModalFlags(lp, true);
            DealershipReflectionHelper.SetGameCursorShown(true);
        }

        private void BuildSwatchesForVehicle(ShowroomVehicleDto dto)
        {
            _activeSwatches.Clear();

            if (dto.Variants.Count > 0)
            {
                _activeSwatches.Add(new ColorSwatchOption
                {
                    Label = "Standart",
                    ColorHex = "-",
                    SwatchColor = new Color32(200, 206, 218, 255),
                    VariantVehicleId = dto.VehicleId,
                    IsReset = true
                });

                for (int i = 0; i < dto.Variants.Count && _activeSwatches.Count < 8; i++)
                {
                    VehicleColorVariantDto v = dto.Variants[i];
                    DealershipReflectionHelper.TryParseHexColor(v.ColorHex, out Color32 col);
                    _activeSwatches.Add(new ColorSwatchOption
                    {
                        Label = string.IsNullOrWhiteSpace(v.Name) ? $"Varyant {i + 1}" : v.Name,
                        ColorHex = v.ColorHex,
                        SwatchColor = col,
                        VariantVehicleId = v.VehicleId,
                        IsReset = false
                    });
                }
                return;
            }

            if (dto.LiveVehicle != null && DealershipReflectionHelper.IsVehiclePaintable(dto.LiveVehicle))
            {
                _activeSwatches.Add(new ColorSwatchOption { Label = "Orijinal", ColorHex = "-", SwatchColor = new Color32(190, 198, 210, 255), IsReset = true });
                _activeSwatches.Add(new ColorSwatchOption { Label = "Mat Siyah", ColorHex = "#181A1F", SwatchColor = new Color32(24, 26, 31, 255) });
                _activeSwatches.Add(new ColorSwatchOption { Label = "İnci Beyazı", ColorHex = "#F0F3F8", SwatchColor = new Color32(240, 243, 248, 255) });
                _activeSwatches.Add(new ColorSwatchOption { Label = "Yarış Kırmızısı", ColorHex = "#D9262E", SwatchColor = new Color32(217, 38, 46, 255) });
                _activeSwatches.Add(new ColorSwatchOption { Label = "Gece Mavisi", ColorHex = "#1E5FD9", SwatchColor = new Color32(30, 95, 217, 255) });
                _activeSwatches.Add(new ColorSwatchOption { Label = "Zümrüt Yeşili", ColorHex = "#1EAD5C", SwatchColor = new Color32(30, 173, 92, 255) });
                _activeSwatches.Add(new ColorSwatchOption { Label = "Altın Sarısı", ColorHex = "#EBB328", SwatchColor = new Color32(235, 179, 40, 255) });
                _activeSwatches.Add(new ColorSwatchOption { Label = "Asil Mor", ColorHex = "#8C38E6", SwatchColor = new Color32(140, 56, 230, 255) });
            }
        }

        public void SelectColorSwatch(int index)
        {
            if (index < 0 || index >= _activeSwatches.Count) return;
            _selectedSwatchIdx = index;
            ColorSwatchOption opt = _activeSwatches[index];

            if (_paintSnapshot.Count > 0)
            {
                if (opt.IsReset)
                {
                    foreach (var kv in _paintSnapshot)
                        if (kv.Key != null) kv.Key.SetColor("_PaintColor", kv.Value);
                }
                else
                {
                    DealershipReflectionHelper.PreviewPaintColor(_paintSnapshot, opt.SwatchColor);
                }
            }

            _uiController.UpdateSelectedSwatch(_activeSwatches, _selectedSwatchIdx);
        }

        public void CloseInspectMenu(bool restoreCursor)
        {
            if (!IsMenuOpen) return;
            IsMenuOpen = false;
            _isDraggingOrbit = false;
            _activeMenuVehicle = null;
            _activeSwatches.Clear();

            DealershipReflectionHelper.RestorePaintColors(_paintSnapshot);
            _uiController?.HideInspectPanel();
            MapReflectionHelper.ClearUiSelection();

            Player lp = Player.LocalPlayer;
            if (lp != null)
            {
                DealershipReflectionHelper.SetModalFlags(lp, false);

                if (!AtelierShopClientController.IsShopSessionActive &&
                    !BankClientController.IsBankOpen &&
                    !CharCreatorClientController.IsCreatorOpen &&
                    !IdentityClientController.IsIdentityOpen)
                {
                    DealershipReflectionHelper.SetVanillaHudVisible(true);
                }

                if (restoreCursor)
                {
                    if (_hasSavedCam && _savedCamTr != null)
                    {
                        _savedCamTr.localPosition = _savedCamLocalPos;
                        _savedCamTr.localRotation = _savedCamLocalRot;
                    }

                    if (lp.look != null)
                    {
                        DealershipReflectionHelper.SetPerspectiveRaw(lp, _savedPerspective);
                        DealershipReflectionHelper.SetPlayerLookAngles(lp.look, _savedYaw, _savedPitch);
                    }

                    if (!MapClientController.IsMapOpen &&
                        !AtelierShopClientController.IsShopSessionActive &&
                        !BankClientController.IsBankOpen &&
                        !CharCreatorClientController.IsCreatorOpen &&
                        !IdentityClientController.IsIdentityOpen)
                    {
                        MapReflectionHelper.EnsureLifeUiOpen();
                        if (!MapReflectionHelper.IsPauseMenuOpen() && !MapReflectionHelper.IsChatting())
                            DealershipReflectionHelper.SetGameCursorShown(false);
                    }
                }
            }

            _hasSavedCam = false;
            _savedCamTr = null;
        }

        public void RequestTestDrive()
        {
            if (_activeMenuVehicle == null || _activeMenuVehicle.IsP2PMode) return;
            if (_dataService.CloseAtNight && DealershipReflectionHelper.IsNighttime())
            {
                _uiController.ShowToast(true, "Galeri akşam saatlerinde kapalıdır! Sabah tekrar bekleriz.");
                return;
            }

            uint id = _activeMenuVehicle.InstanceId;
            _testingVehicleName = _activeMenuVehicle.Name;
            GetSelectedColorPayload(out string hex, out ushort varId);

            _awaitingTestStart = true;
            _awaitingTestUntil = Time.unscaledTime + 3.0f;
            _nextActionCmdAt = Time.unscaledTime + 0.60f;

            CloseInspectMenu(restoreCursor: true);
            if (!_dataService.SendToServer($"TRY|{id}|{hex}|{varId}"))
                ChatManager.sendChat(EChatMode.GLOBAL, $"/galeri deneid {id} {hex} {varId}");
        }

        public void RequestBuyVehicle()
        {
            if (_activeMenuVehicle == null) return;

            if (_activeMenuVehicle.IsP2PMode)
            {
                uint p2pId = _activeMenuVehicle.InstanceId;
                _nextActionCmdAt = Time.unscaledTime + 0.60f;
                CloseInspectMenu(restoreCursor: true);
                _dataService.SendToServer($"BUY_P2P|{p2pId}");
                return;
            }

            if (_dataService.CloseAtNight && DealershipReflectionHelper.IsNighttime())
            {
                _uiController.ShowToast(true, "Galeri akşam saatlerinde kapalıdır! Sabah tekrar bekleriz.");
                return;
            }

            if (!_uiController.TryGetCustomPlateSelection(out bool useCustomPlate, out string plateToken, out string plateErr))
            {
                _uiController.ShowToast(true, plateErr);
                return;
            }

            uint id = _activeMenuVehicle.InstanceId;
            GetSelectedColorPayload(out string hex, out ushort varId);
            _nextActionCmdAt = Time.unscaledTime + 0.60f;

            CloseInspectMenu(restoreCursor: true);

            string packet = useCustomPlate
                ? $"BUY|{id}|{hex}|{varId}|{DealershipDataService.EncodeB64(plateToken)}"
                : $"BUY|{id}|{hex}|{varId}";

            if (!_dataService.SendToServer(packet))
            {
                string chatCmd = useCustomPlate
                    ? $"/galeri satinalid {id} {hex} {varId} {plateToken}"
                    : $"/galeri satinalid {id} {hex} {varId}";
                ChatManager.sendChat(EChatMode.GLOBAL, chatCmd);
            }
        }

        public void RequestListP2PVehicle(string rawPrice)
        {
            if (_activeMenuVehicle == null || !_activeMenuVehicle.IsP2PMode) return;
            string clean = (rawPrice ?? "").Trim().Replace(",", "").Replace(".", "");
            if (!decimal.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal price) || price <= 0m)
            {
                _uiController.ShowToast(true, "Geçerli bir satış fiyatı girin!");
                return;
            }

            uint id = _activeMenuVehicle.InstanceId;
            _nextActionCmdAt = Time.unscaledTime + 0.60f;
            CloseInspectMenu(restoreCursor: true);
            _dataService.SendToServer($"LIST_SALE|{id}|{price.ToString(CultureInfo.InvariantCulture)}");
        }

        public void RequestCancelP2PSale()
        {
            if (_activeMenuVehicle == null || !_activeMenuVehicle.IsP2PMode) return;
            uint id = _activeMenuVehicle.InstanceId;
            _nextActionCmdAt = Time.unscaledTime + 0.60f;
            CloseInspectMenu(restoreCursor: true);
            _dataService.SendToServer($"CANCEL_SALE|{id}");
        }

        private void GetSelectedColorPayload(out string hex, out ushort variantId)
        {
            hex = "-";
            variantId = 0;
            if (_selectedSwatchIdx >= 0 && _selectedSwatchIdx < _activeSwatches.Count)
            {
                ColorSwatchOption opt = _activeSwatches[_selectedSwatchIdx];
                if (opt.VariantVehicleId != 0) variantId = opt.VariantVehicleId;
                else if (!opt.IsReset && !string.IsNullOrEmpty(opt.ColorHex)) hex = opt.ColorHex;
            }
        }

        public void RequestFinishTestDrive()
        {
            _nextActionCmdAt = Time.unscaledTime + 0.60f;
            if (!_dataService.SendToServer("END_TEST"))
                ChatManager.sendChat(EChatMode.GLOBAL, "/galeri bitir");
        }

        private void HandleVehiclesUpdated()
        {
            if (IsMenuOpen && _activeMenuVehicle != null && !_activeMenuVehicle.IsP2PMode &&
                _dataService.VehiclesByInstance.TryGetValue(_activeMenuVehicle.InstanceId, out ShowroomVehicleDto updated))
            {
                updated.LiveVehicle = _activeMenuVehicle.LiveVehicle;
                _activeMenuVehicle = updated;
                BuildSwatchesForVehicle(updated);
                _selectedSwatchIdx = Mathf.Clamp(_selectedSwatchIdx, 0, Mathf.Max(0, _activeSwatches.Count - 1));
                _uiController.ShowInspectPanel(updated, _activeSwatches, _selectedSwatchIdx);
            }
        }

        private void HandleListingsUpdated()
        {
            if (!IsMenuOpen || _activeMenuVehicle == null || !_activeMenuVehicle.IsP2PMode) return;

            InteractableVehicle live = _activeMenuVehicle.LiveVehicle ?? FindLiveVehicleByInstance(_activeMenuVehicle.InstanceId);
            ShowroomVehicleDto refreshed = live != null ? TryBuildP2PDto(live) : null;
            if (refreshed == null)
            {
                CloseInspectMenu(restoreCursor: true);
                return;
            }

            _activeMenuVehicle = refreshed;
            _uiController.ShowInspectPanel(refreshed, _activeSwatches, 0);
        }

        private void HandleBalanceUpdated()
        {
            if (IsMenuOpen && _activeMenuVehicle != null)
                _uiController.ShowInspectPanel(_activeMenuVehicle, _activeSwatches, _selectedSwatchIdx);
        }

        private void HandleServerTestStarted(uint instanceId, string vehicleName, int durationSec)
        {
            IsTesting = true;
            _awaitingTestStart = false;
            _testStartedAt = Time.unscaledTime;
            _testingVehicleName = string.IsNullOrEmpty(vehicleName) ? "Test Aracı" : vehicleName;
            _localTestEndsAt = Time.realtimeSinceStartup + durationSec;
            _lastShownSec = durationSec;

            if (IsMenuOpen) CloseInspectMenu(restoreCursor: true);
            _uiController.UpdateTestHud(_testingVehicleName, durationSec);
        }

        private void HandleServerTestTick(int remainingSec)
        {
            if (!IsTesting) return;
            _localTestEndsAt = Time.realtimeSinceStartup + remainingSec;
            _lastShownSec = remainingSec;
            _uiController.UpdateTestHud(_testingVehicleName, remainingSec);
        }

        private void HandleServerTestEnded(string reason)
        {
            EndLocalTestState();
            if (!string.IsNullOrWhiteSpace(reason))
                _uiController.ShowToast(false, reason);
        }

        private void HandleServerToast(bool isError, string msg) => _uiController.ShowToast(isError, msg);

        private void HandleVehiclePurchased(Vector3 deliveryPos, string vehicleName)
        {
            MapClientController.TryActivateExternalGps(new Vector2(deliveryPos.x, deliveryPos.z), $"Yeni Araç: {vehicleName}");
            SpawnDeliveryMarker(deliveryPos);
            _nextPlateSweepAt = 0f;
            _uiController.ShowToast(false, $"{vehicleName} teslimat alanına çıkarıldı! GPS rotası çizildi.");
        }

        private void SpawnDeliveryMarker(Vector3 pos)
        {
            DestroyDeliveryMarker();
            _deliveryMarkerPos = pos;
            _deliveryMarkerExpiresAt = Time.unscaledTime + 25f;

            try
            {
                if (_sharedCubeMesh == null) _sharedCubeMesh = BuildCubeMesh();

                Shader sh = Shader.Find("Standard") ?? Shader.Find("Unlit/Color");
                _deliveryMarkerMat = new Material(sh);
                Color gold = new Color(1.0f, 0.78f, 0.22f, 1f);
                _deliveryMarkerMat.color = gold;
                _deliveryMarkerMat.EnableKeyword("_EMISSION");
                _deliveryMarkerMat.SetColor("_EmissionColor", gold * 1.8f);

                _deliveryMarkerObj = new GameObject("_AtelierDeliveryMarker");
                DontDestroyOnLoad(_deliveryMarkerObj);
                _deliveryMarkerObj.transform.position = pos + new Vector3(0f, 0.12f, 0f);

                const int segs = 32;
                const float radius = 3.0f;
                float segLen = (2f * Mathf.PI * radius / segs) * 1.08f;

                for (int i = 0; i < segs; i++)
                {
                    float a = (i / (float)segs) * Mathf.PI * 2f;
                    GameObject seg = new GameObject($"Seg_{i}");
                    seg.transform.SetParent(_deliveryMarkerObj.transform, false);
                    seg.transform.localPosition = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                    seg.transform.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)));
                    seg.transform.localScale = new Vector3(0.10f, 0.04f, segLen);
                    seg.AddComponent<MeshFilter>().sharedMesh = _sharedCubeMesh;
                    seg.AddComponent<MeshRenderer>().sharedMaterial = _deliveryMarkerMat;
                }
            }
            catch { }
        }

        private void UpdateDeliveryMarker(Player lp)
        {
            if (_deliveryMarkerObj == null) return;
            if (Time.unscaledTime >= _deliveryMarkerExpiresAt ||
                (lp.movement != null && lp.movement.getVehicle() != null) ||
                Vector3.Distance(lp.transform.position, _deliveryMarkerPos) <= 4.2f)
            {
                DestroyDeliveryMarker();
                return;
            }
            _deliveryMarkerObj.transform.Rotate(0f, Time.unscaledDeltaTime * 28f, 0f, Space.Self);
        }

        private void DestroyDeliveryMarker()
        {
            if (_deliveryMarkerObj != null) { Destroy(_deliveryMarkerObj); _deliveryMarkerObj = null; }
            if (_deliveryMarkerMat != null) { Destroy(_deliveryMarkerMat); _deliveryMarkerMat = null; }
        }

        private static Mesh BuildCubeMesh()
        {
            Mesh m = new Mesh();
            m.vertices = new[]
            {
                new Vector3(-0.5f,-0.5f,0.5f), new Vector3(0.5f,-0.5f,0.5f), new Vector3(0.5f,0.5f,0.5f), new Vector3(-0.5f,0.5f,0.5f),
                new Vector3(0.5f,-0.5f,-0.5f), new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(-0.5f,0.5f,-0.5f), new Vector3(0.5f,0.5f,-0.5f)
            };
            m.triangles = new[] { 0,1,2,0,2,3, 4,5,6,4,6,7, 5,0,3,5,3,6, 1,4,7,1,7,2, 3,2,7,3,7,6, 5,4,1,5,1,0 };
            m.RecalculateNormals();
            return m;
        }

        private void EndLocalTestState()
        {
            IsTesting = false;
            _awaitingTestStart = false;
            _outOfTestCarSince = -1f;
            _lastShownSec = -1;
            _uiController?.SetTestHudVisible(false);
        }
    }
}
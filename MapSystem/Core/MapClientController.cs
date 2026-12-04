using System.Collections;
using System.Collections.Generic;
using AtelierClothingClient.DealershipSystem.Core;
using AtelierClothingClient.MapSystem.Roads;
using AtelierClothingClient.MapSystem.UI;
using SDG.Unturned;
using UnityEngine;

namespace AtelierClothingClient.MapSystem.Core
{
    public class MapClientController : MonoBehaviour
    {
        public static MapClientController Instance { get; private set; }
        public static bool IsMapOpen { get; private set; }

        public static void TryActivateExternalGps(Vector2 worldXZ, string title)
        {
            if (Instance == null) return;
            Instance.ActivateGps(worldXZ, title, out _);
        }

        private MapDataService _dataService;
        private RoadGraphBuilder _roadBuilder;
        private RoadPathfinder _pathfinder;
        private MapTextureFactory _texFactory;
        private MapUIController _uiController;
        private RoadPlacementGuard _roadGuard;

        private bool _levelInitialized;
        private string _lastLevelName;
        private Coroutine _roadBuildRoutine;

        private float _suppressVanillaMapUntil;
        private float _suppressPauseMenuUntil;

        private bool _hasActiveGps;
        private Vector2 _gpsTargetPos;
        private string _gpsTargetTitle;
        private bool _endedAtRoadEdge;
        private float _cachedRoadDistance = -1f;
        private readonly List<Vector2> _routeWaypoints = new List<Vector2>();
        private readonly List<Vector2> _routeNormPoints = new List<Vector2>();
        private int _routeWaypointIdx;
        private Vector2 _lastRoutePlayerPos;
        private float _lastRouteRecalcTime;

        private void Awake()
        {
            Instance = this;
            MapReflectionHelper.EnsureInitialized();

            _texFactory = new MapTextureFactory();
            _dataService = new MapDataService();
            _roadBuilder = new RoadGraphBuilder();
            _pathfinder = new RoadPathfinder(_roadBuilder);
            _uiController = new MapUIController(this, _dataService, _texFactory);
            _roadGuard = new RoadPlacementGuard(_roadBuilder, _texFactory);
            _roadGuard.Initialize();

            _dataService.OnDataChanged += HandleMapDataChanged;
            _dataService.OnRoadConfigChanged += HandleRoadConfigChanged;
            _dataService.OnServerCommand += HandleServerCommand;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_roadBuildRoutine != null) StopCoroutine(_roadBuildRoutine);
            SetMapOpen(false, restoreHudImmediately: false);
            _roadGuard?.Dispose();
            _uiController?.Dispose();
            _dataService?.DisposeLevelTextures();
            _texFactory?.Dispose();
            IsMapOpen = false;
        }

        private void Update()
        {
            Player localPlayer = Player.LocalPlayer;
            if (localPlayer == null || !Level.isLoaded)
            {
                if (_levelInitialized) ResetForMenuOrDisconnect();
                return;
            }

            string currentLvl = Level.info != null ? Level.info.name : "LoadedLevel";
            if (!_levelInitialized || _lastLevelName != currentLvl)
            {
                InitializeForLevel(currentLvl);
            }

            if (localPlayer.life != null && localPlayer.life.isDead)
            {
                if (IsMapOpen) SetMapOpen(false);
                _uiController.SetMinimapVisible(false);
                _roadGuard?.UpdateGuard(null, true);
                return;
            }

            _dataService.PollServerBridge();

            KeyCode mapKey = MapReflectionHelper.GetConfiguredMapKey();
            bool canInterceptKey = !AtelierShopClientController.IsShopSessionActive
                                   && !DealershipClientController.IsMenuOpen
                                   && !MapReflectionHelper.IsChatting()
                                   && !MapReflectionHelper.IsUiInputFocused()
                                   && !MapReflectionHelper.IsPauseMenuOpen();

            if (canInterceptKey && MapReflectionHelper.GetKeyDown(mapKey))
            {
                _suppressVanillaMapUntil = Time.unscaledTime + 0.25f;
                SetMapOpen(!IsMapOpen);
            }

            if (IsMapOpen)
            {
                if (MapReflectionHelper.GetKeyDown(KeyCode.Escape))
                {
                    _suppressPauseMenuUntil = Time.unscaledTime + 0.25f;
                    SetMapOpen(false);
                    return;
                }

                MapReflectionHelper.SetLocalMapModalFlags(localPlayer, true);
                MapReflectionHelper.SetGameCursorShown(true);
            }
            else
            {
                bool showMinimap = !AtelierShopClientController.IsShopSessionActive
                                   && !DealershipClientController.IsMenuOpen
                                   && !MapReflectionHelper.IsVanillaDashboardActive()
                                   && !MapReflectionHelper.IsPauseMenuOpen();
                _uiController.SetMinimapVisible(showMinimap);
            }

            UpdateGpsTracking(localPlayer);
            _uiController.Tick(localPlayer, IsMapOpen, _hasActiveGps, _gpsTargetPos, _gpsTargetTitle, _cachedRoadDistance);
            _roadGuard?.UpdateGuard(localPlayer, IsMapOpen || AtelierShopClientController.IsShopSessionActive || DealershipClientController.IsMenuOpen || MapReflectionHelper.IsPauseMenuOpen());
        }

        private void LateUpdate()
        {
            if (!_levelInitialized) return;

            if (IsMapOpen || AtelierShopClientController.IsShopSessionActive || DealershipClientController.IsMenuOpen || Time.unscaledTime <= _suppressVanillaMapUntil)
            {
                if (MapReflectionHelper.IsVanillaDashboardActive() &&
                    (IsMapOpen || AtelierShopClientController.IsShopSessionActive || DealershipClientController.IsMenuOpen || MapReflectionHelper.IsVanillaInfoTabActive() || Time.unscaledTime <= _suppressVanillaMapUntil))
                {
                    MapReflectionHelper.CloseVanillaDashboard();
                }
            }
            else if (MapReflectionHelper.IsVanillaDashboardActive() && MapReflectionHelper.IsVanillaInfoTabActive())
            {
                MapReflectionHelper.RedirectVanillaMapTabToInventory();
            }

            if (Time.unscaledTime <= _suppressPauseMenuUntil && MapReflectionHelper.IsPauseMenuOpen())
            {
                MapReflectionHelper.ClosePauseMenu();
                if (!IsMapOpen && !AtelierShopClientController.IsShopSessionActive && !DealershipClientController.IsMenuOpen && !MapReflectionHelper.IsChatting())
                    MapReflectionHelper.SetGameCursorShown(false);
            }

            if (IsMapOpen)
            {
                MapReflectionHelper.SetGameCursorShown(true);
            }
            else if (Player.LocalPlayer != null)
            {
                _roadGuard?.UpdateGuard(Player.LocalPlayer, AtelierShopClientController.IsShopSessionActive || DealershipClientController.IsMenuOpen || MapReflectionHelper.IsPauseMenuOpen());
            }
        }

        private void InitializeForLevel(string levelName)
        {
            _levelInitialized = true;
            _lastLevelName = levelName;
            ClearGps();

            _dataService.LoadLevelData(_texFactory);
            _uiController.EnsureBuilt();
            _uiController.RefreshStaticMapContent();

            if (_roadBuildRoutine != null) StopCoroutine(_roadBuildRoutine);
            _roadBuildRoutine = StartCoroutine(BuildRoadsRoutine());
        }

        private IEnumerator BuildRoadsRoutine()
        {
            yield return new WaitForSeconds(0.5f);
            if (!_levelInitialized || !Level.isLoaded) yield break;

            yield return _roadBuilder.BuildRoadGraphCoroutine(_dataService.GetEffectiveMapSize(), _dataService.CustomRoadKeywords);
            _uiController.Rebuild3DBuildings();

            if (_hasActiveGps && Player.LocalPlayer != null)
            {
                Vector3 p = Player.LocalPlayer.transform.position;
                RecalculateRoadRoute(new Vector2(p.x, p.z));
            }
        }

        private void ResetForMenuOrDisconnect()
        {
            _levelInitialized = false;
            _lastLevelName = null;
            if (_roadBuildRoutine != null) { StopCoroutine(_roadBuildRoutine); _roadBuildRoutine = null; }
            SetMapOpen(false, restoreHudImmediately: false);
            ClearGps();
            _roadBuilder.Clear();
            _uiController.SetMinimapVisible(false);
            _roadGuard?.UpdateGuard(null, true);
            _dataService.DisposeLevelTextures();
        }

        private void HandleMapDataChanged()
        {
            if (_uiController != null && _uiController.IsBuilt)
                _uiController.RefreshStaticMapContent();

            if (_hasActiveGps && Player.LocalPlayer != null)
            {
                Vector3 p = Player.LocalPlayer.transform.position;
                RecalculateRoadRoute(new Vector2(p.x, p.z));
            }
        }

        private void HandleRoadConfigChanged(bool rebuild)
        {
            if (!_levelInitialized || !Level.isLoaded || !rebuild) return;
            if (_roadBuildRoutine != null) StopCoroutine(_roadBuildRoutine);
            _roadBuildRoutine = StartCoroutine(BuildRoadsRoutine());
        }

        private void HandleServerCommand(string cmd)
        {
            if (cmd == "TOGGLE") SetMapOpen(!IsMapOpen);
            else if (cmd == "OPEN") SetMapOpen(true);
            else if (cmd == "CLOSE") SetMapOpen(false);
        }

        public void SetMapOpen(bool open, bool restoreHudImmediately = true)
        {
            if (IsMapOpen == open && _uiController.IsBuilt) return;
            IsMapOpen = open;

            if (open)
            {
                _uiController.EnsureBuilt();
                if (MapReflectionHelper.IsVanillaDashboardActive())
                    MapReflectionHelper.CloseVanillaDashboard();

                if (Player.LocalPlayer != null)
                    MapReflectionHelper.SetLocalMapModalFlags(Player.LocalPlayer, true);

                MapReflectionHelper.SetGameCursorShown(true);
                _uiController.SetMinimapVisible(false);
                _uiController.SetFullscreenMapVisible(true);
                _roadGuard?.UpdateGuard(null, true);

                if (Player.LocalPlayer != null)
                {
                    Vector3 p = Player.LocalPlayer.transform.position;
                    _uiController.FocusOnWorldPos(new Vector2(p.x, p.z), instant: true);
                }
            }
            else
            {
                _uiController.SetFullscreenMapVisible(false);
                MapReflectionHelper.ClearUiSelection();

                if (Player.LocalPlayer != null)
                    MapReflectionHelper.SetLocalMapModalFlags(Player.LocalPlayer, false);

                if (restoreHudImmediately && !AtelierShopClientController.IsShopSessionActive && !DealershipClientController.IsMenuOpen)
                {
                    MapReflectionHelper.EnsureLifeUiOpen();
                    if (!MapReflectionHelper.IsVanillaDashboardActive() && !MapReflectionHelper.IsPauseMenuOpen() && !MapReflectionHelper.IsChatting())
                        MapReflectionHelper.SetGameCursorShown(false);
                }
            }
        }

        public void ActivateGps(Vector2 targetWorldXZ, string title, out bool endedAtRoadEdge)
        {
            _hasActiveGps = true;
            _gpsTargetPos = targetWorldXZ;
            _gpsTargetTitle = title;
            _endedAtRoadEdge = false;
            endedAtRoadEdge = false;

            if (Player.LocalPlayer != null)
            {
                Vector3 p = Player.LocalPlayer.transform.position;
                RecalculateRoadRoute(new Vector2(p.x, p.z));
                endedAtRoadEdge = _endedAtRoadEdge;
            }
        }

        public void ClearGps()
        {
            _hasActiveGps = false;
            _gpsTargetTitle = null;
            _endedAtRoadEdge = false;
            _cachedRoadDistance = -1f;
            _routeWaypoints.Clear();
            _routeNormPoints.Clear();
            _routeWaypointIdx = 0;
            _uiController?.UpdateRouteLine(_routeNormPoints);
        }

        private void UpdateGpsTracking(Player localPlayer)
        {
            if (!_hasActiveGps) return;

            Vector3 p = localPlayer.transform.position;
            Vector2 posXZ = new Vector2(p.x, p.z);

            float directDist = Vector2.Distance(posXZ, _gpsTargetPos);
            if (directDist < 12f)
            {
                ClearGps();
                _uiController.ShowReachedStatus();
                return;
            }

            if (_routeWaypoints.Count >= 2)
            {
                _pathfinder.EvaluateRouteGuidance(
                    _routeWaypoints,
                    _gpsTargetPos,
                    posXZ,
                    ref _routeWaypointIdx,
                    out float remMeters,
                    out _,
                    out bool needsRecalc);

                _cachedRoadDistance = remMeters;

                bool movedFar = (posXZ - _lastRoutePlayerPos).sqrMagnitude >= 22f * 22f;
                if (_roadBuilder.IsBuilt &&
                    (Time.unscaledTime - _lastRouteRecalcTime >= 0.65f) &&
                    (needsRecalc || movedFar))
                {
                    RecalculateRoadRoute(posXZ);
                }
            }
            else
            {
                _cachedRoadDistance = directDist;
                if (_roadBuilder.IsBuilt && (Time.unscaledTime - _lastRouteRecalcTime >= 0.75f))
                    RecalculateRoadRoute(posXZ);
            }
        }

        private void RecalculateRoadRoute(Vector2 startXZ)
        {
            _lastRoutePlayerPos = startXZ;
            _lastRouteRecalcTime = Time.unscaledTime;

            _routeWaypoints.Clear();
            _routeNormPoints.Clear();
            _routeWaypointIdx = 0;

            if (_roadBuilder.IsBuilt)
            {
                List<Vector2> pts = _pathfinder.BuildStrictRoadRoute(
                    startXZ,
                    _gpsTargetPos,
                    out float totalMeters,
                    out bool endedAtEdge);

                _endedAtRoadEdge = endedAtEdge;
                _cachedRoadDistance = totalMeters;

                if (pts != null && pts.Count >= 2)
                {
                    _routeWaypoints.AddRange(pts);
                }
                else
                {
                    _routeWaypoints.Add(startXZ);
                    _routeWaypoints.Add(_gpsTargetPos);
                }
            }
            else
            {
                _cachedRoadDistance = Vector2.Distance(startXZ, _gpsTargetPos);
                _routeWaypoints.Add(startXZ);
                _routeWaypoints.Add(_gpsTargetPos);
            }

            for (int i = 0; i < _routeWaypoints.Count; i++)
                _routeNormPoints.Add(_dataService.WorldToNormalized(_routeWaypoints[i]));

            _uiController.UpdateRouteLine(_routeNormPoints);
        }

        public Vector2 GetRouteLookaheadTarget(Vector2 posXZ)
        {
            if (_routeWaypoints.Count < 2) return _gpsTargetPos;
            _pathfinder.EvaluateRouteGuidance(_routeWaypoints, _gpsTargetPos, posXZ, ref _routeWaypointIdx, out _, out Vector2 lookahead, out _);
            return lookahead;
        }

        public void GetTurnByTurnInstruction(Vector2 posXZ, float playerYawDeg, out TurnDirection dir, out float distMeters)
        {
            if (!_hasActiveGps)
            {
                dir = TurnDirection.None;
                distMeters = 0f;
                return;
            }
            _pathfinder.EvaluateTurnByTurn(_routeWaypoints, _gpsTargetPos, posXZ, playerYawDeg, _routeWaypointIdx, out dir, out distMeters);
        }
    }
}
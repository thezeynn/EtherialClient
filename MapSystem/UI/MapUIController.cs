using System;
using System.Collections.Generic;
using AtelierClothingClient.MapSystem.Core;
using AtelierClothingClient.MapSystem.Roads;
using SDG.Unturned;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.MapSystem.UI
{
    public class MapUIController
    {
        private const float MapCanvasSize = 1900f;
        private const float MinimapContentSize = 2040f;
        private const float MinZoom = 0.56f;
        private const float MaxZoom = 5.00f;

        private static readonly Color ColRowBgDefault = new Color(0.10f, 0.13f, 0.19f, 0.92f);
        private static readonly Color ColRowBorderDefault = new Color(1.00f, 1.00f, 1.00f, 0.08f);
        private static readonly Color ColRowBgSelected = new Color(0.08f, 0.24f, 0.16f, 0.96f);
        private static readonly Color ColRowBorderSelected = new Color(0.18f, 0.92f, 0.48f, 1.00f);

        private readonly MapClientController _controller;
        private readonly MapDataService _data;
        private readonly MapTextureFactory _tex;
        private readonly Minimap3DRenderer _minimap3D = new Minimap3DRenderer();

        private MapUIReferences _ui;
        private object _font;

        private readonly List<RectTransform> _scalableMarkers = new List<RectTransform>();
        private readonly List<RectTransform> _miniScalableMarkers = new List<RectTransform>();
        private readonly List<GameObject> _spawnedStaticObjects = new List<GameObject>();
        private readonly List<BlipBinding> _blipBindings = new List<BlipBinding>();
        private readonly List<CityBinding> _cityBindings = new List<CityBinding>();
        private readonly List<SidebarRowBinding> _sidebarRows = new List<SidebarRowBinding>();
        private readonly List<Vector2> _lastRouteNormPoints = new List<Vector2>();
        private readonly Vector3[] _cornersCache = new Vector3[4];

        private bool _zonesVisible = true;
        private bool _use3DMinimap = true;
        private string _activeFilterKey = "ALL";
        private string _searchQuery = "";
        private MapBlipData _selectedLocation;

        private float _zoom = 1.0f;
        private float _targetZoom = 1.0f;
        private float _lastAppliedFullZoom = -1f;
        private Vector2 _panOffset = Vector2.zero;
        private Vector2 _targetPanOffset = Vector2.zero;
        private bool _isDragging;
        private Vector2 _lastMousePos;
        private float _totalDragDist;

        // Dinamik Minimap Zoom & Hız Takibi
        private float _minimapZoom = 1.0f;
        private float _lastAppliedMiniZoom = -1f;
        private float _mini3DHeading;
        private bool _hasMini3DHeading;
        private Vector2 _prevSamplePosXZ;
        private bool _hasPrevSamplePos;
        private float _smoothedSpeedMps;

        // Kişisel / Kilitli Araç Takibi
        private object _cachedPersonalVehicle;
        private bool _hasPersonalCar;
        private Vector2 _personalCarPos;
        private string _personalCarName = "Kişisel Aracım";
        private float _nextVehicleScanAt;

        // 0-GC Metin Throttle
        private float _nextMiniTextUpdateAt;
        private float _nextMapTextUpdateAt;

        private string _lastCoordsText = "";
        private string _lastGpsBarText = "";
        private string _lastMiniDistText = "";
        private string _lastMiniZoneText = "";
        private string _lastTurnText = "";
        private TurnDirection _lastTurnDir = TurnDirection.None;
        private string _lastDistText = "";
        private string _lastEtaText = "";
        private string _lastZoomText = "";
        private int _lastOnlineCount = -1;

        private struct BlipBinding
        {
            public MapBlipData Data;
            public GameObject FullObj;
            public GameObject MiniObj;
            public RectTransform Mini3DRt;
        }

        private struct CityBinding
        {
            public MapCityLabelData Data;
            public RectTransform Mini3DRt;
        }

        private struct SidebarRowBinding
        {
            public MapBlipData Data;
            public GameObject RowObj;
            public RectTransform RowRt;
            public Image Bg;
            public Image Border;
        }

        public bool IsBuilt => _ui != null && _ui.RootObj != null;

        public MapUIController(MapClientController controller, MapDataService data, MapTextureFactory tex)
        {
            _controller = controller;
            _data = data;
            _tex = tex;
        }

        public void EnsureBuilt()
        {
            if (IsBuilt) return;
            _font = MapReflectionHelper.ResolveBuiltinFont();

            _ui = MapUIBuilder.Build(
                _tex,
                _font,
                onClose: () => _controller.SetMapOpen(false),
                onZoomIn: () => { AdjustZoom(1.30f); MapReflectionHelper.ClearUiSelection(); },
                onZoomOut: () => { AdjustZoom(0.77f); MapReflectionHelper.ClearUiSelection(); },
                onFocusPlayer: () =>
                {
                    if (Player.LocalPlayer != null)
                    {
                        Vector3 p = Player.LocalPlayer.transform.position;
                        FocusOnWorldPos(new Vector2(p.x, p.z), instant: false);
                    }
                    MapReflectionHelper.ClearUiSelection();
                },
                onToggleZones: ToggleZones,
                onToggleMinimap3D: ToggleMinimap3D,
                onStartGps: OnStartGpsClicked,
                onClearGps: OnClearGpsClicked,
                onFilterSelected: ApplyFilter,
                onSearchChanged: ApplySidebarSearch,
                onPersonalCarClicked: OnPersonalCarClicked,
                onOpenFromMinimap: () => _controller.SetMapOpen(true));

            ApplyMapSpritesAndOceanColor();
            ApplyMinimapModeVisuals();
        }

        public void Dispose()
        {
            _minimap3D.Dispose();
            _spawnedStaticObjects.Clear();
            _blipBindings.Clear();
            _cityBindings.Clear();
            _sidebarRows.Clear();
            _scalableMarkers.Clear();
            _miniScalableMarkers.Clear();
            _lastRouteNormPoints.Clear();
            _cachedPersonalVehicle = null;

            if (_ui != null && _ui.RootObj != null)
            {
                UnityEngine.Object.Destroy(_ui.RootObj);
                _ui = null;
            }
        }

        public void SetFullscreenMapVisible(bool visible)
        {
            if (!IsBuilt) return;
            if (_ui.FullscreenPanel.activeSelf != visible)
                _ui.FullscreenPanel.SetActive(visible);

            _isDragging = false;
            _nextMapTextUpdateAt = 0f;

            if (visible)
            {
                int online = Provider.clients != null ? Provider.clients.Count : 1;
                if (online != _lastOnlineCount)
                {
                    _lastOnlineCount = online;
                    _ui.TxtOnline.text = $"● {online} Çevrimiçi";
                }
            }
        }

        public void SetMinimapVisible(bool visible)
        {
            if (!IsBuilt) return;
            if (_ui.MinimapPanel.activeSelf != visible)
                _ui.MinimapPanel.SetActive(visible);
        }

        public void UpdateRouteLine(List<Vector2> normalizedPoints)
        {
            _lastRouteNormPoints.Clear();
            if (normalizedPoints != null)
                _lastRouteNormPoints.AddRange(normalizedPoints);

            if (!IsBuilt) return;
            _ui.FullRouteRenderer.SetPoints(normalizedPoints);
            _ui.MiniRouteRenderer.SetPoints(normalizedPoints);
            _minimap3D.UpdateRoute(normalizedPoints);
            _nextMiniTextUpdateAt = 0f;
        }

        public void Rebuild3DBuildings()
        {
            if (IsBuilt && _minimap3D.IsReady)
                _minimap3D.RebuildBuildingsFromLevel();
        }

        public void ShowReachedStatus()
        {
            if (!IsBuilt) return;
            _ui.TxtInfoStatus.text = "●  Hedefinize Ulaştınız";
            _ui.TxtInfoStatus.color = new Color(0.32f, 0.90f, 0.58f, 1f);
            _selectedLocation = null;
            RefreshSidebarHighlights();
        }

        public void RefreshStaticMapContent()
        {
            if (!IsBuilt) return;

            ApplyMapSpritesAndOceanColor();

            Sprite chosen = _data.SatelliteSprite ?? _data.ChartSprite;
            Texture chosenTex = chosen != null ? chosen.texture : null;
            _minimap3D.EnsureInitialized(chosenTex, _data.OceanColor, _data.GetEffectiveMapSize(), _data.VisualOffsetX, _data.VisualOffsetZ);
            _minimap3D.RebuildBuildingsFromLevel();
            _minimap3D.UpdateRoute(_lastRouteNormPoints);
            if (_ui.Minimap3DRawImage != null)
                _ui.Minimap3DRawImage.texture = _minimap3D.OutputTexture;

            for (int i = 0; i < _spawnedStaticObjects.Count; i++)
                if (_spawnedStaticObjects[i] != null) UnityEngine.Object.Destroy(_spawnedStaticObjects[i]);
            _spawnedStaticObjects.Clear();
            _blipBindings.Clear();
            _cityBindings.Clear();
            _sidebarRows.Clear();
            _scalableMarkers.Clear();
            _miniScalableMarkers.Clear();
            _lastAppliedFullZoom = -1f;
            _lastAppliedMiniZoom = -1f;

            _scalableMarkers.Add(_ui.PlayerArrowMarker);
            _scalableMarkers.Add(_ui.GpsTargetMarker);
            _scalableMarkers.Add(_ui.PersonalCarMarker);

            _miniScalableMarkers.Add(_ui.MiniGpsTargetMarker);
            _miniScalableMarkers.Add(_ui.MiniPersonalCarMarker);

            float effSize = _data.GetEffectiveMapSize();

            // 1. Bölgeler
            for (int i = 0; i < _data.Zones.Count; i++)
            {
                MapZoneData z = _data.Zones[i];
                Vector2 norm = _data.WorldToNormalized(z.WorldPos);
                float diaPx = (z.RadiusMeters * 2f / effSize) * MapCanvasSize;

                GameObject zObj = new GameObject($"Zone_{i}", typeof(RectTransform), typeof(Image));
                zObj.transform.SetParent(_ui.LayerZones, false);
                RectTransform rt = zObj.GetComponent<RectTransform>();
                rt.anchorMin = norm;
                rt.anchorMax = norm;
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(diaPx, diaPx);

                Image img = zObj.GetComponent<Image>();
                img.sprite = _tex.Circle;
                img.color = z.FillColor;
                img.raycastTarget = false;
                _spawnedStaticObjects.Add(zObj);
            }

            // 2. Şehir İsimleri
            for (int i = 0; i < _data.Cities.Count; i++)
            {
                MapCityLabelData city = _data.Cities[i];
                Vector2 norm = _data.WorldToNormalized(city.WorldPos);
                string upper = city.Name.ToUpperInvariant();

                Text fullTxt = MapUIBuilder.CreateText($"City_{i}", _ui.LayerCities, _font, upper, 15, MapFontStyle.Bold, MapTextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.96f));
                RectTransform fRt = fullTxt.rectTransform;
                fRt.anchorMin = norm;
                fRt.anchorMax = norm;
                fRt.anchoredPosition = Vector2.zero;
                fRt.sizeDelta = new Vector2(240f, 32f);
                MapUIBuilder.AddDropShadow(fullTxt.gameObject);
                _spawnedStaticObjects.Add(fullTxt.gameObject);
                _scalableMarkers.Add(fRt);

                Text miniTxt = MapUIBuilder.CreateText($"MiniCity_{i}", _ui.MiniLayerCities, _font, upper, 14, MapFontStyle.Bold, MapTextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.96f));
                RectTransform mRt = miniTxt.rectTransform;
                mRt.anchorMin = norm;
                mRt.anchorMax = norm;
                mRt.anchoredPosition = Vector2.zero;
                mRt.sizeDelta = new Vector2(220f, 28f);
                MapUIBuilder.AddDropShadow(miniTxt.gameObject);
                _spawnedStaticObjects.Add(miniTxt.gameObject);
                _miniScalableMarkers.Add(mRt);

                Text mini3dTxt = MapUIBuilder.CreateText($"Mini3DCity_{i}", _ui.Mini3DCities, _font, upper, 11, MapFontStyle.Bold, MapTextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.94f));
                RectTransform m3Rt = mini3dTxt.rectTransform;
                m3Rt.sizeDelta = new Vector2(180f, 22f);
                MapUIBuilder.AddDropShadow(mini3dTxt.gameObject);
                mini3dTxt.gameObject.SetActive(false);
                _spawnedStaticObjects.Add(mini3dTxt.gameObject);
                _cityBindings.Add(new CityBinding { Data = city, Mini3DRt = m3Rt });
            }

            // 3. Blipler + Sol Liste Satırları
            for (int i = 0; i < _data.Blips.Count; i++)
            {
                MapBlipData blip = _data.Blips[i];
                Vector2 norm = _data.WorldToNormalized(blip.WorldPos);
                Sprite iconSp = _tex.GetIconSprite(blip.IconKey);

                GameObject fullBlip = new GameObject($"Blip_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                fullBlip.transform.SetParent(_ui.LayerBlips, false);
                RectTransform fbRt = fullBlip.GetComponent<RectTransform>();
                fbRt.anchorMin = norm;
                fbRt.anchorMax = norm;
                fbRt.anchoredPosition = Vector2.zero;
                fbRt.sizeDelta = new Vector2(40f, 40f);

                Image fbImg = fullBlip.GetComponent<Image>();
                fbImg.sprite = iconSp;
                fbImg.color = Color.white;

                Button fbBtn = fullBlip.GetComponent<Button>();
                fbBtn.navigation = new Navigation { mode = Navigation.Mode.None };
                MapBlipData captured = blip;
                fbBtn.onClick.AddListener(() =>
                {
                    SelectLocation(captured);
                    MapReflectionHelper.ClearUiSelection();
                });

                _spawnedStaticObjects.Add(fullBlip);
                _scalableMarkers.Add(fbRt);

                GameObject miniBlip = new GameObject($"MiniBlip_{i}", typeof(RectTransform), typeof(Image));
                miniBlip.transform.SetParent(_ui.MiniLayerBlips, false);
                RectTransform mbRt = miniBlip.GetComponent<RectTransform>();
                mbRt.anchorMin = norm;
                mbRt.anchorMax = norm;
                mbRt.anchoredPosition = Vector2.zero;
                mbRt.sizeDelta = new Vector2(28f, 28f);
                Image mbImg = miniBlip.GetComponent<Image>();
                mbImg.sprite = iconSp;
                mbImg.raycastTarget = false;
                _spawnedStaticObjects.Add(miniBlip);
                _miniScalableMarkers.Add(mbRt);

                GameObject mini3dBlip = new GameObject($"Mini3DBlip_{i}", typeof(RectTransform), typeof(Image));
                mini3dBlip.transform.SetParent(_ui.Mini3DBlips, false);
                RectTransform m3bRt = mini3dBlip.GetComponent<RectTransform>();
                m3bRt.sizeDelta = new Vector2(22f, 22f);
                Image m3bImg = mini3dBlip.GetComponent<Image>();
                m3bImg.sprite = iconSp;
                m3bImg.raycastTarget = false;
                mini3dBlip.SetActive(false);
                _spawnedStaticObjects.Add(mini3dBlip);

                _blipBindings.Add(new BlipBinding { Data = blip, FullObj = fullBlip, MiniObj = miniBlip, Mini3DRt = m3bRt });

                CreateSidebarRow(blip, i, iconSp);
            }

            ApplyFilter(_activeFilterKey);
            ApplySidebarSearch(_ui.SearchInput != null ? _ui.SearchInput.text : "");
            RefreshSidebarHighlights();
            ApplyMapTransform();
            ApplyMinimapModeVisuals();
        }

        private void CreateSidebarRow(MapBlipData blip, int index, Sprite iconSp)
        {
            GameObject row = new GameObject($"Quick_{index}", typeof(RectTransform), typeof(Image), typeof(Button));
            row.transform.SetParent(_ui.LeftListContent, false);
            RectTransform rRt = row.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 1f);
            rRt.anchorMax = new Vector2(0.5f, 1f);
            rRt.pivot = new Vector2(0.5f, 0.5f);
            rRt.anchoredPosition = new Vector2(0f, -22f - index * 44f);
            rRt.sizeDelta = new Vector2(246f, 38f);

            Image bg = row.GetComponent<Image>();
            bg.sprite = _tex.RoundedFill;
            bg.type = Image.Type.Sliced;
            bg.color = ColRowBgDefault;

            GameObject borderObj = new GameObject("RowBorder", typeof(RectTransform), typeof(Image));
            borderObj.transform.SetParent(row.transform, false);
            MapUIBuilder.StretchFull(borderObj.GetComponent<RectTransform>());
            Image borderImg = borderObj.GetComponent<Image>();
            borderImg.sprite = _tex.RoundedBorder;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = ColRowBorderDefault;
            borderImg.raycastTarget = false;

            Button btn = row.GetComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.25f, 1.25f, 1.35f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.95f, 1f);
            btn.colors = cb;

            MapBlipData captured = blip;
            btn.onClick.AddListener(() =>
            {
                if (_activeFilterKey != "ALL") ApplyFilter("ALL");
                SelectLocation(captured);
                FocusOnWorldPos(captured.WorldPos, instant: false);
                StartGpsForLocation(captured);
                MapReflectionHelper.ClearUiSelection();
            });

            GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(row.transform, false);
            RectTransform irt = iconObj.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0f, 0.5f);
            irt.anchorMax = new Vector2(0f, 0.5f);
            irt.anchoredPosition = new Vector2(18f, 0f);
            irt.sizeDelta = new Vector2(24f, 24f);
            Image iImg = iconObj.GetComponent<Image>();
            iImg.sprite = iconSp;
            iImg.raycastTarget = false;

            Text tTitle = MapUIBuilder.CreateText("Txt_Title", row.transform, _font, blip.Title, 12, MapFontStyle.Bold, MapTextAnchor.MiddleLeft, new Color(0.92f, 0.95f, 1f));
            RectTransform ttRt = tTitle.rectTransform;
            ttRt.anchorMin = new Vector2(0f, 0.5f);
            ttRt.anchorMax = new Vector2(0f, 0.5f);
            ttRt.anchoredPosition = new Vector2(114f, 0f);
            ttRt.sizeDelta = new Vector2(146f, 30f);

            Text tBadge = MapUIBuilder.CreateText("Txt_Badge", row.transform, _font, blip.BadgeLabel, 10, MapFontStyle.Bold, MapTextAnchor.MiddleRight, new Color(0.56f, 0.64f, 0.75f, 1f));
            RectTransform tbRt = tBadge.rectTransform;
            tbRt.anchorMin = new Vector2(1f, 0.5f);
            tbRt.anchorMax = new Vector2(1f, 0.5f);
            tbRt.anchoredPosition = new Vector2(-30f, 0f);
            tbRt.sizeDelta = new Vector2(54f, 24f);

            _spawnedStaticObjects.Add(row);
            _sidebarRows.Add(new SidebarRowBinding
            {
                Data = blip,
                RowObj = row,
                RowRt = rRt,
                Bg = bg,
                Border = borderImg
            });
        }

        private void ApplySidebarSearch(string query)
        {
            _searchQuery = (query ?? "").Trim();
            int visibleIdx = 0;

            for (int i = 0; i < _sidebarRows.Count; i++)
            {
                SidebarRowBinding r = _sidebarRows[i];
                bool match = string.IsNullOrEmpty(_searchQuery)
                    || (r.Data.Title != null && r.Data.Title.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0)
                    || (r.Data.BadgeLabel != null && r.Data.BadgeLabel.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0);

                if (r.RowObj != null && r.RowObj.activeSelf != match)
                    r.RowObj.SetActive(match);

                if (match && r.RowRt != null)
                {
                    r.RowRt.anchoredPosition = new Vector2(0f, -22f - visibleIdx * 44f);
                    visibleIdx++;
                }
            }

            if (_ui.LeftListContent != null)
            {
                RectTransform listContentRt = _ui.LeftListContent.GetComponent<RectTransform>();
                listContentRt.sizeDelta = new Vector2(252f, visibleIdx * 44f);
            }

            if (_ui.TxtLeftCount != null)
            {
                _ui.TxtLeftCount.text = string.IsNullOrEmpty(_searchQuery)
                    ? $"{_data.Blips.Count} Nokta"
                    : $"{visibleIdx}/{_data.Blips.Count}";
            }
        }

        private void RefreshSidebarHighlights()
        {
            for (int i = 0; i < _sidebarRows.Count; i++)
            {
                SidebarRowBinding row = _sidebarRows[i];
                bool selected = _selectedLocation != null && row.Data == _selectedLocation;
                if (row.Bg != null) row.Bg.color = selected ? ColRowBgSelected : ColRowBgDefault;
                if (row.Border != null) row.Border.color = selected ? ColRowBorderSelected : ColRowBorderDefault;
            }
        }

        public void Tick(Player localPlayer, bool isMapOpen, bool hasActiveGps, Vector2 gpsTargetPos, string gpsTargetTitle, float cachedRoadDistance)
        {
            if (!IsBuilt || localPlayer == null) return;

            Vector3 p = localPlayer.transform.position;
            Vector2 posXZ = new Vector2(p.x, p.z);
            float yaw = localPlayer.transform.eulerAngles.y;
            Vector2 pNorm = _data.WorldToNormalized(posXZ);

            float dt = Time.unscaledDeltaTime;
            if (_hasPrevSamplePos && dt > 0.0005f)
            {
                float instSpeed = Vector2.Distance(posXZ, _prevSamplePosXZ) / dt;
                if (instSpeed < 120f)
                    _smoothedSpeedMps = Mathf.Lerp(_smoothedSpeedMps, instSpeed, Mathf.Clamp01(dt * 4.0f));
            }
            _prevSamplePosXZ = posXZ;
            _hasPrevSamplePos = true;

            bool allowScan = Time.unscaledTime >= _nextVehicleScanAt;
            if (allowScan) _nextVehicleScanAt = Time.unscaledTime + 0.55f;

            _hasPersonalCar = MapReflectionHelper.TryGetPersonalVehicle(
                localPlayer,
                ref _cachedPersonalVehicle,
                allowScan,
                out bool isInVehicle,
                out _personalCarPos,
                out _personalCarName);

            if (isMapOpen)
            {
                HandlePanAndZoomInput();
                HandleKeyboardPanAndFocus(posXZ);

                _zoom = Mathf.Lerp(_zoom, _targetZoom, dt * 14f);
                _panOffset = Vector2.Lerp(_panOffset, _targetPanOffset, dt * 16f);
                _panOffset = ClampPanOffset(_panOffset, _zoom);
                ApplyMapTransform();

                _ui.PlayerArrowMarker.anchorMin = pNorm;
                _ui.PlayerArrowMarker.anchorMax = pNorm;
                _ui.PlayerArrowMarker.anchoredPosition = Vector2.zero;
                _ui.PlayerArrowMarker.localRotation = Quaternion.Euler(0f, 0f, -yaw);

                if (_hasPersonalCar)
                {
                    if (!_ui.PersonalCarMarker.gameObject.activeSelf) _ui.PersonalCarMarker.gameObject.SetActive(true);
                    Vector2 carNorm = _data.WorldToNormalized(_personalCarPos);
                    _ui.PersonalCarMarker.anchorMin = carNorm;
                    _ui.PersonalCarMarker.anchorMax = carNorm;
                    _ui.PersonalCarMarker.anchoredPosition = Vector2.zero;
                }
                else if (_ui.PersonalCarMarker.gameObject.activeSelf)
                {
                    _ui.PersonalCarMarker.gameObject.SetActive(false);
                }

                if (hasActiveGps)
                {
                    if (!_ui.GpsTargetMarker.gameObject.activeSelf) _ui.GpsTargetMarker.gameObject.SetActive(true);
                    Vector2 tNorm = _data.WorldToNormalized(gpsTargetPos);
                    _ui.GpsTargetMarker.anchorMin = tNorm;
                    _ui.GpsTargetMarker.anchorMax = tNorm;
                    _ui.GpsTargetMarker.anchoredPosition = Vector2.zero;
                }
                else if (_ui.GpsTargetMarker.gameObject.activeSelf)
                {
                    _ui.GpsTargetMarker.gameObject.SetActive(false);
                }

                if (Time.unscaledTime >= _nextMapTextUpdateAt)
                {
                    _nextMapTextUpdateAt = Time.unscaledTime + 0.10f;

                    string zText = $"{_zoom:0.0}x";
                    if (_lastZoomText != zText) { _lastZoomText = zText; _ui.TxtTopZoom.text = zText; }

                    string district = _data.GetNearestLocationName(posXZ);
                    string cText = $"X {p.x:F0}  •  Z {p.z:F0}  |  {district}";
                    if (_lastCoordsText != cText) { _lastCoordsText = cText; _ui.TxtPlayerCoords.text = cText; }

                    UpdateSelectedInfoDistance(posXZ, hasActiveGps, gpsTargetPos, cachedRoadDistance);

                    string gpsBar;
                    if (hasActiveGps)
                    {
                        float dist = cachedRoadDistance > 0f ? cachedRoadDistance : Vector2.Distance(posXZ, gpsTargetPos);
                        Vector2 lookTarget = _controller.GetRouteLookaheadTarget(posXZ);
                        string dirHint = GetBearingHint(posXZ, lookTarget, yaw);
                        gpsBar = $"GPS: {gpsTargetTitle} ({dist:F0}m • {dirHint})";
                    }
                    else
                    {
                        gpsBar = "GPS: İşaret Yok";
                    }

                    if (_lastGpsBarText != gpsBar) { _lastGpsBarText = gpsBar; _ui.TxtActiveGps.text = gpsBar; }
                }
            }
            else if (_ui.MinimapPanel.activeSelf)
            {
                if (_use3DMinimap && _minimap3D.IsReady)
                {
                    UpdateMinimap3D(posXZ, yaw, dt, isInVehicle, hasActiveGps, gpsTargetPos);
                }
                else
                {
                    UpdateMinimap2D(pNorm, yaw, dt, isInVehicle, hasActiveGps, gpsTargetPos);
                }

                // Dönüş uyarı kutusunu sadece araç içerisindeyken ve aktif GPS varken göster
                bool showTurnBanner = hasActiveGps && isInVehicle;
                if (_ui.NavTurnBannerObj != null && _ui.NavTurnBannerObj.activeSelf != showTurnBanner)
                {
                    _ui.NavTurnBannerObj.SetActive(showTurnBanner);
                    if (showTurnBanner) _nextMiniTextUpdateAt = 0f;
                }

                if (Time.unscaledTime >= _nextMiniTextUpdateAt)
                {
                    _nextMiniTextUpdateAt = Time.unscaledTime + 0.15f;

                    if (hasActiveGps)
                    {
                        float showDist = cachedRoadDistance > 0f ? cachedRoadDistance : Vector2.Distance(posXZ, gpsTargetPos);
                        string dStr = showDist >= 1000f ? $"{(showDist / 1000f):0.00} km" : $"{showDist:F0} m";
                        if (_lastMiniDistText != dStr) { _lastMiniDistText = dStr; _ui.TxtMiniDist.text = dStr; }

                        if (showTurnBanner)
                        {
                            UpdateNavTurnBanner(posXZ, yaw);
                        }
                        else
                        {
                            _lastTurnText = "";
                            _lastTurnDir = TurnDirection.None;
                        }
                    }
                    else
                    {
                        if (_lastMiniDistText != "")
                        {
                            _lastMiniDistText = "";
                            _ui.TxtMiniDist.text = "";
                        }
                        _lastTurnText = "";
                        _lastTurnDir = TurnDirection.None;
                    }

                    string zName = _data.GetNearestLocationName(posXZ).ToUpperInvariant();
                    if (_lastMiniZoneText != zName) { _lastMiniZoneText = zName; _ui.TxtMiniZone.text = zName; }
                }
            }
        }

        private void UpdateNavTurnBanner(Vector2 posXZ, float yaw)
        {
            if (_ui.NavTurnBannerObj == null) return;

            _controller.GetTurnByTurnInstruction(posXZ, yaw, out TurnDirection dir, out float distMeters);

            int rounded = distMeters >= 100f
                ? Mathf.RoundToInt(distMeters / 10f) * 10
                : Mathf.Max(5, Mathf.RoundToInt(distMeters / 5f) * 5);

            string text;
            switch (dir)
            {
                case TurnDirection.Arrive:
                    text = "Hedefe ulaşıyorsunuz";
                    break;
                case TurnDirection.UTurn:
                    text = "U dönüşü yapın";
                    break;
                case TurnDirection.Right:
                    text = distMeters <= 25f ? "Hemen sağa dön" : $"{rounded}m sonra sağa dön";
                    break;
                case TurnDirection.SlightRight:
                    text = distMeters <= 25f ? "Hafif sağa yönel" : $"{rounded}m sonra hafif sağa";
                    break;
                case TurnDirection.Left:
                    text = distMeters <= 25f ? "Hemen sola dön" : $"{rounded}m sonra sola dön";
                    break;
                case TurnDirection.SlightLeft:
                    text = distMeters <= 25f ? "Hafif sola yönel" : $"{rounded}m sonra hafif sola";
                    break;
                default:
                    text = "Düz devam et";
                    break;
            }

            if (_lastTurnText != text)
            {
                _lastTurnText = text;
                _ui.TxtNavTurn.text = text;
            }

            if (_lastTurnDir != dir)
            {
                _lastTurnDir = dir;
                RectTransform iconRt = _ui.ImgNavTurnIcon.rectTransform;
                switch (dir)
                {
                    case TurnDirection.Right:
                    case TurnDirection.SlightRight:
                        _ui.ImgNavTurnIcon.sprite = _tex.TurnRight;
                        _ui.ImgNavTurnIcon.color = new Color(0.84f, 0.42f, 1.0f, 1f);
                        iconRt.localScale = Vector3.one;
                        iconRt.localRotation = Quaternion.Euler(0f, 0f, dir == TurnDirection.SlightRight ? 25f : 0f);
                        break;
                    case TurnDirection.Left:
                    case TurnDirection.SlightLeft:
                        _ui.ImgNavTurnIcon.sprite = _tex.TurnRight;
                        _ui.ImgNavTurnIcon.color = new Color(0.84f, 0.42f, 1.0f, 1f);
                        iconRt.localScale = new Vector3(-1f, 1f, 1f);
                        iconRt.localRotation = Quaternion.Euler(0f, 0f, dir == TurnDirection.SlightLeft ? -25f : 0f);
                        break;
                    case TurnDirection.UTurn:
                        _ui.ImgNavTurnIcon.sprite = _tex.TurnUTurn;
                        _ui.ImgNavTurnIcon.color = new Color(1.0f, 0.68f, 0.22f, 1f);
                        iconRt.localScale = Vector3.one;
                        iconRt.localRotation = Quaternion.identity;
                        break;
                    case TurnDirection.Arrive:
                        _ui.ImgNavTurnIcon.sprite = _tex.GpsPin;
                        _ui.ImgNavTurnIcon.color = Color.white;
                        iconRt.localScale = Vector3.one;
                        iconRt.localRotation = Quaternion.identity;
                        break;
                    default:
                        _ui.ImgNavTurnIcon.sprite = _tex.TurnStraight;
                        _ui.ImgNavTurnIcon.color = new Color(0.18f, 0.86f, 1.0f, 1f);
                        iconRt.localScale = Vector3.one;
                        iconRt.localRotation = Quaternion.identity;
                        break;
                }
            }
        }

        private void UpdateMinimap3D(Vector2 posXZ, float yaw, float dt, bool isInVehicle, bool hasActiveGps, Vector2 gpsTargetPos)
        {
            _minimap3D.RenderFrame(posXZ, yaw, _smoothedSpeedMps, isInVehicle);

            if (!_hasMini3DHeading) { _mini3DHeading = yaw; _hasMini3DHeading = true; }
            else _mini3DHeading = Mathf.LerpAngle(_mini3DHeading, yaw, Mathf.Clamp01(dt * 9f));

            if (_minimap3D.TryProjectWorldXZ(posXZ, out Vector2 pUV))
            {
                if (!_ui.Mini3DPlayerArrow.gameObject.activeSelf) _ui.Mini3DPlayerArrow.gameObject.SetActive(true);
                _ui.Mini3DPlayerArrow.anchorMin = pUV;
                _ui.Mini3DPlayerArrow.anchorMax = pUV;
                _ui.Mini3DPlayerArrow.anchoredPosition = Vector2.zero;
                _ui.Mini3DPlayerArrow.localRotation = Quaternion.Euler(0f, 0f, -Mathf.DeltaAngle(_mini3DHeading, yaw));
            }

            if (_hasPersonalCar && _minimap3D.TryProjectWorldXZ(_personalCarPos, out Vector2 carUV))
            {
                if (!_ui.Mini3DPersonalCar.gameObject.activeSelf) _ui.Mini3DPersonalCar.gameObject.SetActive(true);
                _ui.Mini3DPersonalCar.anchorMin = carUV;
                _ui.Mini3DPersonalCar.anchorMax = carUV;
                _ui.Mini3DPersonalCar.anchoredPosition = Vector2.zero;
            }
            else if (_ui.Mini3DPersonalCar.gameObject.activeSelf)
            {
                _ui.Mini3DPersonalCar.gameObject.SetActive(false);
            }

            if (hasActiveGps && _minimap3D.TryProjectWorldXZ(gpsTargetPos, out Vector2 gpsUV))
            {
                if (!_ui.Mini3DGpsTarget.gameObject.activeSelf) _ui.Mini3DGpsTarget.gameObject.SetActive(true);
                _ui.Mini3DGpsTarget.anchorMin = gpsUV;
                _ui.Mini3DGpsTarget.anchorMax = gpsUV;
                _ui.Mini3DGpsTarget.anchoredPosition = Vector2.zero;
            }
            else if (_ui.Mini3DGpsTarget.gameObject.activeSelf)
            {
                _ui.Mini3DGpsTarget.gameObject.SetActive(false);
            }

            for (int i = 0; i < _blipBindings.Count; i++)
            {
                RectTransform rt = _blipBindings[i].Mini3DRt;
                if (rt == null) continue;
                bool vis = _minimap3D.TryProjectWorldXZ(_blipBindings[i].Data.WorldPos, out Vector2 uv);
                if (rt.gameObject.activeSelf != vis) rt.gameObject.SetActive(vis);
                if (vis)
                {
                    rt.anchorMin = uv;
                    rt.anchorMax = uv;
                    rt.anchoredPosition = Vector2.zero;
                }
            }

            for (int i = 0; i < _cityBindings.Count; i++)
            {
                RectTransform rt = _cityBindings[i].Mini3DRt;
                if (rt == null) continue;
                bool vis = _minimap3D.TryProjectWorldXZ(_cityBindings[i].Data.WorldPos, out Vector2 uv);
                if (rt.gameObject.activeSelf != vis) rt.gameObject.SetActive(vis);
                if (vis)
                {
                    rt.anchorMin = uv;
                    rt.anchorMax = uv;
                    rt.anchoredPosition = Vector2.zero;
                }
            }
        }

        private void UpdateMinimap2D(Vector2 pNorm, float yaw, float dt, bool isInVehicle, bool hasActiveGps, Vector2 gpsTargetPos)
        {
            float targetMiniZoom = isInVehicle
                ? Mathf.Lerp(0.94f, 0.62f, Mathf.InverseLerp(2f, 30f, _smoothedSpeedMps))
                : 1.00f;

            _minimapZoom = Mathf.Lerp(_minimapZoom, targetMiniZoom, Mathf.Clamp01(dt * 3.5f));

            _ui.MinimapContentRt.localScale = new Vector3(_minimapZoom, _minimapZoom, 1f);
            _ui.MinimapContentRt.anchoredPosition = new Vector2(
                -(pNorm.x - 0.5f) * MinimapContentSize * _minimapZoom,
                -(pNorm.y - 0.5f) * MinimapContentSize * _minimapZoom);
            _ui.MiniPlayerArrowRt.localRotation = Quaternion.Euler(0f, 0f, -yaw);

            if (Mathf.Abs(_minimapZoom - _lastAppliedMiniZoom) > 0.005f)
            {
                _lastAppliedMiniZoom = _minimapZoom;
                float invMini = 1f / Mathf.Pow(Mathf.Max(0.50f, _minimapZoom), 0.72f);
                Vector3 miniScale = new Vector3(invMini, invMini, 1f);
                for (int i = 0; i < _miniScalableMarkers.Count; i++)
                {
                    if (_miniScalableMarkers[i] != null)
                        _miniScalableMarkers[i].localScale = miniScale;
                }
                _ui.MiniRouteRenderer.SetStyle(6.8f * invMini);
            }

            if (_hasPersonalCar)
            {
                if (!_ui.MiniPersonalCarMarker.gameObject.activeSelf) _ui.MiniPersonalCarMarker.gameObject.SetActive(true);
                Vector2 carNorm = _data.WorldToNormalized(_personalCarPos);
                _ui.MiniPersonalCarMarker.anchorMin = carNorm;
                _ui.MiniPersonalCarMarker.anchorMax = carNorm;
                _ui.MiniPersonalCarMarker.anchoredPosition = Vector2.zero;
            }
            else if (_ui.MiniPersonalCarMarker.gameObject.activeSelf)
            {
                _ui.MiniPersonalCarMarker.gameObject.SetActive(false);
            }

            if (hasActiveGps)
            {
                if (!_ui.MiniGpsTargetMarker.gameObject.activeSelf) _ui.MiniGpsTargetMarker.gameObject.SetActive(true);
                Vector2 tNorm = _data.WorldToNormalized(gpsTargetPos);
                _ui.MiniGpsTargetMarker.anchorMin = tNorm;
                _ui.MiniGpsTargetMarker.anchorMax = tNorm;
                _ui.MiniGpsTargetMarker.anchoredPosition = Vector2.zero;
            }
            else if (_ui.MiniGpsTargetMarker.gameObject.activeSelf)
            {
                _ui.MiniGpsTargetMarker.gameObject.SetActive(false);
            }
        }

        private void ToggleMinimap3D()
        {
            _use3DMinimap = !_use3DMinimap;
            ApplyMinimapModeVisuals();
            MapReflectionHelper.ClearUiSelection();
        }

        private void ApplyMinimapModeVisuals()
        {
            if (!IsBuilt) return;

            bool use3D = _use3DMinimap && _minimap3D.IsReady;
            if (_ui.Minimap3DViewObj != null) _ui.Minimap3DViewObj.SetActive(use3D);
            if (_ui.Minimap3DOverlayObj != null) _ui.Minimap3DOverlayObj.SetActive(use3D);
            if (_ui.Minimap2DContentObj != null) _ui.Minimap2DContentObj.SetActive(!use3D);
            if (_ui.Minimap2DArrowObj != null) _ui.Minimap2DArrowObj.SetActive(!use3D);

            if (_ui.ImgToggleMinimap3DBg != null)
            {
                _ui.ImgToggleMinimap3DBg.color = _use3DMinimap
                    ? new Color(0.14f, 0.68f, 0.88f, 1f)
                    : new Color(0.11f, 0.14f, 0.20f, 0.92f);
            }
            if (_ui.TxtToggleMinimap3D != null)
                _ui.TxtToggleMinimap3D.text = _use3DMinimap ? "3D RADAR" : "2D HARİTA";
        }

        private void HandlePanAndZoomInput()
        {
            Vector2 mousePos = MapReflectionHelper.GetMousePosition();
            float scroll = MapReflectionHelper.GetMouseScrollDeltaY();

            if (Mathf.Abs(scroll) > 0.001f && !IsMouseOverRect(_ui.LeftSidebarRt, mousePos) && !IsMouseOverRect(_ui.RightSidebarRt, mousePos))
            {
                float oldTargetZoom = _targetZoom;
                float factor = Mathf.Pow(1.18f, Mathf.Clamp(scroll, -3f, 3f));
                _targetZoom = Mathf.Clamp(_targetZoom * factor, MinZoom, MaxZoom);

                _ui.MapViewportRt.GetWorldCorners(_cornersCache);
                float vpW = _cornersCache[2].x - _cornersCache[0].x;
                float vpH = _cornersCache[2].y - _cornersCache[0].y;
                if (vpW > 1f && vpH > 1f)
                {
                    float u = (mousePos.x - _cornersCache[0].x) / vpW;
                    float v = (mousePos.y - _cornersCache[0].y) / vpH;
                    Rect vpRect = _ui.MapViewportRt.rect;
                    Vector2 localMouse = new Vector2((u - 0.5f) * vpRect.width, (v - 0.5f) * vpRect.height);

                    float ratio = _targetZoom / oldTargetZoom;
                    _targetPanOffset = localMouse - (localMouse - _targetPanOffset) * ratio;
                    _targetPanOffset = ClampPanOffset(_targetPanOffset, _targetZoom);
                }
            }

            if (MapReflectionHelper.GetMouseButtonDown(0) && !IsPointerOverChrome(mousePos))
            {
                _isDragging = true;
                _lastMousePos = mousePos;
                _totalDragDist = 0f;
            }

            if (_isDragging && MapReflectionHelper.GetMouseButton(0))
            {
                Vector2 delta = mousePos - _lastMousePos;
                _lastMousePos = mousePos;
                _totalDragDist += delta.magnitude;

                float sf = MapReflectionHelper.GetCanvasScaleFactor(_ui.RootCanvas);
                _targetPanOffset += delta / sf;
                _targetPanOffset = ClampPanOffset(_targetPanOffset, _targetZoom);
                _panOffset = _targetPanOffset;
            }

            if (_isDragging && MapReflectionHelper.GetMouseButtonUp(0))
            {
                _isDragging = false;
                if (_totalDragDist < 7f)
                    PlaceWaypointAtScreenPos(mousePos);
            }

            if (MapReflectionHelper.GetMouseButtonDown(1) && !IsPointerOverChrome(mousePos))
            {
                PlaceWaypointAtScreenPos(mousePos);
            }
        }

        private void HandleKeyboardPanAndFocus(Vector2 playerPosXZ)
        {
            if (MapReflectionHelper.IsUiInputFocused()) return;

            if (MapReflectionHelper.GetKeyDown(KeyCode.Space))
            {
                FocusOnWorldPos(playerPosXZ, instant: false);
                return;
            }

            float ax = 0f, ay = 0f;
            if (MapReflectionHelper.GetKey(KeyCode.LeftArrow)) ax -= 1f;
            if (MapReflectionHelper.GetKey(KeyCode.RightArrow)) ax += 1f;
            if (MapReflectionHelper.GetKey(KeyCode.DownArrow)) ay -= 1f;
            if (MapReflectionHelper.GetKey(KeyCode.UpArrow)) ay += 1f;

            if (ax != 0f || ay != 0f)
            {
                Vector2 dir = new Vector2(ax, ay).normalized;
                _targetPanOffset -= dir * (950f * Time.unscaledDeltaTime);
                _targetPanOffset = ClampPanOffset(_targetPanOffset, _targetZoom);
            }
        }

        private void OnPersonalCarClicked()
        {
            if (!_hasPersonalCar) return;

            MapBlipData carLoc = new MapBlipData
            {
                Id = "Personal_Car",
                IconKey = "galeri",
                Title = _personalCarName,
                Category = "KİŞİSEL ARAÇ",
                SecurityTag = "PARK HALİNDE",
                Status = "Park Konumu Aktif",
                Description = $"Aracınızın son bilinen/kilitli konumu.\nKoordinat: X {_personalCarPos.x:F0}  •  Z {_personalCarPos.y:F0}",
                WorldPos = _personalCarPos,
                AccentColor = new Color(1.00f, 0.78f, 0.16f, 1f)
            };

            SelectLocation(carLoc);
            StartGpsForLocation(carLoc);
            MapReflectionHelper.ClearUiSelection();
        }

        private void PlaceWaypointAtScreenPos(Vector2 screenPos)
        {
            _ui.MapContentRt.GetWorldCorners(_cornersCache);
            float mapW = _cornersCache[2].x - _cornersCache[0].x;
            float mapH = _cornersCache[2].y - _cornersCache[0].y;
            if (mapW <= 1f || mapH <= 1f) return;

            float nx = (screenPos.x - _cornersCache[0].x) / mapW;
            float ny = (screenPos.y - _cornersCache[0].y) / mapH;
            if (nx < 0f || nx > 1f || ny < 0f || ny > 1f) return;

            Vector2 worldXZ = _data.NormalizedToWorld(new Vector2(nx, ny));
            if (MapReflectionHelper.IsWorldPointUnderwater(worldXZ.x, worldXZ.y))
            {
                _ui.TxtInfoStatus.text = "●  Su üzerine GPS işareti koyulamaz!";
                _ui.TxtInfoStatus.color = new Color(0.95f, 0.35f, 0.35f, 1f);
                return;
            }

            MapBlipData customPin = new MapBlipData
            {
                Id = "Custom_GPS",
                IconKey = "polis",
                Title = "GPS İşareti",
                Category = "KULLANICI İŞARETİ",
                SecurityTag = _data.GetNearestLocationName(worldXZ).ToUpperInvariant(),
                Status = "Yol Rotası Aktif",
                Description = $"Haritada işaretlenen konum.\nKoordinat: X {worldXZ.x:F0}  •  Z {worldXZ.y:F0}",
                WorldPos = worldXZ,
                AccentColor = new Color(0.72f, 0.36f, 0.98f, 1f)
            };

            SelectLocation(customPin);
            StartGpsForLocation(customPin);
            MapReflectionHelper.ClearUiSelection();
        }

        private void SelectLocation(MapBlipData loc)
        {
            _selectedLocation = loc;
            _lastDistText = "";
            _lastEtaText = "";
            _nextMapTextUpdateAt = 0f;

            _ui.TxtInfoTitle.text = loc.Title;
            _ui.TxtInfoCategory.text = (loc.Category ?? "GENEL").ToUpperInvariant();
            _ui.TxtInfoStatus.text = $"●  {loc.Status ?? "Aktif"}";
            _ui.TxtInfoStatus.color = new Color(0.32f, 0.90f, 0.58f, 1f);
            _ui.TxtInfoDesc.text = loc.Description ?? "";
            _ui.ImgInfoAccentBar.color = loc.AccentColor;

            RefreshSidebarHighlights();

            if (Player.LocalPlayer != null)
            {
                Vector3 p = Player.LocalPlayer.transform.position;
                UpdateSelectedInfoDistance(new Vector2(p.x, p.z), false, Vector2.zero, -1f);
            }
        }

        private void OnStartGpsClicked()
        {
            if (_selectedLocation == null)
            {
                _ui.TxtInfoStatus.text = "●  Önce haritadan veya listeden nokta seçin!";
                _ui.TxtInfoStatus.color = new Color(0.95f, 0.72f, 0.25f, 1f);
                MapReflectionHelper.ClearUiSelection();
                return;
            }
            StartGpsForLocation(_selectedLocation);
            MapReflectionHelper.ClearUiSelection();
        }

        private void StartGpsForLocation(MapBlipData loc)
        {
            _controller.ActivateGps(loc.WorldPos, loc.Title, out bool endedAtRoadEdge);
            _ui.TxtInfoStatus.text = endedAtRoadEdge
                ? $"●  Rota en yakın yol kenarına çizildi: {loc.Title}"
                : $"●  Yol Rotası Aktif: {loc.Title}";
            _ui.TxtInfoStatus.color = new Color(0.32f, 0.90f, 0.58f, 1f);
            _nextMapTextUpdateAt = 0f;
            _nextMiniTextUpdateAt = 0f;
        }

        private void OnClearGpsClicked()
        {
            _controller.ClearGps();
            _selectedLocation = null;
            RefreshSidebarHighlights();
            _ui.TxtInfoStatus.text = "●  GPS İşareti Temizlendi";
            _ui.TxtInfoStatus.color = new Color(0.72f, 0.78f, 0.86f, 1f);
            _nextMapTextUpdateAt = 0f;
            _nextMiniTextUpdateAt = 0f;
            MapReflectionHelper.ClearUiSelection();
        }

        private void UpdateSelectedInfoDistance(Vector2 pXZ, bool hasActiveGps, Vector2 gpsTarget, float cachedRoadDist)
        {
            if (_selectedLocation == null) return;

            float dist = (hasActiveGps && cachedRoadDist > 0f && Vector2.Distance(gpsTarget, _selectedLocation.WorldPos) < 5f)
                ? cachedRoadDist
                : Vector2.Distance(pXZ, _selectedLocation.WorldPos);

            int eta = Mathf.Max(1, Mathf.RoundToInt(dist / 16f));
            string dStr = $"{dist:F0} m";
            string eStr = $"~{eta} sn";

            if (_lastDistText != dStr) { _lastDistText = dStr; _ui.TxtInfoDistance.text = dStr; }
            if (_lastEtaText != eStr) { _lastEtaText = eStr; _ui.TxtInfoEta.text = eStr; }
        }

        public void FocusOnWorldPos(Vector2 worldXZ, bool instant)
        {
            if (!IsBuilt) return;
            Vector2 norm = _data.WorldToNormalized(worldXZ);
            Vector2 localPt = (norm - new Vector2(0.5f, 0.5f)) * MapCanvasSize;
            _targetPanOffset = ClampPanOffset(-localPt * _targetZoom, _targetZoom);
            if (instant)
            {
                _zoom = _targetZoom;
                _panOffset = _targetPanOffset;
                ApplyMapTransform();
            }
        }

        private void AdjustZoom(float multiplier)
        {
            float oldTarget = _targetZoom;
            _targetZoom = Mathf.Clamp(_targetZoom * multiplier, MinZoom, MaxZoom);
            float ratio = _targetZoom / oldTarget;
            _targetPanOffset = ClampPanOffset(_targetPanOffset * ratio, _targetZoom);
        }

        private Vector2 ClampPanOffset(Vector2 pan, float zoomLevel)
        {
            float halfViewW = _ui.MapViewportRt.rect.width > 10f ? _ui.MapViewportRt.rect.width * 0.5f : 960f;
            float halfViewH = _ui.MapViewportRt.rect.height > 10f ? _ui.MapViewportRt.rect.height * 0.5f : 540f;
            float halfMap = MapCanvasSize * 0.5f * zoomLevel;

            float maxX = Mathf.Max(160f, halfMap - halfViewW + 300f);
            float maxY = Mathf.Max(160f, halfMap - halfViewH + 160f);
            return new Vector2(Mathf.Clamp(pan.x, -maxX, maxX), Mathf.Clamp(pan.y, -maxY, maxY));
        }

        private void ApplyMapTransform()
        {
            _ui.MapContentRt.localScale = new Vector3(_zoom, _zoom, 1f);
            _ui.MapContentRt.anchoredPosition = _panOffset;

            if (Mathf.Abs(_zoom - _lastAppliedFullZoom) > 0.002f)
            {
                _lastAppliedFullZoom = _zoom;
                float invScale = 1f / Mathf.Pow(Mathf.Max(0.40f, _zoom), 0.72f);
                Vector3 mScale = new Vector3(invScale, invScale, 1f);
                for (int i = 0; i < _scalableMarkers.Count; i++)
                {
                    if (_scalableMarkers[i] != null)
                        _scalableMarkers[i].localScale = mScale;
                }
                _ui.FullRouteRenderer.SetStyle(5.0f * invScale);
            }
        }

        private void ApplyFilter(string key)
        {
            _activeFilterKey = key;
            int mask = 15;
            switch (key)
            {
                case "STATE": mask = 1; break;
                case "BUSINESS": mask = 2; break;
                case "JOBS": mask = 4; break;
                case "ILLEGAL": mask = 8; break;
            }

            foreach (var kv in _ui.FilterTabBgs)
            {
                if (kv.Value == null) continue;
                kv.Value.color = kv.Key == key
                    ? new Color(0.14f, 0.68f, 0.88f, 1f)
                    : new Color(0.11f, 0.14f, 0.20f, 0.92f);
            }

            for (int i = 0; i < _blipBindings.Count; i++)
            {
                bool show = (_blipBindings[i].Data.LayerBit & mask) != 0;
                if (_blipBindings[i].FullObj != null) _blipBindings[i].FullObj.SetActive(show);
            }

            MapReflectionHelper.ClearUiSelection();
        }

        private void ToggleZones()
        {
            _zonesVisible = !_zonesVisible;
            if (_ui.LayerZones != null) _ui.LayerZones.gameObject.SetActive(_zonesVisible);
            if (_ui.ImgToggleZonesBg != null)
            {
                _ui.ImgToggleZonesBg.color = _zonesVisible
                    ? new Color(0.16f, 0.66f, 0.45f, 1f)
                    : new Color(0.11f, 0.14f, 0.20f, 0.92f);
            }
            MapReflectionHelper.ClearUiSelection();
        }

        private void ApplyMapSpritesAndOceanColor()
        {
            if (!IsBuilt) return;

            Sprite chosen = _data.SatelliteSprite ?? _data.ChartSprite;
            _ui.MapBgImage.sprite = chosen;
            _ui.MinimapBgImage.sprite = chosen;

            Color ocean = _data.OceanColor;
            _ui.FullscreenBgImage.color = ocean;
            _ui.ViewportBgImage.color = ocean;
            _ui.MinimapMaskBg.color = ocean;
        }

        private bool IsPointerOverChrome(Vector2 mousePos)
        {
            if (IsMouseOverRect(_ui.TopBarRt, mousePos) ||
                IsMouseOverRect(_ui.LeftSidebarRt, mousePos) ||
                IsMouseOverRect(_ui.RightSidebarRt, mousePos) ||
                IsMouseOverRect(_ui.BottomLeftRt, mousePos) ||
                IsMouseOverRect(_ui.BottomCenterRt, mousePos) ||
                IsMouseOverRect(_ui.BottomRightRt, mousePos))
                return true;

            if (_ui.PersonalCarMarker != null && _ui.PersonalCarMarker.gameObject.activeInHierarchy &&
                IsMouseOverRect(_ui.PersonalCarMarker, mousePos))
                return true;

            for (int i = 0; i < _blipBindings.Count; i++)
            {
                GameObject go = _blipBindings[i].FullObj;
                if (go != null && go.activeInHierarchy && IsMouseOverRect(go.GetComponent<RectTransform>(), mousePos))
                    return true;
            }
            return false;
        }

        private bool IsMouseOverRect(RectTransform rt, Vector2 mousePos)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) return false;
            rt.GetWorldCorners(_cornersCache);
            return mousePos.x >= _cornersCache[0].x && mousePos.x <= _cornersCache[2].x &&
                   mousePos.y >= _cornersCache[0].y && mousePos.y <= _cornersCache[2].y;
        }

        private static string GetBearingHint(Vector2 from, Vector2 to, float playerYaw)
        {
            Vector2 d = to - from;
            float targetAngle = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(playerYaw, targetAngle);
            if (Mathf.Abs(delta) < 18f) return "▲ İLERİ";
            if (Mathf.Abs(delta) > 155f) return "▼ ARKADA";
            return delta > 0 ? $"↗ {delta:F0}° SAĞ" : $"↖ {Mathf.Abs(delta):F0}° SOL";
        }
    }
}
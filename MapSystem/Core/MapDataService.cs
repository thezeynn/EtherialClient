using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using AtelierClothingClient.MapSystem.UI;
using SDG.Unturned;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.MapSystem.Core
{
    public class MapDataService
    {
        public readonly List<MapBlipData> Blips = new List<MapBlipData>();
        public readonly List<MapCityLabelData> Cities = new List<MapCityLabelData>();
        public readonly List<MapZoneData> Zones = new List<MapZoneData>();
        public readonly List<string> CustomRoadKeywords = new List<string>();

        public Texture2D ChartTexture { get; private set; }
        public Texture2D SatelliteTexture { get; private set; }
        public Sprite ChartSprite { get; private set; }
        public Sprite SatelliteSprite { get; private set; }
        public bool HasChart { get; private set; }
        public bool HasSatellite { get; private set; }
        public Color OceanColor { get; private set; } = new Color(0.06f, 0.10f, 0.16f, 1f);

        public float VisualOffsetX { get; set; } = 4.2f;
        public float VisualOffsetZ { get; set; } = -6.0f;
        public float OverrideMapSize { get; set; } = 0f;

        private Text _bridgeText;
        private readonly Queue<string> _bridgeQueue = new Queue<string>();
        private string _lastRawPolled = "";
        private int _lastSeq = -1;
        private float _nextBridgeScanAt;
        private float _nextSyncRequestAt;
        private int _syncAttempts;

        private string[] _chunkBuffer;
        private int _chunksReceived;

        public event System.Action OnDataChanged;
        public event System.Action<bool> OnRoadConfigChanged;
        public event System.Action<string> OnServerCommand;

        public float GetEffectiveMapSize()
        {
            if (OverrideMapSize > 100f) return OverrideMapSize;
            return Mathf.Max(512f, Level.size - (Level.border * 2f));
        }

        public Vector2 WorldToNormalized(Vector2 worldXZ)
        {
            float size = GetEffectiveMapSize();
            return new Vector2(
                Mathf.Clamp01(((worldXZ.x + VisualOffsetX) / size) + 0.5f),
                Mathf.Clamp01(((worldXZ.y + VisualOffsetZ) / size) + 0.5f));
        }

        public Vector2 NormalizedToWorld(Vector2 norm)
        {
            float size = GetEffectiveMapSize();
            return new Vector2(
                ((norm.x - 0.5f) * size) - VisualOffsetX,
                ((norm.y - 0.5f) * size) - VisualOffsetZ);
        }

        public void LoadLevelData(MapTextureFactory texFactory)
        {
            DisposeLevelTextures();
            Blips.Clear();
            Cities.Clear();
            Zones.Clear();
            CustomRoadKeywords.Clear();

            _bridgeText = null;
            _bridgeQueue.Clear();
            _lastRawPolled = "";
            _lastSeq = -1;
            _syncAttempts = 0;
            _nextSyncRequestAt = 0f;
            _chunkBuffer = null;
            _chunksReceived = 0;

            LoadLevelMapTextures(texFactory);
            LoadLevelLocationNodes();
            LoadLocalOverrideConfig();
            OnDataChanged?.Invoke();
        }

        public void PollServerBridge()
        {
            if (_bridgeText == null)
            {
                if (Time.unscaledTime < _nextBridgeScanAt) return;
                _nextBridgeScanAt = Time.unscaledTime + 0.35f;

                GameObject go = GameObject.Find("Bridge_MapData");
                if (go != null)
                {
                    _bridgeText = go.GetComponent<Text>();
                    if (_bridgeText != null)
                    {
                        _lastSeq = -1;
                        _syncAttempts = 0;
                        _bridgeText.RegisterDirtyVerticesCallback(OnBridgeDirty);
                        if (!string.IsNullOrEmpty(_bridgeText.text))
                            _bridgeQueue.Enqueue(_bridgeText.text);
                        return;
                    }
                }

                if (!Provider.isServer)
                {
                    if (_nextSyncRequestAt <= 0f)
                        _nextSyncRequestAt = Time.unscaledTime + 1.8f;

                    if (_syncAttempts < 3 && Time.unscaledTime >= _nextSyncRequestAt)
                    {
                        _syncAttempts++;
                        _nextSyncRequestAt = Time.unscaledTime + 4.0f;
                        ChatManager.sendChat(EChatMode.GLOBAL, "/haritasync");
                    }
                }
                return;
            }

            if (_bridgeQueue.Count == 0 && !string.IsNullOrEmpty(_bridgeText.text) && _bridgeText.text != _lastRawPolled)
                _bridgeQueue.Enqueue(_bridgeText.text);

            while (_bridgeQueue.Count > 0)
            {
                string raw = _bridgeQueue.Dequeue();
                if (string.IsNullOrEmpty(raw)) continue;
                _lastRawPolled = raw;

                int sep = raw.IndexOf('|');
                if (sep <= 0) continue;

                if (!int.TryParse(raw.Substring(0, sep), out int seq) || seq <= _lastSeq) continue;
                _lastSeq = seq;

                HandleBridgePacket(raw.Substring(sep + 1));
            }
        }

        private void OnBridgeDirty()
        {
            if (_bridgeText != null && !string.IsNullOrEmpty(_bridgeText.text))
                _bridgeQueue.Enqueue(_bridgeText.text);
        }

        private void HandleBridgePacket(string body)
        {
            if (string.IsNullOrEmpty(body)) return;

            if (body.StartsWith("CMD|"))
            {
                OnServerCommand?.Invoke(body.Substring(4).Trim().ToUpperInvariant());
                return;
            }

            if (body.StartsWith("CHUNK|"))
            {
                string[] parts = body.Split('|');
                if (parts.Length < 4) return;
                if (!int.TryParse(parts[1], out int idx) || !int.TryParse(parts[2], out int total) || total <= 0) return;

                if (_chunkBuffer == null || _chunkBuffer.Length != total)
                {
                    _chunkBuffer = new string[total];
                    _chunksReceived = 0;
                }

                if (idx >= 0 && idx < total && _chunkBuffer[idx] == null)
                {
                    _chunkBuffer[idx] = parts[3];
                    _chunksReceived++;
                }

                if (_chunksReceived >= total)
                {
                    string joined = string.Concat(_chunkBuffer);
                    _chunkBuffer = null;
                    _chunksReceived = 0;
                    ParseServerMapPayload(DecodeB64(joined));
                }
                return;
            }

            ParseServerMapPayload(body);
        }

        private void ParseServerMapPayload(string payload)
        {
            if (string.IsNullOrEmpty(payload)) return;

            try
            {
                float prevSize = OverrideMapSize;
                string prevKw = string.Join(",", CustomRoadKeywords.ToArray());

                Blips.Clear();
                Zones.Clear();
                bool clearedCities = false;

                string[] lines = payload.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    string[] p = lines[i].Trim().Split('|');
                    if (p.Length < 2) continue;

                    string tag = p[0];
                    if (tag == "CFG" && p.Length >= 4)
                    {
                        if (float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float ox)) VisualOffsetX = ox;
                        if (float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float oz)) VisualOffsetZ = oz;
                        if (float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float ms)) OverrideMapSize = ms;

                        CustomRoadKeywords.Clear();
                        if (p.Length >= 5 && !string.IsNullOrEmpty(p[4]))
                        {
                            string[] kws = DecodeB64(p[4]).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int k = 0; k < kws.Length; k++)
                            {
                                string trimmed = kws[k].Trim().ToLowerInvariant();
                                if (!string.IsNullOrEmpty(trimmed)) CustomRoadKeywords.Add(trimmed);
                            }
                        }
                    }
                    else if (tag == "BLIP" && p.Length >= 6)
                    {
                        if (float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                            float.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
                        {
                            string title = DecodeB64(p[2]);
                            string desc = DecodeB64(p[5]);
                            string cat = p.Length >= 7 ? DecodeB64(p[6]) : "";
                            string sec = p.Length >= 8 ? DecodeB64(p[7]) : "";
                            string status = p.Length >= 9 ? DecodeB64(p[8]) : "";
                            AddBlip(p[1], title, new Vector2(x, z), desc, cat, sec, status);
                        }
                    }
                    else if (tag == "CITY" && p.Length >= 4)
                    {
                        if (!clearedCities) { Cities.Clear(); clearedCities = true; }
                        if (float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                            float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
                        {
                            Cities.Add(new MapCityLabelData { Name = DecodeB64(p[1]), WorldPos = new Vector2(x, z) });
                        }
                    }
                    else if (tag == "ZONE" && p.Length >= 6)
                    {
                        if (float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float r) &&
                            float.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                            float.TryParse(p[5], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
                        {
                            AddZone(DecodeB64(p[1]), p[2], r, new Vector2(x, z));
                        }
                    }
                }

                if (Cities.Count == 0 && !clearedCities)
                    LoadLevelLocationNodes();

                OnDataChanged?.Invoke();

                string newKw = string.Join(",", CustomRoadKeywords.ToArray());
                if (Mathf.Abs(prevSize - OverrideMapSize) > 1f || prevKw != newKw)
                    OnRoadConfigChanged?.Invoke(true);
            }
            catch { }
        }

        private void LoadLevelMapTextures(MapTextureFactory texFactory)
        {
            string levelPath = GetLevelDirectoryPath();
            if (!string.IsNullOrEmpty(levelPath))
            {
                string satPath = Path.Combine(levelPath, "Map.png");
                string chartPath = Path.Combine(levelPath, "Chart.png");

                if (File.Exists(satPath))
                {
                    SatelliteTexture = LoadPngTexture(satPath);
                    if (SatelliteTexture != null)
                    {
                        SatelliteSprite = Sprite.Create(SatelliteTexture, new Rect(0f, 0f, SatelliteTexture.width, SatelliteTexture.height), new Vector2(0.5f, 0.5f), 100f);
                        HasSatellite = true;
                        OceanColor = SampleCornerOceanColor(SatelliteTexture);
                    }
                }

                // Map.png varsa Chart.png hiç yüklenmez (RAM/VRAM tasarrufu)
                if (!HasSatellite && File.Exists(chartPath))
                {
                    ChartTexture = LoadPngTexture(chartPath);
                    if (ChartTexture != null)
                    {
                        ChartSprite = Sprite.Create(ChartTexture, new Rect(0f, 0f, ChartTexture.width, ChartTexture.height), new Vector2(0.5f, 0.5f), 100f);
                        HasChart = true;
                        OceanColor = SampleCornerOceanColor(ChartTexture);
                    }
                }
            }

            if (!HasChart && !HasSatellite && texFactory != null)
            {
                SatelliteSprite = texFactory.GetOrCreateFallbackMapSprite();
                OceanColor = new Color(0.06f, 0.10f, 0.16f, 1f);
            }
        }

        private Texture2D LoadPngTexture(string path)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                if (MapReflectionHelper.LoadImageIntoTexture(tex, bytes, false))
                    return tex;
                UnityEngine.Object.Destroy(tex);
            }
            catch { }
            return null;
        }

        private static Color SampleCornerOceanColor(Texture2D tex)
        {
            try
            {
                Color c = tex.GetPixel(4, 4);
                c.a = 1f;
                return c;
            }
            catch { return new Color(0.06f, 0.10f, 0.16f, 1f); }
        }

        private static string GetLevelDirectoryPath()
        {
            try
            {
                if (Level.info == null) return null;
                Type t = Level.info.GetType();
                PropertyInfo p = t.GetProperty("path", BindingFlags.Public | BindingFlags.Instance);
                if (p != null) return p.GetValue(Level.info, null) as string;
                FieldInfo f = t.GetField("path", BindingFlags.Public | BindingFlags.Instance);
                if (f != null) return f.GetValue(Level.info) as string;
            }
            catch { }
            return null;
        }

        private void LoadLevelLocationNodes()
        {
            try
            {
#pragma warning disable CS0618
                var nodes = LevelNodes.nodes;
#pragma warning restore CS0618
                if (nodes == null) return;

                for (int i = 0; i < nodes.Count; i++)
                {
                    LocationNode locNode = nodes[i] as LocationNode;
                    if (locNode == null || string.IsNullOrWhiteSpace(locNode.name)) continue;

                    Cities.Add(new MapCityLabelData
                    {
                        Name = locNode.name.Trim(),
                        WorldPos = new Vector2(locNode.point.x, locNode.point.z)
                    });
                }
            }
            catch { }
        }

        private void LoadLocalOverrideConfig()
        {
            try
            {
                string dllDir = Path.GetDirectoryName(typeof(MapDataService).Assembly.Location) ?? "";
                string cfgPath = Path.Combine(dllDir, "MapConfig.txt");
                if (!File.Exists(cfgPath)) return;

                string[] lines = File.ReadAllLines(cfgPath);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                    string[] p = line.Split('|');
                    if (p.Length < 2) continue;
                    string tag = p[0].Trim().ToUpperInvariant();

                    if (tag == "OFFSET" && p.Length >= 3)
                    {
                        if (float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float ox)) VisualOffsetX = ox;
                        if (float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float oz)) VisualOffsetZ = oz;
                    }
                    else if (tag == "MAPSIZE" && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float ms))
                    {
                        OverrideMapSize = ms;
                    }
                    else if (tag == "BLIP" && p.Length >= 5)
                    {
                        if (float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float bx) &&
                            float.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out float bz))
                        {
                            string desc = p.Length >= 6 ? p[5] : $"Koordinat: X {bx:F0} • Z {bz:F0}";
                            AddBlip(p[1], p[2], new Vector2(bx, bz), desc);
                        }
                    }
                    else if (tag == "CITY" && p.Length >= 4)
                    {
                        if (float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float cx) &&
                            float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float cz))
                        {
                            Cities.Add(new MapCityLabelData { Name = p[1].Trim(), WorldPos = new Vector2(cx, cz) });
                        }
                    }
                    else if (tag == "ZONE" && p.Length >= 6)
                    {
                        if (float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float rad) &&
                            float.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out float zx) &&
                            float.TryParse(p[5], NumberStyles.Float, CultureInfo.InvariantCulture, out float zz))
                        {
                            AddZone(p[1], p[2], rad, new Vector2(zx, zz));
                        }
                    }
                }
            }
            catch { }
        }

        public void AddBlip(string iconRaw, string title, Vector2 pos, string description = "", string customCat = "", string customSec = "", string customStatus = "")
        {
            string iconKey = MapIconHelper.NormalizeIconKey(iconRaw, customCat, title);
            MapIconHelper.GetDefaultsForIcon(iconKey, out string defCat, out string defSec, out string badge, out int layerBit, out Color accent);

            Blips.Add(new MapBlipData
            {
                Id = $"Blip_{Blips.Count}",
                IconKey = iconKey,
                Title = title,
                Category = !string.IsNullOrWhiteSpace(customCat) ? customCat : defCat,
                SecurityTag = !string.IsNullOrWhiteSpace(customSec) ? customSec : defSec,
                Status = !string.IsNullOrWhiteSpace(customStatus) ? customStatus : "Aktif",
                Description = string.IsNullOrWhiteSpace(description)
                    ? $"{title} konumu.\nKoordinat: X {pos.x:F0}  •  Z {pos.y:F0}"
                    : description,
                WorldPos = pos,
                BadgeLabel = badge,
                LayerBit = layerBit,
                AccentColor = accent
            });
        }

        public void AddZone(string name, string colorRaw, float radiusMeters, Vector2 pos)
        {
            string normColor = MapIconHelper.NormalizeZoneColor(colorRaw, out Color fillColor);
            Zones.Add(new MapZoneData
            {
                Name = name,
                ColorType = normColor,
                RadiusMeters = Mathf.Clamp(radiusMeters, 40f, 600f),
                WorldPos = pos,
                FillColor = fillColor
            });
        }

        public string GetNearestLocationName(Vector2 pos)
        {
            for (int i = 0; i < Zones.Count; i++)
            {
                if (Vector2.Distance(pos, Zones[i].WorldPos) <= Zones[i].RadiusMeters)
                    return Zones[i].Name;
            }

            string best = "Ada Geneli";
            float bestDist = 420f;
            for (int i = 0; i < Cities.Count; i++)
            {
                float d = Vector2.Distance(pos, Cities[i].WorldPos);
                if (d < bestDist) { bestDist = d; best = Cities[i].Name; }
            }

            if (bestDist > 260f)
            {
                float bestBlipDist = 240f;
                for (int i = 0; i < Blips.Count; i++)
                {
                    float d = Vector2.Distance(pos, Blips[i].WorldPos);
                    if (d < bestBlipDist) { bestBlipDist = d; best = Blips[i].Title; }
                }
            }
            return best;
        }

        public void DisposeLevelTextures()
        {
            if (ChartSprite != null) { UnityEngine.Object.Destroy(ChartSprite); ChartSprite = null; }
            if (SatelliteSprite != null) { UnityEngine.Object.Destroy(SatelliteSprite); SatelliteSprite = null; }
            if (ChartTexture != null) { UnityEngine.Object.Destroy(ChartTexture); ChartTexture = null; }
            if (SatelliteTexture != null) { UnityEngine.Object.Destroy(SatelliteTexture); SatelliteTexture = null; }
            HasChart = false;
            HasSatellite = false;
        }

        private static string DecodeB64(string b64)
        {
            if (string.IsNullOrEmpty(b64)) return "";
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(b64)); }
            catch { return ""; }
        }
    }
}
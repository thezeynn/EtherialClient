using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SDG.Unturned;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.DealershipSystem.Core
{
    public class DealershipDataService
    {
        public readonly Dictionary<uint, ShowroomVehicleDto> VehiclesByInstance = new Dictionary<uint, ShowroomVehicleDto>();
        public readonly HashSet<uint> MyOwnedVehicleIds = new HashSet<uint>();
        public readonly Dictionary<uint, PlayerSaleListingDto> ForSaleByInstance = new Dictionary<uint, PlayerSaleListingDto>();

        public bool IsInDealershipZone { get; private set; }
        public string ZoneName { get; private set; } = "Oto Galeri";
        public decimal PlayerBalance { get; private set; }
        public bool HasServerBalance { get; private set; }
        public string CurrencySymbol { get; private set; } = "$";
        public int TestDriveDurationSeconds { get; private set; } = 60;
        public ushort LicensePlateItemId { get; private set; } = 9995;
        public bool AllowCustomPlates { get; private set; } = true;
        public decimal CustomPlatePrice3Digit { get; private set; } = 15000m;
        public decimal CustomPlatePrice2Digit { get; private set; } = 25000m;
        public string CityPlateCode { get; private set; } = "34";
        public bool CloseAtNight { get; private set; } = true;
        public bool HasBridgeConnected => _bridgeS2C != null;

        private Text _bridgeS2C;
        private InputField _bridgeC2S;
        private readonly Queue<string> _queue = new Queue<string>();
        private string _lastRaw = "";
        private int _lastSeq = -1;
        private int _c2sSeq;
        private float _nextScanAt;
        private string[] _chunkBuffer;
        private int _chunksReceived;
        private GameObject _virtualBridgeRoot;

        public event System.Action OnVehiclesUpdated;
        public event System.Action OnBalanceUpdated;
        public event System.Action OnListingsUpdated;
        public event System.Action<uint, string, int> OnTestStarted;
        public event System.Action<int> OnTestTick;
        public event System.Action<string> OnTestEnded;
        public event System.Action<bool, string> OnToastReceived;
        public event System.Action<Vector3, string> OnVehiclePurchased;

        public void Reset()
        {
            VehiclesByInstance.Clear();
            MyOwnedVehicleIds.Clear();
            ForSaleByInstance.Clear();
            IsInDealershipZone = false;
            HasServerBalance = false;
            LicensePlateItemId = 9995;
            AllowCustomPlates = true;
            CustomPlatePrice3Digit = 15000m;
            CustomPlatePrice2Digit = 25000m;
            CityPlateCode = "34";
            CloseAtNight = true;
            _bridgeS2C = null;
            _bridgeC2S = null;
            _queue.Clear();
            _lastRaw = "";
            _lastSeq = -1;
            _c2sSeq = 0;
            _chunkBuffer = null;
            _chunksReceived = 0;

            if (_virtualBridgeRoot != null)
            {
                UnityEngine.Object.Destroy(_virtualBridgeRoot);
                _virtualBridgeRoot = null;
            }
        }

        public void PollServerBridge()
        {
            if (_bridgeS2C == null)
            {
                if (Time.unscaledTime < _nextScanAt) return;
                _nextScanAt = Time.unscaledTime + 0.40f;

                GameObject go = GameObject.Find("Bridge_Galeri_S2C");
                if (go == null)
                    go = EnsureVirtualBridgeReceiver();
                if (go == null) return;

                _bridgeS2C = go.GetComponent<Text>();
                if (_bridgeS2C == null) return;

                GameObject c2sGo = GameObject.Find("Bridge_Galeri_C2S");
                if (c2sGo != null) _bridgeC2S = c2sGo.GetComponent<InputField>();

                _lastSeq = -1;
                _bridgeS2C.RegisterDirtyVerticesCallback(OnBridgeDirty);
                if (!string.IsNullOrEmpty(_bridgeS2C.text))
                    _queue.Enqueue(_bridgeS2C.text);

                SendToServer("READY");
                return;
            }

            if (_virtualBridgeRoot != null)
                DealershipReflectionHelper.RegisterVirtualUiEffect(25405, _virtualBridgeRoot);

            if (_queue.Count == 0 && !string.IsNullOrEmpty(_bridgeS2C.text) && _bridgeS2C.text != _lastRaw)
                _queue.Enqueue(_bridgeS2C.text);

            while (_queue.Count > 0)
            {
                string raw = _queue.Dequeue();
                if (string.IsNullOrEmpty(raw)) continue;
                _lastRaw = raw;

                int sep = raw.IndexOf('|');
                if (sep <= 0) continue;
                if (!int.TryParse(raw.Substring(0, sep), out int seq)) continue;

                string body = raw.Substring(sep + 1);
                if (seq <= _lastSeq)
                {
                    if (body.StartsWith("INIT|"))
                        _lastSeq = seq - 1;
                    else
                        continue;
                }

                _lastSeq = seq;
                try { HandlePacket(body); } catch { }
            }
        }

        private GameObject EnsureVirtualBridgeReceiver()
        {
            if (_virtualBridgeRoot == null)
            {
                _virtualBridgeRoot = new GameObject("_AtelierGaleriVirtualBridge", typeof(RectTransform));
                UnityEngine.Object.DontDestroyOnLoad(_virtualBridgeRoot);
                DealershipReflectionHelper.ConfigureOverlayCanvas(_virtualBridgeRoot, 0);

                GameObject s2cObj = new GameObject("Bridge_Galeri_S2C", typeof(RectTransform), typeof(Text));
                s2cObj.transform.SetParent(_virtualBridgeRoot.transform, false);
                Text txt = s2cObj.GetComponent<Text>();
                txt.text = "";
                txt.color = Color.clear;
                txt.raycastTarget = false;
            }

            DealershipReflectionHelper.RegisterVirtualUiEffect(25405, _virtualBridgeRoot);
            Transform tr = _virtualBridgeRoot.transform.Find("Bridge_Galeri_S2C");
            return tr != null ? tr.gameObject : null;
        }

        private void OnBridgeDirty()
        {
            if (_bridgeS2C != null && !string.IsNullOrEmpty(_bridgeS2C.text))
                _queue.Enqueue(_bridgeS2C.text);
        }

        public bool SendToServer(string payload)
        {
            _c2sSeq++;
            string pkt = $"{_c2sSeq}|{payload}";

            if (_bridgeC2S != null)
            {
                _bridgeC2S.text = pkt;
                _bridgeC2S.onEndEdit.Invoke(pkt);
                return true;
            }

            return DealershipReflectionHelper.TrySendEffectText("Bridge_Galeri_C2S", pkt);
        }

        private void HandlePacket(string body)
        {
            if (string.IsNullOrEmpty(body)) return;

            if (body.StartsWith("INIT|"))
            {
                string[] p = body.Split('|');
                if (p.Length >= 5)
                {
                    if (decimal.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out decimal bal))
                    {
                        PlayerBalance = bal;
                        HasServerBalance = true;
                    }
                    CurrencySymbol = DecodeB64(p[3]);
                    if (string.IsNullOrEmpty(CurrencySymbol)) CurrencySymbol = "$";
                    if (int.TryParse(p[4], out int dur) && dur > 0) TestDriveDurationSeconds = dur;
                    if (p.Length >= 6 && ushort.TryParse(p[5], out ushort plateId) && plateId != 0)
                        LicensePlateItemId = plateId;
                    if (p.Length >= 7)
                        AllowCustomPlates = p[6] == "1";
                    if (p.Length >= 8 && decimal.TryParse(p[7], NumberStyles.Float, CultureInfo.InvariantCulture, out decimal p3))
                        CustomPlatePrice3Digit = p3;
                    if (p.Length >= 9 && decimal.TryParse(p[8], NumberStyles.Float, CultureInfo.InvariantCulture, out decimal p2))
                        CustomPlatePrice2Digit = p2;
                    if (p.Length >= 10)
                    {
                        string code = DecodeB64(p[9]);
                        if (!string.IsNullOrWhiteSpace(code)) CityPlateCode = code;
                    }
                    if (p.Length >= 11)
                        CloseAtNight = p[10] == "1";
                    OnBalanceUpdated?.Invoke();
                }
            }
            else if (body.StartsWith("ZONE|"))
            {
                string[] p = body.Split('|');
                if (p.Length >= 3)
                {
                    IsInDealershipZone = p[1] == "1";
                    string zn = DecodeB64(p[2]);
                    if (!string.IsNullOrWhiteSpace(zn)) ZoneName = zn;
                    if (!IsInDealershipZone) VehiclesByInstance.Clear();
                    OnVehiclesUpdated?.Invoke();
                }
            }
            else if (body.StartsWith("VEHICLES|"))
            {
                ParseVehiclesPayload(body.Substring(9));
            }
            else if (body.StartsWith("VEH_CHUNK|"))
            {
                string[] p = body.Split('|');
                if (p.Length < 4) return;
                if (!int.TryParse(p[1], out int idx) || !int.TryParse(p[2], out int total) || total <= 0) return;

                if (_chunkBuffer == null || _chunkBuffer.Length != total)
                {
                    _chunkBuffer = new string[total];
                    _chunksReceived = 0;
                }
                if (idx >= 0 && idx < total && _chunkBuffer[idx] == null)
                {
                    _chunkBuffer[idx] = p[3];
                    _chunksReceived++;
                }
                if (_chunksReceived >= total)
                {
                    string joined = string.Concat(_chunkBuffer);
                    _chunkBuffer = null;
                    _chunksReceived = 0;
                    ParseVehiclesPayload(DecodeB64(joined));
                }
            }
            else if (body.StartsWith("MY_VEHICLES|"))
            {
                MyOwnedVehicleIds.Clear();
                string listStr = body.Substring(12);
                string[] ids = listStr.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < ids.Length; i++)
                {
                    if (uint.TryParse(ids[i], out uint id))
                        MyOwnedVehicleIds.Add(id);
                }
                OnListingsUpdated?.Invoke();
            }
            else if (body.StartsWith("FOR_SALE|"))
            {
                ForSaleByInstance.Clear();
                string data = body.Substring(9);
                string[] lines = data.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    string[] f = lines[i].Split(';');
                    if (f.Length < 4 || !uint.TryParse(f[0], out uint id)) continue;
                    decimal.TryParse(f[1], NumberStyles.Float, CultureInfo.InvariantCulture, out decimal price);
                    ForSaleByInstance[id] = new PlayerSaleListingDto
                    {
                        InstanceId = id,
                        Price = price,
                        SellerName = DecodeB64(f[2]),
                        LicensePlate = DecodeB64(f[3])
                    };
                }
                OnListingsUpdated?.Invoke();
            }
            else if (body.StartsWith("TEST_START|"))
            {
                string[] p = body.Split('|');
                if (p.Length >= 4)
                {
                    uint.TryParse(p[1], out uint id);
                    string vName = DecodeB64(p[2]);
                    int.TryParse(p[3], out int dur);
                    OnTestStarted?.Invoke(id, vName, Math.Max(1, dur));
                }
            }
            else if (body.StartsWith("TEST_TICK|"))
            {
                string[] p = body.Split('|');
                if (p.Length >= 2 && int.TryParse(p[1], out int sec))
                    OnTestTick?.Invoke(sec);
            }
            else if (body.StartsWith("TEST_END|"))
            {
                string reason = body.Length > 9 ? DecodeB64(body.Substring(9)) : "";
                OnTestEnded?.Invoke(reason);
            }
            else if (body.StartsWith("PURCHASED|"))
            {
                string[] p = body.Split('|');
                if (p.Length >= 5 &&
                    float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float px) &&
                    float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float py) &&
                    float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float pz))
                {
                    OnVehiclePurchased?.Invoke(new Vector3(px, py, pz), DecodeB64(p[4]));
                }
            }
            else if (body.StartsWith("TOAST|"))
            {
                string[] p = body.Split('|');
                if (p.Length >= 3)
                    OnToastReceived?.Invoke(p[1] == "1", DecodeB64(p[2]));
            }
        }

        private void ParseVehiclesPayload(string data)
        {
            VehiclesByInstance.Clear();
            if (!string.IsNullOrEmpty(data))
            {
                string[] lines = data.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    string[] f = lines[i].Split(';');
                    if (f.Length < 13) continue;

                    if (!uint.TryParse(f[0], out uint instId)) continue;
                    ushort.TryParse(f[1], out ushort vehId);
                    decimal.TryParse(f[4], NumberStyles.Float, CultureInfo.InvariantCulture, out decimal price);
                    float.TryParse(f[5], NumberStyles.Float, CultureInfo.InvariantCulture, out float spd);
                    ushort.TryParse(f[6], out ushort fuel);
                    byte.TryParse(f[7], out byte seats);
                    byte.TryParse(f[8], out byte tCols);
                    byte.TryParse(f[9], out byte tRows);
                    float.TryParse(f[10], NumberStyles.Float, CultureInfo.InvariantCulture, out float px);
                    float.TryParse(f[11], NumberStyles.Float, CultureInfo.InvariantCulture, out float py);
                    float.TryParse(f[12], NumberStyles.Float, CultureInfo.InvariantCulture, out float pz);

                    ShowroomVehicleDto dto = new ShowroomVehicleDto
                    {
                        InstanceId = instId,
                        VehicleId = vehId,
                        Name = DecodeB64(f[2]),
                        Category = DecodeB64(f[3]),
                        Price = price,
                        HasServerPrice = true,
                        MaxSpeedKmh = spd,
                        FuelMax = fuel,
                        SeatCount = seats,
                        TrunkCols = tCols,
                        TrunkRows = tRows,
                        Position = new Vector3(px, py, pz)
                    };

                    if (f.Length >= 14 && !string.IsNullOrEmpty(f[13]))
                    {
                        string[] vars = f[13].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                        for (int v = 0; v < vars.Length; v++)
                        {
                            string[] vp = vars[v].Split(':');
                            if (vp.Length >= 3 && ushort.TryParse(vp[0], out ushort vId))
                            {
                                dto.Variants.Add(new VehicleColorVariantDto
                                {
                                    VehicleId = vId,
                                    ColorHex = vp[1],
                                    Name = DecodeB64(vp[2])
                                });
                            }
                        }
                    }

                    VehiclesByInstance[instId] = dto;
                }
            }
            OnVehiclesUpdated?.Invoke();
        }

        public static string EncodeB64(string text)
        {
            return string.IsNullOrEmpty(text) ? "" : Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
        }

        private static string DecodeB64(string b64)
        {
            if (string.IsNullOrEmpty(b64)) return "";
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(b64)); }
            catch { return ""; }
        }
    }
}
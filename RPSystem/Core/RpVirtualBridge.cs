using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.RPSystem.Core
{
    public class RpVirtualBridge
    {
        private readonly short _effectKey;
        private readonly string _rootName;
        private readonly string _s2cName;
        private readonly string _c2sName;
        private readonly bool _retryReadyUntilAck;
        private readonly float _initialReadyDelay;

        private GameObject _rootObj;
        private Text _s2cText;
        private readonly Queue<string> _queue = new Queue<string>();
        private string _lastRaw = "";
        private int _lastSeq = -1;
        private int _c2sSeq;
        private float _nextScanAt;
        private bool _receivedAnyPacket;
        private float _nextReadyAt;
        private int _readyAttempts;

        private string[] _chunkBuffer;
        private int _chunksReceived;

        public event Action<string> OnPacketReceived;

        public RpVirtualBridge(
            short effectKey,
            string rootName,
            string s2cName,
            string c2sName,
            bool retryReadyUntilAck = true,
            float initialReadyDelay = 0.35f)
        {
            _effectKey = effectKey;
            _rootName = rootName;
            _s2cName = s2cName;
            _c2sName = c2sName;
            _retryReadyUntilAck = retryReadyUntilAck;
            _initialReadyDelay = Mathf.Max(0.05f, initialReadyDelay);
        }

        public void Reset()
        {
            _s2cText = null;
            _queue.Clear();
            _lastRaw = "";
            _lastSeq = -1;
            _c2sSeq = 0;
            _receivedAnyPacket = false;
            _nextReadyAt = 0f;
            _readyAttempts = 0;
            _chunkBuffer = null;
            _chunksReceived = 0;

            if (_rootObj != null)
            {
                UnityEngine.Object.Destroy(_rootObj);
                _rootObj = null;
            }
        }

        public void Poll()
        {
            if (_s2cText == null)
            {
                if (Time.unscaledTime < _nextScanAt) return;
                _nextScanAt = Time.unscaledTime + 0.25f;

                GameObject go = GameObject.Find(_s2cName) ?? EnsureVirtualReceiver();
                if (go == null) return;

                _s2cText = go.GetComponent<Text>();
                if (_s2cText == null) return;

                _lastSeq = -1;
                _s2cText.RegisterDirtyVerticesCallback(OnDirty);
                if (!string.IsNullOrEmpty(_s2cText.text))
                    _queue.Enqueue(_s2cText.text);

                _readyAttempts = 0;
                _nextReadyAt = Time.unscaledTime + _initialReadyDelay;
                return;
            }

            if (_rootObj != null)
                RpUiReflectionHelper.RegisterVirtualUiEffect(_effectKey, _rootObj);

            if (!_receivedAnyPacket && Time.unscaledTime >= _nextReadyAt)
            {
                if (_readyAttempts == 0 || (_retryReadyUntilAck && _readyAttempts < 20))
                {
                    _readyAttempts++;
                    _nextReadyAt = Time.unscaledTime + 2.1f;
                    SendToServer("READY");
                }
            }

            if (_queue.Count == 0 && !string.IsNullOrEmpty(_s2cText.text) && _s2cText.text != _lastRaw)
                _queue.Enqueue(_s2cText.text);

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
                    if (body.StartsWith("OPEN|") || body.StartsWith("SYNC|") || body.StartsWith("HUD|") || body.StartsWith("CHUNK|0|"))
                        _lastSeq = seq - 1;
                    else
                        continue;
                }

                _lastSeq = seq;
                _receivedAnyPacket = true;
                HandleBody(body);
            }
        }

        private void HandleBody(string body)
        {
            if (string.IsNullOrEmpty(body)) return;

            if (body.StartsWith("CHUNK|"))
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
                    string decoded = DecodeB64(joined);
                    if (!string.IsNullOrEmpty(decoded))
                        OnPacketReceived?.Invoke(decoded);
                }
                return;
            }

            OnPacketReceived?.Invoke(body);
        }

        private GameObject EnsureVirtualReceiver()
        {
            if (_rootObj == null)
            {
                _rootObj = new GameObject(_rootName, typeof(RectTransform));
                UnityEngine.Object.DontDestroyOnLoad(_rootObj);
                RpUiReflectionHelper.ConfigureOverlayCanvas(_rootObj, 0);

                GameObject s2cObj = new GameObject(_s2cName, typeof(RectTransform), typeof(Text));
                s2cObj.transform.SetParent(_rootObj.transform, false);
                Text txt = s2cObj.GetComponent<Text>();
                txt.text = "";
                txt.color = Color.clear;
                txt.raycastTarget = false;
            }

            RpUiReflectionHelper.RegisterVirtualUiEffect(_effectKey, _rootObj);
            Transform tr = _rootObj.transform.Find(_s2cName);
            return tr != null ? tr.gameObject : null;
        }

        private void OnDirty()
        {
            if (_s2cText != null && !string.IsNullOrEmpty(_s2cText.text))
                _queue.Enqueue(_s2cText.text);
        }

        public bool SendToServer(string payload)
        {
            _c2sSeq++;
            string pkt = $"{_c2sSeq}|{payload}";
            return RpUiReflectionHelper.TrySendEffectText(_c2sName, pkt);
        }

        public static string EncodeB64(string text)
        {
            return string.IsNullOrEmpty(text) ? "" : Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
        }

        public static string DecodeB64(string b64)
        {
            if (string.IsNullOrEmpty(b64)) return "";
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(b64)); }
            catch { return ""; }
        }
    }
}
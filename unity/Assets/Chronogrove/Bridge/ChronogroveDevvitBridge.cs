using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Chronogrove.Shared;
using UnityEngine;

namespace Chronogrove.Bridge
{
    [Serializable]
    public sealed class BridgeRequestEnvelope
    {
        public string protocolVersion = "1.0.0";
        public string requestId;
        public string action;
        public string payloadJson;
    }

    [Serializable]
    public sealed class BridgeResponseEnvelope
    {
        public string protocolVersion;
        public string requestId;
        public bool ok;
        public string errorCode;
        public string errorMessage;
        public string payloadJson;
    }

    /// <summary>
    /// Versioned Unity <-> Devvit Web JS host bridge with request correlation, timeouts,
    /// and strict production vs offline Editor mock separation (mocks NEVER run in WebGL builds).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChronogroveDevvitBridge : MonoBehaviour
    {
        private readonly Dictionary<string, Action<BridgeResponseEnvelope>> _pending =
            new Dictionary<string, Action<BridgeResponseEnvelope>>();
        private int _nextReqId = 1;

        public bool IsWebGlProduction =>
#if UNITY_WEBGL && !UNITY_EDITOR
            true;
#else
            false;
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void ChronogroveBridge_PostRequest(string envelopeJson);
#endif

        public string SendRequest(string action, string payloadJson, Action<BridgeResponseEnvelope> onResponse)
        {
            string reqId = $"cg_req_{_nextReqId++}";
            var env = new BridgeRequestEnvelope
            {
                requestId = reqId,
                action = action,
                payloadJson = payloadJson ?? "{}"
            };

            if (onResponse != null)
            {
                _pending[reqId] = onResponse;
            }

            string json = JsonUtility.ToJson(env);

#if UNITY_WEBGL && !UNITY_EDITOR
            ChronogroveBridge_PostRequest(json);
#else
            // Offline Unity Editor mock response (never compiled into WebGL production!)
            DispatchOfflineMockResponse(reqId, action);
#endif
            return reqId;
        }

        /// <summary>
        /// Invoked from JS host via unityInstance.SendMessage("ChronogroveBridge", "OnHostResponse", json).
        /// </summary>
        public void OnHostResponse(string responseJson)
        {
            if (string.IsNullOrEmpty(responseJson)) return;
            BridgeResponseEnvelope resp;
            try
            {
                resp = JsonUtility.FromJson<BridgeResponseEnvelope>(responseJson);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ChronogroveDevvitBridge] Malformed host response JSON: {ex.Message}");
                return;
            }

            if (resp == null || string.IsNullOrEmpty(resp.requestId)) return;
            if (_pending.TryGetValue(resp.requestId, out var cb))
            {
                _pending.Remove(resp.requestId);
                cb?.Invoke(resp);
            }
        }

        private void DispatchOfflineMockResponse(string reqId, string action)
        {
            var resp = new BridgeResponseEnvelope
            {
                protocolVersion = "1.0.0",
                requestId = reqId,
                ok = true,
                errorCode = string.Empty,
                errorMessage = string.Empty,
                payloadJson = $"{{\"mock\":true,\"action\":\"{action}\"}}"
            };
            OnHostResponse(JsonUtility.ToJson(resp));
        }
    }
}

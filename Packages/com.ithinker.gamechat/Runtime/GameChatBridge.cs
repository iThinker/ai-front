using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace IThinker.GameChat
{
    internal sealed class GameChatBridge
    {
        private const string BaseUrl = "http://127.0.0.1:47653/v1/game-sessions";
        private string sessionId;
        private string updateToken;
        private UnityWebRequest activeRequest;

        internal bool HasSession => sessionId != null;
        internal bool Succeeded { get; private set; }

        internal static bool IsSupported
        {
            get
            {
#if UNITY_EDITOR || UNITY_STANDALONE
                return true;
#else
                return false;
#endif
            }
        }

        internal IEnumerator Synchronize(byte[] body)
        {
            var creating = !HasSession;
            yield return Request(creating ? "POST" : "PUT", creating ? "" : "/" + sessionId, body);
            if (!Succeeded)
            {
                Revoke();
                yield break;
            }
        }

        internal IEnumerator Open(GameChatProvider provider)
        {
            var body = Encoding.UTF8.GetBytes("{\"provider\":\"" + GameChatPayload.ProviderId(provider) + "\"}");
            yield return Request("POST", "/" + sessionId + "/open", body);
        }

        internal void Abort()
        {
            if (activeRequest == null) return;
            activeRequest.Abort();
            activeRequest.Dispose();
            activeRequest = null;
            Succeeded = false;
        }

        internal void Revoke()
        {
            if (!HasSession) return;
            var request = NewRequest("DELETE", "/" + sessionId, null);
            sessionId = null;
            updateToken = null;
            try
            {
                request.SendWebRequest().completed += _ => request.Dispose();
            }
            catch (InvalidOperationException)
            {
                request.Dispose();
            }
        }

        private IEnumerator Request(string method, string suffix, byte[] body)
        {
            Succeeded = false;
            var request = NewRequest(method, suffix, body);
            activeRequest = request;
            UnityWebRequestAsyncOperation operation = null;
            try
            {
                operation = request.SendWebRequest();
            }
            catch (InvalidOperationException)
            {
                activeRequest = null;
                request.Dispose();
            }
            if (operation == null)
            {
                if (activeRequest == request)
                {
                    activeRequest = null;
                    request.Dispose();
                }
                yield break;
            }
            yield return operation;
            if (activeRequest != request) yield break;
            try
            {
                Succeeded = request.result == UnityWebRequest.Result.Success;
                if (Succeeded && suffix.Length == 0)
                {
                    var response = JsonUtility.FromJson<SessionResponse>(request.downloadHandler.text);
                    Succeeded = response != null && IsOpaque(response.sessionId) && IsOpaque(response.updateToken);
                    if (Succeeded)
                    {
                        sessionId = response.sessionId;
                        updateToken = response.updateToken;
                    }
                }
            }
            catch (ArgumentException)
            {
                Succeeded = false;
            }
            finally
            {
                activeRequest = null;
                request.Dispose();
            }
        }

        private UnityWebRequest NewRequest(string method, string suffix, byte[] body)
        {
            var request = new UnityWebRequest(BaseUrl + suffix, method)
            {
                timeout = 5,
                redirectLimit = 0,
                downloadHandler = new DownloadHandlerBuffer()
            };
            if (body != null)
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.SetRequestHeader("Content-Type", "application/json");
            }
            if (HasSession)
                request.SetRequestHeader("Authorization", "Bearer " + updateToken);
            return request;
        }

        private static bool IsOpaque(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 256) return false;
            foreach (var character in value)
            {
                if (!(character >= 'a' && character <= 'z') && !(character >= 'A' && character <= 'Z') &&
                    !(character >= '0' && character <= '9') && character != '-' && character != '_')
                    return false;
            }
            return true;
        }

        [Serializable]
        private sealed class SessionResponse
        {
            public string sessionId;
            public string updateToken;
        }
    }
}

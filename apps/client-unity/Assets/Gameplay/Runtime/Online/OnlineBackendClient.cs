using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace HuyenLo.Probes.Online
{
    [Serializable]
    public sealed class OnlineAuthRequest
    {
        public string username;
        public string password;
    }

    [Serializable]
    public sealed class OnlineCharacterSummary
    {
        public long characterId;
        public string name;
        public int level;
        public int classId;
        public int headIndex;
        public int outfitId;
        public long gold;
        public string lastMapId;
    }

    [Serializable]
    public sealed class OnlineAuthResponse
    {
        public long accountId;
        public string username;
        public string accessToken;
        public string refreshToken;
        public string accessExpiresAtUtc;
        public OnlineCharacterSummary[] characters;
    }

    [Serializable]
    public sealed class OnlineCreateCharacterRequest
    {
        public string name;
        public int headIndex;
    }

    [Serializable]
    public sealed class OnlineTicketResponse
    {
        public string ticketId;
        public long characterId;
        public string expiresAtUtc;
        public string gameServerHost;
        public int gameServerPort;
    }

    [Serializable]
    public sealed class OnlineApiError
    {
        public string code;
        public string message;
    }

    [Serializable]
    internal sealed class CharacterListWrapper
    {
        public OnlineCharacterSummary[] items;
    }

    public sealed class OnlineApiResult<T>
    {
        public bool ok;
        public long statusCode;
        public bool networkUnreachable;
        public string errorCode;
        public string errorMessage;
        public T data;
    }

    public sealed class OnlineSessionState
    {
        public bool isOnlineMode;
        public string apiBaseUrl;
        public long accountId;
        public string username;
        public string accessToken;
        public string refreshToken;
        public readonly List<OnlineCharacterSummary> characters = new List<OnlineCharacterSummary>();
        public OnlineCharacterSummary selectedCharacter;
        public OnlineTicketResponse activeTicket;

        public void Clear()
        {
            isOnlineMode = false;
            accountId = 0;
            username = string.Empty;
            accessToken = string.Empty;
            refreshToken = string.Empty;
            characters.Clear();
            selectedCharacter = null;
            activeTicket = null;
        }
    }

    /// <summary>
    /// Async UnityWebRequest client for the ASP.NET Core 8 backend API (ONL-02).
    /// Runs on Unity SynchronizationContext without blocking the main thread.
    /// </summary>
    public static class OnlineBackendClient
    {
        public static async Task<bool> CheckHealthAsync(string baseUrl = null)
        {
            string url = TrimSlash(baseUrl ?? OnlineConfig.ApiBaseUrl) + "/health";
            using var req = UnityWebRequest.Get(url);
            req.timeout = 2;
            await SendAsync(req);
            return req.result == UnityWebRequest.Result.Success && req.responseCode == 200;
        }

        public static Task<OnlineApiResult<OnlineAuthResponse>> LoginAsync(string username, string password, string baseUrl = null) =>
            SendJsonAsync<OnlineAuthResponse>("POST", "/api/v1/auth/login",
                new OnlineAuthRequest { username = username, password = password }, null, baseUrl);

        public static Task<OnlineApiResult<OnlineAuthResponse>> RegisterAsync(string username, string password, string baseUrl = null) =>
            SendJsonAsync<OnlineAuthResponse>("POST", "/api/v1/auth/register",
                new OnlineAuthRequest { username = username, password = password }, null, baseUrl);

        public static Task<OnlineApiResult<OnlineCharacterSummary>> CreateCharacterAsync(string accessToken, string name, int headIndex, string baseUrl = null) =>
            SendJsonAsync<OnlineCharacterSummary>("POST", "/api/v1/characters",
                new OnlineCreateCharacterRequest { name = name, headIndex = headIndex }, accessToken, baseUrl);

        public static Task<OnlineApiResult<OnlineTicketResponse>> RequestTicketAsync(string accessToken, long characterId, string baseUrl = null) =>
            SendJsonAsync<OnlineTicketResponse>("POST", $"/api/v1/characters/{characterId}/ticket", null, accessToken, baseUrl);

        public static async Task<OnlineApiResult<OnlineCharacterSummary[]>> ListCharactersAsync(string accessToken, string baseUrl = null)
        {
            var res = await SendJsonAsync<CharacterListWrapper>("GET", "/api/v1/characters", null, accessToken, baseUrl, wrapArray: true);
            return new OnlineApiResult<OnlineCharacterSummary[]>
            {
                ok = res.ok,
                statusCode = res.statusCode,
                networkUnreachable = res.networkUnreachable,
                errorCode = res.errorCode,
                errorMessage = res.errorMessage,
                data = res.data != null ? res.data.items : Array.Empty<OnlineCharacterSummary>()
            };
        }

        private static async Task<OnlineApiResult<T>> SendJsonAsync<T>(
            string method,
            string path,
            object body,
            string bearerToken,
            string baseUrl,
            bool wrapArray = false)
        {
            string url = TrimSlash(baseUrl ?? OnlineConfig.ApiBaseUrl) + path;
            using var req = new UnityWebRequest(url, method);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = 8;
            req.SetRequestHeader("Accept", "application/json");
            if (!string.IsNullOrEmpty(bearerToken))
                req.SetRequestHeader("Authorization", "Bearer " + bearerToken);

            if (body != null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(body));
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.SetRequestHeader("Content-Type", "application/json");
            }
            else if (method == "POST")
            {
                req.uploadHandler = new UploadHandlerRaw(Array.Empty<byte>());
                req.SetRequestHeader("Content-Type", "application/json");
            }

            await SendAsync(req);

            if (req.result == UnityWebRequest.Result.ConnectionError)
            {
                return new OnlineApiResult<T>
                {
                    ok = false,
                    statusCode = 0,
                    networkUnreachable = true,
                    errorCode = "NETWORK_UNREACHABLE",
                    errorMessage = $"Không kết nối được Backend ({TrimSlash(baseUrl ?? OnlineConfig.ApiBaseUrl)})."
                };
            }

            string raw = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;
            if (req.responseCode >= 200 && req.responseCode < 300)
            {
                if (wrapArray)
                    raw = "{\"items\":" + (string.IsNullOrWhiteSpace(raw) ? "[]" : raw) + "}";
                T parsed = string.IsNullOrWhiteSpace(raw) ? default : JsonUtility.FromJson<T>(raw);
                return new OnlineApiResult<T> { ok = true, statusCode = req.responseCode, data = parsed };
            }

            OnlineApiError err = null;
            if (!string.IsNullOrWhiteSpace(raw))
            {
                try { err = JsonUtility.FromJson<OnlineApiError>(raw); }
                catch { }
            }

            return new OnlineApiResult<T>
            {
                ok = false,
                statusCode = req.responseCode,
                errorCode = err != null && !string.IsNullOrEmpty(err.code) ? err.code : $"HTTP_{req.responseCode}",
                errorMessage = err != null && !string.IsNullOrEmpty(err.message) ? err.message : $"Lỗi máy chủ ({req.responseCode})."
            };
        }

        private static Task SendAsync(UnityWebRequest req)
        {
            var tcs = new TaskCompletionSource<bool>();
            var op = req.SendWebRequest();
            op.completed += _ => tcs.TrySetResult(true);
            return tcs.Task;
        }

        private static string TrimSlash(string url) => string.IsNullOrEmpty(url) ? OnlineConfig.DefaultApiUrl : url.TrimEnd('/');
    }
}

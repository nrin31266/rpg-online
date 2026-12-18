using System;
using System.Collections.Generic;
using System.Globalization;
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
    internal sealed class RefreshRequest
    {
        public string refreshToken;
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

        public bool IsValidFor(long selectedId, DateTimeOffset now, out DateTimeOffset expiry) =>
            DateTimeOffset.TryParse(expiresAtUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out expiry) && expiry > now &&
            selectedId > 0 && characterId == selectedId &&
            Guid.TryParse(ticketId, out var id) && id != Guid.Empty &&
            !string.IsNullOrWhiteSpace(gameServerHost) && Uri.CheckHostName(gameServerHost) != UriHostNameType.Unknown &&
            gameServerPort > 0 && gameServerPort <= ushort.MaxValue &&
            (OnlineConfig.Installed?.Accepts(gameServerHost, gameServerPort) ?? true);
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

        private int sessionVersion;
        private Task<OnlineApiResult<OnlineAuthResponse>> pendingRefresh;

        public void ApplyLogin(OnlineAuthResponse auth)
        {
            Clear();
            isOnlineMode = true;
            accountId = auth.accountId;
            username = auth.username;
            accessToken = auth.accessToken;
            refreshToken = auth.refreshToken;
            SetCharacters(auth.characters);
        }

        public void SetCharacters(OnlineCharacterSummary[] list)
        {
            long previousId = selectedCharacter?.characterId ?? 0;
            activeTicket = null;
            characters.Clear();
            if (list != null) characters.AddRange(list);
            selectedCharacter = characters.Find(ch => ch.characterId == previousId)
                ?? (characters.Count > 0 ? characters[0] : null);
        }

        // Only retry a 401. Concurrent requests share one refresh for this login.
        public async Task<OnlineApiResult<T>> AuthorizedAsync<T>(Func<string, Task<OnlineApiResult<T>>> send)
        {
            var token = accessToken;
            var refresh = refreshToken;
            int version = sessionVersion;
            var result = await send(token);
            if (result.statusCode != 401 || string.IsNullOrEmpty(refresh) || version != sessionVersion)
                return result;

            if (token == accessToken && refresh == refreshToken)
            {
                var flight = pendingRefresh ??= OnlineBackendClient.RefreshAsync(refresh, apiBaseUrl);
                var renewed = await flight;
                if (pendingRefresh == flight)
                {
                    pendingRefresh = null;
                    if (renewed.ok && renewed.data.accountId == accountId && version == sessionVersion)
                    {
                        accessToken = renewed.data.accessToken;
                        refreshToken = renewed.data.refreshToken;
                    }
                }
                if (!renewed.ok)
                    return new OnlineApiResult<T> { statusCode = renewed.statusCode, errorCode = renewed.errorCode,
                        networkUnreachable = renewed.networkUnreachable, errorMessage = renewed.errorMessage };
            }

            if (version != sessionVersion || accessToken == token || string.IsNullOrEmpty(accessToken)) return result;
            return await send(accessToken);
        }

        public void Clear()
        {
            ++sessionVersion;
            pendingRefresh = null;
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
        public static async Task<string> ReadinessErrorAsync(string baseUrl = null)
        {
            var result = await SendJsonAsync<HealthResponse>("GET", "/health", null, null, baseUrl, timeout: 4);
            if (!result.ok || result.data == null || !result.data.ok) return "Chưa kết nối API";
            if (OnlineConfig.Installed == null) return null;
            if (!string.Equals(result.data.world, OnlineConfig.Installed.world, StringComparison.Ordinal))
                return "Sai thế giới đã cấu hình";
            if (result.data.protocol != OnlineConfig.Protocol) return "Phiên bản game không tương thích";
            return result.data.worldReady ? null : "Đang chờ máy chủ trò chơi";
        }

        public static async Task<bool> CheckHealthAsync(string baseUrl = null) =>
            await ReadinessErrorAsync(baseUrl) == null;

        [Serializable]
        private sealed class HealthResponse
        {
            public bool ok;
            public string world;
            public int protocol;
            public bool worldReady;
        }

        internal static Task<OnlineApiResult<OnlineAuthResponse>> RefreshAsync(string refreshToken, string baseUrl) =>
            SendJsonAsync<OnlineAuthResponse>("POST", "/api/v1/auth/refresh",
                new RefreshRequest { refreshToken = refreshToken }, null, baseUrl);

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
            bool wrapArray = false, int timeout = 8)
        {
            string endpoint = baseUrl ?? OnlineConfig.ApiBaseUrl;
            if (!OnlineConfig.IsValidApiUrl(endpoint))
                return new OnlineApiResult<T> { errorCode = "INVALID_URL", errorMessage = "Địa chỉ API không hợp lệ." };
            var installed = OnlineConfig.Installed;
            if (installed != null && endpoint.TrimEnd('/') != installed.apiUrl)
                return new OnlineApiResult<T> { errorCode = "WRONG_SERVER", errorMessage = "Máy chủ đã thay đổi. Hãy mở lại game." };

            try
            {
                return await SendRequestAsync<T>(endpoint.TrimEnd('/') + path, method, body, bearerToken, wrapArray, timeout);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException ||
                                       ex is UriFormatException || ex is UnityException)
            {
                return new OnlineApiResult<T> { networkUnreachable = true, errorCode = "REQUEST_FAILED",
                    errorMessage = "Không gửi được yêu cầu. Kiểm tra địa chỉ API và cấu hình HTTPS." };
            }
        }

        private static async Task<OnlineApiResult<T>> SendRequestAsync<T>(string url, string method, object body,
            string bearerToken, bool wrapArray, int timeout)
        {
            using var req = new UnityWebRequest(url, method);
            OnlineConfig.Installed?.Configure(req);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = timeout;
            req.redirectLimit = 0;
            req.SetRequestHeader("Accept", "application/json");
            if (!string.IsNullOrEmpty(bearerToken))
                req.SetRequestHeader("Authorization", "Bearer " + bearerToken);

            if (body != null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(body));
                req.uploadHandler = new UploadHandlerRaw(bytes);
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
                    errorMessage = "Không kết nối được máy chủ. Vui lòng thử lại."
                };
            }

            string raw = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;
            if (req.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    if (wrapArray) raw = "{\"items\":" + raw + "}";
                    var data = JsonUtility.FromJson<T>(raw);
                    if (data != null && IsValidResponse(data))
                        return new OnlineApiResult<T> { ok = true, statusCode = req.responseCode, data = data };
                }
                catch (ArgumentException) { /* Empty or malformed success response. */ }

                return new OnlineApiResult<T> { statusCode = req.responseCode, errorCode = "INVALID_RESPONSE",
                    errorMessage = "Dữ liệu máy chủ không hợp lệ. Vui lòng thử lại." };
            }

            OnlineApiError err = null;
            if (!string.IsNullOrWhiteSpace(raw))
            {
                try { err = JsonUtility.FromJson<OnlineApiError>(raw); }
                catch (ArgumentException) { }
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

        private static bool IsValidResponse(object data)
        {
            bool ValidCharacter(OnlineCharacterSummary ch) => ch != null && ch.characterId > 0 &&
                !string.IsNullOrWhiteSpace(ch.name) && ch.headIndex >= 0 && ch.headIndex <= 2;

            return data switch
            {
                OnlineAuthResponse auth => auth.accountId > 0 && !string.IsNullOrWhiteSpace(auth.username) &&
                    !string.IsNullOrWhiteSpace(auth.accessToken) && !string.IsNullOrWhiteSpace(auth.refreshToken) &&
                    (auth.characters == null || Array.TrueForAll(auth.characters, ValidCharacter)),
                CharacterListWrapper list => list.items != null && Array.TrueForAll(list.items, ValidCharacter),
                OnlineCharacterSummary character => ValidCharacter(character),
                _ => true
            };
        }
    }
}

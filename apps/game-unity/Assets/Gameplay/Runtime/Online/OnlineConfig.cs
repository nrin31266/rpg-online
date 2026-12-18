using System;
using UnityEngine;

namespace HuyenLo.Probes.Online
{
    public static class OnlineConfig
    {
        public const int Protocol = 11;
        public const string DefaultApiUrl = "http://127.0.0.1:5080";
        public const string DefaultGameHost = "127.0.0.1";
        public const ushort DefaultGamePort = 7770;

        public static bool IsDedicatedServerBuild
        {
            get
            {
#if UNITY_SERVER
                return true;
#else
                return HasArg("--server") || Application.isBatchMode && HasArg("--dedicated");
#endif
            }
        }

        public static bool ForceOfflineCli => IsOfflineRequested(Environment.GetCommandLineArgs());

        public static bool IsOfflineRequested(string[] args) =>
            Array.Exists(args, arg => string.Equals(arg, "-offline", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--offline", StringComparison.OrdinalIgnoreCase));

        public static bool IsValidApiUrl(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
            !string.IsNullOrEmpty(uri.Host) && uri.Port > 0 && string.IsNullOrEmpty(uri.UserInfo) &&
            string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment);

        public static bool ForceOnlineCli => HasArg("--online");

        static readonly Lazy<OnlineEndpoint> installed = new(() =>
        {
            if (Application.isEditor || IsDedicatedServerBuild || ForceOfflineCli ||
                GetArg("--api-url") != null || Environment.GetEnvironmentVariable("HUYENLO_API_URL") != null)
                return null;
            return OnlineEndpoint.Read(WorldConfigPath(Application.dataPath, Application.platform));
        });

        // The operator distributes the public file next to the .app, outside its signed Contents.
        public static string WorldConfigPath(string dataPath, RuntimePlatform platform)
        {
            var parent = System.IO.Directory.GetParent(dataPath);
            if (platform == RuntimePlatform.OSXPlayer) parent = parent.Parent;
            return System.IO.Path.Combine(parent.FullName, "huyenlo-server.json");
        }

        public static OnlineEndpoint Installed => installed.Value;
        public static string ApiBaseUrl =>
            GetArg("--api-url") ??
            Environment.GetEnvironmentVariable("HUYENLO_API_URL") ??
            Installed?.apiUrl ?? DefaultApiUrl;

        public static string GameServerHost =>
            GetArg("--server-host") ??
            Environment.GetEnvironmentVariable("HUYENLO_GAME_HOST") ??
            DefaultGameHost;

        public static ushort GameServerPort
        {
            get
            {
                string raw = GetArg("--server-port") ?? GetArg("--port") ?? Environment.GetEnvironmentVariable("HUYENLO_GAME_PORT");
                return ushort.TryParse(raw, out ushort port) && port > 0 ? port : DefaultGamePort;
            }
        }

        public static string ServerInstanceId =>
            GetArg("--server-id") ??
            Environment.GetEnvironmentVariable("HUYENLO_SERVER_ID") ??
            "gs-local-1";

#if UNITY_SERVER || UNITY_EDITOR
        public static string InternalServerSecret =>
            GetArg("--internal-secret") ??
            Environment.GetEnvironmentVariable("HUYENLO_INTERNAL_SECRET") ??
            string.Empty;
#endif

        public static bool HasArg(string flag)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        public static string GetArg(string key)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return null;
        }
    }
}

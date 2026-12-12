using System;
using UnityEngine;

namespace HuyenLo.Probes.Online
{
    public static class OnlineConfig
    {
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

        public static bool ForceOfflineCli => HasArg("--offline");
        public static bool ForceOnlineCli => HasArg("--online");

        public static string ApiBaseUrl =>
            GetArg("--api-url") ??
            Environment.GetEnvironmentVariable("HUYENLO_API_URL") ??
            DefaultApiUrl;

        public static string GameServerHost =>
            GetArg("--server-host") ??
            Environment.GetEnvironmentVariable("HUYENLO_GAME_HOST") ??
            DefaultGameHost;

        public static ushort GameServerPort
        {
            get
            {
                string raw = GetArg("--server-port") ?? Environment.GetEnvironmentVariable("HUYENLO_GAME_PORT");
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

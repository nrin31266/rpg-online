using FishNet.Managing;
using FishNet.Managing.Object;
using FishNet.Managing.Server;
using HuyenLo.Probes.Online;
using UnityEngine;

namespace HuyenLo.Probes.Network
{
    internal static class NetworkBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Start()
        {
#if UNITY_SERVER || UNITY_EDITOR
            if (OnlineConfig.IsDedicatedServerBuild)
            {
                if (string.IsNullOrEmpty(OnlineConfig.InternalServerSecret) || !OnlineConfig.IsValidApiUrl(OnlineConfig.ApiBaseUrl))
                {
                    Debug.LogError("Missing server credentials or invalid API endpoint.");
                    Application.Quit(1);
                    return;
                }
                var server = Create(true);
                if (!server.ServerManager.StartConnection(OnlineConfig.GameServerPort))
                    Application.Quit(1);
                return;
            }
#endif
#if !UNITY_SERVER
            if (OnlineConfig.ForceOfflineCli || Application.isEditor && Application.isBatchMode) return;
            var bridge = new GameObject("OnlineEntry");
            Object.DontDestroyOnLoad(bridge);
            bridge.AddComponent<FishNetRuntimeBridge>();
#endif
        }

        internal static NetworkManager Create(bool dedicated)
        {
            var root = new GameObject("HuyenLoNetwork");
            root.SetActive(false);
            root.AddComponent<ServerManager>().SetStartOnHeadless(false);
#if UNITY_SERVER || UNITY_EDITOR
            if (dedicated) root.AddComponent<GameTicketAuthenticator>();
#endif
            var manager = root.AddComponent<NetworkManager>();
            manager.SpawnablePrefabs = ScriptableObject.CreateInstance<SinglePrefabObjects>();
            root.SetActive(true);
            manager.TimeManager.SetTickRate(50);
            return manager;
        }
    }
}

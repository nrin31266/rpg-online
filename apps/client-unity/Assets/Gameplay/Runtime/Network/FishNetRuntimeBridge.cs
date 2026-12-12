using System;
using FishNet.Managing;
using HuyenLo.Probes.Online;
using UnityEngine;

namespace HuyenLo.Probes.Network
{
    /// <summary>
    /// ONL-03 entry scaffold registering IOnlineRuntimeBridge against FishNet NetworkManager.
    /// Expanded in Wave 3+ for headless 8-zone LocalPhysicsMode.Physics2D & full server authority.
    /// </summary>
    public sealed class FishNetRuntimeBridge : MonoBehaviour, IOnlineRuntimeBridge
    {
        private NetworkManager networkManager;

        public bool IsConnected => networkManager != null && networkManager.IsClientStarted;
        public bool IsDedicatedServer => OnlineConfig.IsDedicatedServerBuild || (networkManager != null && networkManager.IsServerOnlyStarted);

        private void Awake()
        {
            networkManager = FindAnyObjectByType<NetworkManager>();
            OnlineRuntimeRegistry.RegisterBridge(this);
        }

        private void OnDestroy()
        {
            OnlineRuntimeRegistry.UnregisterBridge(this);
        }

        public void ConnectWithTicket(OnlineTicketResponse ticket, OnlineCharacterSummary character, Action onJoined, Action<string> onError)
        {
            if (networkManager == null) networkManager = FindAnyObjectByType<NetworkManager>();
            if (networkManager == null)
            {
                onError?.Invoke("Chưa có NetworkManager trong cảnh — hãy chạy Offline hoặc gắn FishNet NetworkManager (ONL-03).");
                return;
            }
            string host = !string.IsNullOrEmpty(ticket?.gameServerHost) ? ticket.gameServerHost : OnlineConfig.GameServerHost;
            ushort port = ticket != null && ticket.gameServerPort > 0 ? (ushort)ticket.gameServerPort : OnlineConfig.GameServerPort;
            networkManager.ClientManager.StartConnection(host, port);
            onJoined?.Invoke();
        }

        public void Disconnect()
        {
            if (networkManager != null && networkManager.IsClientStarted)
                networkManager.ClientManager.StopConnection();
        }
    }
}

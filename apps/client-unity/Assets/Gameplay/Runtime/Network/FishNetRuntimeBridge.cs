using FishNet.Managing;
using FishNet.Transporting;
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

        public bool IsConnectionActive => networkManager != null &&
            networkManager.TransportManager.Transport.GetConnectionState(false) != LocalConnectionState.Stopped;

        public bool TryStartConnection(OnlineTicketResponse ticket, OnlineCharacterSummary character, out string error)
        {
            if (networkManager == null) networkManager = FindAnyObjectByType<NetworkManager>();
            if (networkManager == null)
            {
                error = "Đã nhận vé. Chưa có kết nối tới máy chủ trò chơi.";
                return false;
            }

            if (IsConnectionActive || !networkManager.ClientManager.StartConnection(ticket.gameServerHost, (ushort)ticket.gameServerPort))
            {
                error = "Không thể bắt đầu kết nối. Vui lòng thử lại.";
                return false;
            }

            error = null;
            return true;
        }

        public void Disconnect()
        {
            if (IsConnectionActive)
                networkManager.ClientManager.StopConnection();
        }
    }
}

using System;

namespace HuyenLo.Probes.Online
{
    /// <summary>
    /// Decouples core UI/Gameplay (HuyenLo.Gameplay) from the FishNet assembly (HuyenLo.Gameplay.Network).
    /// </summary>
    public interface IOnlineRuntimeBridge
    {
        bool IsConnected { get; }
        bool IsDedicatedServer { get; }
        void ConnectWithTicket(OnlineTicketResponse ticket, OnlineCharacterSummary character, Action onJoined, Action<string> onError);
        void Disconnect();
    }

    public static class OnlineRuntimeRegistry
    {
        public static OnlineSessionState ActiveSession { get; } = new OnlineSessionState();
        public static IOnlineRuntimeBridge Bridge { get; private set; }

        public static void RegisterBridge(IOnlineRuntimeBridge bridge)
        {
            Bridge = bridge;
        }

        public static void UnregisterBridge(IOnlineRuntimeBridge bridge)
        {
            if (Bridge == bridge) Bridge = null;
        }
    }
}

using UnityEngine;

namespace HuyenLo.Probes.Online
{
    /// <summary>
    /// Decouples core UI/Gameplay (HuyenLo.Gameplay) from the FishNet assembly (HuyenLo.Gameplay.Network).
    /// </summary>
    public interface IOnlineRuntimeBridge
    {
        bool IsConnected { get; }
        bool IsDedicatedServer { get; }
        // Transport startup alone never authorizes entry to the world.
        bool IsConnectionActive { get; }
        bool TryStartConnection(OnlineTicketResponse ticket, OnlineCharacterSummary character, out string error);
        void Disconnect();
    }

    public static class OnlineRuntimeRegistry
    {
        public static OnlineSessionState ActiveSession { get; } = new OnlineSessionState();
        public static IOnlineRuntimeBridge Bridge { get; private set; }

        // The Editor can enter Play Mode with domain reload disabled.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            Bridge = null;
            ActiveSession.Clear();
        }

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

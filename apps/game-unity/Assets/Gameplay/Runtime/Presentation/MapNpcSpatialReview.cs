using System;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Simulation;
using UnityEngine;

namespace HuyenLo.Probes.Presentation
{
    /// <summary>Review presentation and spatial bindings only. No dialogue, rewards or transitions.</summary>
    public sealed class MapNpcSpatialReview : MonoBehaviour
    {
        [Serializable] public sealed class NpcEntry
        {
            public NpcId id;
            public BambooProbeArena.Npc presentation;
            public Vector2 sourceFeet;
            public string surface;
        }
        [Serializable] public sealed class ReturnArrival
        {
            public string existingExitId,neighborZoneId;
            public Vector2 neighborTriggerLocal,map01ArrivalLocal;
        }
        public string mapId="mock_vankhe";
        public NpcEntry[] npcs;
        public WorldInteractableAnchor[] preparedAnchors;
        public ReturnArrival[] preparedReturns;
        public Transform spawn;
        public MapPhysicsReviewRig rig;
        int frame=-1;
        void Update()
        {
            // Same frames, cadence and native scale as BambooProbeArena.Update.
            // The Arena component itself requires combat/DEV services and is not
            // added to this isolated spatial review.
            int next=Time.time%BambooProbeArena.NpcIdleCycleSeconds<BambooProbeArena.NpcIdleFirstFrameSeconds?0:1;
            if(next==frame)return;frame=next;
            foreach(var npc in npcs)
                if(npc.presentation.view!=null)npc.presentation.view.sprite=npc.presentation.frames[frame];
        }
        public float DistanceToNpc(NpcId id)
        {
            foreach(var n in npcs)if(n.id==id)return Vector2.Distance(rig.player.Position,n.presentation.view.transform.position);
            throw new ArgumentException("NPC absent from this review: "+id);
        }
        public bool WithinExistingNpcRange(NpcId id)=>DistanceToNpc(id)<=ArenaEconomySession.NpcInteractRange;
    }
}

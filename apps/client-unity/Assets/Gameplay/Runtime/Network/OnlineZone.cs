using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using HuyenLo.Probes.Simulation;

namespace HuyenLo.Probes.Network
{
    public sealed class OnlineZone : MonoBehaviour
    {
        [Serializable]
        public struct Exit
        {
            public string id, destination, quest;
            public int level;
            public Vector2 feet, arrival;
        }

        [Serializable]
        public struct MobSpawn
        {
            public string definitionId, spawnGroup;
            public Vector2 home, walkX, patrolX;
            public int level;
            public bool fixedAppearance, linhBien;
        }

        public ArenaMockZoneManager.ZoneNpcPlacement[] npcs;
        public MobSpawn[] mobs;
        public PhysicsMaterial2D feetMaterial;
        public string id;
        public Vector2 entry, safe;
        public Exit[] exits;
        public BambooProbeVisual avatar;
        public Collider2D bounds;
        public PhysicsScene2D World => gameObject.scene.GetPhysicsScene2D();
        readonly RaycastHit2D[] hits = new RaycastHit2D[64];

        public bool Ground(Vector2 point, out Vector2 feet, bool exact = false)
        {
            feet = default;
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y)) return false;
            int count = World.Raycast(point + Vector2.up * .2f, Vector2.down, exact ? .45f : 32,
                new ContactFilter2D { useTriggers = false }, hits);
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.distance <= 0f || hit.normal.y <= .5f || !hit.collider.TryGetComponent<BambooProbeSurface>(out _)) continue;
                if (hit.collider.gameObject.scene != gameObject.scene)
                    throw new InvalidOperationException("Cross-zone physics hit " + id);
                feet = hit.point;
                if (exact && bounds && !bounds.bounds.Contains(feet)) return false;
                foreach (var exit in exits)
                    if (WorldInteractableSession.InsideExit(feet, exit.feet)) return false;
                return true;
            }
            return false;
        }
    }
}

using System;
using System.Linq;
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
        internal const float DetectionX = 2.125f;
        public BambooProbeCombatDefinition combat;
        public BambooProbeMobDefinition[] species;
        public BambooProbeSkillPreview skills;

        internal bool ClearPath(Vector2 from, Vector2 to)
        {
            int count = World.Linecast(from, to, ContactFilter2D.noFilter, hits);
            for (int i = 0; i < count; i++)
            {
                var c = hits[i].collider;
                if (!c.isTrigger && !c.usedByEffector && c.TryGetComponent<BambooProbeSurface>(out _)) return false;
            }
            return true;
        }
        public PhysicsMaterial2D feetMaterial;
        public Economy.ArenaItemCatalog catalog;
        public string[] outfitIds;
        public UI.ArenaUiTheme theme;
        public string id;
        public Vector2 entry, safe;
        public Exit[] exits;
        public BambooProbeVisual avatar;
        public Collider2D bounds;
        public PhysicsScene2D World => gameObject.scene.GetPhysicsScene2D();
        readonly RaycastHit2D[] hits = new RaycastHit2D[64];

        // The authored map entry is fighter A. Reflect it across the court,
        // never treating the recovery anchor by the wall as a fighting position.
        internal bool TryDuelSpawns(out Vector2 left, out Vector2 right)
        {
            left = right = default;
            if (id != ArenaMockZoneManager.LuanVoDaiZoneId || !bounds) return false;
            float halfGap = bounds.bounds.center.x - entry.x;
            return halfGap >= .5f && Ground(entry, out left, true) &&
                Ground(entry + Vector2.right * (2 * halfGap), out right, true) &&
                Mathf.Abs(left.y - right.y) < .01f;
        }

        Transform seal;
        internal bool TrySeal(out int slot, out Vector2 position)
        {
            position = default;
            slot = id switch {
                ArenaMockZoneManager.TrucAnhLamZoneId => 0,
                ArenaMockZoneManager.BachVanNhaiZoneId => 1,
                ArenaMockZoneManager.XichNhamCocZoneId => 2,
                _ => -1
            };
            if (slot < 0) return false;
            if (!seal)
            {
                string name = "QuestProp_SealPlacement_" + (slot + 1);
                seal = GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            }
            if (!seal) return false;
            position = seal.position;
            return true;
        }

        Transform rack;
        internal bool TryRack(out Vector2 position)
        {
            position = default;
            if (id != ArenaMockZoneManager.ThanhTrucVienZoneId) return false;
            if (!rack) rack = GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "QuestProp_HV_Q2_SupplyRack");
            if (!rack) return false;
            position = rack.position;
            return true;
        }

        Collider2D[] surfaces;
        internal static BambooProbeMotor Spawn(OnlineZone zone, Vector2 feet, bool prediction = false)
        {
            var actor = new GameObject(prediction ? "OwnerPrediction" : "ServerActor");
            SceneManager.MoveGameObjectToScene(actor, zone.gameObject.scene);
            actor.transform.position = feet;
            var box = actor.AddComponent<BoxCollider2D>();
            box.sharedMaterial = zone.feetMaterial;
            box.size = new Vector2(.65f,1.35f);
            box.offset = new Vector2(0,.675f);
            var body = actor.AddComponent<Rigidbody2D>();
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var motor = actor.AddComponent<BambooProbeMotor>();
            motor.enabled = false; // Only the network tick may step the motor.
            zone.surfaces ??= zone.GetComponentsInChildren<Collider2D>(true)
                .Where(c => c.TryGetComponent<BambooProbeSurface>(out _)).ToArray();
            motor.BindNetworkSurfaces(zone.surfaces);
            int facing = zone.id == ArenaMockZoneManager.LuanVoDaiZoneId && zone.bounds &&
                feet.x > zone.bounds.bounds.center.x ? -1 : 1;
            if (prediction)
            {
                motor.ResetProbe(feet, false);
                motor.FaceAction(facing);
                return motor;
            }
            if (motor.PlaceOnGround(feet, facing)) return motor;
            UnityEngine.Object.Destroy(actor);
            return null;
        }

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

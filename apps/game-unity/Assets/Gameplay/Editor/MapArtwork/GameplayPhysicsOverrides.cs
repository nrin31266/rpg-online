using System;
using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Simulation;
using UnityEditor;
using UnityEngine;

namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>
    /// Gameplay-approved physics overrides applied onto imported map geometry roots:
    /// one-way bridge deck in Van Khe Thon and walkable NSO-style building rooftops
    /// across Van Khe Thon and Thanh Truc Vien without altering source exports.
    /// </summary>
    internal static class GameplayPhysicsOverrides
    {
        private readonly struct OneWayRoofSpec
        {
            public readonly string id;
            public readonly int x0;
            public readonly int x1;
            public readonly int y;

            public OneWayRoofSpec(string id, int x0, int x1, int y)
            {
                this.id = id;
                this.x0 = x0;
                this.x1 = x1;
                this.y = y;
            }
        }

        private static readonly OneWayRoofSpec[] VanKheRoofs =
        {
            new OneWayRoofSpec("Roof_VK_Forge_Eave", 684, 1044, 903),
            new OneWayRoofSpec("Roof_VK_Forge_Top", 744, 984, 834),
            new OneWayRoofSpec("Roof_VK_Warehouse_Eave", 1728, 2016, 723),
            new OneWayRoofSpec("Roof_VK_Warehouse_Top", 1782, 1964, 654),
            new OneWayRoofSpec("Roof_VK_Pharmacy_Eave", 4968, 5400, 867),
            new OneWayRoofSpec("Roof_VK_Pharmacy_Top", 5022, 5348, 798)
        };

        private static readonly OneWayRoofSpec[] ThanhTrucVienRoofs =
        {
            new OneWayRoofSpec("Roof_TTV_Supply_Eave", 1008, 1434, 972),
            new OneWayRoofSpec("Roof_TTV_Supply_Top", 1068, 1382, 906),
            new OneWayRoofSpec("Roof_TTV_BasicHall_Eave", 2664, 3672, 1152),
            new OneWayRoofSpec("Roof_TTV_BasicHall_Top", 2712, 3624, 1086),
            new OneWayRoofSpec("Roof_TTV_ClassHall_Porch", 4738, 5480, 1118),
            new OneWayRoofSpec("Roof_TTV_ClassHall_1FEave", 4608, 5616, 855),
            new OneWayRoofSpec("Roof_TTV_ClassHall_1FTop", 4668, 5558, 786),
            new OneWayRoofSpec("Roof_TTV_ClassHall_2FEaveL", 4758, 5028, 648),
            new OneWayRoofSpec("Roof_TTV_ClassHall_2FEaveR", 5166, 5436, 648),
            new OneWayRoofSpec("Roof_TTV_ClassHall_2FTop", 4812, 5414, 582)
        };

        public static void Apply(GameObject geometryRoot, GameObject overlayRoot, MapPhysicsData data, Vector2 origin, string zoneId)
        {
            if (geometryRoot == null || data == null) return;
            GameObject overlay = overlayRoot != null ? overlayRoot : geometryRoot.transform.Find("ColliderOverlay")?.gameObject;

            RemoveExistingRoofs(geometryRoot.transform);
            if (overlay != null) RemoveExistingRoofs(overlay.transform);

            OneWayRoofSpec[] specs = null;
            if (string.Equals(zoneId, ArenaMockZoneManager.VanKheZoneId, StringComparison.Ordinal))
            {
                MakeOneWay(geometryRoot, overlay, "bridge_deck");
                specs = VanKheRoofs;
            }
            else if (string.Equals(zoneId, ArenaMockZoneManager.ThanhTrucVienZoneId, StringComparison.Ordinal))
            {
                specs = ThanhTrucVienRoofs;
            }

            if (specs == null || specs.Length == 0) return;

            var lineMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Gameplay/Data/PixelUnlit.mat");
            var noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/GameArt/Environment/Bamboo/NoFrictionWall.physicsMaterial2D")
                ?? AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Gameplay/Data/BambooPlayer_NoFriction.physicsMaterial2D");
            int overlayLayer = overlay != null ? overlay.layer : 30;
            const float thickness = 0.0625f;

            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                var center = data.Point((s.x0 + s.x1) * 0.5f, s.y, origin) - Vector2.up * (thickness * 0.5f);
                var size = new Vector2((s.x1 - s.x0) / (float)data.ppu, thickness);
                var go = new GameObject(s.id);
                go.transform.SetParent(geometryRoot.transform, false);
                go.transform.position = center;
                var box = go.AddComponent<BoxCollider2D>();
                box.size = size;
                box.sharedMaterial = noFriction;
                box.usedByEffector = true;
                var effector = go.AddComponent<PlatformEffector2D>();
                effector.useOneWay = true;
                effector.surfaceArc = 179f;
                go.AddComponent<BambooProbeSurface>();

                if (overlay != null)
                {
                    var lineGo = new GameObject(s.id);
                    lineGo.transform.SetParent(overlay.transform, false);
                    lineGo.layer = overlayLayer;
                    var line = lineGo.AddComponent<LineRenderer>();
                    line.sharedMaterial = lineMat;
                    line.sortingOrder = 5000;
                    line.useWorldSpace = true;
                    line.startColor = line.endColor = Color.yellow;
                    line.startWidth = line.endWidth = 0.035f;
                    line.positionCount = 5;
                    var a = center - size * 0.5f;
                    var b = center + size * 0.5f;
                    line.SetPositions(new[]
                    {
                        new Vector3(a.x, a.y), new Vector3(a.x, b.y),
                        new Vector3(b.x, b.y), new Vector3(b.x, a.y),
                        new Vector3(a.x, a.y)
                    });
                }
            }
            Physics2D.SyncTransforms();
        }

        public static void ApplyNpcPlacementOverrides(ArenaMockZoneManager.ZoneEntry zone, BambooProbeArena arena, Vector2 origin, string zoneId)
        {
            if (zone == null || zone.npcPlacements == null) return;
            if (!string.Equals(zoneId, ArenaMockZoneManager.ThanhTrucVienZoneId, StringComparison.Ordinal)) return;

            for (int i = 0; i < zone.npcPlacements.Length; i++)
            {
                var p = zone.npcPlacements[i];
                Vector2? overrideLocal = p.npcId switch
                {
                    NpcId.PhongDu => new Vector2(50.40f, 9.354f),
                    NpcId.DiepLam => new Vector2(55.75f, 9.354f),
                    _ => null
                };
                if (!overrideLocal.HasValue) continue;
                Vector2 worldPos = origin + overrideLocal.Value;
                p.position = worldPos;
                zone.npcPlacements[i] = p;
                if (arena != null && arena.Npcs != null && (int)p.npcId < arena.Npcs.Length)
                {
                    var view = arena.Npcs[(int)p.npcId].view;
                    if (view != null)
                    {
                        view.transform.position = new Vector3(worldPos.x, worldPos.y, view.transform.position.z);
                        EditorUtility.SetDirty(view.transform);
                    }
                }
            }
        }

        private static void MakeOneWay(GameObject geometryRoot, GameObject overlay, string childName)
        {
            var tf = geometryRoot.transform.Find(childName);
            if (tf == null || !tf.TryGetComponent<BoxCollider2D>(out var box)) return;
            box.usedByEffector = true;
            if (!tf.TryGetComponent<PlatformEffector2D>(out var effector))
                effector = tf.gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 179f;

            if (overlay != null)
            {
                var lineTf = overlay.transform.Find(childName);
                if (lineTf != null && lineTf.TryGetComponent<LineRenderer>(out var line))
                    line.startColor = line.endColor = Color.yellow;
            }
        }

        private static void RemoveExistingRoofs(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                if (child.name.StartsWith("Roof_", StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }
    }
}

using System.Linq;
using UnityEngine;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Network;
using HuyenLo.Probes.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;

namespace HuyenLo.Probes.Editor
{
    // Resolve the same assets for both builds without duplicating the catalog in Resources.
    public sealed class OnlineZoneAssets : IProcessSceneWithReport
    {
        public int callbackOrder => 1;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root.TryGetComponent<OnlineZone>(out var zone)) continue;
                zone.catalog = AssetDatabase.LoadAssetAtPath<ArenaItemCatalog>("Assets/Gameplay/Data/ArenaItemCatalog.asset");
                if (!zone.catalog) throw new BuildFailedException("Missing player catalog");
                var appearance = AssetDatabase.LoadAssetAtPath<BambooProbeAppearances>("Assets/Gameplay/Data/BambooProbeAppearances.asset");
                zone.outfitIds = appearance.outfits.Select(o => o.id).ToArray();
                zone.combat = AssetDatabase.LoadAssetAtPath<BambooProbeCombatDefinition>("Assets/Gameplay/Data/BambooProbeCombat.asset");
                var definitions = AssetDatabase.FindAssets("t:BambooProbeMobDefinition", new[] { "Assets/GameArt/Probes/CombatArena" })
                    .Select(g => AssetDatabase.LoadAssetAtPath<BambooProbeMobDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                    .ToDictionary(d => d.id);
                zone.species = zone.mobs.Select(m => m.definitionId).Distinct().Select(id => definitions[id]).ToArray();
                if (!zone.combat) throw new BuildFailedException("Missing combat data");
                if (!zone.avatar) continue;
                zone.skills = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gameplay/Prefabs/VoPhucH01_LocalMovement.prefab")
                    .GetComponent<BambooProbeSkillPreview>();
                if (!zone.skills) throw new BuildFailedException("Missing skill art");
                zone.theme = AssetDatabase.LoadAssetAtPath<ArenaUiTheme>("Assets/GameArt/UI/ArenaUiTheme.asset");
                if (!zone.theme) throw new BuildFailedException("Missing player UI theme");
            }
        }
    }
}

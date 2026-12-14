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
                if (!zone.avatar) continue;
                zone.theme = AssetDatabase.LoadAssetAtPath<ArenaUiTheme>("Assets/GameArt/UI/ArenaUiTheme.asset");
                if (!zone.theme) throw new BuildFailedException("Missing player UI theme");
            }
        }
    }
}

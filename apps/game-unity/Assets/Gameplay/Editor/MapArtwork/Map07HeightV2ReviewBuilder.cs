using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using HuyenLo.Probes;
using HuyenLo.Probes.Presentation;
using System.Linq;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Isolated artwork/physics review; the original NSO097 gameplay scene is not replaced.</summary>
    public static class Map07HeightV2ReviewBuilder
    {
        public const string SceneName="Map07HeightPreviewV2";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map07HeightPreviewV2.unity";
        public const string Folder="art-source/map-integration/previews/map07-height-v2/exports/";
        [MenuItem("Huyen Lo/Map Artwork/Build Map07 Height Preview V2")]
        public static void Build()
        {
            using(Map07V2ReviewSaveGuard.Begin())
                {
                HuyenLoMapPhysicsBuilder.BuildReview(SceneName,ScenePath,Folder+"assembly.json",Folder+"physics.json","Map07HeightV2");
                var scene=SceneManager.GetSceneByName(SceneName);
                var rig=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MapPhysicsReviewRig>(true)).Single();
                // Hide only the owned instance legacy VFX selector; retain original input/visual components.
                var skillPreview=rig.player.GetComponent<BambooProbeSkillPreview>();
                var previewSettings=new SerializedObject(skillPreview);previewSettings.FindProperty("hideLegacyBar").boolValue=true;previewSettings.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(skillPreview);
                // The movement-only prefab leaves attack renderer slots empty. Mirror the existing
                // CombatArena presentation bindings only on this owned review instance.
                var actorVisual=rig.player.GetComponent<BambooProbeVisual>();var visualSettings=new SerializedObject(actorVisual);
                foreach(var slot in new[]{"actionWeapon","weaponHand"})
                {
                    if(visualSettings.FindProperty(slot).objectReferenceValue!=null)continue;
                    var renderer=actorVisual.CreatePreviewLayer(slot=="actionWeapon"?"ActionWeapon":"WeaponHand");renderer.sortingOrder=slot=="actionWeapon"?40:50;
                    visualSettings.FindProperty(slot).objectReferenceValue=renderer;
                }
                visualSettings.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.RecordPrefabInstancePropertyModifications(actorVisual);
                var definition=AssetDatabase.LoadAssetAtPath<BambooProbeMobDefinition>("Assets/GameArt/Probes/CombatArena/Mob_141.asset");
                foreach(var previous in scene.GetRootGameObjects().Where(g=>g.name=="REVIEW_ONLY_Boss141_StaticVisual_NoAI_NoCombat"))UnityEngine.Object.DestroyImmediate(previous);
                var proxy=new GameObject("REVIEW_ONLY_Boss141_StaticVisual_NoAI_NoCombat");SceneManager.MoveGameObjectToScene(proxy,scene);
                proxy.transform.position=rig.origin+new Vector2(167.25f,15.75f);proxy.transform.localScale=Vector3.one*definition.visualScale;
                var visual=proxy.AddComponent<SpriteRenderer>();visual.sprite=definition.poses[definition.idle[0]];
                visual.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Gameplay/Data/PixelUnlit.mat");visual.sortingOrder=2000;
                EditorSceneManager.SaveScene(scene,ScenePath);
            }
        }
        [MenuItem("Huyen Lo/Map Artwork/Open Map07 Height Preview V2")]
        public static void Open()=>HuyenLoMapPhysicsBuilder.OpenIsolatedReview(SceneName,ScenePath);
    }
}

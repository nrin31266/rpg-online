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
    public static class Map07HeightReviewBuilder
    {
        public const string SceneName="Map07HeightPreviewV1";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map07HeightPreviewV1.unity";
        public const string Folder="art-source/map-integration/previews/map07-height-v1/exports/";
        [MenuItem("Huyen Lo/Map Artwork/Build Map07 Height Preview V1")]
        public static void Build()
        {
            using(Map07ReviewSaveGuard.Begin())
                {
                HuyenLoMapPhysicsBuilder.BuildReview(SceneName,ScenePath,Folder+"assembly.json",Folder+"physics.json","Map07HeightV1");
                var scene=SceneManager.GetSceneByName(SceneName);
                var rig=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MapPhysicsReviewRig>(true)).Single();
                // Hide only the owned instance legacy VFX selector; retain original input/visual components.
                var skillPreview=rig.player.GetComponent<BambooProbeSkillPreview>();
                var previewSettings=new SerializedObject(skillPreview);previewSettings.FindProperty("hideLegacyBar").boolValue=true;previewSettings.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(skillPreview);
                var definition=AssetDatabase.LoadAssetAtPath<BambooProbeMobDefinition>("Assets/GameArt/Probes/CombatArena/Mob_141.asset");
                var proxy=new GameObject("REVIEW_ONLY_Boss141_StaticVisual_NoAI_NoCombat");SceneManager.MoveGameObjectToScene(proxy,scene);
                proxy.transform.position=rig.origin+new Vector2(167.25f,15.75f);proxy.transform.localScale=Vector3.one*definition.visualScale;
                var visual=proxy.AddComponent<SpriteRenderer>();visual.sprite=definition.poses[definition.idle[0]];
                visual.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Gameplay/Data/PixelUnlit.mat");visual.sortingOrder=2000;
                EditorSceneManager.SaveScene(scene,ScenePath);
            }
        }
        [MenuItem("Huyen Lo/Map Artwork/Open Map07 Height Preview V1")]
        public static void Open()=>HuyenLoMapPhysicsBuilder.OpenIsolatedReview(SceneName,ScenePath);
    }
}

using System;
using System.Linq;
using UnityEditor;
using UnityEngine.SceneManagement;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Independent V2 source and scene; V1 and production assets remain untouched.</summary>
    public static class Map05V2ReviewBuilder
    {
        public const string SceneName="Map05HeightPreviewV2";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map05HeightPreviewV2.unity";
        public const string Folder="art-source/map-integration/previews/map05-height-v2/exports/";
        [MenuItem("Huyen Lo/Map Artwork/Build Map05 Height Preview V2")]
        public static void Build(){using(Map05ReviewSaveGuard.Begin())HuyenLoMapPhysicsBuilder.BuildReview(SceneName,ScenePath,Folder+"assembly.json",Folder+"physics.json","Map05HeightV2");}
        [MenuItem("Huyen Lo/Map Artwork/Open Map05 Height Preview V2")]
        public static void Open()=>HuyenLoMapPhysicsBuilder.OpenIsolatedReview(SceneName,ScenePath);
    }
    /// <summary>Preserve the five existing dirty font snapshots while this owned review is active.</summary>
    public sealed class Map05V2FontSaveGuard : AssetModificationProcessor
    {
        private static string[] OnWillSaveAssets(string[] paths)
        {
            return SceneManager.GetActiveScene().path==Map05V2ReviewBuilder.ScenePath
                ?paths.Where(p=>!p.StartsWith("Assets/GameArt/UI/Fonts/",StringComparison.Ordinal)).ToArray():paths;
        }
    }
}

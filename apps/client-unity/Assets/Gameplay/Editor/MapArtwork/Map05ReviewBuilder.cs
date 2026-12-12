using UnityEditor;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Owned review only; NSO059 and all production bindings remain unchanged.</summary>
    public static class Map05ReviewBuilder
    {
        public const string SceneName="Map05HeightPreview";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map05HeightPreview.unity";
        public const string Folder="art-source/map-integration/previews/map05-height-v1/exports/";
        [MenuItem("Huyen Lo/Map Artwork/Build Map05 Height Preview")]
        public static void Build(){using(Map05ReviewSaveGuard.Begin())HuyenLoMapPhysicsBuilder.BuildReview(SceneName,ScenePath,Folder+"assembly.json",Folder+"physics.json","Map05Height");}
        [MenuItem("Huyen Lo/Map Artwork/Open Map05 Height Preview")]
        public static void Open()=>HuyenLoMapPhysicsBuilder.OpenIsolatedReview(SceneName,ScenePath);
    }
}

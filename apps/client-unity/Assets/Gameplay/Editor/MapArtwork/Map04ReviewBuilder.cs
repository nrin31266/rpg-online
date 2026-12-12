using UnityEditor;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Owned review only; NSO135 and all production bindings remain unchanged.</summary>
    public static class Map04ReviewBuilder
    {
        public const string SceneName="Map04HeightPreview";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map04HeightPreview.unity";
        public const string Folder="art-source/map-integration/previews/map04-height-v1/exports/";
        [MenuItem("Huyen Lo/Map Artwork/Build Map04 Height Preview")]
        public static void Build()=>HuyenLoMapPhysicsBuilder.BuildReview(SceneName,ScenePath,Folder+"assembly.json",Folder+"physics.json","Map04Height");
        [MenuItem("Huyen Lo/Map Artwork/Open Map04 Height Preview")]
        public static void Open()=>HuyenLoMapPhysicsBuilder.OpenIsolatedReview(SceneName,ScenePath);
    }
}

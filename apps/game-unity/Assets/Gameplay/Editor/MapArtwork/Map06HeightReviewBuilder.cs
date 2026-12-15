using UnityEditor;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Isolated artwork/physics review; the original NSO096 gameplay scene is not replaced.</summary>
    public static class Map06HeightReviewBuilder
    {
        public const string SceneName="Map06HeightPreviewV1";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map06HeightPreviewV1.unity";
        public const string Folder="art-source/map-integration/previews/map06-height-v1/exports/";
        [MenuItem("Huyen Lo/Map Artwork/Build Map06 Height Preview V1")]
        public static void Build()
        {
            using(Map06ReviewSaveGuard.Begin())
                HuyenLoMapPhysicsBuilder.BuildReview(SceneName,ScenePath,Folder+"assembly.json",Folder+"physics.json","Map06HeightV1");
        }
        [MenuItem("Huyen Lo/Map Artwork/Open Map06 Height Preview V1")]
        public static void Open()=>HuyenLoMapPhysicsBuilder.OpenIsolatedReview(SceneName,ScenePath);
    }
}

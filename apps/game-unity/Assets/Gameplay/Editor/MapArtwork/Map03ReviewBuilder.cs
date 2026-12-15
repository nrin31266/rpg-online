using UnityEditor;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Isolated, unapproved height review; production NSO004 remains unchanged.</summary>
    public static class Map03ReviewBuilder
    {
        public const string SceneName="Map03HeightPreview";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map03HeightPreview.unity";
        public const string Folder="art-source/map-integration/exports/suong-hoa-nguyen/";
        [MenuItem("Huyen Lo/Map Artwork/Build Map03 Height Preview")]
        public static void Build()=>HuyenLoMapPhysicsBuilder.BuildReview(SceneName,ScenePath,Folder+"assembly.json",Folder+"physics.json","Map03Height");
        [MenuItem("Huyen Lo/Map Artwork/Open Map03 Height Preview")]
        public static void Open()=>HuyenLoMapPhysicsBuilder.OpenIsolatedReview(SceneName,ScenePath);
    }
}

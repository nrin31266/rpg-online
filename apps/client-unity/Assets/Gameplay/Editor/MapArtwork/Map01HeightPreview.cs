using UnityEditor;

namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Unapproved height delta; never writes the approved artwork or Phase02B scene.</summary>
    public static class Map01HeightPreview
    {
        public const string SceneName="Map01HeightPreview";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map01HeightPreview.unity";
        public const string Folder="art-source/map-integration/previews/map01-height-v1/exports/";
        [MenuItem("Huyen Lo/Map Artwork/Build Map01 Height Preview")]
        public static void Build()=>HuyenLoMapPhysicsBuilder.BuildReview(SceneName,ScenePath,Folder+"assembly.json",Folder+"physics.json");
        [MenuItem("Huyen Lo/Map Artwork/Open Map01 Height Preview")]
        public static void Open()=>HuyenLoMapPhysicsBuilder.OpenIsolatedReview(SceneName,ScenePath);
    }
}

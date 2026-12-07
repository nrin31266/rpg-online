using UnityEditor;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Separate unapproved height proposal; no production zone binding.</summary>
    public static class Map02HeightPreview
    {
        public const string SceneName="Map02HeightPreview";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map02HeightPreview.unity";
        public static string Folder=>GameplayMapAuthoring.FindSource("mock_thanhtrucvien")!=null?"art-source/map-integration/exports/thanh-truc-vien/":"art-source/map-integration/previews/map02-height-v1/exports/";
        [MenuItem("Huyen Lo/Map Artwork/Build Map02 Height Preview")]
        public static void Build()=>HuyenLoMapPhysicsBuilder.BuildReview(SceneName,ScenePath,Folder+"assembly.json",Folder+"physics.json","Map02Height");
        [MenuItem("Huyen Lo/Map Artwork/Open Map02 Height Preview")]
        public static void Open()=>HuyenLoMapPhysicsBuilder.OpenIsolatedReview(SceneName,ScenePath);
    }
}

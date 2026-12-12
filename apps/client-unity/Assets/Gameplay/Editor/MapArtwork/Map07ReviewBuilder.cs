using UnityEditor;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Isolated artwork/physics review; the original NSO097 gameplay scene is not replaced.</summary>
    public static class Map07ReviewBuilder
    {
        public const string SceneName="Map07PhysicsReview";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map07PhysicsReview.unity";
        public const string Folder="art-source/map-integration/exports/co-an-cam-dia/";
        [MenuItem("Huyen Lo/Map Artwork/Build Map07 Physics Review")]
        public static void Build()
        {
            using(Map07ReviewSaveGuard.Begin())
                HuyenLoMapPhysicsBuilder.BuildReview(SceneName,ScenePath,Folder+"assembly.json",Folder+"physics.json","Map07");
        }
        [MenuItem("Huyen Lo/Map Artwork/Open Map07 Physics Review")]
        public static void Open()=>HuyenLoMapPhysicsBuilder.OpenIsolatedReview(SceneName,ScenePath);
    }
}

using UnityEditor;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Isolated artwork/physics review; the original NSO096 gameplay scene is not replaced.</summary>
    public static class Map06ReviewBuilder
    {
        public const string SceneName="Map06PhysicsReview";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map06PhysicsReview.unity";
        public const string Folder="art-source/map-integration/exports/xich-nham-coc/";
        [MenuItem("Huyen Lo/Map Artwork/Build Map06 Physics Review")]
        public static void Build()
        {
            using(Map06ReviewSaveGuard.Begin())
                HuyenLoMapPhysicsBuilder.BuildReview(SceneName,ScenePath,Folder+"assembly.json",Folder+"physics.json","Map06");
        }
        [MenuItem("Huyen Lo/Map Artwork/Open Map06 Physics Review")]
        public static void Open()=>HuyenLoMapPhysicsBuilder.OpenIsolatedReview(SceneName,ScenePath);
    }
}

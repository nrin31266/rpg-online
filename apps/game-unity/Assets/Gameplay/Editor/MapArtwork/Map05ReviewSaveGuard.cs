using System;
using System.Linq;
using UnityEditor;
using UnityEngine.SceneManagement;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Keep existing dynamic font edits out of Map05-owned review saves/imports.</summary>
    public sealed class Map05ReviewSaveGuard : AssetModificationProcessor
    {
        private static int depth;
        private const string FontRoot="Assets/GameArt/UI/Fonts/";
        public static IDisposable Begin(){depth++;return new Scope();}
        private sealed class Scope : IDisposable {public void Dispose(){depth--;}}
        private static string[] OnWillSaveAssets(string[] paths)
        {
            string scene=SceneManager.GetActiveScene().path;
            bool owned=depth>0||scene==Map05ReviewBuilder.ScenePath||scene=="Assets/Gameplay/Scenes/Review/Map05PhysicsReview.unity";
            return owned?paths.Where(p=>!p.StartsWith(FontRoot,StringComparison.Ordinal)).ToArray():paths;
        }
    }
}

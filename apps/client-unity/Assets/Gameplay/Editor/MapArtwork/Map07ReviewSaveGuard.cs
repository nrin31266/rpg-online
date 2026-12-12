using System;
using System.Linq;
using UnityEditor;
using UnityEngine.SceneManagement;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Keep the existing dirty font assets out of saves performed in this owned review.</summary>
    public sealed class Map07ReviewSaveGuard:AssetModificationProcessor
    {
        static int depth;
        public static IDisposable Begin(){depth++;return new Scope();}
        sealed class Scope:IDisposable {public void Dispose(){depth--;}}
        static string[] OnWillSaveAssets(string[] paths)=>depth>0||SceneManager.GetActiveScene().path==Map07ReviewBuilder.ScenePath||SceneManager.GetActiveScene().path==Map07HeightReviewBuilder.ScenePath
            ?paths.Where(p=>!p.StartsWith("Assets/GameArt/UI/Fonts/",StringComparison.Ordinal)).ToArray():paths;
    }
}

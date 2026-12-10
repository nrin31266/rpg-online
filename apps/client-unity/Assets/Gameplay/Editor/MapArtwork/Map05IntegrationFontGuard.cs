using System;
using System.Linq;
using UnityEditor;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Opt-in task guard: preserve existing unsaved font changes during Map05 authoring/tests.</summary>
    public sealed class Map05IntegrationFontGuard : AssetModificationProcessor
    {
        public const string Key="HuyenLo.Map05Integration.PreserveFontEdits";
        static string[] OnWillSaveAssets(string[] paths)=>SessionState.GetBool(Key,false)
            ?paths.Where(p=>!p.StartsWith("Assets/GameArt/UI/Fonts/",StringComparison.Ordinal)).ToArray():paths;
    }
}

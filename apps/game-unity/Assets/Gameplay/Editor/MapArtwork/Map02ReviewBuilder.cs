using System;
using HuyenLo.Probes.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuyenLo.MapArtwork.Editor
{
    public static class Map02ReviewBuilder
    {
        public const string SceneName="Map02PhysicsReview";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map02PhysicsReview.unity";
        public const string ReferenceScene="Map02ApprovedReference";
        public const string ReferenceRoot="MapRoot_Map02_Reference";
        public const string ReferenceCamera="Map02ReferenceCamera";
        public static ZoneArtworkSource Source=>GameplayMapAuthoring.FindReviewSource("mock_thanhtrucvien")
            ?? throw new InvalidOperationException("Map02 review source not registered");
        [MenuItem("Huyen Lo/Map Artwork/Build Map02 Artwork + Physics Review")]
        public static void Build()
        {
            var s=Source;
            HuyenLoMapPhysicsBuilder.BuildReview(SceneName,ScenePath,s.assembly,s.physics,"Map02");
        }
        [MenuItem("Huyen Lo/Map Artwork/Open Map02 Physics Review")]
        public static void Open()=>HuyenLoMapPhysicsBuilder.OpenIsolatedReview(SceneName,ScenePath);
        public static string CaptureReference(string directory)
        {
            HuyenLoMapBuilder.BuildReview(ReferenceScene,Source.reference,ReferenceRoot,ReferenceCamera);
            var scene=SceneManager.GetSceneByName(ReferenceScene);
            try { return HuyenLoMapBuilder.CaptureArtworkScene(scene,directory,0,Source.reference,ReferenceRoot,ReferenceCamera,"unity-map02-reference-"); }
            finally { EditorSceneManager.CloseScene(scene,true); }
        }
    }
}

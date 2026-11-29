using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HuyenLo.Probes.Editor
{
    public static class BambooProbeSkillAuthoring
    {
        private const string Art = "Assets/GameArt/Skills/Probe";
        [MenuItem("Huyen Lo/Probes/Import selected skill visuals")]
        public static void Import()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath,"../../.."));
            Directory.CreateDirectory(Art);
            foreach(var file in new[]{"catalog.json","fragments.png"})
                File.Copy(Path.Combine(root,"art/non-map/skills/probe",file),Art+"/"+file,true);
            AssetDatabase.Refresh();
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(Art+"/catalog.json");
            var catalog = JsonUtility.FromJson<BambooProbeSkillPreview.Catalog>(text.text);
            var icons = new Texture2D[7];
            for(int i=0;i<7;i++)
            {
                string destination=Art+"/icon-"+catalog.profiles[i].paint+".png";
                File.Copy(Path.Combine(root,catalog.profiles[i].iconFile),destination,true);
                AssetDatabase.ImportAsset(destination,ImportAssetOptions.ForceUpdate);
                Configure(destination,FilterMode.Bilinear);
                icons[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(destination);
            }
            Configure(Art+"/fragments.png",FilterMode.Point);
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/fragments.png");
            string path="Assets/Probes/CharacterBamboo/Prefabs/VoPhucH01_LocalMovement.prefab";
            var prefab=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var player=prefab.GetComponentInChildren<BambooProbeVisual>(true);
                if(player==null) throw new InvalidOperationException("Player prefab has no visual");
                var component=player.GetComponent<BambooProbeSkillPreview>() ?? player.gameObject.AddComponent<BambooProbeSkillPreview>();
                var serialized=new SerializedObject(component);
                serialized.FindProperty("catalogSource").objectReferenceValue=text;
                serialized.FindProperty("fragmentAtlas").objectReferenceValue=texture;
                var list=serialized.FindProperty("icons");list.arraySize=7;
                for(int i=0;i<7;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=icons[i];
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(prefab,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            AssetDatabase.SaveAssets();
            Debug.Log("Imported selected 7 skill visuals; R rehearses art only.");
        }
        private static void Configure(string path,FilterMode filter)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.filterMode=filter;importer.wrapMode=TextureWrapMode.Clamp;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.maxTextureSize=8192;importer.SaveAndReimport();
        }
    }
}

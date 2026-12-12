using System;
using HuyenLo.Probes.Presentation;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Native capture in bounded horizontal strips for maps wider than GPU targets.</summary>
    public static class MapArtworkStripCapture
    {
        public static string Capture(string sceneName,string export,string rootName,string cameraName,string folder,int phase)
        {
            var scene=SceneManager.GetSceneByName(sceneName);
            if(!scene.IsValid())throw new InvalidOperationException("Owned artwork scene is not loaded");
            var roots=scene.GetRootGameObjects();var root=roots.Single(g=>g.name==rootName);var camera=roots.Single(g=>g.name==cameraName).GetComponent<Camera>();
            var doc=HuyenLoMapBuilder.LoadDocument(export);var sequences=root.GetComponentsInChildren<MapArtworkWaterSequence>();var animations=sequences.Select(s=>s.animate).ToArray();
            var position=camera.transform.position;float ortho=camera.orthographicSize;var prior=RenderTexture.active;Directory.CreateDirectory(folder);
            var excluded=new System.Collections.Generic.List<Renderer>();
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i)!=scene)foreach(var go in SceneManager.GetSceneAt(i).GetRootGameObjects())foreach(var r in go.GetComponentsInChildren<Renderer>(true))if(!r.forceRenderingOff)excluded.Add(r);
            try
            {
                foreach(var r in excluded)r.forceRenderingOff=true;
                foreach(var s in sequences){s.animate=false;s.ApplyFrame(phase);}
                int strip=4032,count=(doc.width+strip-1)/strip;
                for(int i=0;i<count;i++)
                {
                    int x=i*strip,width=Math.Min(strip,doc.width-x);
                    var target=new RenderTexture(width,doc.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=1};
                    var image=new Texture2D(width,doc.height,TextureFormat.RGBA32,false,false);
                    try
                    {
                        camera.orthographicSize=doc.height/(2f*doc.ppu);camera.aspect=width/(float)doc.height;
                        camera.transform.position=new Vector3(root.transform.position.x+(x+width*.5f)/doc.ppu,root.transform.position.y+doc.height/(2f*doc.ppu),position.z);
                        target.Create();
                        if(GraphicsSettings.currentRenderPipeline!=null)RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                        else{camera.targetTexture=target;camera.Render();camera.targetTexture=null;}
                        RenderTexture.active=target;image.ReadPixels(new Rect(0,0,width,doc.height),0,0,false);image.Apply(false);
                        File.WriteAllBytes(Path.Combine(folder,"phase-"+phase+"-strip-"+i+".png"),image.EncodeToPNG());
                    }
                    finally{RenderTexture.active=prior;target.Release();Object.DestroyImmediate(image);Object.DestroyImmediate(target);}
                }
                File.WriteAllText(Path.Combine(folder,"statistics.json"),JsonUtility.ToJson(HuyenLoMapBuilder.Statistics(root,doc),true));
                return "PASS: phase "+phase+", "+count+" native strips";
            }
            finally
            {
                camera.transform.position=position;camera.orthographicSize=ortho;camera.ResetAspect();RenderTexture.active=prior;
                for(int i=0;i<sequences.Length;i++)sequences[i].animate=animations[i];foreach(var r in excluded)if(r!=null)r.forceRenderingOff=false;
            }
        }
    }
}

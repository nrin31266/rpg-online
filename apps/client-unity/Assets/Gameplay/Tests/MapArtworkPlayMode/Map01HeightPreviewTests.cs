#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HuyenLo.Probes;
using HuyenLo.Probes.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HuyenLo.MapArtwork.Tests
{
    public sealed class Map01HeightPreviewTests
    {
        const string ScenePath="Assets/Gameplay/Scenes/Review/Map01PhysicsReview.unity";
        const string Baseline="Assets/Gameplay/Scenes/Review/Map01PhysicsReview.unity";
        const string Evidence="/tmp/huyen-lo-map01-height-preview";
        MapPhysicsReviewRig rig; BambooProbeMotor motor;
        [UnitySetUp] public IEnumerator Setup(){yield return Load(ScenePath);}
        IEnumerator Load(string path)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            rig=Object.FindAnyObjectByType<MapPhysicsReviewRig>();Assert.NotNull(rig);motor=rig.player;
            motor.GetComponent<BambooProbeInput>().enabled=false;yield return new WaitForFixedUpdate();
        }
        void Capture(string name)
        {
            var cam=rig.output;var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var prior=RenderTexture.active;
            var im=new Texture2D(1920,1080,TextureFormat.RGBA32,false,false);
            try{cam.aspect=16f/9;rt.Create();RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,1920,1080),0,0,false);im.Apply();Directory.CreateDirectory(Evidence);File.WriteAllBytes(Path.Combine(Evidence,name+".png"),im.EncodeToPNG());}
            finally{cam.ResetAspect();RenderTexture.active=prior;rt.Release();Object.Destroy(rt);Object.Destroy(im);}
        }
        IEnumerator Idle(float seconds)
        {
            float end=Time.time+seconds;while(Time.time<end){motor.SubmitIntent(0,false,false,false);yield return new WaitForFixedUpdate();}
        }
        IEnumerator JumpProbe(string prefix,bool reachable)
        {
            var rows=new List<string>();
            foreach(var pair in new[]{new[]{"surface_shelf_step","OV_WAREHOUSE_lower"},new[]{"OV_PHARMACY_upper","OV_PHARMACY_lower"}})
            {
                var target=rig.SampleFeet(pair[0]);var low=rig.SampleFeet(pair[1]);var from=new Vector2(target.x,low.y);
                Assert.IsTrue(motor.PlaceOnGround(from));yield return Idle(.3f);Capture(prefix+"-"+pair[0]+"-lower");
                float floor=motor.Position.y,apex=floor,began=Time.time;bool first=true;
                while(Time.time-began<1.8f)
                {
                    float elapsed=Time.time-began;motor.SubmitIntent(0,first,elapsed<.04f,elapsed>=.04f);first=false;
                    apex=Mathf.Max(apex,motor.Position.y);yield return new WaitForFixedUpdate();
                }
                Assert.IsTrue(motor.Grounded);Assert.AreEqual(1,motor.JumpCount);Assert.AreEqual(0,motor.AirJumpCount,"Single-beat fixture must never use the second beat");
                Assert.AreEqual(reachable?target.y:from.y,motor.Position.y,.04f);Capture(prefix+"-"+pair[0]+"-landed");
                rows.Add(pair[0]+"\t"+(target.y-from.y)+"\t"+(apex-floor)+"\t"+motor.Position.y+"\t"+reachable);
            }
            File.WriteAllLines(Path.Combine(Evidence,prefix+"-single-beat.tsv"),rows);
        }
        [UnityTest] public IEnumerator ProposedDirectLinksLandWithOneBeat(){yield return JumpProbe("proposed",true);}
        [UnityTest] public IEnumerator PromotedOfficialLinksRetainApprovedSingleBeatBehavior()
        {
            yield return Load(Baseline);yield return JumpProbe("official",true);
        }
        IEnumerator Drive(string id)
        {
            var target=rig.SampleFeet(id);float until=Time.time+10,lastJump=-100,stalled=0,previous=motor.Position.x;
            while(Time.time<until)
            {
                var p=motor.Position;float dx=target.x-p.x;
                if(Mathf.Abs(dx)<.16f&&Mathf.Abs(p.y-target.y)<.06f&&motor.Grounded){motor.ClearInput();yield return Idle(.18f);Capture("route-"+id);yield break;}
                float axis=Mathf.Abs(dx)>.1f?Mathf.Sign(dx):0;
                stalled=Mathf.Abs(p.x-previous)<.005f&&axis!=0?stalled+Time.fixedDeltaTime:0;previous=p.x;
                bool press=motor.Grounded&&Time.time-lastJump>.6f&&(stalled>.14f||(target.y>p.y+.1f&&Mathf.Abs(dx)<2.5f));
                if(press){lastJump=Time.time;stalled=0;}
                bool hold=Time.time-lastJump<.04f;motor.SubmitIntent(axis,press,hold,!hold);
                File.AppendAllText(Path.Combine(Evidence,"preview-route.tsv"),id+"\t"+Time.time+"\t"+p.x+"\t"+p.y+"\t"+motor.Grounded+"\n");
                yield return new WaitForFixedUpdate();
            }
            Capture("BLOCKED-"+id);Assert.Fail("Preview continuous route blocked: "+id+" at "+motor.Position+" target "+target);
        }
        [UnityTest] public IEnumerator ContinuousPreviewRouteUsesSingleBeatsAndPreservesCameraAndTuning()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gameplay/Prefabs/VoPhucH01_LocalMovement.prefab");
            Assert.AreEqual(JsonUtility.ToJson(prefab.GetComponent<BambooProbeMotor>()),JsonUtility.ToJson(motor));
            Assert.AreEqual(5.625f,rig.output.orthographicSize,.001f);
            Directory.CreateDirectory(Evidence);File.WriteAllText(Path.Combine(Evidence,"preview-route.tsv"),"goal\ttime\tx\ty\tgrounded\n");
            Assert.IsTrue(motor.PlaceOnGround(rig.SampleFeet("from_academy")));
            foreach(var id in new[]{"bach_luyen","moc_an","OV_WAREHOUSE_upper","OV_WAREHOUSE_entry_low","OV_WAREHOUSE_lower","warehouse_below_step","surface_shelf_step","moc_an","lam_ba","bridge","hao_vu","OV_PHARMACY_lower","OV_PHARMACY_upper","yen_thao","from_fields","OV_PHARMACY_lower","hao_vu","bridge","review_start"})
                yield return Drive(id);
            Assert.AreEqual(0,motor.AirJumpCount,"Preview route uses short single-beat inputs throughout");
            Assert.AreEqual(JsonUtility.ToJson(prefab.GetComponent<BambooProbeMotor>()),JsonUtility.ToJson(motor));
            File.WriteAllText(Path.Combine(Evidence,"preview-route-result.json"),"{\"completed\":true,\"teleportsAfterStart\":0,\"secondBeats\":0,\"driver\":\"existing motor public intents, short taps\"}");
        }
    }
}
#endif

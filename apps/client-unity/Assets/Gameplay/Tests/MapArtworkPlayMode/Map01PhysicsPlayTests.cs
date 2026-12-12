#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    public sealed class Map01PhysicsPlayTests
    {
        const string Evidence="/tmp/huyen-lo-map01-phase02b";
        MapPhysicsReviewRig rig;BambooProbeMotor motor;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/Review/Map01PhysicsReview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;rig=Object.FindAnyObjectByType<MapPhysicsReviewRig>();Assert.NotNull(rig);motor=rig.player;
            // Deterministic physics harness supplies the same public intents;
            // live keyboard input is tested separately through MCP.
            motor.GetComponent<BambooProbeInput>().enabled=false;
            yield return new WaitForFixedUpdate();
        }
        void StartAt(string id){Assert.IsTrue(motor.PlaceOnGround(rig.SampleFeet(id)));motor.SetSpawnPosition(motor.Position);}
        IEnumerator Idle(float seconds)
        {
            float end=Time.time+seconds;while(Time.time<end){motor.SubmitIntent(0,false,false,false);yield return new WaitForFixedUpdate();}
        }
        void Capture(string name)
        {
            var cam=rig.output;var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=1};
            var old=RenderTexture.active;var im=new Texture2D(1920,1080,TextureFormat.RGBA32,false,false);
            try{cam.aspect=16f/9;rt.Create();RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,1920,1080),0,0,false);im.Apply(false);Directory.CreateDirectory(Evidence);File.WriteAllBytes(Path.Combine(Evidence,name+".png"),im.EncodeToPNG());}
            finally{cam.ResetAspect();RenderTexture.active=old;rt.Release();Object.Destroy(rt);Object.Destroy(im);}
        }
        IEnumerator Drive(string id,float timeout=8)
        {
            Vector2 target=rig.SampleFeet(id);float until=Time.time+timeout,lastJump=-100,stalled=0,prior=motor.Position.x;
            bool heldBefore=false;var trace=new List<string>();
            while(Time.time<until)
            {
                var p=motor.Position;float dx=target.x-p.x;
                if(Mathf.Abs(dx)<.16f&&Mathf.Abs(p.y-target.y)<.06f&&motor.Grounded){motor.ClearInput();File.AppendAllLines(Path.Combine(Evidence,"continuous-route.tsv"),trace);yield return null;Capture("route-"+id);yield break;}
                float axis=Mathf.Abs(dx)>.10f?Mathf.Sign(dx):0;
                stalled=Mathf.Abs(p.x-prior)<.005f&&axis!=0?stalled+Time.fixedDeltaTime:0;prior=p.x;
                bool press=motor.Grounded&&Time.time-lastJump>.65f&&(stalled>.18f||(target.y>p.y+.1f&&Mathf.Abs(dx)<3.5f));
                if(press){lastJump=Time.time;stalled=0;}
                bool hold=Time.time-lastJump<.55f;
                motor.SubmitIntent(axis,press,hold,heldBefore&&!hold);heldBefore=hold;
                trace.Add(id+"\t"+Time.time+"\t"+p.x+"\t"+p.y+"\t"+motor.Grounded+"\t"+press);
                yield return new WaitForFixedUpdate();
            }
            File.AppendAllLines(Path.Combine(Evidence,"continuous-route.tsv"),trace);Capture("route-BLOCKED-"+id);
            Assert.Fail("Continuous route blocked at "+id+" current="+motor.Position+" target="+target);
        }
        [Test] public void ReviewKeepsPrefabMovementAndOmitsArenaOnlyDebugHud()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gameplay/Prefabs/VoPhucH01_LocalMovement.prefab");
            Assert.AreEqual(JsonUtility.ToJson(prefab.GetComponent<BambooProbeMotor>()),JsonUtility.ToJson(motor),"Review must retain every serialized motor tuning value");
            Assert.IsNull(motor.GetComponent<BambooProbeDebugTools>(),"Arena DEV callbacks require combat/camera bindings absent from this movement-only review");
            Assert.NotNull(motor.GetComponent<BambooProbeInput>());
            Assert.NotNull(rig.output);Assert.NotNull(rig.ownerCamera);Assert.NotNull(rig.cameraBounds);Assert.NotNull(rig.overlay);
            Assert.IsTrue(rig.output.gameObject.activeInHierarchy);Assert.IsTrue(rig.ownerCamera.activeInHierarchy);
            Assert.DoesNotThrow(()=>motor.ResetProbe());
            Assert.IsTrue(motor.GetComponent<Rigidbody2D>().simulated);Assert.IsTrue(motor.GetComponent<BoxCollider2D>().enabled);
        }
        [UnityTest] public IEnumerator ContinuousRouteVisitsBuildingsBothOverlapFloorsAndBridgeBothWays()
        {
            Directory.CreateDirectory(Evidence);File.WriteAllText(Path.Combine(Evidence,"continuous-route.tsv"),"goal\ttime\tx\ty\tgrounded\tjump\n");
            StartAt("from_academy");
            // One start placement only. No teleport after this point.
            foreach(var id in new[]{"bach_luyen","moc_an","OV_WAREHOUSE_upper","OV_WAREHOUSE_entry_low","OV_WAREHOUSE_lower","surface_center_low_step","surface_shelf_step","OV_WAREHOUSE_upper","lam_ba","review_start","bridge","hao_vu","OV_PHARMACY_lower","from_fields","OV_PHARMACY_upper","yen_thao","hao_vu","OV_PHARMACY_lower","from_fields","hao_vu","bridge","review_start"})
                yield return Drive(id);
            Assert.Greater(motor.JumpCount,0);Assert.Greater(motor.AirJumpCount,0);
            File.WriteAllText(Path.Combine(Evidence,"continuous-route-result.json"),"{\"completed\":true,\"teleportsAfterStart\":0,\"driver\":\"existing BambooProbeMotor public intents\"}");
        }
        [UnityTest] public IEnumerator TwoBeatJumpAndLandingUseExistingMotor()
        {
            StartAt("review_start");float floor=motor.Position.y;int before=motor.JumpCount;float end=Time.time+2.5f;bool first=true;float began=Time.time;float apex=floor;
            while(Time.time<end){bool hold=Time.time-began<.6f;motor.SubmitIntent(0,first,hold,false);first=false;apex=Mathf.Max(apex,motor.Position.y);yield return new WaitForFixedUpdate();}
            Assert.AreEqual(before+1,motor.JumpCount);Assert.GreaterOrEqual(motor.AirJumpCount,1);Assert.IsTrue(motor.Grounded);Assert.AreEqual(floor,motor.Position.y,.03f);Assert.Greater(apex-floor,2);
            Capture("two-beat-landing");
        }
        [UnityTest] public IEnumerator WaterProbeUsesRealTriggerAndBedButCannotExitClosedSourceCavity()
        {
            StartAt("water_floor");yield return Idle(.25f);Assert.IsTrue(motor.Submerged);Capture("water-isolated-probe");
            float until=Time.time+2;while(Time.time<until){motor.SubmitIntent(-1,false,false,false);yield return new WaitForFixedUpdate();}
            Assert.Greater(motor.Position.x,rig.origin.x+37.5f); // source west bank, not a hidden escape
            float started=Time.time;bool first=true;float max=motor.Position.y;
            while(Time.time-started<1.5f){motor.SubmitIntent(0,first,true,false);first=false;max=Mathf.Max(max,motor.Position.y);yield return new WaitForFixedUpdate();}
            Assert.Less(max,rig.origin.y+4.5f,"Solid deck must block ascent before water-surface feet height");
            File.WriteAllText(Path.Combine(Evidence,"water-access-limitation.json"),"{\"submergedTriggerAndBed\":\"PASS_ISOLATED\",\"continuousEntryExit\":\"BLOCKED_BY_SOURCE_SOLID_DECK_AND_BANKS\"}");
        }
        [UnityTest] public IEnumerator MapEdgesAndExistingCameraStayWithinCanvas()
        {
            foreach(var item in new[]{new{id="from_academy",axis=-1f,name="west"},new{id="from_fields",axis=1f,name="east"}})
            {
                StartAt(item.id);float until=Time.time+2;
                while(Time.time<until){motor.SubmitIntent(item.axis,false,false,false);yield return new WaitForFixedUpdate();}
                yield return Idle(.3f);var box=motor.GetComponent<BoxCollider2D>();Assert.GreaterOrEqual(box.bounds.min.x,rig.origin.x-.01f);Assert.LessOrEqual(box.bounds.max.x,rig.origin.x+63.01f);
                var cam=rig.output;Assert.AreEqual(5.625f,cam.orthographicSize,.001f);float halfX=cam.orthographicSize*cam.aspect;
                Assert.GreaterOrEqual(cam.transform.position.x-halfX,rig.origin.x-.03f);Assert.LessOrEqual(cam.transform.position.x+halfX,rig.origin.x+63.03f);
                Assert.GreaterOrEqual(cam.transform.position.y-cam.orthographicSize,rig.origin.y-.03f);Assert.LessOrEqual(cam.transform.position.y+cam.orthographicSize,rig.origin.y+18.03f);Capture("camera-"+item.name);
            }
        }
    }
}
#endif

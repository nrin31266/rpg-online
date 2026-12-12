#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HuyenLo.Probes;
using HuyenLo.Probes.Presentation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace HuyenLo.MapArtwork.Tests
{
    public sealed class Map03HeightPlayTests
    {
        const string Evidence="/tmp/huyen-lo-map03-integration";
        MapPhysicsReviewRig rig;BambooProbeMotor motor;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/Review/Map03HeightPreview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            rig=Object.FindAnyObjectByType<MapPhysicsReviewRig>();motor=rig.player;motor.GetComponent<BambooProbeInput>().enabled=false;Directory.CreateDirectory(Evidence);yield return Idle(.2f);
        }
        IEnumerator Idle(float seconds){float end=Time.time+seconds;while(Time.time<end){motor.SubmitIntent(0,false,false,false);yield return new WaitForFixedUpdate();}}
        IEnumerator Drive(Vector2 target)
        {
            float until=Time.time+12,lastJump=-100,stalled=0,previous=motor.Position.x;
            var trace=new List<string>();
            while(Time.time<until)
            {
                var p=motor.Position;float dx=target.x-p.x;
                if(Mathf.Abs(dx)<.015f&&Mathf.Abs(p.y-target.y)<.06f&&motor.Grounded){motor.ClearInput();File.AppendAllLines(Path.Combine(Evidence,"continuous-route.tsv"),trace);yield return Idle(.12f);yield break;}
                // Narrow authored steps have only a few pixels of margin beyond the
                // original 0.65u body. Stop at the waypoint, not 0.1u before it.
                float axis=Mathf.Clamp(dx*6f,-1,1);
                stalled=Mathf.Abs(p.x-previous)<.005f&&axis!=0?stalled+Time.fixedDeltaTime:0;previous=p.x;
                bool press=motor.Grounded&&Time.time-lastJump>.6f&&(stalled>.14f||(target.y>p.y+.1f&&Mathf.Abs(dx)<2.5f));
                if(press){lastJump=Time.time;stalled=0;}
                trace.Add(Time.time+"\t"+p.x+"\t"+p.y+"\t"+target.x+"\t"+target.y+"\t"+motor.Grounded);
                bool hold=Time.time-lastJump<.04f;motor.SubmitIntent(axis,press,hold,!hold);
                yield return new WaitForFixedUpdate();
            }
            File.AppendAllLines(Path.Combine(Evidence,"continuous-route.tsv"),trace);
            Assert.Fail("Map03 route blocked at "+motor.Position+" target "+target);
        }
        [UnityTest] public IEnumerator MainQuestAndBothHuntingLoopsAreContinuouslyReachable()
        {
            Assert.IsTrue(motor.PlaceOnGround(rig.SampleFeet("review_start")));
            foreach(var id in new[]{"main_outbound","main_return","wolf_loop_A","wolf_loop_B"})
            {
                foreach(var point in rig.routes.Single(r=>r.id==id).points)yield return Drive(point);
            }
            Assert.AreEqual(0,motor.AirJumpCount,"Review routes should not require the second beat");
            File.WriteAllText(Path.Combine(Evidence,"route-result.json"),"{\"completed\":true,\"teleportsAfterStart\":0,\"singleBeatsOnly\":true,\"routes\":4}");
        }
        [UnityTest] public IEnumerator BothOverlapFloorsHaveIndependentSupportAndPlayerStaysVisible()
        {
            foreach(var id in new[]{"OV_A","OV_B"})
            foreach(var level in new[]{"_upper","_lower"})
            {
                var feet=rig.SampleFeet(id+level);Assert.IsTrue(motor.PlaceOnGround(feet));yield return Idle(.25f);Assert.IsTrue(motor.Grounded);Assert.AreEqual(feet.y,motor.Position.y,.04f);
                var v=rig.output.WorldToViewportPoint(motor.Position+Vector2.up*.6f);Assert.That(v.x,Is.InRange(0f,1f));Assert.That(v.y,Is.InRange(0f,1f));
            }
            Assert.AreEqual(5.625f,rig.output.orthographicSize,.001f);
        }
        [UnityTest] public IEnumerator OriginalJumpEnvelopeAndResetAreMeasuredWithoutRetuning()
        {
            var rows=new List<string>();
            foreach(bool second in new[]{false,true})
            {
                var floor=rig.origin+new Vector2(24f,3f);Assert.IsTrue(motor.PlaceOnGround(floor));yield return Idle(.2f);float apex=floor.y,start=Time.time;bool first=true;
                while(Time.time-start<2.2f)
                {
                    bool held=Time.time-start<(second?1f:.04f);motor.SubmitIntent(0,first,held,!held);first=false;apex=Mathf.Max(apex,motor.Position.y);yield return new WaitForFixedUpdate();
                }
                Assert.IsTrue(motor.Grounded);Assert.AreEqual(second?1:0,motor.AirJumpCount);rows.Add((second?"two":"single")+"\t"+(apex-floor.y)+"\t"+((apex-floor.y)*96));
            }
            File.WriteAllLines(Path.Combine(Evidence,"jump-envelope.tsv"),rows);
            foreach(var feet in new[]{rig.origin+new Vector2(.6f,4.5f),rig.origin+new Vector2(137.4f,7.5f)})
            {
                Assert.IsTrue(motor.PlaceOnGround(feet));yield return Idle(.5f);var cam=rig.output;float half=cam.orthographicSize*cam.aspect;
                Assert.GreaterOrEqual(cam.transform.position.x-half,rig.origin.x-.03f);Assert.LessOrEqual(cam.transform.position.x+half,rig.origin.x+138.03f);
                Assert.GreaterOrEqual(cam.transform.position.y-cam.orthographicSize,rig.origin.y-.03f);Assert.LessOrEqual(cam.transform.position.y+cam.orthographicSize,rig.origin.y+21.03f);
            }
            motor.ResetProbe();yield return Idle(.25f);Assert.AreEqual(rig.SampleFeet("review_start").x,motor.Position.x,.05f);
        }
    }
}
#endif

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
    public sealed class Map05V2HeightPlayTests
    {
        const string Evidence="/tmp/huyen-lo-map05-v2/play";
        MapPhysicsReviewRig rig;BambooProbeMotor motor;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/Review/Map05HeightPreviewV2.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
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
            Assert.Fail("Map05 route blocked at "+motor.Position+" target "+target);
        }
        IEnumerator Continuous(string id)
        {
            var route=rig.routes.Single(r=>r.id==id);
            Assert.IsTrue(motor.PlaceOnGround(route.points[0]),id+" start support");yield return Idle(.15f);
            foreach(var point in route.points)yield return Drive(point);
            int forwardJumps=motor.JumpCount;
            var authoredReturn=rig.routes.FirstOrDefault(r=>r.id==id+"_return");
            foreach(var point in authoredReturn!=null?authoredReturn.points:route.points.Reverse())yield return Drive(point);
            Assert.AreEqual(0,motor.AirJumpCount,"Comfort route should not require second beat: "+id);
            File.AppendAllText(Path.Combine(Evidence,"route-completion.tsv"),id+"\tcontinuous forward/reverse\tforwardJumps="+forwardJumps+"\treturnJumps="+(motor.JumpCount-forwardJumps)+"\tairJumps="+motor.AirJumpCount+"\n");
        }
        [UnityTest] public IEnumerator MainRouteBothWays(){yield return Continuous("lower_pass");}
        [UnityTest] public IEnumerator OverlapAApproachAndReturn(){yield return Continuous("upper_loop_A");}
        [UnityTest] public IEnumerator OverlapBQuestApproachAndReturn(){yield return Continuous("upper_loop_B");}
        [UnityTest] public IEnumerator OverlapCApproachAndReturn(){yield return Continuous("upper_loop_C");}
        [UnityTest] public IEnumerator OverlookSpurAndReturn(){yield return Continuous("overlook_spur");}
        [UnityTest] public IEnumerator WaterfallUsesFourNativePhasesAt180msAndLoopsInPlay()
        {
            var sequences=rig.GetComponentInParent<Transform>().gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MapArtworkWaterSequence>(true)).ToArray();
            Assert.Greater(sequences.Length,0);
            foreach(var sequence in sequences)
            {
                Assert.AreEqual(4,sequence.frames.Length);Assert.AreEqual(.18f,sequence.frameSeconds,.000001f);
                for(int phase=0;phase<=4;phase++)
                {
                    sequence.ShowAtTime((phase+.01)*sequence.frameSeconds);
                    Assert.AreSame(sequence.frames[phase%4],sequence.GetComponent<SpriteRenderer>().sprite);
                }
            }
            var shown=new HashSet<Sprite>();float until=Time.unscaledTime+1f;
            while(Time.unscaledTime<until){shown.Add(sequences[0].GetComponent<SpriteRenderer>().sprite);yield return null;}
            Assert.AreEqual(4,shown.Count,"Real Update must animate every phase during a 720ms cycle");
            Assert.IsFalse(Object.FindObjectsByType<BambooProbeSurface>(FindObjectsSortMode.None).Any(s=>s.Water));
            File.WriteAllText(Path.Combine(Evidence,"waterfall-animation.json"),"{\"phases\":4,\"frameSeconds\":0.18,\"cycleSeconds\":0.72,\"realPlayUpdate\":true,\"waterGameplay\":false}");
        }
        [UnityTest] public IEnumerator BothOverlapFloorsHaveIndependentSupportAndPlayerStaysVisible()
        {
            foreach(var id in new[]{"OV_A","OV_B","OV_C"})
            foreach(var level in new[]{"_upper","_lower"})
            {
                var feet=rig.SampleFeet(id+level);Assert.IsTrue(motor.PlaceOnGround(feet));rig.ownerCamera.GetComponent<BambooProbeCamera>().SnapAfterTeleport(motor.Position);yield return Idle(.25f);Assert.IsTrue(motor.Grounded);Assert.AreEqual(feet.y,motor.Position.y,.04f);
                var v=rig.output.WorldToViewportPoint(motor.Position+Vector2.up*.6f);Assert.That(v.x,Is.InRange(0f,1f));Assert.That(v.y,Is.InRange(0f,1f));
            }
            Assert.AreEqual(5.625f,rig.output.orthographicSize,.001f);
        }
        [UnityTest] public IEnumerator OriginalJumpEnvelopeAndResetAreMeasuredWithoutRetuning()
        {
            var rows=new List<string>();
            foreach(bool second in new[]{false,true})
            {
                var floor=rig.origin+new Vector2(4f,6f);Assert.IsTrue(motor.PlaceOnGround(floor));yield return Idle(.2f);float apex=floor.y,start=Time.time;bool first=true;
                while(Time.time-start<2.2f)
                {
                    bool held=Time.time-start<(second?1f:.04f);motor.SubmitIntent(0,first,held,!held);first=false;apex=Mathf.Max(apex,motor.Position.y);yield return new WaitForFixedUpdate();
                }
                Assert.IsTrue(motor.Grounded);Assert.AreEqual(second?1:0,motor.AirJumpCount);rows.Add((second?"two":"single")+"\t"+(apex-floor.y)+"\t"+((apex-floor.y)*96));
            }
            File.WriteAllLines(Path.Combine(Evidence,"jump-envelope.tsv"),rows);
            foreach(var feet in new[]{rig.origin+new Vector2(.6f,6f),rig.origin+new Vector2(179.4f,12f)})
            {
                Assert.IsTrue(motor.PlaceOnGround(feet));yield return Idle(.5f);var cam=rig.output;float half=cam.orthographicSize*cam.aspect;
                Assert.GreaterOrEqual(cam.transform.position.x-half,rig.origin.x-.03f);Assert.LessOrEqual(cam.transform.position.x+half,rig.origin.x+180.03f);
                Assert.GreaterOrEqual(cam.transform.position.y-cam.orthographicSize,rig.origin.y-.03f);Assert.LessOrEqual(cam.transform.position.y+cam.orthographicSize,rig.origin.y+42.03f);
            }
            motor.ResetProbe();yield return Idle(.25f);Assert.AreEqual(rig.SampleFeet("review_start").x,motor.Position.x,.05f);
        }
    }
}
#endif

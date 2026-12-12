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
    public sealed class Map07HeightPlayTests
    {
        const string Evidence="/tmp/huyen-lo-map07-review/play-height";
        MapPhysicsReviewRig rig;BambooProbeMotor motor;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/Review/Map07HeightPreviewV1.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            rig=Object.FindAnyObjectByType<MapPhysicsReviewRig>();motor=rig.player;motor.GetComponent<BambooProbeInput>().enabled=false;Directory.CreateDirectory(Evidence);yield return Idle(.2f);
        }
        IEnumerator Idle(float seconds){float end=Time.time+seconds;while(Time.time<end){motor.SubmitIntent(0,false,false,false);yield return new WaitForFixedUpdate();}}
        IEnumerator Drive(Vector2 target)
        {
            // 60u main terrace needs >13s at the unchanged 4.5u/s motor speed.
            float until=Time.time+8f+Vector2.Distance(motor.Position,target)/3f,lastJump=-100,stalled=0,previous=motor.Position.x;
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
            Assert.Fail("Map07 route blocked at "+motor.Position+" target "+target);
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
        [UnityTest] public IEnumerator MainRouteBothWays(){yield return Continuous("lower_ruins");}
        [UnityTest] public IEnumerator OverlapAApproachAndReturn(){yield return Continuous("OV_A_upper");}
        [UnityTest] public IEnumerator OverlapBQuestApproachAndReturn(){yield return Continuous("OV_B_upper");}
        [UnityTest] public IEnumerator LowerCombatCorridorsRemainWalkableUnderOpaqueUpperBodies()
        {
            foreach(var span in new[]{new Vector3(57,78,15.75f),new Vector3(110,120,13.5f)})
            {
                var start=rig.origin+new Vector2(span.x,span.z);var end=rig.origin+new Vector2(span.y,span.z);
                Assert.IsTrue(motor.PlaceOnGround(start));yield return Idle(.15f);int before=motor.JumpCount;
                yield return Drive(end);yield return Drive(start);Assert.AreEqual(before,motor.JumpCount,"Lower flat corridor must not require jumping");
            }
        }
        [UnityTest] public IEnumerator BothOverlapFloorsHaveIndependentSupportAndPlayerStaysVisible()
        {
            foreach(var id in new[]{"OV_A","OV_B"})
            foreach(var level in new[]{"_upper","_lower"})
            {
                var feet=rig.SampleFeet(id+level);Assert.IsTrue(motor.PlaceOnGround(feet));rig.ownerCamera.GetComponent<BambooProbeCamera>().SnapAfterTeleport(motor.Position);yield return Idle(.25f);Assert.IsTrue(motor.Grounded);Assert.AreEqual(feet.y,motor.Position.y,.04f);
                var v=rig.output.WorldToViewportPoint(motor.Position+Vector2.up*.6f);Assert.That(v.x,Is.InRange(0f,1f));Assert.That(v.y,Is.InRange(0f,1f));
            }
            Assert.AreEqual(5.625f,rig.output.orthographicSize,.001f);
        }
        [UnityTest] public IEnumerator BossCourtContinuousBothWaysKeepsFullBossInCameraAtMeleeDistance()
        {
            var start=rig.origin+new Vector2(146,15.75f);var end=rig.origin+new Vector2(188.4f,15.75f);
            Assert.IsTrue(motor.PlaceOnGround(start));yield return Idle(.15f);int before=motor.JumpCount;
            yield return Drive(end);yield return Drive(start);Assert.AreEqual(before,motor.JumpCount,"Flat Boss court");
            foreach(float x in new[]{165.5f,169f})
            {
                yield return Drive(rig.origin+new Vector2(x,15.75f));yield return Idle(.4f);
                var proxy=GameObject.Find("REVIEW_ONLY_Boss141_StaticVisual_NoAI_NoCombat");Assert.IsNotNull(proxy);
                var b=proxy.GetComponent<SpriteRenderer>().bounds;
                foreach(var corner in new[]{b.min,b.max}){var v=rig.output.WorldToViewportPoint(corner);Assert.That(v.x,Is.InRange(0f,1f));Assert.That(v.y,Is.InRange(0f,1f));}
            }
            File.WriteAllText(Path.Combine(Evidence,"boss-court.txt"),"42.4u continuous walk each direction; zero jumps; static native Boss visual visible at both melee sides. No AI/combat claim.");
        }
        [UnityTest] public IEnumerator OriginalJumpEnvelopeAndResetAreMeasuredWithoutRetuning()
        {
            var rows=new List<string>();
            foreach(bool second in new[]{false,true})
            {
                var floor=rig.origin+new Vector2(4f,15.75f);Assert.IsTrue(motor.PlaceOnGround(floor));yield return Idle(.2f);float apex=floor.y;int tick=0;
                Assert.AreEqual(.02f,Time.fixedDeltaTime,.00001f);
                while(tick<110)
                {
                    // Two exact physics ticks = 40ms. Time.time subtraction at
                    // long scene times can accidentally hold for a third tick.
                    bool held=tick<(second?50:2);motor.SubmitIntent(0,tick==0,held,!held);tick++;apex=Mathf.Max(apex,motor.Position.y);yield return new WaitForFixedUpdate();
                }
                Assert.IsTrue(motor.Grounded);Assert.AreEqual(second?1:0,motor.AirJumpCount);rows.Add((second?"two":"single")+"\t"+(apex-floor.y)+"\t"+((apex-floor.y)*96));
            }
            File.WriteAllLines(Path.Combine(Evidence,"jump-envelope.tsv"),rows);
            Assert.AreEqual(179.3548f,float.Parse(rows[0].Split('\t')[2]),2f);
            Assert.AreEqual(276.1843f,float.Parse(rows[1].Split('\t')[2]),2f);
            foreach(var feet in new[]{rig.origin+new Vector2(.6f,15.75f),rig.origin+new Vector2(188.4f,15.75f)})
            {
                Assert.IsTrue(motor.PlaceOnGround(feet));yield return Idle(.5f);var cam=rig.output;float half=cam.orthographicSize*cam.aspect;
                Assert.GreaterOrEqual(cam.transform.position.x-half,rig.origin.x-.03f);Assert.LessOrEqual(cam.transform.position.x+half,rig.origin.x+189.03f);
                Assert.GreaterOrEqual(cam.transform.position.y-cam.orthographicSize,rig.origin.y-.03f);Assert.LessOrEqual(cam.transform.position.y+cam.orthographicSize,rig.origin.y+42.03f);
            }
            motor.ResetProbe();yield return Idle(.25f);Assert.AreEqual(rig.SampleFeet("review_start").x,motor.Position.x,.05f);
        }
    }
}
#endif

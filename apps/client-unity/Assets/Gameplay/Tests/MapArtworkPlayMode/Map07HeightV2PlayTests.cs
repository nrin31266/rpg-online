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
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace HuyenLo.MapArtwork.Tests
{
    public sealed class Map07HeightV2PlayTests
    {
        const string Evidence="/tmp/huyen-lo-map07-v2/play";
        MapPhysicsReviewRig rig;BambooProbeMotor motor;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/Review/Map07HeightPreviewV2.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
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
                if(Mathf.Abs(dx)<.015f&&Mathf.Abs(p.y-target.y)<.06f&&motor.Grounded){motor.ClearInput();File.AppendAllLines(Path.Combine(Evidence,"continuous-route.tsv"),trace);yield return Idle(.12f);CaptureTraversedZone();yield break;}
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
        void Capture(string name)
        {
            var cam=rig.output;int w=1280,h=Mathf.RoundToInt(w/cam.aspect);var prior=RenderTexture.active;
            var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=1};var im=new Texture2D(w,h,TextureFormat.RGBA32,false,false);
            try {rt.Create();RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,w,h),0,0,false);im.Apply(false);File.WriteAllBytes(Path.Combine(Evidence,name+".png"),im.EncodeToPNG());}
            finally {RenderTexture.active=prior;rt.Release();Object.Destroy(rt);Object.Destroy(im);}
        }
        void CaptureTraversedZone()
        {
            float x=motor.Position.x-rig.origin.x;string name=x<24?"entry":x<55.5f?"outer":x<88.5f?"left":x<121.5f?"hall":x<145.5f?"right":"boss";
            string lane=motor.Position.y-rig.origin.y>24?"high":motor.Position.y-rig.origin.y>18.5f?"middle":"low";
            string path=Path.Combine(Evidence,"game-"+name+"-"+lane+".png");if(!File.Exists(path))Capture("game-"+name+"-"+lane);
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
        [UnityTest] public IEnumerator MainRouteBothWays(){yield return Continuous("low");}
        [UnityTest] public IEnumerator MiddleAlternativeEndToEndAndReturn(){yield return Continuous("middle");}
        [UnityTest] public IEnumerator HighAlternativeEndToEndAndReturn(){yield return Continuous("high");}
        [UnityTest] public IEnumerator LowerCombatCorridorsRemainWalkableUnderOpaqueUpperBodies()
        {
            foreach(var span in new[]{new Vector3(30,45,15.75f),new Vector3(60,80,13.5f),new Vector3(92,106,10.5f),new Vector3(130,137,15.75f)})
            {
                var start=rig.origin+new Vector2(span.x,span.z);var end=rig.origin+new Vector2(span.y,span.z);
                Assert.IsTrue(motor.PlaceOnGround(start));yield return Idle(.15f);int before=motor.JumpCount;
                yield return Drive(end);yield return Drive(start);Assert.AreEqual(before,motor.JumpCount,"Lower flat corridor must not require jumping");
            }
        }
        [UnityTest] public IEnumerator BothOverlapFloorsHaveIndependentSupportAndPlayerStaysVisible()
        {
            foreach(var id in new[]{"OV_OUTER","OV_LEFT","OV_HALL","OV_RIGHT"})
            foreach(var level in (id=="OV_LEFT"||id=="OV_HALL"?new[]{"_upper","_middle","_lower"}:new[]{"_upper","_lower"}))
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
                // Authored near-seal circle extents, not the24u rear monument: readable in the unchanged camera.
                foreach(var corner in new[]{new Vector2(165.5f,17.4375f),new Vector2(169f,20.9375f)})
                {var v=rig.output.WorldToViewportPoint(rig.origin+corner);Assert.That(v.x,Is.InRange(0f,1f));Assert.That(v.y,Is.InRange(0f,1f),"Near Boss seal circle clipped");}
            }
            Capture("game-boss-melee");
            File.WriteAllText(Path.Combine(Evidence,"boss-court.txt"),"42.4u continuous walk each direction; zero jumps; static native Boss visual visible at both melee sides. No AI/combat claim.");
        }
        [UnityTest] public IEnumerator OriginalMobProjectileAndSkillPresentationStaysInFrontOnAllOverlapTiers()
        {
            var preview=motor.GetComponent<BambooProbeSkillPreview>();
            int profile=System.Array.FindIndex(preview.Data.profiles,p=>p.bow&&p.stand.Any(f=>f.draws.Any(d=>d.role=="projectile")));
            Assert.GreaterOrEqual(profile,0,"Original bow rehearsal must have projectile source frames");
            var roles=preview.Data.profiles[profile].stand.SelectMany(f=>f.draws).Select(d=>d.role??"").Distinct().ToArray();
            Assert.IsTrue(roles.Any(r=>r.Contains("vfx")||r.Contains("impact")),"Original source VFX/impact frames required");
            var definition=UnityEditor.AssetDatabase.LoadAssetAtPath<BambooProbeMobDefinition>("Assets/GameArt/Probes/CombatArena/Mob_218.asset");
            var go=new GameObject("REVIEW_ONLY_Actual218_Presentation_NoAI_NoCombat");go.SetActive(false);
            var view=go.AddComponent<BambooProbeMobPreview>();var body=new GameObject("Visual").AddComponent<SpriteRenderer>();body.transform.SetParent(go.transform,false);body.sortingOrder=80;
            body.sharedMaterial=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Gameplay/Data/PixelUnlit.mat");
            var so=new UnityEditor.SerializedObject(view);so.FindProperty("definition").objectReferenceValue=definition;so.FindProperty("visual").objectReferenceValue=body;so.ApplyModifiedPropertiesWithoutUndo();
            go.SetActive(true);view.CombatDriven=true;view.Mode=BambooProbeMobPreview.PreviewMode.Attack;
            try
            {
                foreach(var sample in rig.samples.Where(p=>p.id.StartsWith("OV_")))
                {
                    Assert.IsTrue(motor.PlaceOnGround(sample.feet));rig.ownerCamera.GetComponent<BambooProbeCamera>().SnapAfterTeleport(motor.Position);yield return Idle(.3f);
                    go.transform.position=sample.feet+Vector2.right*2;view.Sample(.55f);
                    Assert.AreEqual(0,go.GetComponentsInChildren<Collider2D>().Length,"Presentation fixture never adds a mob collider");
                    Assert.IsTrue(body.enabled);Assert.Greater(body.sortingOrder,-15900);Assert.Greater(motor.GetComponentInChildren<SpriteRenderer>().sortingOrder,-15900);
                    preview.ResetRehearsal();preview.Select(profile);Assert.IsTrue(preview.PlaySelected());
                    yield return Idle(.32f);Capture("overlap-"+sample.id+"-native-presentation");
                    var vp=rig.output.WorldToViewportPoint(body.bounds.center);Assert.That(vp.x,Is.InRange(0f,1f));Assert.That(vp.y,Is.InRange(0f,1f));
                    File.AppendAllText(Path.Combine(Evidence,"overlap-presentation.tsv"),sample.id+"\tactual218 native pose + original bow projectile/VFX rehearsal\t"+string.Join(",",roles)+"\tno AI/damage/credit fixture\n");
                    preview.Stop();
                }
            }
            finally {preview.Stop();Object.Destroy(go);}
        }
        [UnityTest] public IEnumerator OriginalJumpEnvelopeAndResetAreMeasuredWithoutRetuning()
        {
            var rows=new List<string>();
            foreach(bool second in new[]{false,true})
            {
                var floor=rig.origin+new Vector2(4f,18f);Assert.IsTrue(motor.PlaceOnGround(floor));yield return Idle(.2f);float apex=floor.y;int tick=0;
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
            foreach(var feet in new[]{rig.origin+new Vector2(.6f,18f),rig.origin+new Vector2(188.4f,15.75f)})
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

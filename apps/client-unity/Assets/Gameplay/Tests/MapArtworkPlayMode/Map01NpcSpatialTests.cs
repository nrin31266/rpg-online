#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HuyenLo.MapArtwork.Tests
{
    public sealed class Map01NpcSpatialTests
    {
        const string Evidence="/tmp/huyen-lo-map01-phase02c";
        MapNpcSpatialReview review;MapPhysicsReviewRig rig;BambooProbeMotor motor;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/Review/Map01NpcReview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            review=Object.FindAnyObjectByType<MapNpcSpatialReview>();Assert.NotNull(review);rig=review.rig;motor=rig.player;
            motor.GetComponent<BambooProbeInput>().enabled=false;Directory.CreateDirectory(Evidence);yield return new WaitForFixedUpdate();
        }
        void Capture(string id)
        {
            var cam=rig.output;var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var old=RenderTexture.active;var im=new Texture2D(1920,1080,TextureFormat.RGBA32,false,false);
            try{cam.aspect=16f/9;rt.Create();RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,1920,1080),0,0,false);im.Apply();File.WriteAllBytes(Path.Combine(Evidence,id+".png"),im.EncodeToPNG());}
            finally{cam.ResetAspect();RenderTexture.active=old;rt.Release();Object.Destroy(rt);Object.Destroy(im);}
        }
        IEnumerator Drive(string id,float offset=0)
        {
            var target=rig.SampleFeet(id)+Vector2.right*offset;float end=Time.time+10,lastJump=-100,previous=motor.Position.x,stalled=0;
            while(Time.time<end)
            {
                var p=motor.Position;float dx=target.x-p.x;
                if(Mathf.Abs(dx)<.16f&&Mathf.Abs(p.y-target.y)<.06f&&motor.Grounded){motor.ClearInput();yield return new WaitForSeconds(.2f);Capture("npc-route-"+id);yield break;}
                float axis=Mathf.Abs(dx)>.1f?Mathf.Sign(dx):0;stalled=Mathf.Abs(p.x-previous)<.005f&&axis!=0?stalled+Time.fixedDeltaTime:0;previous=p.x;
                bool press=motor.Grounded&&Time.time-lastJump>.6f&&(stalled>.14f||(target.y>p.y+.1f&&Mathf.Abs(dx)<2.5f));if(press){lastJump=Time.time;stalled=0;}
                bool hold=Time.time-lastJump<.04f;motor.SubmitIntent(axis,press,hold,!hold);
                File.AppendAllText(Path.Combine(Evidence,"npc-continuous-route.tsv"),id+"\t"+Time.time+"\t"+p.x+"\t"+p.y+"\n");yield return new WaitForFixedUpdate();
            }
            Assert.Fail("NPC access blocked: "+id+" at "+motor.Position);
        }
        [UnityTest] public IEnumerator FiveExistingNpcIdentitiesStandOnHeightV1AndAnimate()
        {
            CollectionAssert.AreEquivalent(new[]{NpcId.LamBa,NpcId.YenThao,NpcId.BachLuyen,NpcId.MocAn,NpcId.HaoVu},review.npcs.Select(n=>n.id));
            foreach(var n in review.npcs)
            {
                var v=n.presentation.view;Assert.AreEqual(2,n.presentation.frames.Length);Assert.AreEqual(1.15f,v.transform.localScale.x,.001f);Assert.AreEqual(70,v.sortingOrder);
                foreach(var f in n.presentation.frames){Assert.NotNull(f);Assert.AreEqual(96,f.pixelsPerUnit);Assert.AreEqual(new Vector2(96,28),f.pivot);}
                Assert.AreEqual(rig.origin+n.sourceFeet,(Vector2)v.transform.position);
                var hits=Physics2D.RaycastAll((Vector2)v.transform.position+Vector2.up*.1f,Vector2.down,.2f).Where(h=>h.collider.TryGetComponent<BambooProbeSurface>(out _)&&!h.collider.isTrigger).ToArray();
                Assert.IsTrue(hits.Any(h=>Mathf.Abs(h.point.y-v.transform.position.y)<.001f),n.id+" is unsupported or on wrong layer");
            }
            // Sample across a full original0.9s cycle; every original frame must appear.
            foreach(var n in review.npcs)
            {
                bool a=false,b=false;float end=Time.time+1;
                while(Time.time<end){a|=n.presentation.view.sprite==n.presentation.frames[0];b|=n.presentation.view.sprite==n.presentation.frames[1];yield return null;}
                Assert.IsTrue(a&&b,n.id+" idle animation did not cycle");
            }
            Assert.IsNull(Object.FindAnyObjectByType<BambooProbeMobPreview>());
            Assert.IsNull(Object.FindAnyObjectByType<ArenaMockZoneManager>());Assert.IsNull(Object.FindAnyObjectByType<WorldInteractableSession>());
        }
        [UnityTest] public IEnumerator ContinuousRouteReachesAllFiveNpcWithinExistingRange()
        {
            File.WriteAllText(Path.Combine(Evidence,"npc-continuous-route.tsv"),"marker\ttime\tx\ty\n");Assert.IsTrue(motor.PlaceOnGround(rig.SampleFeet("from_academy")));
            foreach(var pair in new[]{new{marker="bach_luyen",id=NpcId.BachLuyen},new{marker="moc_an",id=NpcId.MocAn},new{marker="lam_ba",id=NpcId.LamBa},new{marker="hao_vu",id=NpcId.HaoVu},new{marker="yen_thao",id=NpcId.YenThao}})
            {
                // Stop beside the NPC, so the evidence shows both bodies rather
                // than placing the player at the NPC's exact foot coordinate.
                float offset=pair.id==NpcId.LamBa||pair.id==NpcId.HaoVu?1.1f:-1.1f;
                yield return Drive(pair.marker,offset);Assert.IsTrue(review.WithinExistingNpcRange(pair.id));Assert.LessOrEqual(review.DistanceToNpc(pair.id),ArenaEconomySession.NpcInteractRange);
            }
            yield return Drive("from_fields");yield return Drive("bridge");yield return Drive("review_start");
            Assert.AreEqual(0,motor.AirJumpCount);File.WriteAllText(Path.Combine(Evidence,"npc-route-result.json"),"{\"npcsReached\":5,\"range\":2.0,\"teleportsAfterStart\":0,\"secondBeats\":0,\"dialogueOrQuestClaim\":false}");
        }
        [Test] public void SpawnSafeAnchorAndPreparedArrivalsHaveSupportAndNoBounce()
        {
            var registry=new WorldInteractableRegistry();var safe=review.preparedAnchors.Single(a=>a.kind==WorldInteractableKind.SafeAnchor);
            registry.Register(new WorldInteractableDef{id=safe.id,kind=safe.kind,position=safe.anchor.position,interactRange=safe.interactRange,grantsSafeHeal=safe.grantsSafeHeal});
            Assert.IsTrue(registry.EvaluateInteraction(safe.id,safe.anchor.position,1,_=>false,_=>false,out var outcome));
            Assert.AreEqual("anchor_vankhe",outcome.boundSafeAnchorId);Assert.AreEqual((Vector2)safe.anchor.position,outcome.boundSafePosition);
            Assert.IsTrue(motor.PlaceOnGround(review.spawn.position));Assert.IsTrue(motor.Grounded);Assert.AreEqual(review.spawn.position.y,motor.Position.y,.03f);
            motor.SetSpawnPosition(motor.Position);motor.ResetProbe();Assert.AreEqual(review.spawn.position.y,motor.Position.y,.03f);
            foreach(var exit in review.preparedAnchors.Where(a=>a.kind==WorldInteractableKind.EdgeExit))
            {
                Assert.AreEqual(1,exit.requiredLevel);Assert.IsTrue(string.IsNullOrEmpty(exit.requiredQuestId));
                var back=review.preparedReturns.Single(p=>p.neighborZoneId==exit.destinationZoneId);
                Assert.Greater(Mathf.Abs(back.map01ArrivalLocal.x-(exit.anchor.position.x-rig.origin.x)),.42f+.325f);
                Assert.Greater(Mathf.Abs(exit.destinationPos.x-back.neighborTriggerLocal.x),.42f+.325f);
                Assert.IsTrue(motor.PlaceOnGround(rig.origin+back.map01ArrivalLocal));Assert.AreEqual(rig.origin.y+back.map01ArrivalLocal.y,motor.Position.y,.03f);
            }
        }
    }
}
#endif

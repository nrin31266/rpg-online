#if UNITY_EDITOR
using System.Collections;
using HuyenLo.Probes;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HuyenLo.ProbeTests
{
    public sealed class BambooProbeSkillPreviewTests
    {
        [UnityTest]
        public IEnumerator SelectedArtworkSamplesEveryOutfitWithoutCombatSideEffects()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Probes/CharacterBamboo/CharacterBambooMovement.unity",new LoadSceneParameters(LoadSceneMode.Single));
            var preview=Object.FindFirstObjectByType<BambooProbeSkillPreview>();
            var visual=preview.GetComponent<BambooProbeVisual>();
            var motor=preview.GetComponent<BambooProbeMotor>();
            var combat=preview.GetComponent<BambooProbeCombatSession>();
            Assert.IsTrue(combat.AIEnabled,"Mobs must attack by default");
            Assert.IsFalse(combat.Invulnerable,"Do not leave test invulnerability enabled");
            combat.AIEnabled=false;combat.Invulnerable=true;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(motor.Grounded);
            Assert.AreEqual(.1f,preview.Data.sampleSeconds,.00001f,"Match selected NSO reference GIF cadence");
            var ids=new[]{0,1,46,64,17,61,67};
            var cooldowns=new[]{.5f,.3f,.3f,.3f,.5f,.35f,.35f};
            int hp=combat.PlayerHP, casts=combat.PlayerCasts, hits=combat.ResolvedHits;
            for(int i=0;i<7;i++)
            {
                Assert.AreEqual(ids[i],preview.Data.profiles[i].paint);
                Assert.AreEqual(cooldowns[i],preview.Data.profiles[i].cooldown,.00001f,"Local NSO maximum-rank cooldown");
                preview.Select(i);Assert.IsTrue(preview.PlaySelected());
                Assert.IsFalse(preview.PlaySelected(),"Cannot restart a running rehearsal");
                Assert.Greater(preview.RemainingCooldown(i),0);
                // Changing selection during a cast must not replace the running frame sequence.
                preview.Select((i+1)%7);
                for(int outfit=0;outfit<4;outfit++)
                {
                    visual.OutfitIndex=outfit;
                    for(int frame=0;frame<preview.Data.profiles[i].stand.Length;frame++)
                    {
                        preview.Sample(frame);
                        if(preview.Data.profiles[i].stand[frame].hasPose)
                            Assert.AreEqual(preview.Data.profiles[i].stand[frame].pose,visual.CurrentPose);
                    }
                }
                preview.Stop();Assert.IsFalse(preview.IsPlaying);
                preview.Select(i);Assert.IsFalse(preview.PlaySelected(),"Cooldown persists after effects are stopped");
            }
            Assert.AreEqual(hp,combat.PlayerHP);Assert.AreEqual(casts,combat.PlayerCasts);Assert.AreEqual(hits,combat.ResolvedHits);
            preview.ResetRehearsal();preview.Select(0);Assert.IsTrue(preview.PlaySelected());
            Assert.IsTrue(preview.OverridesPose);
            yield return new WaitForSeconds(.63f);
            Assert.IsFalse(preview.OverridesPose,"Return locomotion before the impact tail ends");
            Assert.IsTrue(visual.CurrentPose==0 || visual.CurrentPose==1,"No frozen attack stance in effect tail");
            Assert.IsTrue(preview.PlaySelected(),"Ready cooldown can restart while impact tail is still playing");
            preview.ResetRehearsal();preview.Select(3);Assert.IsTrue(preview.PlaySelected());
            yield return new WaitForSeconds(.33f);
            Assert.IsTrue(preview.OverridesPose);
            Assert.IsTrue(preview.PlaySelected(),"Source cooldown permits recast without waiting for the entire pose sequence");
            preview.ResetRehearsal();preview.Select(0);Assert.IsTrue(preview.PlaySelected());
            preview.Sample(0);
            var current=preview.Data.profiles[0].stand[0];
            int targetIndex=System.Array.FindIndex(current.draws,d=>d.world);
            var target=System.Array.Find(visual.GetComponentsInChildren<SpriteRenderer>(),r=>r.name=="SkillPreview"+(current.outfits[visual.OutfitIndex].draws.Length+targetIndex));
            var targetPosition=target.transform.position;var origin=visual.transform.position;
            visual.transform.position=origin+Vector3.right;
            preview.Sample(0);Assert.Less(Vector3.Distance(targetPosition,target.transform.position),.0001f,"Target must not follow caster");
            visual.transform.position=origin;
            preview.GetComponent<BambooProbeInput>().SendMessage("OnApplicationFocus",false);
            Assert.IsFalse(preview.IsPlaying);
            preview.GetComponent<BambooProbeInput>().SendMessage("OnApplicationFocus",true);
            var input=preview.GetComponent<BambooProbeInput>(); input.enabled=false;
            motor.SubmitIntent(0,true,true,false,false);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(motor.Grounded);
            for(int i=0;i<7;i++)
            {
                preview.ResetRehearsal();
                preview.Select(i);
                bool supported=preview.Data.profiles[i].fly.Length>0;
                Assert.AreEqual(supported,preview.PlaySelected(),"Air support for paint "+ids[i]);
                if(supported) for(int frame=0;frame<preview.Data.profiles[i].fly.Length;frame++)
                { preview.Sample(frame); if(preview.Data.profiles[i].fly[frame].hasPose) Assert.AreEqual(preview.Data.profiles[i].fly[frame].pose,visual.CurrentPose); }
                preview.Stop();
            }
            Assert.AreEqual(casts,combat.PlayerCasts);Assert.AreEqual(hits,combat.ResolvedHits);
        }
    }
}
#endif

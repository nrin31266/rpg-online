#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Simulation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace HuyenLo.MapArtwork.Tests
{
    // Fixtures drive the real production services. They are not physical-key or natural quest-journey evidence.
    public sealed class Map04GameplayIntegrationTests
    {
        const string Evidence="/tmp/huyen-lo-map04-production";
        ArenaMockZoneManager zones;BambooProbeMotor motor;BambooProbeCombatSession combat;ArenaEconomySession economy;QuestSession quests;WorldInteractableSession world;GroundLootSession loot;
        bool background;Random.State random;
        [UnitySetUp] public IEnumerator Setup()
        {
            background=Application.runInBackground;Application.runInBackground=true;random=Random.state;Random.InitState(31);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/CombatArena.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            zones=Object.FindAnyObjectByType<ArenaMockZoneManager>();motor=Object.FindAnyObjectByType<BambooProbeMotor>();combat=motor.GetComponent<BambooProbeCombatSession>();economy=motor.GetComponent<ArenaEconomySession>();quests=motor.GetComponent<QuestSession>();world=motor.GetComponent<WorldInteractableSession>();loot=motor.GetComponent<GroundLootSession>();
            motor.GetComponent<BambooProbeInput>().enabled=false;Directory.CreateDirectory(Evidence);Assert.IsTrue(zones.SwitchZone("mock_trucanhlam"));yield return Idle(.2f);
        }
        [TearDown] public void Restore(){Application.runInBackground=background;Random.state=random;}
        IEnumerator Idle(float seconds){float end=Time.time+seconds;while(Time.time<end){motor.SubmitIntent(0,false,false,false);yield return new WaitForFixedUpdate();}}
        void At(Vector2 feet){Assert.IsTrue(motor.PlaceOnGround(feet),"Unsupported fixture position "+feet);}
        [UnityTest] public IEnumerator All24ActorsPatrolAndConservativeClearanceUsesActualGeometry()
        {
            Assert.AreEqual(24,combat.Mobs.Length);Assert.AreEqual(24,combat.Mobs.Select(m=>m.view).Distinct().Count());
            Assert.AreEqual(4,combat.Mobs.Count(m=>m.view.Definition.id=="arena-178"));Assert.AreEqual(10,combat.Mobs.Count(m=>m.view.Definition.id=="arena-131"));Assert.AreEqual(10,combat.Mobs.Count(m=>m.view.Definition.id=="arena-134"));
            var initial=combat.Mobs.Select(m=>m.position).ToArray();var moved=new bool[24];var rows=new List<string>();float end=Time.time+9;
            while(Time.time<end)
            {
                for(int i=0;i<combat.Mobs.Length;i++)
                {
                    var m=combat.Mobs[i];moved[i]|=Vector2.Distance(initial[i],m.position)>.025f;
                    Assert.That(m.position.x,Is.InRange(m.walkX.x-.02f,m.walkX.y+.02f),"Patrol escaped "+i);
                    if(!m.IsFlying){Assert.AreEqual(m.home.y,m.position.y,.02f);Assert.IsTrue(Physics2D.RaycastAll(m.position+Vector2.up*.1f,Vector2.down,.22f).Any(h=>!h.collider.isTrigger&&h.normal.y>.5f&&h.collider.GetComponent<BambooProbeSurface>()!=null),"Support "+i);}
                    if(i<2)
                    {
                        var renderers=m.view.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.enabled&&r.sprite!=null).ToArray();
                        float top=renderers.Max(r=>r.bounds.max.y);float bridgeBottom=11.25f-.0625f;
                        Assert.Less(top,bridgeBottom,"Real Giap Thu sprite intersects bridge underside");
                        rows.Add(combat.Clock+"\t"+i+"\t"+m.position+"\t"+top+"\t"+bridgeBottom);
                    }
                }
                yield return Idle(.05f);
            }
            Assert.IsTrue(moved.All(v=>v),"Each original actor must actually patrol");File.WriteAllLines(Evidence+"/clearance-patrol.tsv",rows);
        }
        [UnityTest] public IEnumerator AllThreeSpeciesDetectAttackAndReturnWithinTheirOriginalBounds()
        {
            var rows=new List<string>();
            foreach(int index in new[]{11,0,2})
            {
                var m=combat.Mobs[index];combat.Invulnerable=false;combat.SetPlayerHpMpForProbe(combat.MaxHP,combat.MaxMP);At(m.home+Vector2.left*.85f);int hp=combat.PlayerHP;bool chase=false,attack=false;float end=Time.time+15;
                while(Time.time<end&&combat.PlayerHP==hp){chase|=m.state==BambooProbeCombatSession.MobState.Chase;attack|=m.state==BambooProbeCombatSession.MobState.Attack;rows.Add(combat.Clock+"\t"+index+"\t"+m.position+"\t"+m.state);yield return Idle(.025f);}
                Assert.IsTrue(attack,"No native attack "+index);Assert.Less(combat.PlayerHP,hp,"No native damage "+index);
                At(zones.FindZone("mock_trucanhlam").defaultEntryPos);bool returned=false;end=Time.time+20;
                while(Time.time<end){if(!m.engaged&&Vector2.Distance(m.position,m.home+(m.IsFlying?Vector2.up*.9f:Vector2.zero))<.2f){returned=true;break;}yield return Idle(.05f);}
                Assert.IsTrue(returned,"No bounded return "+index);Assert.That(m.position.x,Is.InRange(m.walkX.x-.02f,m.walkX.y+.02f));rows.Add("species "+m.view.Definition.id+" chase="+chase+" attack="+attack+" return="+returned);
            }
            File.WriteAllLines(Evidence+"/species-ai.tsv",rows);
        }
        [UnityTest] public IEnumerator RealWeaponKillsAtEligibleLevelsGrantExpGoldAndRespawnWithoutDuplicates()
        {
            combat.Invulnerable=true;combat.AIEnabled=false;var dead=new List<BambooProbeCombatSession.Mob>();var rows=new List<string>();
            foreach(int index in new[]{11,0,2})
            {
                var m=combat.Mobs[index];economy.DevPrepareKitForQuest(index==11?5:7,m.level,index==2?2:index==11?0:1);Assert.IsTrue(combat.SelectSkill(index==11?0:index==2?4:1));At(new Vector2(m.position.x-(index==2?2f:.8f),m.home.y));yield return Idle(.15f);
                int exp=economy.CurrentExp,level=combat.PlayerLevel,casts=combat.PlayerCasts;long gold=economy.Gold;float end=Time.time+25;int life=m.life;
                while(m.hp>0&&Time.time<end){combat.Select(index);combat.Execute();yield return Idle(.65f);}
                Assert.AreEqual(0,m.hp,"Native weapon kill "+index+" / "+combat.Feedback);Assert.Greater(combat.PlayerCasts,casts);Assert.IsTrue(economy.CurrentExp>exp||combat.PlayerLevel>level,"Eligible EXP "+index);
                yield return Idle(GroundLootSession.DropLandDelaySeconds+.1f);Assert.Greater(economy.Gold,gold,"Native kill gold "+index);
                foreach(var drop in loot.Container.Entries.ToArray())
                {
                    Assert.IsTrue(Physics2D.RaycastAll(drop.Position+Vector2.up*.15f,Vector2.down,.4f).Any(h=>!h.collider.isTrigger&&h.normal.y>.5f),"Loot floor");At(drop.Position);string msg;Assert.IsTrue(loot.TryPickup(drop.DropId,out msg),msg);rows.Add("physical pickup "+drop.TemplateId+" at "+drop.Position);
                }
                dead.Add(m);rows.Add(m.view.Definition.id+" level="+level+" life="+life+" native kill EXP/gold");
            }
            At(zones.FindZone("mock_trucanhlam").defaultEntryPos);yield return Idle(combat.Definition.respawn+.3f);
            foreach(var m in dead){Assert.Greater(m.hp,0);Assert.IsFalse(m.engaged);}
            Assert.AreEqual(24,combat.Mobs.Select(m=>m.view).Distinct().Count());File.WriteAllLines(Evidence+"/native-kill-loot-respawn.txt",rows);
        }
        [UnityTest] public IEnumerator SealPlacementUsesRealQ11EligibilityShardAndDeduplication()
        {
            combat.AIEnabled=false;string message;At(new Vector2(105,9.75f));Assert.IsFalse(world.TryInteract("SealPlacement_1",out message),"Inactive Q11 must block");
            quests.DevJumpBeforeQuest("Q11");yield return Idle(.1f);
            Assert.IsTrue(quests.ExecuteNpcQuestOption(new QuestNpcMenuOption(QuestNpcMenuOptionKind.AcceptQuest,"Q11","Nhận nhiệm vụ"),NpcId.BachLuyen).ok);
            economy.GrantQuestReward(0,0,"q_nguyen_lieu_co_an",3,motor.Position);
            var option=quests.GetNpcMenuOptions(NpcId.LamBa).Single(o=>o.QuestId=="Q11"&&o.Kind==QuestNpcMenuOptionKind.QuestAction);Assert.IsTrue(quests.ExecuteNpcQuestOption(option,NpcId.LamBa).ok);
            option=quests.GetNpcMenuOptions(NpcId.BachLuyen).Single(o=>o.QuestId=="Q11"&&o.Kind==QuestNpcMenuOptionKind.QuestAction);Assert.IsTrue(quests.ExecuteNpcQuestOption(option,NpcId.BachLuyen).ok);
            Assert.IsTrue(zones.SwitchZone("mock_trucanhlam"));yield return Idle(.1f);At(new Vector2(105,9.75f));economy.SetDevPlayerLevel(14);Assert.IsFalse(world.TryInteract("SealPlacement_1",out message),"Lv14 must block");
            economy.SetDevPlayerLevel(15);At(new Vector2(100,9.75f));Assert.IsFalse(world.TryInteract("SealPlacement_1",out message),"Range must block");At(new Vector2(105,9.75f));
            Assert.AreEqual(1,economy.CountItem("q_manh_tran_an_1"));Assert.IsTrue(world.TryInteract("SealPlacement_1",out message),message);Assert.AreEqual(0,economy.CountItem("q_manh_tran_an_1"));Assert.AreEqual(1,quests.Machine.Q11PlacedSealsMask);
            Assert.IsFalse(world.TryInteract("SealPlacement_1",out message));Assert.AreEqual(1,quests.Machine.Q11PlacedSealsMask);
            File.WriteAllText(Evidence+"/q11.txt","PASS inactive quest, level, range, real smithing/shard consumption, mask dedup; DEV eligibility fixture, not natural Q11 journey.");
        }
        IEnumerator Exit(string id){At(world.Anchors.Single(a=>a.id==id).anchor.position);string msg;Assert.IsTrue(world.TryInteract(id,out msg),msg);yield return Idle(1.1f);}
        [UnityTest] public IEnumerator TwoWayPortalsSafeAnchorAndRevivePreserveState()
        {
            quests.DevJumpBeforeQuest("Q11");Assert.IsTrue(zones.SwitchZone("mock_trucanhlam"));yield return Idle(.1f);combat.AIEnabled=false;combat.Invulnerable=true;
            int hp=combat.PlayerHP,mp=combat.PlayerMP,exp=economy.CurrentExp;long gold=economy.Gold;var bag=economy.Bag;var q=quests.Machine;
            foreach(var pair in new[]{new[]{"exit_tal_to_shn","mock_suonghoa","exit_shn_to_tal"},new[]{"exit_tal_to_bvn","mock_bachvannhai","exit_bvn_to_tal"}})
            {
                yield return Exit(pair[0]);Assert.AreEqual(pair[1],zones.CurrentZoneId);yield return Idle(1.2f);Assert.AreEqual(pair[1],zones.CurrentZoneId);yield return Exit(pair[2]);Assert.AreEqual("mock_trucanhlam",zones.CurrentZoneId);Assert.IsTrue(motor.Grounded);
                Assert.AreEqual(hp,combat.PlayerHP);Assert.AreEqual(mp,combat.PlayerMP);Assert.AreEqual(exp,economy.CurrentExp);Assert.AreEqual(gold,economy.Gold);Assert.AreSame(bag,economy.Bag);Assert.AreSame(q,quests.Machine);
            }
            At(new Vector2(3,3.75f));string message;Assert.IsTrue(world.TryInteract("anchor_tal",out message),message);Assert.AreEqual(new Vector2(3,3.75f),world.BoundSafePosition);
            combat.SetPlayerHpMpForProbe(0,0);Assert.IsTrue(economy.TryReviveWithScroll().ok);yield return Idle(.2f);Assert.IsTrue(motor.Grounded);Assert.AreEqual("mock_trucanhlam",zones.CurrentZoneId);
            File.WriteAllText(Evidence+"/transitions-respawn.txt","PASS both neighbors in both directions; no ping-pong; HP/MP/EXP/gold/bag/quest preserved; native SafeAnchor/revive.");
        }
    }
}
#endif

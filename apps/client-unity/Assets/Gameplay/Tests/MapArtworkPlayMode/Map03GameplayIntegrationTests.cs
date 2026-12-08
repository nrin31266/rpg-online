#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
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
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace HuyenLo.MapArtwork.Tests
{
    // Service/motor fixtures against real production actors; never physical-key evidence.
    public sealed class Map03GameplayIntegrationTests
    {
        const string Evidence="/tmp/huyen-lo-map03-production";
        ArenaMockZoneManager zones;BambooProbeMotor motor;BambooProbeCombatSession combat;ArenaEconomySession economy;QuestSession quests;WorldInteractableSession world;GroundLootSession loot;
        bool background;Random.State random;
        [UnitySetUp] public IEnumerator Setup()
        {
            background=Application.runInBackground;Application.runInBackground=true;random=Random.state;Random.InitState(31);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/CombatArena.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            zones=Object.FindAnyObjectByType<ArenaMockZoneManager>();motor=Object.FindAnyObjectByType<BambooProbeMotor>();combat=motor.GetComponent<BambooProbeCombatSession>();economy=motor.GetComponent<ArenaEconomySession>();quests=motor.GetComponent<QuestSession>();world=motor.GetComponent<WorldInteractableSession>();loot=motor.GetComponent<GroundLootSession>();
            motor.GetComponent<BambooProbeInput>().enabled=false;Directory.CreateDirectory(Evidence);yield return Idle(.2f);
        }
        [TearDown] public void Restore(){Application.runInBackground=background;Random.state=random;}
        IEnumerator Idle(float seconds){float end=Time.time+seconds;while(Time.time<end){motor.SubmitIntent(0,false,false,false);yield return new WaitForFixedUpdate();}}
        IEnumerator Enter(){Assert.IsTrue(zones.SwitchZone("mock_suonghoa"));yield return Idle(.25f);}
        void At(Vector2 feet){Assert.IsTrue(motor.PlaceOnGround(feet),"Unsupported fixture position "+feet);}
        IEnumerator Exit(string id)
        {
            At(world.Anchors.Single(a=>a.id==id).anchor.position);string message;Assert.IsTrue(world.TryInteract(id,out message),message);yield return Idle(1.1f);
        }
        void Accept(string id)
        {
            var option=quests.GetNpcMenuOptions(NpcId.YenThao).Single(p=>p.QuestId==id&&p.Kind==QuestNpcMenuOptionKind.AcceptQuest);
            var result=quests.ExecuteNpcQuestOption(option,NpcId.YenThao);Assert.IsTrue(result.ok,result.message);
        }
        IEnumerator VisitYenThao()
        {
            Assert.IsTrue(zones.SwitchZone("mock_vankhe"));var p=zones.FindZone("mock_vankhe").npcPlacements.Single(n=>n.npcId==NpcId.YenThao);At(p.position+Vector2.left*.7f);
            // Rigidbody interpolation publishes Transform after a physics/frame step;
            // merchant range reads Transform, unlike the motor feet query.
            yield return new WaitForFixedUpdate();yield return null;Assert.IsTrue(economy.IsWithinNpcRange(NpcId.YenThao));
        }
        [System.Serializable] class Point {public float x,y;}
        [System.Serializable] class Route {public string id;public Point[] points;}
        [System.Serializable] class Geometry {public Route[] routes;}
        IEnumerator Drive(Vector2 target)
        {
            float until=Time.time+14,lastJump=-100,stalled=0,previous=motor.Position.x;
            while(Time.time<until)
            {
                var p=motor.Position;float dx=target.x-p.x;
                if(Mathf.Abs(dx)<.015f&&Mathf.Abs(p.y-target.y)<.06f&&motor.Grounded){motor.ClearInput();yield return Idle(.12f);yield break;}
                float axis=Mathf.Clamp(dx*6,-1,1);stalled=Mathf.Abs(p.x-previous)<.005f&&axis!=0?stalled+Time.fixedDeltaTime:0;previous=p.x;
                bool press=motor.Grounded&&Time.time-lastJump>.6f&&(stalled>.14f||(target.y>p.y+.1f&&Mathf.Abs(dx)<2.5f));if(press){lastJump=Time.time;stalled=0;}
                bool hold=Time.time-lastJump<.04f;motor.SubmitIntent(axis,press,hold,!hold);yield return new WaitForFixedUpdate();
            }
            Assert.Fail("Map03 production route blocked "+motor.Position+" -> "+target);
        }
        [UnityTest] public IEnumerator ProductionTerrainRoutesAndBothOverlapFloorsRemainReachable()
        {
            yield return Enter();combat.AIEnabled=false; // isolate geometry; AI/combat are tested separately below
            var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../art-source/map-integration/exports/suong-hoa-nguyen/physics.json"));var geometry=JsonUtility.FromJson<Geometry>(File.ReadAllText(path));
            foreach(var id in new[]{"main_outbound","main_return","wolf_loop_A","wolf_loop_B"})
                foreach(var p in geometry.routes.Single(r=>r.id==id).points)yield return Drive(new Vector2(p.x/96,(2016-p.y)/96));
            Assert.AreEqual(0,motor.AirJumpCount);
            foreach(var floor in new[]{new Vector2(61.125f,8.25f),new Vector2(61.125f,5.25f),new Vector2(103,7.5f),new Vector2(103,4.5f)}){At(floor);yield return Idle(.2f);Assert.IsTrue(motor.Grounded);Assert.AreEqual(floor.y,motor.Position.y,.04f);}
            File.WriteAllText(Evidence+"/production-routes.json","{\"continuousRoutes\":4,\"teleportsAfterRouteStart\":0,\"singleBeatOnly\":true,\"fixture\":\"AI paused only for geometry isolation\",\"overlapSupports\":4}");
        }
        [UnityTest] public IEnumerator AllActorsPatrolWithSupportThenDetectAttackAndReturn()
        {
            yield return Enter();Assert.AreEqual(25,combat.Mobs.Length);Assert.AreEqual(25,combat.Mobs.Select(m=>m.view).Distinct().Count());
            Assert.AreEqual(14,combat.Mobs.Count(m=>m.view.Definition.id=="arena-53"));Assert.AreEqual(11,combat.Mobs.Count(m=>m.view.Definition.id=="arena-178"));
            var start=combat.Mobs.Select(m=>m.position).ToArray();bool moved=false;float end=Time.time+7;var rows=new List<string>();
            while(Time.time<end)
            {
                foreach(var m in combat.Mobs)
                {
                    Assert.That(m.position.x,Is.InRange(m.walkX.x-.02f,m.walkX.y+.02f));Assert.AreEqual(m.home.y,m.position.y,.02f);
                    var hits=Physics2D.RaycastAll(m.position+Vector2.up*.1f,Vector2.down,.22f);Assert.IsTrue(hits.Any(h=>!h.collider.isTrigger&&h.normal.y>.5f&&h.collider.GetComponent<BambooProbeSurface>()!=null),m.spawnGroup);
                    rows.Add(combat.Clock+"\t"+m.spawnGroup+"\t"+m.position+"\t"+m.state);
                }
                moved|=combat.Mobs.Where((m,i)=>Mathf.Abs(m.position.x-start[i].x)>.1f).Any();yield return Idle(.1f);
            }
            Assert.IsTrue(moved,"Original AI must patrol");
            var wolf=combat.Mobs[6];At(new Vector2(Mathf.Min(wolf.walkX.y-.3f,wolf.home.x+1.8f),wolf.home.y));int hp=combat.PlayerHP;bool chase=false,attack=false,damage=false;end=Time.time+10;
            while(Time.time<end){chase|=wolf.state==BambooProbeCombatSession.MobState.Chase;attack|=wolf.state==BambooProbeCombatSession.MobState.Attack||wolf.state==BambooProbeCombatSession.MobState.Recovery;damage|=combat.PlayerHP<hp;if(chase&&attack&&damage)break;yield return Idle(.05f);}
            File.WriteAllLines(Evidence+"/mob-ai.tsv",rows);Assert.IsTrue(chase,"Player entered native passive window but no chase was seen");Assert.IsTrue(attack,"No attack/recovery state was seen");Assert.IsTrue(damage,"Unmodified mob attacks must resolve damage");
            At(zones.FindZone("mock_suonghoa").defaultEntryPos);bool returned=false,sawReturn=false;end=Time.time+15;
            while(Time.time<end){sawReturn|=wolf.state==BambooProbeCombatSession.MobState.Return;if(!wolf.engaged&&Vector2.Distance(wolf.position,wolf.home)<.08f){returned=true;break;}yield return Idle(.05f);}
            Assert.IsTrue(sawReturn);Assert.IsTrue(returned);File.WriteAllLines(Evidence+"/mob-ai.tsv",rows);File.WriteAllText(Evidence+"/mob-ai-result.json","{\"realActors\":25,\"patrolSupport\":true,\"chase\":true,\"attackDamage\":true,\"return\":true}");
        }
        [UnityTest] public IEnumerator RealNoviceSwordKillGrantsExpGoldAndNaturalRespawn()
        {
            quests.DevJumpBeforeQuest("Q4");yield return VisitYenThao();Accept("Q4");yield return Enter();combat.Invulnerable=true;
            var m=combat.Mobs[0];At(m.home+Vector2.left*.9f);yield return Idle(.15f);int hp=m.hp,exp=economy.CurrentExp,lv=combat.PlayerLevel,casts=combat.PlayerCasts;int life=m.life;long gold=economy.Gold;float end=Time.time+25;
            while(m.hp>0&&Time.time<end){combat.Select(0);combat.Execute();yield return Idle(.65f);}
            Assert.Less(m.hp,hp);Assert.AreEqual(0,m.hp);Assert.Greater(combat.PlayerCasts,casts);Assert.IsTrue(economy.CurrentExp>exp||combat.PlayerLevel>lv,"Same-level fixture must grant original EXP");
            yield return Idle(GroundLootSession.DropLandDelaySeconds+.1f);Assert.Greater(economy.Gold,gold,"Native kill gold is credited independently of the 22% physical drop roll");
            if(loot.Container.Entries.Count>0){var drop=loot.Container.Entries.First();At(drop.Position);string message;Assert.IsTrue(loot.TryPickup(drop.DropId,out message),message);}
            At(zones.FindZone("mock_suonghoa").defaultEntryPos);end=Time.time+combat.Definition.respawn+1;
            while(m.hp==0&&Time.time<end)yield return Idle(.1f);
            Assert.Greater(m.hp,0);Assert.AreEqual(life+1,m.life);Assert.AreEqual(m.home,m.position);Assert.AreEqual(25,combat.Mobs.Select(p=>p.view).Distinct().Count());
            File.WriteAllText(Evidence+"/death-loot-respawn.json","{\"fixture\":\"DEV Q4 context at native level3\",\"realNoviceWeaponDamage\":true,\"exp\":true,\"nativeKillGold\":true,\"physicalLootIfRolled\":true,\"natural25SecondRespawn\":true}");
        }
        [UnityTest] public IEnumerator SwordAndBowSkillsUseRealTargetsAndRespectOverlapHeight()
        {
            yield return Enter();combat.Invulnerable=true;
            foreach(bool bow in new[]{false,true})
            {
                economy.DevApplyPresetProfile(bow?DevProfileId.BowLv20:DevProfileId.SwordLv20);Assert.IsTrue(zones.SwitchZone("mock_suonghoa",resetMobs:true));yield return Idle(.15f);combat.FastSkillCooldowns=false;
                var m=combat.Mobs[6];int skill=bow?4:1;
                if(!bow){At(new Vector2(m.home.x,5.25f));yield return Idle(.1f);Assert.IsNotEmpty(combat.SkillTargetBlock(6,skill),"Sword must not hit the upper wolf through overlap height");}
                At(m.home+Vector2.left*(bow?2.5f:.8f));yield return Idle(.15f);int hp=m.hp,casts=combat.PlayerCasts;Assert.IsTrue(combat.SelectSkill(skill));float until=Time.time+10;
                while(m.hp==hp&&Time.time<until){combat.Select(6);combat.Execute();yield return Idle(.8f);}
                Assert.Greater(combat.PlayerCasts,casts);Assert.Less(m.hp,hp,bow?"Real bow hit":"Real sword skill hit");
            }
        }
        [UnityTest] public IEnumerator QuestDropsWolfCreditTransitionsAndPlayerReviveKeepState()
        {
            quests.DevJumpBeforeQuest("Q4");yield return VisitYenThao();Accept("Q4");yield return Enter();combat.Invulnerable=true;
            for(int wave=0;wave<4&&economy.CountItem("q_nam_suong")<5;wave++)
            {
                foreach(int i in Enumerable.Range(0,combat.Mobs.Length).Where(i=>combat.Mobs[i].view.Definition.id=="arena-53"))
                {
                    var m=combat.Mobs[i];if(m.hp<=0)continue;At(m.position+Vector2.left*.8f);combat.HurtMob(i,m.hp);yield return Idle(GroundLootSession.DropLandDelaySeconds+.06f);
                    foreach(var drop in loot.Container.Entries.Where(p=>p.TemplateId=="q_nam_suong").ToArray()){At(drop.Position);string message;Assert.IsTrue(loot.TryPickup(drop.DropId,out message),message);}
                    if(economy.CountItem("q_nam_suong")>=5)break;
                }
                if(economy.CountItem("q_nam_suong")<5){At(zones.FindZone("mock_suonghoa").defaultEntryPos);yield return Idle(combat.Definition.respawn+.2f);}
            }
            Assert.AreEqual(5,economy.CountItem("q_nam_suong"));Assert.AreEqual(QuestState.ReadyToTurnIn,quests.Machine.GetQuestState("Q4",combat.PlayerLevel));
            yield return VisitYenThao();var turn=quests.GetNpcMenuOptions(NpcId.YenThao).Single(p=>p.QuestId=="Q4"&&p.Kind==QuestNpcMenuOptionKind.TurnInQuest);Assert.IsTrue(quests.ExecuteNpcQuestOption(turn,NpcId.YenThao).ok);Accept("Q5");
            var armor=Enumerable.Range(0,economy.Bag.Capacity).Select(i=>economy.Bag.GetSlot(i)).Single(p=>p!=null&&p.templateId=="arm_1_hac_giap");Assert.IsTrue(economy.TryEquip(armor.instanceId).ok);
            var buy=economy.TryBuy(NpcId.YenThao,"food_1_mach_huong_binh",1);Assert.IsTrue(buy.ok,buy.message+" / player="+motor.Position+" / npc="+zones.FindZone("mock_vankhe").npcPlacements.Single(n=>n.npcId==NpcId.YenThao).position);var food=Enumerable.Range(0,economy.Bag.Capacity).Select(i=>economy.Bag.GetSlot(i)).First(p=>p!=null&&p.templateId=="food_1_mach_huong_binh");var use=economy.TryUseItem(food.instanceId);Assert.IsTrue(use.ok,use.message);Assert.AreEqual(3,quests.Machine.GetActiveStepIndex("Q5"));
            yield return Enter();foreach(int i in Enumerable.Range(0,combat.Mobs.Length).Where(i=>combat.Mobs[i].view.Definition.id=="arena-178").Take(8)){At(combat.Mobs[i].position+Vector2.left*.5f);combat.HurtMob(i,combat.Mobs[i].hp);}
            Assert.AreEqual(QuestState.ReadyToTurnIn,quests.Machine.GetQuestState("Q5",combat.PlayerLevel));Assert.AreEqual(4,quests.Machine.GetActiveStepIndex("Q5"));combat.HurtMob(6,1);Assert.AreEqual(QuestState.ReadyToTurnIn,quests.Machine.GetQuestState("Q5",combat.PlayerLevel));
            // Existing DEV context sets eligibility only; no source quest/gate rule is edited.
            quests.DevJumpBeforeQuest("Q7");yield return Enter();combat.Invulnerable=true;int hp=combat.PlayerHP,mp=combat.PlayerMP;long gold=economy.Gold;int exp=economy.CurrentExp;var bag=economy.Bag;var state=quests.Machine;
            foreach(var pair in new[]{new[]{"exit_shn_to_vk","mock_vankhe","exit_vk_to_shn"},new[]{"exit_shn_to_tal","mock_trucanhlam","exit_tal_to_shn"}})
            {
                yield return Exit(pair[0]);Assert.AreEqual(pair[1],zones.CurrentZoneId);yield return Idle(1.2f);Assert.AreEqual(pair[1],zones.CurrentZoneId,"No portal ping-pong");yield return Exit(pair[2]);Assert.AreEqual("mock_suonghoa",zones.CurrentZoneId);
                Assert.AreEqual(hp,combat.PlayerHP);Assert.AreEqual(mp,combat.PlayerMP);Assert.AreEqual(gold,economy.Gold);Assert.AreEqual(exp,economy.CurrentExp);Assert.AreSame(bag,economy.Bag);Assert.AreSame(state,quests.Machine);
            }
            At(world.Anchors.Single(a=>a.id=="anchor_shn").anchor.position);string text;Assert.IsTrue(world.TryInteract("anchor_shn",out text),text);Assert.AreEqual(new Vector2(3,4.5f),world.BoundSafePosition);
            combat.SetPlayerHpMpForProbe(0,0);Assert.IsTrue(economy.TryReviveWithScroll().ok);yield return Idle(.1f);Assert.IsTrue(motor.Grounded);Assert.AreEqual("mock_suonghoa",zones.CurrentZoneId);
            File.WriteAllText(Evidence+"/quest-transition-result.json","{\"fixture\":\"DEV Q4/Q7 context; direct life damage for quest-credit checks\",\"q4RealRngDropsManualPickup\":true,\"q5EightWolfCredit\":true,\"transitionsBothDirections\":true,\"statePreserved\":true,\"playerRevive\":true,\"naturalQuestJourney\":false}");
        }
    }
}
#endif

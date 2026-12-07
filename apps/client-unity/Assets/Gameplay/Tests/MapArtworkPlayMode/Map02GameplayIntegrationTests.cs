#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
using HuyenLo.Probes.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace HuyenLo.MapArtwork.Tests
{
    // Real sessions and original actors, with service/motor intents. These are
    // integration fixtures, not evidence of physical keyboard input.
    public sealed class Map02GameplayIntegrationTests
    {
        const string Evidence="/tmp/huyen-lo-map02-integration";
        ArenaMockZoneManager zones;BambooProbeMotor motor;BambooProbeCombatSession combat;
        ArenaEconomySession economy;WorldInteractableSession world;QuestSession quests;GroundLootSession loot;ArenaUiRouter ui;
        [System.Serializable] class RoutePoint {public float x,y;}
        [System.Serializable] class Route {public string id;public RoutePoint[] points;}
        [System.Serializable] class Physics {public Route[] routes;}
        Physics geometry;
        bool priorBackground;
        [TearDown] public void RestoreEnvironment(){Application.runInBackground=priorBackground;}
        [UnitySetUp] public IEnumerator Setup()
        {
            priorBackground=Application.runInBackground;Application.runInBackground=true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/CombatArena.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            zones=Object.FindAnyObjectByType<ArenaMockZoneManager>();motor=Object.FindAnyObjectByType<BambooProbeMotor>();
            combat=motor.GetComponent<BambooProbeCombatSession>();economy=motor.GetComponent<ArenaEconomySession>();
            world=motor.GetComponent<WorldInteractableSession>();quests=motor.GetComponent<QuestSession>();loot=motor.GetComponent<GroundLootSession>();ui=Object.FindAnyObjectByType<ArenaUiRouter>();
            motor.GetComponent<BambooProbeInput>().enabled=false;
            geometry=JsonUtility.FromJson<Physics>(File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../../../art-source/map-integration/exports/thanh-truc-vien/physics.json"))));
            Directory.CreateDirectory(Evidence);yield return Idle(.2f);
        }
        IEnumerator Idle(float seconds){float end=Time.time+seconds;while(Time.time<end){motor.SubmitIntent(0,false,false,false);yield return new WaitForFixedUpdate();}}
        IEnumerator Exit(string id)
        {
            var a=world.Anchors.Single(p=>p.id==id);Assert.IsTrue(motor.PlaceOnGround(a.anchor.position));
            string message;Assert.IsTrue(world.TryInteract(id,out message),message);yield return Idle(1.1f);
        }
        IEnumerator Npc(NpcId id)
        {
            var p=zones.FindZone(zones.CurrentZoneId).npcPlacements.Single(n=>n.npcId==id);
            Assert.IsTrue(motor.PlaceOnGround(p.position+Vector2.right*.7f));yield return Idle(.1f);
            Assert.IsTrue(economy.IsWithinNpcRange(id));ui.OpenNpcDialogue(id);yield return null;Assert.AreEqual(ArenaModalKind.NpcDialogue,ui.TopModal);ui.CloseAllModals();
        }
        void QuestOption(string id,NpcId npc,QuestNpcMenuOptionKind kind)
        {
            var option=quests.GetNpcMenuOptions(npc).FirstOrDefault(o=>o.QuestId==id&&o.Kind==kind);Assert.AreEqual(id,option.QuestId,"Missing real quest option "+id+" "+npc+" "+kind);
            var result=quests.ExecuteNpcQuestOption(option,npc);Assert.IsTrue(result.ok,result.message);
        }
        IEnumerator Drive(Vector2 target)
        {
            float until=Time.time+14,lastJump=-100,stalled=0,previous=motor.Position.x;
            var trace=new System.Collections.Generic.List<string>();
            while(Time.time<until)
            {
                var p=motor.Position;float dx=target.x-p.x;
                trace.Add(Time.time+"\t"+p.x+"\t"+p.y+"\t"+motor.Velocity+"\t"+motor.Grounded+"\t"+combat.PlayerActing+"\t"+combat.Pending+"\t"+combat.Feedback+"\t"+target);
                if(Mathf.Abs(dx)<.015f&&Mathf.Abs(p.y-target.y)<.06f&&motor.Grounded){File.AppendAllLines(Evidence+"/production-drive.tsv",trace);motor.ClearInput();yield return Idle(.12f);yield break;}
                float axis=Mathf.Clamp(dx*6,-1,1);stalled=Mathf.Abs(p.x-previous)<.005f&&axis!=0?stalled+Time.fixedDeltaTime:0;previous=p.x;
                bool press=motor.Grounded&&Time.time-lastJump>.6f&&(stalled>.14f||(target.y>p.y+.1f&&Mathf.Abs(dx)<2.5f));if(press){lastJump=Time.time;stalled=0;}
                bool hold=Time.time-lastJump<.04f;motor.SubmitIntent(axis,press,hold,!hold);yield return new WaitForFixedUpdate();
            }
            File.AppendAllLines(Evidence+"/production-drive.tsv",trace);
            Assert.Fail("Production route blocked "+motor.Position+" -> "+target);
        }
        IEnumerator RouteThrough(string id){foreach(var p in geometry.routes.Single(r=>r.id==id).points)yield return Drive(new Vector2(p.x/96,(2016-p.y)/96));}
        [UnityTest] public IEnumerator ProductionActorsMentorsAndRepeatedTransitionsKeepState()
        {
            var zone=zones.FindZone("mock_thanhtrucvien");var views=zone.mobs.Select(m=>m.view).ToArray();
            int hp=combat.PlayerHP,mp=combat.PlayerMP;long gold=economy.Gold;var bag=economy.Bag;var equipped=economy.Equipped;var state=quests.Machine;
            for(int n=0;n<3;n++)
            {
                yield return Exit("exit_vk_to_ttv");Assert.AreEqual(zone.zoneId,zones.CurrentZoneId);Assert.AreEqual(5,combat.Mobs.Length);
                Assert.AreEqual(20,zone.mapRoot.GetComponentsInChildren<Collider2D>(true).Length);Assert.AreEqual(72,zone.cameraBounds.bounds.size.x,.001f);Assert.AreEqual(21,zone.cameraBounds.bounds.size.y,.001f);
                Assert.IsNull(Object.FindAnyObjectByType<MapPhysicsReviewRig>());Assert.IsNull(Object.FindAnyObjectByType<MapNpcSpatialReview>());
                foreach(var mob in zone.mobs){Assert.AreEqual("arena-0",mob.view.Definition.id);Assert.IsTrue(mob.view.Definition.dummy);Assert.AreEqual(mob.home,mob.position);Assert.Greater(mob.hp,0);}
                yield return Npc(NpcId.PhongDu);yield return Npc(NpcId.DiepLam);
                yield return Exit("exit_ttv_to_vk");Assert.AreEqual("mock_vankhe",zones.CurrentZoneId);
                Assert.AreEqual(hp,combat.PlayerHP);Assert.AreEqual(mp,combat.PlayerMP);Assert.AreEqual(gold,economy.Gold);Assert.AreSame(bag,economy.Bag);Assert.AreSame(equipped,economy.Equipped);Assert.AreSame(state,quests.Machine);
                CollectionAssert.AreEqual(views,zone.mobs.Select(m=>m.view));
            }
        }
        [UnityTest] public IEnumerator Q1Q2MenuOrderRealRackPickupAndReturnWithoutQuestBypass()
        {
            long gold=economy.Gold;yield return Npc(NpcId.LamBa);QuestOption("Q1",NpcId.LamBa,QuestNpcMenuOptionKind.AcceptQuest);
            foreach(var id in new[]{NpcId.YenThao,NpcId.BachLuyen,NpcId.MocAn})
            {yield return Npc(id);string speech;quests.TryAdvanceNpcTalk(id,out speech);}
            yield return Npc(NpcId.LamBa);QuestOption("Q1",NpcId.LamBa,QuestNpcMenuOptionKind.TurnInQuest);Assert.AreEqual(2,combat.PlayerLevel);Assert.AreEqual(gold+60,economy.Gold);
            yield return Npc(NpcId.MocAn);QuestOption("Q2",NpcId.MocAn,QuestNpcMenuOptionKind.AcceptQuest);
            yield return Exit("exit_vk_to_ttv");yield return RouteThrough("q2_outbound");
            string message;Assert.IsTrue(world.TryInteract("HV_Q2_SupplyRack",out message),message);
            Assert.AreEqual(0,economy.CountItem("q_vai_boc_chuoi"),"Opening the real rack must not bypass ground pickup");
            var drop=loot.Container.Entries.Single(e=>e.TemplateId=="q_vai_boc_chuoi");yield return Idle(GroundLootSession.DropLandDelaySeconds+.1f);
            yield return Drive(drop.Position);Assert.IsTrue(loot.TryPickup(drop.DropId,out message),message);Assert.AreEqual(1,economy.CountItem("q_vai_boc_chuoi"));
            yield return RouteThrough("q2_return");Assert.AreEqual(0,motor.AirJumpCount);
            yield return Exit("exit_ttv_to_vk");yield return Npc(NpcId.MocAn);QuestOption("Q2",NpcId.MocAn,QuestNpcMenuOptionKind.TurnInQuest);
            Assert.IsTrue(quests.Machine.IsQuestCompleted("Q2"));Assert.AreEqual(3,combat.PlayerLevel);Assert.AreEqual(gold+150,economy.Gold);Assert.AreEqual(0,economy.CountItem("q_vai_boc_chuoi"));
            File.WriteAllText(Evidence+"/quest-q2-result.json","{\"serviceJourney\":true,\"questBypass\":false,\"q1ThenQ2\":true,\"realRackAndManualPickup\":true,\"map02RouteTeleports\":0,\"physicalKeyboard\":false}");
            // Continue real quest ordering, then isolate kill-credit semantics:
            // direct damage is a life-event fixture, not a physical-key battle.
            yield return Npc(NpcId.BachLuyen);QuestOption("Q3",NpcId.BachLuyen,QuestNpcMenuOptionKind.AcceptQuest);
            var sword=Enumerable.Range(0,economy.Bag.Capacity).Select(i=>economy.Bag.GetSlot(i)).Single(i=>i!=null&&i.templateId=="wpn_khuyet_nhan_kiem");
            Assert.IsTrue(economy.TryEquip(sword.instanceId).ok);yield return Exit("exit_vk_to_ttv");
            for(int i=0;i<4;i++)
            {
                var m=combat.Mobs[i];combat.HurtMob(i,m.hp);int progress=quests.Machine.GetStepProgress("Q3");
                combat.HurtMob(i,1);Assert.AreEqual(progress,quests.Machine.GetStepProgress("Q3"),"Same dead life must not count twice");
                if(i<3)Assert.AreEqual(i+1,progress);
            }
            yield return Exit("exit_ttv_to_vk");yield return Npc(NpcId.BachLuyen);QuestOption("Q3",NpcId.BachLuyen,QuestNpcMenuOptionKind.TurnInQuest);
            Assert.IsTrue(quests.Machine.IsQuestCompleted("Q3"));Assert.AreEqual(3,combat.PlayerLevel);
            File.WriteAllText(Evidence+"/quest-q3-result.json","{\"orderedAfterQ2\":true,\"questBypass\":false,\"killCreditFixture\":\"direct damage to four distinct real lives\",\"duplicateDeadLifeRejected\":true}");

        }
        [UnityTest] public IEnumerator RealSwordDamageDeathAndRespawnPreserveAllFiveHomes()
        {
            yield return Exit("exit_vk_to_ttv");economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            var lower=combat.Mobs[4];Assert.IsTrue(motor.PlaceOnGround(new Vector2(lower.home.x,8.25f)));yield return Idle(.15f);
            Assert.IsNotEmpty(combat.SkillTargetBlock(4,1),"Original melee rules must reject an upper-floor attack on the lower dummy");
            // Explicit combat fixture; no claim of natural class/quest progression.
            combat.FastSkillCooldowns=false;var homes=combat.Mobs.Select(m=>m.home).ToArray();var definitions=combat.Mobs.Select(m=>m.view.Definition).ToArray();
            for(int i=0;i<combat.Mobs.Length;i++)
            {
                var m=combat.Mobs[i];Assert.IsTrue(motor.PlaceOnGround(m.home+Vector2.left*.8f));yield return Idle(.15f);
                int casts=combat.PlayerCasts;combat.Select(i);Assert.IsTrue(combat.SelectSkill(1));combat.Execute();yield return Idle(.6f);Assert.Greater(combat.PlayerCasts,casts,"Original sword skill must cast at slot "+i);
                float end=Time.time+35;while(m.hp>0&&Time.time<end){combat.Select(i);combat.Execute();yield return Idle(.7f);File.AppendAllText(Evidence+"/sword-hits.tsv",i+"\t"+combat.Clock+"\t"+m.hp+"\t"+combat.PlayerCasts+"\t"+combat.Feedback+"\n");}Assert.AreEqual(0,m.hp,"Death must occur via real damage");
                int life=m.life;end=Time.time+combat.Definition.respawn+1;while(m.hp==0&&Time.time<end)yield return Idle(.2f);
                Assert.Greater(m.hp,0,"Original respawn timer");Assert.Greater(m.life,life);Assert.AreEqual(homes[i],m.position);Assert.AreSame(definitions[i],m.view.Definition);
            }
            File.WriteAllText(Evidence+"/combat-respawn-result.json","{\"fixture\":\"SwordLv20\",\"realSkillDamage\":true,\"fiveDeathsAndRespawns\":true,\"homesPreserved\":true}");
        }
        [UnityTest] public IEnumerator BowFixtureRespectsOriginalSkillRulesAndPlayerRevive()
        {
            yield return Exit("exit_vk_to_ttv");economy.DevApplyPresetProfile(DevProfileId.BowLv20);combat.FastSkillCooldowns=false;
            var m=combat.Mobs[0];Assert.IsTrue(motor.PlaceOnGround(m.home+Vector2.left*2));yield return Idle(.2f);
            Assert.IsTrue(combat.SelectSkill(4));int hp=m.hp,casts=combat.PlayerCasts;float until=Time.time+8;do{combat.Select(0);combat.Execute();yield return Idle(1.1f);}while(m.hp==hp&&Time.time<until);Assert.Greater(combat.PlayerCasts,casts);Assert.Less(m.hp,hp,"Real bow damage, allowing original hit/evasion rolls");
            var safe=world.Anchors.Single(a=>a.id=="anchor_ttv");Assert.IsTrue(motor.PlaceOnGround(safe.anchor.position));string message;Assert.IsTrue(world.TryInteract(safe.id,out message),message);Assert.AreEqual(new Vector2(69.375f,8.25f),world.BoundSafePosition);
            // Dummies do not damage players. Simulate death only to exercise the existing revive service.
            combat.SetPlayerHpMpForProbe(0,0);Assert.IsTrue(economy.TryReviveWithScroll().ok);Assert.AreEqual(Mathf.CeilToInt(combat.MaxHP*.5f),combat.PlayerHP);
        }
    }
}
#endif

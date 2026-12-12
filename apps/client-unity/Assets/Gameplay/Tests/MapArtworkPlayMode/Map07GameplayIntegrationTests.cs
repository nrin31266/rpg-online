#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Simulation;
using HuyenLo.Probes.Presentation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace HuyenLo.MapArtwork.Tests
{
    // Fixtures drive the real production services. They are not physical-key or natural quest-journey evidence.
    public sealed class Map07GameplayIntegrationTests
    {
        const string Evidence="/tmp/huyen-lo-map07-integration/play";
        ArenaMockZoneManager zones;BambooProbeMotor motor;BambooProbeCombatSession combat;ArenaEconomySession economy;QuestSession quests;WorldInteractableSession world;GroundLootSession loot;
        bool background;Random.State random;
        [UnitySetUp] public IEnumerator Setup()
        {
            background=Application.runInBackground;Application.runInBackground=true;random=Random.state;Random.InitState(31);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/CombatArena.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            zones=Object.FindAnyObjectByType<ArenaMockZoneManager>();motor=Object.FindAnyObjectByType<BambooProbeMotor>();combat=motor.GetComponent<BambooProbeCombatSession>();economy=motor.GetComponent<ArenaEconomySession>();quests=motor.GetComponent<QuestSession>();world=motor.GetComponent<WorldInteractableSession>();loot=motor.GetComponent<GroundLootSession>();
            motor.GetComponent<BambooProbeInput>().enabled=false;Directory.CreateDirectory(Evidence);Assert.IsTrue(zones.SwitchZone("mock_coancamdia"));yield return Idle(.2f);
        }
        [TearDown] public void Restore(){Application.runInBackground=background;Random.state=random;}
        IEnumerator Idle(float seconds){float end=Time.time+seconds;while(Time.time<end){motor.SubmitIntent(0,false,false,false);yield return new WaitForFixedUpdate();}}
        void At(Vector2 feet){Assert.IsTrue(motor.PlaceOnGround(feet,resetCombat:false),"Unsupported fixture position "+feet);}
        [UnityTest] public IEnumerator All23RealActorsPatrolAndRemainOnTheirApprovedTier()
        {
            Assert.AreEqual(23,combat.Mobs.Length);Assert.AreEqual(22,combat.Mobs.Count(m=>m.view.Definition.id=="arena-218"));Assert.AreEqual(1,combat.Mobs.Count(m=>m.view.Definition.id=="arena-141"));
            Assert.AreEqual(6,combat.Mobs.Count(m=>!m.view.Definition.boss&&m.home.y<17));Assert.AreEqual(10,combat.Mobs.Count(m=>!m.view.Definition.boss&&m.home.y>=17&&m.home.y<24));Assert.AreEqual(6,combat.Mobs.Count(m=>!m.view.Definition.boss&&m.home.y>=24));
            var initial=combat.Mobs.Select(m=>m.position).ToArray();var moved=new bool[23];float end=Time.time+8;
            while(Time.time<end){for(int i=0;i<23;i++){var m=combat.Mobs[i];moved[i]|=Mathf.Abs(m.position.x-initial[i].x)>.025f;Assert.That(m.position.x,Is.InRange(m.walkX.x-.02f,m.walkX.y+.02f));Assert.AreEqual(m.home.y,m.position.y,.02f);Assert.IsTrue(Physics2D.RaycastAll(m.position+Vector2.up*.1f,Vector2.down,.22f).Any(h=>!h.collider.isTrigger&&h.normal.y>.5f&&h.collider.GetComponent<BambooProbeSurface>()!=null));Assert.IsNotNull(m.view.Visual.sprite);}yield return Idle(.05f);}
            File.WriteAllLines(Evidence+"/patrol.tsv",Enumerable.Range(0,23).Select(i=>i+"\t"+moved[i]+"\t"+combat.Mobs[i].home+"\t"+combat.Mobs[i].patrolX));Assert.IsTrue(moved.All(v=>v),"Stationary original actors: "+string.Join(",",Enumerable.Range(0,23).Where(i=>!moved[i])));
            Assert.AreEqual(23,combat.Mobs.Select(m=>m.view).Distinct().Count());
        }
        [System.Serializable] sealed class RoutePoint {public float x,y;}
        [System.Serializable] sealed class RouteData {public string id;public RoutePoint[] points;}
        [System.Serializable] sealed class Sample {public string id;public float[] feet;}
        [System.Serializable] sealed class PhysicsData {public RouteData[] routes;public Sample[] samples;public Vector2 Point(float x,float y,Vector2 o)=>o+new Vector2(x/96f,(4032-y)/96f);}
        PhysicsData Physics()=>JsonUtility.FromJson<PhysicsData>(File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../../../art-source/map-integration/exports/co-an-cam-dia-approved-v2/physics.json"))));
        IEnumerator Drive(Vector2 target)
        {
            float until=Time.time+8+Vector2.Distance(motor.Position,target)/3,lastJump=-100,stalled=0,previous=motor.Position.x;
            while(Time.time<until){var p=motor.Position;float dx=target.x-p.x;if(Mathf.Abs(dx)<.015f&&Mathf.Abs(p.y-target.y)<.06f&&motor.Grounded){motor.ClearInput();yield return Idle(.12f);yield break;}
                float axis=Mathf.Clamp(dx*6,-1,1);stalled=Mathf.Abs(p.x-previous)<.005f&&axis!=0?stalled+Time.fixedDeltaTime:0;previous=p.x;
                bool press=motor.Grounded&&Time.time-lastJump>.6f&&(stalled>.14f||(target.y>p.y+.1f&&Mathf.Abs(dx)<2.5f));if(press){lastJump=Time.time;stalled=0;}bool hold=Time.time-lastJump<.04f;motor.SubmitIntent(axis,press,hold,!hold);yield return new WaitForFixedUpdate();}
            Assert.Fail("Production Map07 blocked at "+motor.Position+" target "+target);
        }
        IEnumerator ContinuousProductionRoute(string id)
        {
            combat.AIEnabled=false;combat.Invulnerable=true;var d=Physics();var origin=(Vector2)zones.FindZone("mock_coancamdia").mapRoot.transform.position;
            var route=d.routes.Single(r=>r.id==id);At(d.Point(192,route.points[0].y,origin));yield return Idle(.15f);
            // Real return EdgeExit is at0.8u; crossing is covered by the transition tests.
            foreach(var p in route.points)yield return Drive(d.Point(Mathf.Max(192,p.x),p.y,origin));int forward=motor.JumpCount;
            foreach(var p in d.routes.Single(r=>r.id==id+"_return").points)yield return Drive(d.Point(Mathf.Max(192,p.x),p.y,origin));Assert.AreEqual(0,motor.AirJumpCount);
            File.WriteAllText(Evidence+"/production-traversal-"+id+".tsv",id+"\tforward="+forward+"\treturn="+(motor.JumpCount-forward)+"\tair="+motor.AirJumpCount);
        }
        [UnityTest] public IEnumerator LowProductionRouteBothWays(){yield return ContinuousProductionRoute("low");}
        [UnityTest] public IEnumerator MiddleProductionRouteBothWays(){yield return ContinuousProductionRoute("middle");}
        [UnityTest] public IEnumerator HighProductionRouteBothWays(){yield return ContinuousProductionRoute("high");}
        [UnityTest] public IEnumerator FourProductionOverlapsTenFloorsKeepSupportAndNativeSorting()
        {
            combat.AIEnabled=false;combat.Invulnerable=true;var d=Physics();var root=zones.FindZone("mock_coancamdia").mapRoot;var o=(Vector2)root.transform.position;var samples=d.samples.Where(p=>p.id.StartsWith("OV_")).ToArray();Assert.AreEqual(10,samples.Length);
            Assert.AreEqual(38,root.GetComponentsInChildren<Collider2D>(true).Length);Assert.AreEqual(0,root.GetComponentsInChildren<HuyenLo.Probes.Presentation.MapPhysicsReviewRig>(true).Length);Assert.AreEqual(0,root.GetComponentsInChildren<BambooProbeMotor>(true).Length);
            foreach(var sample in samples){var feet=d.Point(sample.feet[0],sample.feet[1],o);At(feet);yield return Idle(.2f);Assert.IsTrue(motor.Grounded);Assert.AreEqual(feet.y,motor.Position.y,.04f);}
            Assert.IsFalse(root.GetComponentsInChildren<BambooProbeSurface>(true).Any(p=>p.Water));Assert.IsFalse(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(t=>t.name.StartsWith("REVIEW_ONLY_")));
        }
        [UnityTest] public IEnumerator GuardsOnLowMiddleHighUseNativeDetectionDamageAndReturn()
        {
            economy.DevPrepareKitForQuest(12,20,1);var rows=new List<string>();
            foreach(int index in new[]{0,5,19}){var m=combat.Mobs[index];combat.Invulnerable=false;combat.SetPlayerHpMpForProbe(combat.MaxHP,combat.MaxMP);At(m.home+Vector2.right*2);bool chase=false,attack=false;float end=Time.time+1;
                while(Time.time<end){chase|=m.state==BambooProbeCombatSession.MobState.Chase;yield return Idle(.02f);}At(m.position+Vector2.left*.85f);int hp=combat.PlayerHP;end=Time.time+15;
                while(combat.PlayerHP==hp&&Time.time<end){chase|=m.state==BambooProbeCombatSession.MobState.Chase;attack|=m.state==BambooProbeCombatSession.MobState.Attack;yield return Idle(.02f);}
                Assert.IsTrue(chase);Assert.IsTrue(attack);Assert.Less(combat.PlayerHP,hp);At(zones.FindZone("mock_coancamdia").defaultEntryPos);end=Time.time+20;
                while(Time.time<end&&(m.engaged||Mathf.Abs(m.position.x-m.home.x)>.3f))yield return Idle(.05f);Assert.IsFalse(m.engaged);Assert.AreEqual(m.home.y,m.position.y,.02f);rows.Add(index+"\t"+m.home+"\tnative AI/damage/return");}
            File.WriteAllLines(Evidence+"/tier-ai.tsv",rows);
        }
        IEnumerator Kill(int index,int skill,float seconds=100)
        {
            var m=combat.Mobs[index];Assert.IsTrue(combat.SelectSkill(skill));float end=Time.time+seconds;int before=combat.PlayerCasts;
            while(m.hp>0&&Time.time<end){At(m.position+Vector2.left*(skill>=4?4f:.8f));combat.Select(index);combat.Execute();yield return Idle(.65f);}
            Assert.AreEqual(0,m.hp,"Native weapon kill: "+index+" / "+combat.Feedback);Assert.Greater(combat.PlayerCasts,before);
        }
        IEnumerator PickAll()
        {yield return Idle(GroundLootSession.DropLandDelaySeconds+.15f);foreach(var drop in loot.Container.Entries.ToArray()){Assert.IsTrue(Physics2D.RaycastAll(drop.Position+Vector2.up*.15f,Vector2.down,.4f).Any(h=>!h.collider.isTrigger&&h.normal.y>.5f));At(drop.Position);string msg;Assert.IsTrue(loot.TryPickup(drop.DropId,out msg),msg);}}
        [UnityTest] public IEnumerator NativeMeleeRangedLootExpAndRespawnWorkOnThreeTiers()
        {
            combat.AIEnabled=false;combat.Invulnerable=true;combat.UnlimitedMP=true;loot.SetRngForTests(()=>.1f);var dead=new List<BambooProbeCombatSession.Mob>();
            foreach(var pair in new[]{new[]{0,1},new[]{5,4},new[]{19,1}}){economy.DevPrepareKitForQuest(12,19,pair[1]>=4?2:1);combat.UnlimitedMP=true;var m=combat.Mobs[pair[0]];int exp=economy.CurrentExp;long gold=economy.Gold;yield return Kill(pair[0],pair[1]);Assert.Greater(economy.CurrentExp,exp);Assert.Greater(economy.Gold,gold);Assert.Greater(loot.Container.Count,0,"Native eligible roll must produce a physical drop on each tier");yield return PickAll();Assert.AreEqual(0,loot.Container.Count);dead.Add(m);}
            At(zones.FindZone("mock_coancamdia").defaultEntryPos);yield return Idle(25.3f);Assert.IsTrue(dead.All(m=>m.hp>0&&Mathf.Abs(m.position.y-m.home.y)<.02f));Assert.AreEqual(23,combat.Mobs.Select(m=>m.view).Distinct().Count());
            File.WriteAllText(Evidence+"/tier-kill-loot.txt","DEV Lv19 kit, invulnerable,AI off,unlimitedMP; real sword/bow execution kills on high/middle/low; eligibleEXP/gold,physical pickup,same-tier25s respawn. Deterministic0.1 loot RNG through original table guarantees a native eligible drop per tier; no forced damage or SpawnDebugDrop.");
        }
        [UnityTest] public IEnumerator BossRealRuntimeTelegraphsDamageAndEmptyAreaReset()
        {
            economy.DevPrepareKitForQuest(12,20,1);var boss=combat.Mobs[22];Assert.IsNotNull(combat.BossEncounter);Assert.AreEqual("arena-141",boss.view.Definition.id);Assert.AreEqual(1.15f,boss.view.Definition.visualScale,.001f);combat.Invulnerable=false;
            At(boss.home+Vector2.left*1.8f);var seen=new HashSet<BossPattern>();void Pattern(BossPattern p,Vector2 _,int __,Vector2[] ___,int ____)=>seen.Add(p);combat.OnBossPatternResolved+=Pattern;
            int hp=combat.PlayerHP;float end=Time.time+35;var presenter=Object.FindAnyObjectByType<InteractablePresenter>();bool telegraph=false;
            try{while(Time.time<end&&seen.Count<4&&combat.PlayerHP>0){telegraph|=presenter.HasActiveBossTelegraphVisual;yield return Idle(.02f);if(combat.PlayerHP<combat.MaxHP/2)combat.SetPlayerHpMpForProbe(combat.MaxHP,combat.MaxMP);}Assert.Greater(seen.Count,0);Assert.IsTrue(telegraph);Assert.Greater(combat.PlayerDamageAt,0);}
            finally{combat.OnBossPatternResolved-=Pattern;}
            combat.Invulnerable=true;At(zones.FindZone("mock_coancamdia").defaultEntryPos);yield return Idle(10.5f);Assert.AreEqual(boss.stats.hp,boss.hp);Assert.IsFalse(boss.engaged);Assert.IsFalse(combat.BossEncounter.ActiveAction.Active);
            File.WriteAllText(Evidence+"/boss-runtime.txt","Native Boss141 AI/telegraph/damage; DEV Lv20 and HP refill to observe patterns: "+string.Join(",",seen)+"; leave arena ->10s reset. No proxy/new AI.");
        }
        [UnityTest] public IEnumerator Q12NativeGuardAndBossKillsGiveCreditRewardLootAndBossRespawn()
        {
            quests.DevJumpBeforeQuest("Q12");yield return Idle(.1f);Assert.IsTrue(quests.Machine.IsQuestCompleted("Q11"));economy.SetDevPlayerLevel(16);
            var accept=new QuestNpcMenuOption(QuestNpcMenuOptionKind.AcceptQuest,"Q12","Nhận nhiệm vụ");Assert.IsFalse(quests.ExecuteNpcQuestOption(accept,NpcId.LamBa).ok);economy.SetDevPlayerLevel(17);Assert.IsTrue(quests.ExecuteNpcQuestOption(accept,NpcId.LamBa).ok);
            economy.DevPrepareKitForQuest(12,20,1);combat.UnlimitedMP=true;combat.Invulnerable=true;Assert.IsTrue(zones.SwitchZone("mock_coancamdia"));yield return Idle(.1f);combat.AIEnabled=false;
            for(int i=0;i<10;i++)yield return Kill(i,1,35);Assert.AreEqual(2,quests.Machine.GetActiveStepIndex("Q12"),"Ten actualguardkills advance to Boss objective");
            int exp=economy.CurrentExp;long gold=economy.Gold;int life=combat.Mobs[22].life;yield return Kill(22,1,140);Assert.AreEqual(exp,economy.CurrentExp,"Original Boss EXP is zero");Assert.AreEqual(gold,economy.Gold,"Original Boss has no direct gold; currency comes from drops");Assert.GreaterOrEqual(loot.Container.Count,6);yield return PickAll();
            long before=economy.Gold;var turn=quests.GetNpcMenuOptions(NpcId.LamBa).Single(o=>o.QuestId=="Q12"&&o.Kind==QuestNpcMenuOptionKind.TurnInQuest);Assert.IsTrue(quests.ExecuteNpcQuestOption(turn,NpcId.LamBa).ok);Assert.IsTrue(quests.Machine.IsQuestCompleted("Q12"));Assert.AreEqual(before+1000,economy.Gold);
            At(zones.FindZone("mock_coancamdia").defaultEntryPos);yield return Idle(60.3f);Assert.Greater(combat.Mobs[22].hp,0);Assert.AreEqual(life+1,combat.Mobs[22].life);Assert.AreEqual(combat.Mobs[22].home.y,combat.Mobs[22].position.y,.02f);
            File.WriteAllText(Evidence+"/q12-boss-kill.txt","DEV prerequisiteQ11completed,kitLv20,AIoff,invulnerability,unlimitedMP; real Q12 Lv16blocked/Lv17accept; enter +10native guard weaponkills +Boss141 nativeweaponkill; originalBoss0EXP/0directgold,bossloot pickup,realturnin1000gold,60sBossrespawn. Not natural questjourney/onlinecredit proof.");
        }
        [UnityTest] public IEnumerator BossTakesNativeMeleeAndProjectileDamageFromBothSides()
        {
            combat.AIEnabled=false;combat.Invulnerable=true;var boss=combat.Mobs[22];
            foreach(int skill in new[]{1,4})foreach(int side in new[]{-1,1})
            {
                economy.DevPrepareKitForQuest(12,20,skill==4?2:1);combat.UnlimitedMP=true;At(boss.home+Vector2.right*side*(skill==4?4f:.8f));
                Assert.IsTrue(combat.SelectSkill(skill));int hp=boss.hp;float end=Time.time+8;
                while(boss.hp==hp&&Time.time<end){combat.Select(22);combat.Execute();yield return Idle(.65f);}
                Assert.Less(boss.hp,hp,"Native skill "+skill+" side "+side);
                Object.FindAnyObjectByType<BambooProbeCamera>().SnapAfterTeleport(motor.Position);yield return Idle(.3f);
                foreach(var corner in new[]{boss.view.Visual.bounds.min,boss.view.Visual.bounds.max}){var v=Camera.main.WorldToViewportPoint(corner);Assert.That(v.x,Is.InRange(0f,1f));Assert.That(v.y,Is.InRange(0f,1f));}
            }
            File.WriteAllText(Evidence+"/boss-two-sided-combat.txt","Native sword and bow execution damage Boss141 from left/right; DEV Lv20 kit,AIoff,invulnerability,unlimitedMP. Original combat and projectile service.");
        }
        [UnityTest] public IEnumerator Map07SafeAnchorReviveAndUngatedReturnPreserveOriginalPolicy()
        {
            combat.AIEnabled=false;combat.Invulnerable=true;economy.DevPrepareKitForQuest(12,20,1);string message;
            var anchor=world.Anchors.Single(a=>a.id=="anchor_coan");At(anchor.anchor.position);Assert.IsTrue(world.TryInteract(anchor.id,out message),message);
            Assert.AreEqual(new Vector2(4,18),world.BoundSafePosition);At(new Vector2(12,18));combat.SetPlayerHpMpForProbe(0,0);
            Assert.IsTrue(economy.TryReviveWithScroll().ok);yield return Idle(.2f);Assert.AreEqual("mock_coancamdia",zones.CurrentZoneId);Assert.IsTrue(motor.Grounded);Assert.AreEqual(18,motor.Position.y,.04f);Assert.AreEqual(12,motor.Position.x,.1f,"Original scroll revives in place");combat.SetPlayerHpMpForProbe(0,0);motor.ResetProbe();yield return Idle(.2f);Assert.Greater(combat.PlayerHP,0);Assert.AreEqual(4,motor.Position.x,.1f,"Original zone spawn reset");Assert.AreEqual(18,motor.Position.y,.04f);
            var exit=world.Anchors.Single(a=>a.id=="exit_coan_to_xnc");Assert.AreEqual(1,exit.requiredLevel);Assert.IsTrue(string.IsNullOrEmpty(exit.requiredQuestId));
            economy.SetDevPlayerLevel(1);yield return Exit(exit.id);Assert.AreEqual("mock_xichnhamcoc",zones.CurrentZoneId);Assert.IsTrue(motor.Grounded);
            File.WriteAllText(Evidence+"/map07-safe-anchor.txt","Real anchor binds Map07(4,18); native scroll revives in place(12,18); native zone reset after death returns to zone spawn(4,18); BoundSafePosition is not consumed by reset; original returnEdgeExit Lv1/noquest accepts Lv1 and lands supported on Map06. DEV kit only.");
        }
        IEnumerator Exit(string id){At(world.Anchors.Single(a=>a.id==id).anchor.position);string msg;Assert.IsTrue(world.TryInteract(id,out msg),msg);yield return Idle(1.1f);}
        [UnityTest] public IEnumerator Q11RealSealsUnlockGateAndTwoWayPortalsPreserveState()
        {
            string message;combat.AIEnabled=false;combat.Invulnerable=true;zones.DevUnlockAllExits=false;Assert.IsTrue(zones.SwitchZone("mock_xichnhamcoc"));yield return Idle(.1f);
            At(world.Anchors.Single(a=>a.id=="exit_xnc_to_coan").anchor.position);Assert.IsFalse(world.TryInteract("exit_xnc_to_coan",out message));
            quests.DevJumpBeforeQuest("Q11");yield return Idle(.1f);
            Assert.IsTrue(quests.ExecuteNpcQuestOption(new QuestNpcMenuOption(QuestNpcMenuOptionKind.AcceptQuest,"Q11","Nhận nhiệm vụ"),NpcId.BachLuyen).ok);
            economy.GrantQuestReward(0,0,"q_nguyen_lieu_co_an",3,motor.Position);
            var option=quests.GetNpcMenuOptions(NpcId.LamBa).Single(o=>o.QuestId=="Q11"&&o.Kind==QuestNpcMenuOptionKind.QuestAction);Assert.IsTrue(quests.ExecuteNpcQuestOption(option,NpcId.LamBa).ok);
            option=quests.GetNpcMenuOptions(NpcId.BachLuyen).Single(o=>o.QuestId=="Q11"&&o.Kind==QuestNpcMenuOptionKind.QuestAction);Assert.IsTrue(quests.ExecuteNpcQuestOption(option,NpcId.BachLuyen).ok);
            Assert.IsTrue(zones.SwitchZone("mock_xichnhamcoc"));yield return Idle(.1f);At(world.Anchors.Single(a=>a.id=="exit_xnc_to_coan").anchor.position);Assert.IsFalse(world.TryInteract("exit_xnc_to_coan",out message),"Active but incomplete Q11 must block");
            foreach(var pair in new[]{new[]{"mock_trucanhlam","SealPlacement_1"},new[]{"mock_bachvannhai","SealPlacement_2"},new[]{"mock_xichnhamcoc","SealPlacement_3"}})
            {Assert.IsTrue(zones.SwitchZone(pair[0]));yield return Idle(.1f);At(world.Anchors.Single(a=>a.id==pair[1]).anchor.position);Assert.IsTrue(world.TryInteract(pair[1],out message),message);}
            Assert.AreEqual(7,quests.Machine.Q11PlacedSealsMask);
            option=quests.GetNpcMenuOptions(NpcId.BachLuyen).Single(o=>o.QuestId=="Q11"&&o.Kind==QuestNpcMenuOptionKind.TurnInQuest);Assert.IsTrue(quests.ExecuteNpcQuestOption(option,NpcId.BachLuyen).ok);Assert.IsTrue(quests.Machine.IsQuestCompleted("Q11"));
            Assert.IsTrue(zones.SwitchZone("mock_xichnhamcoc"));yield return Idle(.1f);economy.SetDevPlayerLevel(14);At(world.Anchors.Single(a=>a.id=="exit_xnc_to_coan").anchor.position);Assert.IsFalse(world.TryInteract("exit_xnc_to_coan",out message),"Completed Q11 still requires Lv15");economy.SetDevPlayerLevel(16);
            int hp=combat.PlayerHP,mp=combat.PlayerMP,exp=economy.CurrentExp;long gold=economy.Gold;var bag=economy.Bag;var q=quests.Machine;
            foreach(var pair in new[]{new[]{"exit_xnc_to_bvn","mock_bachvannhai","exit_bvn_to_xnc"},new[]{"exit_xnc_to_coan","mock_coancamdia","exit_coan_to_xnc"}})
            {
                yield return Exit(pair[0]);Assert.AreEqual(pair[1],zones.CurrentZoneId);yield return Idle(1.2f);Assert.AreEqual(pair[1],zones.CurrentZoneId);yield return Exit(pair[2]);Assert.AreEqual("mock_xichnhamcoc",zones.CurrentZoneId);Assert.IsTrue(motor.Grounded);
                Assert.AreEqual(hp,combat.PlayerHP);Assert.AreEqual(mp,combat.PlayerMP);Assert.AreEqual(exp,economy.CurrentExp);Assert.AreEqual(gold,economy.Gold);Assert.AreSame(bag,economy.Bag);Assert.AreSame(q,quests.Machine);
            }
            At(new Vector2(6,8.25f));Assert.IsTrue(world.TryInteract("anchor_xnc",out message),message);Assert.AreEqual(new Vector2(6,8.25f),world.BoundSafePosition);
            combat.SetPlayerHpMpForProbe(0,0);Assert.IsTrue(economy.TryReviveWithScroll().ok);yield return Idle(.2f);Assert.IsTrue(motor.Grounded);Assert.AreEqual("mock_xichnhamcoc",zones.CurrentZoneId);
            File.WriteAllText(Evidence+"/q11-gate-transitions.txt","DEV eligibility/material fixture; real smithing,three original seal interactions/consumption,turn-in,Q11 completion; incomplete/level gates block without bypass; both neighbors two ways,state preserved,SafeAnchor/revive.");
        }
    }
}
#endif

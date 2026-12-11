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
    public sealed class Map06GameplayIntegrationTests
    {
        const string Evidence="/tmp/huyen-lo-map06-integration/play";
        ArenaMockZoneManager zones;BambooProbeMotor motor;BambooProbeCombatSession combat;ArenaEconomySession economy;QuestSession quests;WorldInteractableSession world;GroundLootSession loot;
        bool background;Random.State random;
        [UnitySetUp] public IEnumerator Setup()
        {
            background=Application.runInBackground;Application.runInBackground=true;random=Random.state;Random.InitState(31);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/CombatArena.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            zones=Object.FindAnyObjectByType<ArenaMockZoneManager>();motor=Object.FindAnyObjectByType<BambooProbeMotor>();combat=motor.GetComponent<BambooProbeCombatSession>();economy=motor.GetComponent<ArenaEconomySession>();quests=motor.GetComponent<QuestSession>();world=motor.GetComponent<WorldInteractableSession>();loot=motor.GetComponent<GroundLootSession>();
            motor.GetComponent<BambooProbeInput>().enabled=false;Directory.CreateDirectory(Evidence);Assert.IsTrue(zones.SwitchZone("mock_xichnhamcoc"));yield return Idle(.2f);
        }
        [TearDown] public void Restore(){Application.runInBackground=background;Random.state=random;}
        IEnumerator Idle(float seconds){float end=Time.time+seconds;while(Time.time<end){motor.SubmitIntent(0,false,false,false);yield return new WaitForFixedUpdate();}}
        void At(Vector2 feet){Assert.IsTrue(motor.PlaceOnGround(feet,resetCombat:false),"Unsupported fixture position "+feet);}
        [UnityTest] public IEnumerator All22ActorsPatrolOnV2AndRenderOriginalDefinitions()
        {
            Assert.AreEqual(22,combat.Mobs.Length);Assert.AreEqual(22,combat.Mobs.Select(m=>m.view).Distinct().Count());
            Assert.AreEqual(13,combat.Mobs.Count(m=>m.view.Definition.id=="arena-203"));Assert.AreEqual(9,combat.Mobs.Count(m=>m.view.Definition.id=="arena-222"));
            var initial=combat.Mobs.Select(m=>m.position).ToArray();var moved=new bool[22];float end=Time.time+8;
            while(Time.time<end)
            {
                for(int i=0;i<22;i++)
                {
                    var m=combat.Mobs[i];moved[i]|=Vector2.Distance(initial[i],m.position)>.025f;
                    Assert.That(m.position.x,Is.InRange(m.walkX.x-.02f,m.walkX.y+.02f));
                    Assert.IsTrue(m.view.GetComponentsInChildren<SpriteRenderer>(true).Any(r=>r.enabled&&r.sprite!=null),"Missing original mob sprite "+i);
                    if(!m.IsFlying){Assert.AreEqual(m.home.y,m.position.y,.02f);Assert.IsTrue(Physics2D.RaycastAll(m.position+Vector2.up*.1f,Vector2.down,.22f).Any(h=>!h.collider.isTrigger&&h.normal.y>.5f&&h.collider.GetComponent<BambooProbeSurface>()!=null),"Ground support "+i);}
                }
                yield return Idle(.05f);
            }
            File.WriteAllLines(Evidence+"/patrol-movement.tsv",Enumerable.Range(0,22).Select(i=>i+"\t"+moved[i]+"\t"+combat.Mobs[i].home+"\t"+combat.Mobs[i].patrolX));Assert.IsTrue(moved.All(v=>v),"Stationary slots: "+string.Join(",",Enumerable.Range(0,22).Where(i=>!moved[i])));File.WriteAllText(Evidence+"/roster-patrol.txt","PASS22 unique actors:9 original bandit222 Lv13,13 original strongman203 Lv16; all patrol and ground actors supported; no QA sprite.");
        }
        [UnityTest] public IEnumerator BothSpeciesDetectAttackAndReturnWithinTheirOriginalBounds()
        {
            var rows=new List<string>();
            foreach(int index in new[]{0,6})
            {
                var m=combat.Mobs[index];economy.SetDevPlayerLevel(m.level);combat.Invulnerable=false;combat.SetPlayerHpMpForProbe(combat.MaxHP,combat.MaxMP);At(m.home+Vector2.right*2f);bool chase=false,attack=false;float approach=Time.time+1f;
                while(Time.time<approach){chase|=m.state==BambooProbeCombatSession.MobState.Chase;yield return Idle(.025f);}
                Assert.IsTrue(chase,"No native chase "+index);At(m.position+Vector2.left*.85f);int hp=combat.PlayerHP;float end=Time.time+15;
                while(Time.time<end&&combat.PlayerHP==hp){chase|=m.state==BambooProbeCombatSession.MobState.Chase;attack|=m.state==BambooProbeCombatSession.MobState.Attack;rows.Add(combat.Clock+"\t"+index+"\t"+m.position+"\t"+m.state+"\tplayer="+motor.Position+"\tzone="+zones.CurrentZoneId+"\thp="+combat.PlayerHP+"\tdamage="+combat.PlayerDamage+"\t"+combat.Feedback);yield return Idle(.025f);}
                File.WriteAllLines(Evidence+"/species-ai.tsv",rows);
                Assert.IsTrue(attack,"No native attack "+index);Assert.Less(combat.PlayerHP,hp,"No native damage "+index);
                At(zones.FindZone("mock_xichnhamcoc").defaultEntryPos);bool returned=false;end=Time.time+20;
                while(Time.time<end){if(!m.engaged&&Vector2.Distance(m.position,m.home+(m.IsFlying?Vector2.up*.9f:Vector2.zero))<.2f){returned=true;break;}yield return Idle(.05f);}
                Assert.IsTrue(returned,"No bounded return "+index);Assert.That(m.position.x,Is.InRange(m.walkX.x-.02f,m.walkX.y+.02f));rows.Add("species "+m.view.Definition.id+" chase="+chase+" attack="+attack+" return="+returned);
            }
            File.WriteAllLines(Evidence+"/species-ai.tsv",rows);
        }
        [UnityTest] public IEnumerator RealWeaponKillsAtEligibleLevelsGrantExpGoldAndRespawnWithoutDuplicates()
        {
            combat.Invulnerable=true;combat.AIEnabled=false;var dead=new List<BambooProbeCombatSession.Mob>();var rows=new List<string>();
            foreach(int index in new[]{0,6})
            {
                var m=combat.Mobs[index];economy.DevPrepareKitForQuest(7,m.level,1);Assert.IsTrue(combat.SelectSkill(1));At(new Vector2(m.position.x-(.8f),m.home.y));yield return Idle(.15f);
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
            At(zones.FindZone("mock_xichnhamcoc").defaultEntryPos);yield return Idle(combat.Definition.respawn+.3f);
            foreach(var m in dead){Assert.Greater(m.hp,0);Assert.IsFalse(m.engaged);}
            Assert.AreEqual(22,combat.Mobs.Select(m=>m.view).Distinct().Count());File.WriteAllLines(Evidence+"/native-kill-loot-respawn.txt",rows);
        }
        [UnityTest] public IEnumerator SealPlacementUsesRealQ11EligibilityShardAndDeduplication()
        {
            combat.AIEnabled=false;string message;At(new Vector2(113.25f,6f));Assert.IsFalse(world.TryInteract("SealPlacement_3",out message),"Inactive Q11 must block");
            quests.DevJumpBeforeQuest("Q11");yield return Idle(.1f);
            Assert.IsTrue(quests.ExecuteNpcQuestOption(new QuestNpcMenuOption(QuestNpcMenuOptionKind.AcceptQuest,"Q11","Nhận nhiệm vụ"),NpcId.BachLuyen).ok);
            economy.GrantQuestReward(0,0,"q_nguyen_lieu_co_an",3,motor.Position);
            var option=quests.GetNpcMenuOptions(NpcId.LamBa).Single(o=>o.QuestId=="Q11"&&o.Kind==QuestNpcMenuOptionKind.QuestAction);Assert.IsTrue(quests.ExecuteNpcQuestOption(option,NpcId.LamBa).ok);
            option=quests.GetNpcMenuOptions(NpcId.BachLuyen).Single(o=>o.QuestId=="Q11"&&o.Kind==QuestNpcMenuOptionKind.QuestAction);Assert.IsTrue(quests.ExecuteNpcQuestOption(option,NpcId.BachLuyen).ok);
            Assert.IsTrue(zones.SwitchZone("mock_xichnhamcoc"));yield return Idle(.1f);At(new Vector2(113.25f,6f));economy.SetDevPlayerLevel(14);Assert.IsFalse(world.TryInteract("SealPlacement_3",out message),"Lv14 must block");
            economy.SetDevPlayerLevel(15);At(new Vector2(108.25f,6f));Assert.IsFalse(world.TryInteract("SealPlacement_3",out message),"Range must block");At(new Vector2(113.25f,6f));
            Assert.AreEqual(1,economy.CountItem("q_manh_tran_an_3"));Assert.IsTrue(world.TryInteract("SealPlacement_3",out message),message);Assert.AreEqual(0,economy.CountItem("q_manh_tran_an_3"));Assert.AreEqual(4,quests.Machine.Q11PlacedSealsMask);
            Assert.IsFalse(world.TryInteract("SealPlacement_3",out message));Assert.AreEqual(4,quests.Machine.Q11PlacedSealsMask);
            File.WriteAllText(Evidence+"/q11.txt","PASS inactive quest, level, range, real smithing/shard consumption, mask dedup; DEV eligibility fixture, not natural Q11 journey.");
        }
        [System.Serializable] sealed class RoutePoint {public float x,y;}
        [System.Serializable] sealed class RouteData {public string id;public RoutePoint[] points;}
        [System.Serializable] sealed class SampleData {public string id;public float[] feet;}
        [System.Serializable] sealed class TraversalData
        {
            public int height,ppu;public RouteData[] routes;public SampleData[] samples;
            public Vector2 Point(float x,float y,Vector2 origin)=>origin+new Vector2(x/ppu,(height-y)/ppu);
        }
        static TraversalData LoadPhysics()=>JsonUtility.FromJson<TraversalData>(File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../../../art-source/map-integration/exports/xich-nham-coc-approved-v2/physics.json"))));
        [UnityTest] public IEnumerator NativeQ10BanditDropPickupCreditsQuestAtEligibleLevel()
        {
            quests.DevJumpBeforeQuest("Q10");yield return Idle(.1f);
            Assert.IsTrue(quests.ExecuteNpcQuestOption(new QuestNpcMenuOption(QuestNpcMenuOptionKind.AcceptQuest,"Q10","Nhận nhiệm vụ"),NpcId.HaoVu).ok);
            economy.DevPrepareKitForQuest(10,13,1);Assert.IsTrue(zones.SwitchZone("mock_xichnhamcoc"));yield return Idle(.1f);combat.AIEnabled=false;combat.Invulnerable=true;Assert.IsTrue(combat.SelectSkill(1));
            int kills=0;
            foreach(var index in Enumerable.Range(0,combat.Mobs.Length).Where(i=>combat.Mobs[i].view.Definition.id=="arena-222"))
            {
                var m=combat.Mobs[index];At(m.home+Vector2.left*.8f);yield return Idle(.1f);float until=Time.time+25;
                while(m.hp>0&&Time.time<until){combat.Select(index);combat.Execute();yield return Idle(.65f);}Assert.AreEqual(0,m.hp,"Native Q10 weapon kill");kills++;
                yield return Idle(GroundLootSession.DropLandDelaySeconds+.15f);
                foreach(var drop in loot.Container.Entries.ToArray()){At(drop.Position);string msg;Assert.IsTrue(loot.TryPickup(drop.DropId,out msg),msg);}
                if(economy.CountItem("q_vat_chung_doat_mach")>0)break;
            }
            Assert.Greater(economy.CountItem("q_vat_chung_doat_mach"),0,"Original30% quest drop did not occur across9 real bandit kills; do not change chance");
            yield return Idle(.1f);Assert.IsTrue(quests.Machine.IsQuestActive("Q10"));Assert.Greater(quests.Machine.GetStepProgress("Q10"),0,"Physical pickup must credit current quest step");
            File.WriteAllText(Evidence+"/q10-native-drop.txt","DEV eligibility/kit + AI disabled; "+kills+" real weapon kills atLv13; native30% Q10 drop, physical pickup and inventory quest credit; no forced quest item/drop chance.");
        }
        [UnityTest] public IEnumerator VietnameseHudAndMobLabelsHaveGlyphs()
        {
            yield return Idle(.25f);var fonts=Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Where(t=>t.isActiveAndEnabled&&t.font!=null).Select(t=>t.font).Distinct().ToArray();Assert.Greater(fonts.Length,0);
            const string sample="Xích Nham Cốc Xích Nham Lực Sĩ Đoạt Mạch Tặc Huyền Môn Nhiệm vụ";
            var missing=new List<string>();foreach(var font in fonts)foreach(char ch in sample)if(!char.IsWhiteSpace(ch)&&!font.HasCharacter(ch,true,true))missing.Add(font.name+":"+ch);
            Assert.IsEmpty(missing,string.Join(",",missing));File.WriteAllText(Evidence+"/vietnamese-glyphs.txt","PASS active HUD font/fallback coverage for Map06 and both original mob names; no font asset saved.");
        }
        [UnityTest] public IEnumerator NativeQ11StrongmanDropPickupCreditsQuestAtEligibleLevel()
        {
            quests.DevJumpBeforeQuest("Q11");yield return Idle(.1f);
            Assert.IsTrue(quests.ExecuteNpcQuestOption(new QuestNpcMenuOption(QuestNpcMenuOptionKind.AcceptQuest,"Q11","Nhận nhiệm vụ"),NpcId.BachLuyen).ok);
            economy.DevPrepareKitForQuest(11,16,1);Assert.IsTrue(zones.SwitchZone("mock_xichnhamcoc"));yield return Idle(.1f);combat.AIEnabled=false;combat.Invulnerable=true;Assert.IsTrue(combat.SelectSkill(1));
            int kills=0;
            foreach(var index in Enumerable.Range(0,combat.Mobs.Length).Where(i=>combat.Mobs[i].view.Definition.id=="arena-203"))
            {
                var m=combat.Mobs[index];At(m.home+Vector2.left*.8f);yield return Idle(.1f);float until=Time.time+25;
                while(m.hp>0&&Time.time<until){combat.Select(index);combat.Execute();yield return Idle(.65f);}Assert.AreEqual(0,m.hp,"Native Q11 weapon kill");kills++;
                yield return Idle(GroundLootSession.DropLandDelaySeconds+.15f);
                foreach(var drop in loot.Container.Entries.ToArray()){At(drop.Position);string msg;Assert.IsTrue(loot.TryPickup(drop.DropId,out msg),msg);}
                if(economy.CountItem("q_nguyen_lieu_co_an")>0)break;
            }
            Assert.Greater(economy.CountItem("q_nguyen_lieu_co_an"),0,"Native28% drop must occur across13 strongmen; do not change chance");
            yield return Idle(.1f);Assert.IsTrue(quests.Machine.IsQuestActive("Q11"));Assert.Greater(quests.Machine.GetStepProgress("Q11"),0);
            File.WriteAllText(Evidence+"/q11-native-drop.txt","DEV eligibility/kit,AI disabled; "+kills+" native strongman weapon kills Lv16,original28% drop,physical pickup and quest credit; no forced item/chance.");
        }
        [UnityTest] public IEnumerator NativeBanditEvasionUsesUnchangedDamageRule()
        {
            economy.DevPrepareKitForQuest(10,13,1);combat.Invulnerable=true;var m=combat.Mobs[0];At(m.home+Vector2.left*.85f);yield return Idle(.1f);
            float end=Time.time+12;while(m.state!=BambooProbeCombatSession.MobState.Attack&&Time.time<end)yield return Idle(.01f);
            Assert.AreEqual(BambooProbeCombatSession.MobState.Attack,m.state);combat.enabled=false;
            int seed=0;for(;seed<10000;seed++){Random.InitState(seed);if(Random.value<.02f)break;}Assert.Less(seed,10000);
            float previous=combat.PlayerDamageAt;for(int tick=0;tick<150&&combat.PlayerDamageAt==previous;tick++){Random.InitState(seed);combat.Step(.01f);}
            Assert.Greater(combat.PlayerDamageAt,previous);Assert.AreEqual(0,combat.PlayerDamage,"Native evasion roll must resolve zero damage");
            Assert.AreEqual("Bạn né đòn",combat.Feedback);
            File.WriteAllText(Evidence+"/native-evasion.txt","Fixture-assisted Lv13 kit + real AI enters attack, deterministic RNG seed="+seed+" at release; native evasion damage=0 and Vietnamese feedback. Stats/AI/evasion probability unchanged; not an observed natural dodge rate.");
        }
        IEnumerator Drive(Vector2 target)
        {
            float until=Time.time+12,lastJump=-100,stalled=0,previous=motor.Position.x;
            while(Time.time<until)
            {
                var p=motor.Position;float dx=target.x-p.x;
                if(Mathf.Abs(dx)<.015f&&Mathf.Abs(p.y-target.y)<.06f&&motor.Grounded){motor.ClearInput();yield return Idle(.12f);yield break;}
                float axis=Mathf.Clamp(dx*6f,-1,1);stalled=Mathf.Abs(p.x-previous)<.005f&&axis!=0?stalled+Time.fixedDeltaTime:0;previous=p.x;
                bool press=motor.Grounded&&Time.time-lastJump>.6f&&(stalled>.14f||(target.y>p.y+.1f&&Mathf.Abs(dx)<2.5f));if(press){lastJump=Time.time;stalled=0;}
                bool hold=Time.time-lastJump<.04f;motor.SubmitIntent(axis,press,hold,!hold);yield return new WaitForFixedUpdate();
            }
            Assert.Fail("Production V2 route blocked at "+motor.Position+" target "+target);
        }
        [UnityTest] public IEnumerator ProductionMainRouteAndAllBranchesReturnWithoutSecondBeat()
        {
            combat.AIEnabled=false;combat.Invulnerable=true;
            var d=LoadPhysics();
            var origin=(Vector2)zones.FindZone("mock_xichnhamcoc").mapRoot.transform.position;var rows=new List<string>();
            foreach(var id in new[]{"lower_canyon","OV_A_upper","OV_B_upper","OV_C_upper"})
            {
                // Active EdgeExits own the outer thresholds; traversal stops
                // inside the zone. Portal crossing is tested separately with
                // real eligibility, never bypassed to walk past the gate.
                var route=d.routes.Single(r=>r.id==id);At(d.Point(Mathf.Clamp(route.points[0].x,144,16560),route.points[0].y,origin));yield return Idle(.15f);
                foreach(var p in route.points)yield return Drive(d.Point(Mathf.Clamp(p.x,144,16560),p.y,origin));int forward=motor.JumpCount;
                foreach(var p in d.routes.Single(r=>r.id==id+"_return").points)yield return Drive(d.Point(Mathf.Clamp(p.x,144,16560),p.y,origin));
                Assert.AreEqual(0,motor.AirJumpCount);rows.Add(id+" forward="+forward+" return="+(motor.JumpCount-forward)+" air="+motor.AirJumpCount);
            }
            File.WriteAllLines(Evidence+"/production-traversal.txt",rows);
        }
        [UnityTest] public IEnumerator ProductionStaticEnvironmentAndOverlapSupportStayNative()
        {
            combat.AIEnabled=false;combat.Invulnerable=true;var z=zones.FindZone("mock_xichnhamcoc");var root=z.mapRoot;
            Assert.AreEqual(0,root.GetComponentsInChildren<HuyenLo.Probes.Presentation.MapArtworkWaterSequence>().Length);
            var d=LoadPhysics();var origin=(Vector2)root.transform.position;
            foreach(var sample in d.samples.Where(p=>p.id.StartsWith("OV_")&&(p.id.EndsWith("_upper")||p.id.EndsWith("_lower"))))
            {var feet=d.Point(sample.feet[0],sample.feet[1],origin);At(feet);yield return Idle(.2f);Assert.AreEqual(feet.y,motor.Position.y,.04f);Assert.IsTrue(motor.Grounded);}
            Assert.IsFalse(root.GetComponentsInChildren<BambooProbeSurface>(true).Any(p=>p.Water));
        }
        IEnumerator Exit(string id){At(world.Anchors.Single(a=>a.id==id).anchor.position);string msg;Assert.IsTrue(world.TryInteract(id,out msg),msg);yield return Idle(1.1f);}
        [UnityTest] public IEnumerator Q11RealSealsUnlockGateAndTwoWayPortalsPreserveState()
        {
            string message;combat.AIEnabled=false;combat.Invulnerable=true;zones.DevUnlockAllExits=false;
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

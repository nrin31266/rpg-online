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
using UnityEngine.UI;
using TMPro;
namespace HuyenLo.MapArtwork.Tests
{
 public sealed class Map08GameplayIntegrationTests
 {
  const string Evidence="/tmp/huyen-lo-map08-integration/play";
  ArenaMockZoneManager zones;BambooProbeMotor motor;BambooProbeCombatSession combat;ArenaEconomySession economy;QuestSession quests;WorldInteractableSession world;ArenaUiRouter ui;bool background;
  [UnitySetUp] public IEnumerator Setup()
  {
   background=Application.runInBackground;Application.runInBackground=true;
   yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/CombatArena.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
   motor=Object.FindAnyObjectByType<BambooProbeMotor>();zones=Object.FindAnyObjectByType<ArenaMockZoneManager>();combat=motor.GetComponent<BambooProbeCombatSession>();economy=motor.GetComponent<ArenaEconomySession>();quests=motor.GetComponent<QuestSession>();world=motor.GetComponent<WorldInteractableSession>();ui=Object.FindAnyObjectByType<ArenaUiRouter>();motor.GetComponent<BambooProbeInput>().enabled=false;
   Assert.IsTrue(zones.SwitchZone("mock_luanvodai"));Directory.CreateDirectory(Evidence);yield return Idle(.15f);
  }
  [TearDown] public void Restore(){Application.runInBackground=background;}
  IEnumerator Idle(float seconds){float end=Time.time+seconds;while(Time.time<end){motor.SubmitIntent(0,false,false,false);yield return new WaitForFixedUpdate();}}
  void At(Vector2 feet,int facing=1){Assert.IsTrue(motor.PlaceOnGround(feet,facing,resetCombat:false));}
  IEnumerator Walk(float x)
  {
   float until=Time.time+12;
   while(Time.time<until){float dx=x-motor.Position.x;if(Mathf.Abs(dx)<.025f&&motor.Grounded){motor.ClearInput();yield break;}motor.SubmitIntent(Mathf.Clamp(dx*6,-1,1),false,false,false);yield return new WaitForFixedUpdate();}
   Assert.Fail("Flat court blocked at "+motor.Position+" targetX="+x);
  }
  [UnityTest] public IEnumerator EntireFlatCourtWalksContinuouslyBothWaysWithoutJumpOrFall()
  {
   At(new Vector2(2,4.5f));yield return Idle(.15f);yield return Walk(28);yield return Walk(2);Assert.AreEqual(0,motor.JumpCount);Assert.AreEqual(4.5f,motor.Position.y,.04f);
   var root=zones.FindZone("mock_luanvodai").mapRoot;Assert.AreEqual(6,root.GetComponentsInChildren<Collider2D>(true).Length);Assert.IsEmpty(root.GetComponentsInChildren<MapPhysicsReviewRig>(true));Assert.IsEmpty(root.GetComponentsInChildren<PlatformEffector2D>(true));
   for(float x=1.85f;x<=28.15f;x+=.25f)Assert.IsTrue(Physics2D.RaycastAll(new Vector2(x,4.65f),Vector2.down,.3f).Any(h=>!h.collider.isTrigger&&h.normal.y>.5f&&h.collider.GetComponent<BambooProbeSurface>()!=null),"Floor seam x="+x);
   File.WriteAllText(Evidence+"/court-walk.txt","Real motor2->28->2u continuously,flat4.5u,no jumps; native support sweep each0.25u; no review rig/oneway/ceiling added.");
  }
  [UnityTest] public IEnumerator BothOriginalSideWallsBlockRealMovementSymmetrically()
  {
   At(new Vector2(2,4.5f));for(int i=0;i<50;i++){motor.SubmitIntent(-1,false,false,false);yield return new WaitForFixedUpdate();}Assert.That(motor.Position.x,Is.InRange(1.5f,1.95f));Assert.IsTrue(motor.Grounded);
   At(new Vector2(28,4.5f));for(int i=0;i<50;i++){motor.SubmitIntent(1,false,false,false);yield return new WaitForFixedUpdate();}Assert.That(motor.Position.x,Is.InRange(28.05f,28.5f));Assert.IsTrue(motor.Grounded);
   Assert.AreEqual(4.5f,motor.Position.y,.04f);
  }
  [UnityTest] public IEnumerator BothProposedMatchSpawnsAreSupportedFacingAndVisibleWithOriginalCamera()
  {
   var zone=zones.FindZone("mock_luanvodai");Assert.AreEqual(new Vector2(10.5f,4.5f),zone.defaultEntryPos);Assert.AreEqual(new Vector2(30,15),(Vector2)zone.cameraBounds.bounds.size);
   var cam=Camera.main;cam.aspect=16f/9f;
   try
   {
    foreach(int side in new[]{1,-1}){float x=side==1?10.5f:19.5f;At(new Vector2(x,4.5f),side);Object.FindAnyObjectByType<BambooProbeCamera>().SnapAfterTeleport(motor.Position);yield return Idle(.3f);Assert.IsTrue(motor.Grounded);Assert.AreEqual(side,motor.Facing);Assert.AreEqual(5.625f,cam.orthographicSize,.001f);
     foreach(float sx in new[]{10.5f,19.5f}){var v=cam.WorldToViewportPoint(new Vector2(sx,5.2f));Assert.That(v.x,Is.InRange(0f,1f));Assert.That(v.y,Is.InRange(0f,1f));}}
   }
   finally { if (cam != null) cam.ResetAspect(); }
   Assert.AreEqual(9f,19.5f-10.5f);File.WriteAllText(Evidence+"/spawn-camera.txt","One real player tested independently at A10.5/B19.5,Y4.5,opposite facing,9u gap,9u own-wall margin; original camera5.625 shows both spawn points. No team selection/match/opponent implementation claim.");
  }
  [UnityTest] public IEnumerator OriginalSingleDoubleJumpAndResetLandOnCourtWithoutRetuning()
  {
   foreach(bool second in new[]{false,true}){At(new Vector2(15,4.5f));yield return Idle(.15f);float initial=motor.Position.y,apex=initial;
    for(int tick=0;tick<110;tick++){bool held=tick<(second?50:2);motor.SubmitIntent(0,tick==0,held,!held);yield return new WaitForFixedUpdate();apex=Mathf.Max(apex,motor.Position.y);}
    Assert.IsTrue(motor.Grounded);Assert.AreEqual(4.5f,motor.Position.y,.04f);Assert.That(apex-initial,Is.InRange(second?2.85f:1.84f,second?2.92f:1.90f));File.AppendAllText(Evidence+"/jump.tsv",second+"\t"+(apex-initial)+"\n");}
   motor.ResetProbe();yield return Idle(.2f);Assert.AreEqual(10.5f,motor.Position.x,.05f);Assert.IsTrue(motor.Grounded);
  }
  [UnityTest] public IEnumerator EmptyArenaKeepsNativeSkillValidationAndProjectileRehearsalWithoutFakeOpponent()
  {
   Assert.IsEmpty(combat.Mobs);Assert.AreEqual(0,Object.FindAnyObjectByType<BambooProbeArena>().Npcs.Count(n=>n.view.gameObject.activeInHierarchy));Assert.IsFalse(world.Anchors.Any(a=>a.destinationZoneId=="mock_luanvodai"));
   foreach(int cl in new[]{1,2}){economy.DevPrepareKitForQuest(9,19,cl);int before=combat.PlayerCasts,hp=combat.PlayerHP;Assert.IsTrue(combat.SelectSkill(cl==1?1:4));combat.Execute();yield return Idle(.8f);Assert.AreEqual(before,combat.PlayerCasts,"No opponent means no live hit/damage claim");Assert.AreEqual(hp,combat.PlayerHP);}
   var preview=motor.GetComponent<BambooProbeSkillPreview>();int profile=System.Array.FindIndex(preview.Data.profiles,p=>p.bow&&p.stand.Any(f=>f.draws.Any(d=>d.role=="projectile")));Assert.GreaterOrEqual(profile,0);preview.ResetRehearsal();preview.Select(profile);Assert.IsTrue(preview.PlaySelected());yield return Idle(.35f);preview.Stop();
   File.WriteAllText(Evidence+"/combat-limit.txt","Native sword/bow Execute rejects empty target set; no opponent/HPdamage/PvPwin-loss implemented. Existing projectile/VFX rehearsal plays as visual QA only; no dummy/mob/new PvP actor created.");
  }
  [UnityTest] public IEnumerator ExistingVillageChallengeAndDevZoneEntryReturnKeepInputAndPlayerState()
  {
   Assert.IsTrue(zones.SwitchZone("mock_vankhe"));yield return Idle(.1f);ui.OpenNpcDialogue(NpcId.HaoVu);yield return null;
   Assert.IsFalse(ui.GetComponentsInChildren<TMP_Text>().Any(t=>t.text=="Lên đài"||t.text=="Tỷ thí luyện tập"));
   Assert.AreEqual("mock_vankhe",zones.CurrentZoneId);ui.CloseAllModals();
   var input=motor.GetComponent<BambooProbeInput>();input.enabled=true;var originalInput=input;int hp=combat.PlayerHP,mp=combat.PlayerMP;long gold=economy.Gold;var bag=economy.Bag;
   ui.SetDevPanelOpen(true);yield return null;var enter=ui.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Zone_LuanVoDai");enter.onClick.Invoke();yield return Idle(.1f);ui.SetDevPanelOpen(false);Assert.AreEqual("mock_luanvodai",zones.CurrentZoneId);Assert.AreSame(originalInput,motor.GetComponent<BambooProbeInput>());Assert.IsTrue(input.enabled);Assert.IsTrue(motor.Grounded);
   ui.SetDevPanelOpen(true);yield return null;var back=ui.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Zone_VanKhe");back.onClick.Invoke();yield return Idle(.1f);ui.SetDevPanelOpen(false);Assert.AreEqual("mock_vankhe",zones.CurrentZoneId);Assert.AreEqual(hp,combat.PlayerHP);Assert.AreEqual(mp,combat.PlayerMP);Assert.AreEqual(gold,economy.Gold);Assert.AreSame(bag,economy.Bag);
   File.WriteAllText(Evidence+"/entry-return.txt","No practice offered before Q9; native DEV zone buttons enter/return with same input component and HP/MP/gold/bag. No physical keyboard/matchmaking evidence.");
  }
  [UnityTest] public IEnumerator Q9RequiresCombatAndRestoresTheVillage()
  {
   foreach(int hero in new[]{1,2})
   {
    quests.DevJumpBeforeQuest("Q9");
    economy.DevPrepareKitForQuest(9,12,hero);
    var hao=zones.FindZone("mock_vankhe").npcPlacements.Single(n=>n.npcId==NpcId.HaoVu);
    At(hao.position+Vector2.left*.6f);
    yield return Idle(.1f);
    Assert.IsTrue(quests.ExecuteNpcQuestOption(new QuestNpcMenuOption(QuestNpcMenuOptionKind.AcceptQuest,"Q9","Nhận"),NpcId.HaoVu).ok);
    long gold=economy.Gold;
    int hp=combat.PlayerHP, mp=combat.PlayerMP;
    ui.OpenNpcDialogue(NpcId.HaoVu);
    yield return null;
    Button Choice(string label) => ui.GetComponentsInChildren<Button>().Single(b=>b.GetComponentsInChildren<TMP_Text>().Any(t=>t.text==label));
    Choice("Tỷ thí luyện tập").onClick.Invoke();
    yield return null;
    Assert.AreEqual("mock_vankhe",zones.CurrentZoneId);
    Choice("Lên đài").onClick.Invoke();
    Assert.AreEqual("mock_luanvodai",zones.CurrentZoneId);
    Assert.AreEqual(1,combat.Mobs.Length);
    Assert.AreEqual(hero==1,combat.Mobs[0].view.Definition.projectile);
    combat.HurtMob(0,99999);
    Assert.Greater(combat.Mobs[0].hp,0);
    quests.ExitPractice();
    Assert.AreEqual(0,quests.Machine.GetActiveStepIndex("Q9"));
    Assert.IsTrue(quests.StartPractice());
    yield return Idle(10.2f);
    Assert.AreEqual(BambooProbeCombatSession.PracticePhase.Fighting,combat.Practice);
    if(hero==1)
    {
     combat.HurtMob(0,combat.Mobs[0].hp);
     yield return Idle(.1f);
     Assert.AreEqual(BambooProbeCombatSession.PracticePhase.Won,combat.Practice);
     combat.Step(60.2f);
     Assert.AreEqual("mock_vankhe",zones.CurrentZoneId);
     Assert.IsFalse(combat.InPractice);
    }
    else
    {
     combat.SetPlayerHpMpForProbe(1,mp);
     yield return Idle(12);
     Assert.AreEqual(BambooProbeCombatSession.PracticePhase.Lost,combat.Practice);
     Assert.AreEqual(0,combat.PlayerHP);
     yield return Idle(.6f);
     Assert.AreEqual(ArenaModalKind.Death,ui.TopModal);
     ui.ReturnToSafeSpawnFromDeath();
     yield return Idle(.1f);
    }
    Assert.AreEqual(1,quests.Machine.GetActiveStepIndex("Q9"));
    Assert.IsTrue(quests.StartPractice());
    combat.Step(10.1f);
    combat.Step(90.1f);
    Assert.AreEqual(BambooProbeCombatSession.PracticePhase.Draw, combat.Practice);
    Assert.AreEqual(1,quests.Machine.GetActiveStepIndex("Q9"));
    quests.ExitPractice();
    Assert.AreEqual("mock_vankhe",zones.CurrentZoneId);
    Assert.IsEmpty(combat.Mobs);
    Assert.AreEqual(gold,economy.Gold);
    Assert.AreEqual(hp,combat.PlayerHP);
    Assert.AreEqual(mp,combat.PlayerMP);
   }
  }
 }
}
#endif

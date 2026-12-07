#if UNITY_EDITOR
using System.Collections;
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
    public sealed class Map01GameplayIntegrationTests
    {
        ArenaMockZoneManager zones;BambooProbeMotor motor;BambooProbeCombatSession combat;
        ArenaEconomySession economy;WorldInteractableSession world;QuestSession quests;ArenaUiRouter ui;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/CombatArena.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;yield return new WaitForFixedUpdate();
            zones=Object.FindAnyObjectByType<ArenaMockZoneManager>();motor=Object.FindAnyObjectByType<BambooProbeMotor>();
            combat=motor.GetComponent<BambooProbeCombatSession>();economy=motor.GetComponent<ArenaEconomySession>();
            world=motor.GetComponent<WorldInteractableSession>();quests=motor.GetComponent<QuestSession>();ui=Object.FindAnyObjectByType<ArenaUiRouter>();
            // Deterministic gameplay-service fixture, not a physical-key test.
            motor.GetComponent<BambooProbeInput>().enabled=false;
        }
        [Test] public void BootUsesApprovedMapAndOriginalServicesWithoutReviewRig()
        {
            Assert.AreEqual("mock_vankhe",zones.CurrentZoneId);Assert.AreEqual(9,zones.Zones.Count);
            var zone=zones.FindZone("mock_vankhe");Assert.AreEqual("MapRoot_MockVanKhe",zone.mapRoot.name);
            Assert.AreEqual(25,zone.mapRoot.GetComponentsInChildren<Collider2D>(true).Length);
            Assert.AreEqual(63,zone.cameraBounds.bounds.size.x,.001f);Assert.AreEqual(18,zone.cameraBounds.bounds.size.y,.001f);
            Assert.AreEqual(new Vector2(32.25f,6.75f),zone.defaultEntryPos);Assert.AreEqual(0,zone.mobs.Length);
            Assert.AreEqual(5,zone.npcPlacements.Length);Assert.IsNull(Object.FindAnyObjectByType<MapPhysicsReviewRig>());
            Assert.IsNull(Object.FindAnyObjectByType<MapNpcSpatialReview>());Assert.IsNotNull(ui);Assert.IsNotNull(quests);
            Assert.IsNotNull(motor.GetComponent<BambooProbeDebugTools>());Assert.IsFalse(zones.DevUnlockAllExits);
            Assert.AreEqual(32.25f,motor.Position.x,.02f);Assert.AreEqual(6.765f,motor.Position.y,.03f);
        }
        [UnityTest] public IEnumerator ExistingNpcMenusAndQ1RemainAvailable()
        {
            foreach(var p in zones.FindZone("mock_vankhe").npcPlacements)
            {
                Assert.IsTrue(motor.PlaceOnGround(p.position+Vector2.right*.8f));yield return new WaitForFixedUpdate();
                Assert.IsTrue(economy.IsWithinNpcRange(p.npcId));ui.OpenNpcDialogue(p.npcId);yield return null;
                Assert.AreEqual(ArenaModalKind.NpcDialogue,ui.TopModal);ui.CloseAllModals();
            }
            var lam=zones.FindZone("mock_vankhe").npcPlacements.Single(p=>p.npcId==NpcId.LamBa);
            Assert.IsTrue(motor.PlaceOnGround(lam.position+Vector2.right*.8f));yield return new WaitForFixedUpdate();
            var option=quests.GetNpcMenuOptions(NpcId.LamBa).FirstOrDefault(o=>o.Kind==QuestNpcMenuOptionKind.AcceptQuest&&o.QuestId=="Q1");
            Assert.AreEqual("Q1",option.QuestId,"Fresh game must offer Q1 through the real quest session");
            var result=quests.ExecuteNpcQuestOption(option,NpcId.LamBa);Assert.IsTrue(result.ok,result.message);
            Assert.IsTrue(quests.Machine.IsQuestActive("Q1"));
        }
        [UnityTest] public IEnumerator RealEdgeExitValidationPreservesStateAndReturnArrivalsDoNotBounce()
        {
            Assert.IsFalse(zones.DevUnlockAllExits);int hp=combat.PlayerHP,mp=combat.PlayerMP,level=combat.PlayerLevel;long gold=economy.Gold;
            var bag=economy.Bag;var equipment=economy.Equipped;var questMachine=quests.Machine;
            foreach(var pair in new[]{new[]{"exit_vk_to_ttv","mock_thanhtrucvien","exit_ttv_to_vk"},new[]{"exit_vk_to_shn","mock_suonghoa","exit_shn_to_vk"}})
            {
                var outward=world.Anchors.Single(a=>a.id==pair[0]);
                Assert.IsFalse(outward.devForceUnlocked);Assert.IsTrue(motor.PlaceOnGround(outward.anchor.position));
                string message;Assert.IsTrue(world.TryInteract(pair[0],out message),message);yield return null;
                Assert.AreEqual(pair[1],zones.CurrentZoneId);
                var back=world.Anchors.Single(a=>a.id==pair[2]);
                Assert.IsTrue(motor.PlaceOnGround(back.anchor.position));
                Assert.IsTrue(world.TryInteract(pair[2],out message),message);yield return new WaitForSeconds(1.1f);
                Assert.AreEqual("mock_vankhe",zones.CurrentZoneId,"Safe arrival must not re-enter the exit");
                Assert.AreEqual(back.destinationPos.x,motor.Position.x,.03f);Assert.AreEqual(back.destinationPos.y,motor.Position.y,.04f);
                Assert.AreEqual(hp,combat.PlayerHP);Assert.AreEqual(mp,combat.PlayerMP);Assert.AreEqual(level,combat.PlayerLevel);Assert.AreEqual(gold,economy.Gold);
                Assert.AreSame(bag,economy.Bag);Assert.AreSame(equipment,economy.Equipped);Assert.AreSame(questMachine,quests.Machine);
            }
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(32.25f,6.75f)));string safeMessage;
            Assert.IsTrue(world.TryInteract("anchor_vankhe",out safeMessage),safeMessage);
            Assert.AreEqual("anchor_vankhe",world.BoundSafeAnchorId);Assert.AreEqual(new Vector2(32.25f,6.75f),world.BoundSafePosition);
        }
    }
}
#endif

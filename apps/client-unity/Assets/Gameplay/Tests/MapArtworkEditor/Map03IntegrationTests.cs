using System.Linq;
using HuyenLo.MapArtwork.Editor;
using NUnit.Framework;
namespace HuyenLo.MapArtwork.Tests
{
    public sealed class Map03IntegrationTests
    {
        [Test] public void ExistingTwentyFiveActorSlotsAndPortalPoliciesArePreserved()
        {
            var d=GameplayMapAuthoring.LoadSpatial(GameplayMapAuthoring.FindSource("mock_suonghoa"));
            Assert.AreEqual(25,d.mobs.Length);Assert.AreEqual(14,d.mobs.Count(m=>m.expectedDefinitionId=="arena-53"));Assert.AreEqual(11,d.mobs.Count(m=>m.expectedDefinitionId=="arena-178"));
            CollectionAssert.AreEqual(Enumerable.Range(0,25),d.mobs.Select(m=>m.slot));Assert.AreEqual(0,d.npcs.Length);Assert.AreEqual(0,d.props.Length);
            foreach(var m in d.mobs){Assert.GreaterOrEqual(m.local[0],m.walkLocal[0]);Assert.LessOrEqual(m.local[0],m.walkLocal[1]);Assert.AreEqual(m.expectedDefinitionId=="arena-53"?2:4,m.expectedLevel);}
            Assert.AreEqual(1,d.exits.Single(e=>e.id=="exit_shn_to_vk").requiredLevel);
            var east=d.exits.Single(e=>e.id=="exit_shn_to_tal");Assert.AreEqual(5,east.requiredLevel);Assert.AreEqual("Q6",east.requiredQuestId);
            Assert.AreEqual(3,d.spawn.local[0]);Assert.AreEqual(4.5f,d.spawn.local[1]);
        }
        [Test] public void SharedReplacementIsRepeatableAndPreservesOtherZonesAndCameras()
        {StringAssert.StartsWith("PASS:",Map03IntegrationBuilder.VerifyIsolatedReplacement());}
    }
}

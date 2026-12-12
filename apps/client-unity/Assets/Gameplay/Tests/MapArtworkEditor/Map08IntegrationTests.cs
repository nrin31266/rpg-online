using HuyenLo.MapArtwork.Editor;
using NUnit.Framework;
namespace HuyenLo.MapArtwork.Tests
{
 public sealed class Map08IntegrationTests
 {
  [Test] public void IsolatedReplacementKeepsEveryOtherZoneCameraAndOriginalPolicy()
  {StringAssert.StartsWith("PASS",Map08IntegrationBuilder.VerifyIsolatedReplacement());}
  [Test] public void AllEightTargetMapsSelectApprovedSourcesAndSandboxKeepsDefault()
  {Assert.AreEqual(8,GameplayMapAuthoring.LoadSources().zones.Length);Assert.IsNull(GameplayMapAuthoring.FindSource("zone_sandbox"));Assert.AreEqual("luan-vo-dai-approved-v1",GameplayMapAuthoring.FindSource("mock_luanvodai").artworkVersion);}
 }
}

using NUnit.Framework;
using HuyenLo.MapArtwork.Editor;
namespace HuyenLo.MapArtwork.Tests
{
    public sealed class Map05IntegrationTests
    {
        [Test] public void ReplacementPreservesAllOriginalActorsAndOtherZonesTwice()
        {StringAssert.StartsWith("PASS",Map05IntegrationBuilder.VerifyIsolatedReplacement());}
    }
}

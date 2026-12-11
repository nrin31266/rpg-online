using HuyenLo.MapArtwork.Editor;
using NUnit.Framework;
namespace HuyenLo.MapArtwork.Tests
{
    public sealed class Map06IntegrationTests
    {
        [Test] public void ReplacementPreservesAllOriginalActorsAndOtherZonesTwice()
        {StringAssert.StartsWith("PASS",Map06IntegrationBuilder.VerifyIsolatedReplacement());}
    }
}

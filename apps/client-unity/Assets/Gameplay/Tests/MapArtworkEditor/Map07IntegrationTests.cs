using HuyenLo.MapArtwork.Editor;
using NUnit.Framework;
namespace HuyenLo.MapArtwork.Tests
{
    public sealed class Map07IntegrationTests
    {
        [Test] public void ReplacementPreservesAllOriginalActorsAndOtherZonesTwice()
        {StringAssert.StartsWith("PASS",Map07IntegrationBuilder.VerifyIsolatedReplacement());}
    }
}

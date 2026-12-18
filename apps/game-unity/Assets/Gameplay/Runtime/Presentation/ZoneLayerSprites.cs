using UnityEngine;

namespace HuyenLo.Probes.Presentation
{
    // Temporary build assets reference the original sprites in renderer order.
    public sealed class ZoneLayerSprites : ScriptableObject
    {
        public Sprite[] sprites;
        public static string ResourcePath(string zoneId) => "HuyenLoLayers/" + zoneId;
    }
}

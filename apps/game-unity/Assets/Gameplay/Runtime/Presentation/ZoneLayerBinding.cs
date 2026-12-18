using UnityEngine;

namespace HuyenLo.Probes.Presentation
{
    // Only the built CombatArena contains these bindings. Network map scenes load their own art.
    [DisallowMultipleComponent]
    public sealed class ZoneLayerBinding : MonoBehaviour
    {
        public string zoneId;
        public SpriteRenderer[] layers;

        void OnEnable()
        {
            var set = Resources.Load<ZoneLayerSprites>(ZoneLayerSprites.ResourcePath(zoneId));
            if (!set || set.sprites.Length != layers.Length)
            {
                Debug.LogError($"Missing layer sprites for {zoneId}", this);
                return;
            }
            for (int i = 0; i < layers.Length; ++i) layers[i].sprite = set.sprites[i];
#if HUYENLO_SMOKE
            Debug.Log($"MAP_LAYERS zone={zoneId} count={layers.Length}");
#endif
        }

        void OnDisable()
        {
            foreach (var layer in layers)
                if (layer) layer.sprite = null;
            if (gameObject.scene.isLoaded && !Application.exitCancellationToken.IsCancellationRequested)
                Resources.UnloadUnusedAssets();
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    /// <summary>
    /// Reusable animated 4-layer UI character portrait widget shared by Start Menu (Create/Select),
    /// Inventory character card, and Player Inspect modal.
    /// </summary>
    public sealed class PlayerPortraitPreview
    {
        private readonly Image previewWeapon;
        private readonly Image previewBody;
        private readonly Image previewHead;
        private readonly Image previewFront;
        private readonly float pixelScale;
        private readonly Vector2 feetAnchor;

        private BambooProbeVisual sourceVisual;
        private int outfitIndex;
        private int headIndex;
        private bool useBow;
        private bool hasWeapon;
        private int lastPose = -1;

        private PlayerPortraitPreview(
            Image weapon, Image body, Image head, Image front,
            float pxScale, Vector2 feetOffset)
        {
            previewWeapon = weapon;
            previewBody = body;
            previewHead = head;
            previewFront = front;
            pixelScale = pxScale;
            feetAnchor = feetOffset;
        }

        public static PlayerPortraitPreview Create(Transform parent, float pixelScale, Vector2 feetAnchor)
        {
            Image MakeLayer(string layerName)
            {
                var im = ArenaUiStyle.CreateRect(layerName, parent).gameObject.AddComponent<Image>();
                im.preserveAspect = false;
                im.raycastTarget = false;
                return im;
            }

            return new PlayerPortraitPreview(
                MakeLayer("Weapon"),
                MakeLayer("Body"),
                MakeLayer("Head"),
                MakeLayer("Front"),
                pixelScale,
                feetAnchor);
        }

        public void Bind(BambooProbeVisual visual, int outfitIdx, int headIdx, bool bow, bool armed, float elapsedTime = 0f)
        {
            sourceVisual = visual;
            outfitIndex = outfitIdx;
            headIndex = headIdx;
            useBow = bow;
            hasWeapon = armed;
            lastPose = -1;
            Render(BambooProbeVisual.IdlePoseAt(elapsedTime));
        }

        public void Tick(float elapsedTime)
        {
            if (sourceVisual == null) return;
            int pose = BambooProbeVisual.IdlePoseAt(elapsedTime);
            if (pose != lastPose)
                Render(pose);
        }

        public void Render(int idlePose)
        {
            if (sourceVisual == null || sourceVisual.Appearances == null) return;
            lastPose = idlePose;
            sourceVisual.GetIdlePreviewLayout(outfitIndex, headIndex, useBow, hasWeapon,
                out var bodyL, out var headL, out var weaponL, out var frontL, idlePose);

            ApplyLayer(previewWeapon, weaponL);
            ApplyLayer(previewBody, bodyL);
            ApplyLayer(previewHead, headL);
            ApplyLayer(previewFront, frontL);
        }

        private void ApplyLayer(Image img, BambooProbeVisual.PreviewLayer layer)
        {
            if (img == null) return;
            bool active = layer.sprite != null;
            img.enabled = active;
            img.sprite = active ? layer.sprite : null;
            if (!active) return;

            var sp = layer.sprite;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(sp.pivot.x / sp.rect.width, sp.pivot.y / sp.rect.height);
            rt.sizeDelta = sp.rect.size * pixelScale;
            rt.anchoredPosition = feetAnchor + layer.localUnits * (96f * pixelScale);
            rt.localScale = layer.localScale;
            rt.localRotation = Quaternion.Euler(0f, 0f, layer.rotationZ);
        }
    }
}

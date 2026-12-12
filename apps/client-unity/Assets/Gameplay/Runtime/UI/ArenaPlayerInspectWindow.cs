using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Simulation;
using TMPro;
using UnityEngine;

namespace HuyenLo.Probes.UI
{
    /// <summary>
    /// Inspect modal for another player (ambient AI or future online player),
    /// reusing the exact same PlayerProfileCardView as the local Inventory character card.
    /// </summary>
    public sealed class ArenaPlayerInspectWindow : MonoBehaviour
    {
        private ArenaUiRouter router;
        private bool built;
        private RectTransform frameRect;
        private TMP_Text titleText;
        private PlayerProfileCardView profileCard;
        private RemotePlayerActor targetActor;
        private EquipmentSlot? selectedSlot;
        private float openedAt;

        public RemotePlayerActor InspectedActor => targetActor;

        public void Open(RemotePlayerActor actor)
        {
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            EnsureBuilt();
            targetActor = actor;
            selectedSlot = null;
            openedAt = Time.unscaledTime;
            Refresh();
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            var theme = router != null ? router.Theme : null;

            var bg = ArenaUiStyle.CreateSlicedImage("InspectFrame", transform, theme != null ? theme.panel : null, 1f);
            frameRect = bg.rectTransform;
            frameRect.anchorMin = frameRect.anchorMax = new Vector2(0.5f, 0.5f);
            frameRect.pivot = new Vector2(0.5f, 0.5f);
            frameRect.sizeDelta = new Vector2(316f, 492f);

            var banner = ArenaUiStyle.CreateSlicedImage("Banner", frameRect, theme != null ? theme.banner : null, 1f);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            banner.rectTransform.anchoredPosition = new Vector2(0f, -4f);
            banner.rectTransform.sizeDelta = new Vector2(244f, 36f);
            titleText = ArenaUiStyle.CreateText("InspectTitle", banner.transform, theme, "Thông Tin Nhân Vật", 16f,
                ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, title: true, outlined: true);
            ArenaUiStyle.Stretch(titleText.rectTransform, 14f, 4f, 14f, 4f);

            var cardHost = ArenaUiStyle.CreateRect("ProfileCardHost", frameRect);
            ArenaUiStyle.Stretch(cardHost, 18f, 20f, 18f, 38f);
            profileCard = PlayerProfileCardView.Build(cardHost, theme, OnGearSlotClicked);

            var cmds = ArenaUiStyle.CreateWindowCommands(frameRect);
            ArenaUiStyle.CreateWindowCommand("CloseInspectBtn", cmds, theme, "Đóng [2]", 122f, true, () => router?.CloseTopModal());
        }

        private void OnGearSlotClicked(EquipmentSlot slot)
        {
            selectedSlot = selectedSlot == slot ? null : slot;
            Refresh();
            if (targetActor == null || router == null || !targetActor.gear.TryGetValue(slot, out var inst) || inst == null)
                return;
            var def = router.Economy?.Catalog?.Get(inst.templateId);
            if (def == null) return;
            string enh = inst.enhanceLevel > 0 ? $" +{inst.enhanceLevel}" : "";
            router.ShowToast(true, $"<b>{def.displayName}{enh}</b> ({EquipmentStatEvaluator.SlotDisplayName(slot)})", ToastCategory.System);
        }

        private void Refresh()
        {
            if (targetActor == null) return;
            if (titleText != null)
                titleText.text = "Thông Tin Nhân Vật";

            var visual = router?.Combat != null ? router.Combat.GetComponent<BambooProbeVisual>() : null;
            var catalog = router?.Economy?.Catalog;
            var snapshot = targetActor.ToProfileSnapshot();
            profileCard?.Bind(snapshot, router?.Theme, catalog, visual, selectedSlot, Time.unscaledTime - openedAt);
        }

        private void Update()
        {
            if (!built || !gameObject.activeInHierarchy || targetActor == null) return;
            profileCard?.TickPreview(Time.unscaledTime - openedAt);
        }
    }
}

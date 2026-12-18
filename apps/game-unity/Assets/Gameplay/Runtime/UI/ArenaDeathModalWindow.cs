using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public sealed class ArenaDeathModalWindow : MonoBehaviour
    {
        [SerializeField] private ArenaUiRouter router;
        private bool built;
        private RectTransform dialogueFrameRect;
        private GameObject observeChipObject;
        private Button reviveHereBtn;
        private Button returnBtn;
        private Button observeBtn;
        private TMP_Text reviveLabel;

        ArenaUiTheme onlineTheme;
        int onlineScrolls;
        System.Action revive, village, observe, reopen;

        public void OpenOnline(ArenaUiTheme theme, int scrolls, System.Action useScroll,
            System.Action returnHome, System.Action watch, System.Action show)
        {
            onlineTheme = theme;
            onlineScrolls = scrolls;
            revive = useScroll;
            village = returnHome;
            observe = watch;
            reopen = show;
            Open(false);
        }

        public void Open(bool observing)
        {
            EnsureBuilt();
            Refresh(observing);
        }

        public void SetObserving(bool observing)
        {
            EnsureBuilt();
            if (dialogueFrameRect != null) dialogueFrameRect.gameObject.SetActive(!observing);
            if (observeChipObject != null) observeChipObject.SetActive(observing);
            if (!observing) RefreshReviveLabel();
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            var theme = router != null ? router.Theme : onlineTheme;

            var bg = ArenaUiStyle.CreateSlicedImage("DialogueFrame", transform, theme != null ? theme.panel : null, 1.0f);
            dialogueFrameRect = bg.rectTransform;
            dialogueFrameRect.anchorMin = dialogueFrameRect.anchorMax = new Vector2(0.5f, 0f);
            dialogueFrameRect.pivot = new Vector2(0.5f, 0f);
            dialogueFrameRect.anchoredPosition = new Vector2(0f, 86f);
            dialogueFrameRect.sizeDelta = new Vector2(520f, 118f);

            var banner = ArenaUiStyle.CreateSlicedImage("Banner", bg.transform, theme != null ? theme.banner : null, 1.0f);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            banner.rectTransform.anchoredPosition = new Vector2(0f, -4f);
            banner.rectTransform.sizeDelta = new Vector2(230f, 34f);
            var title = ArenaUiStyle.CreateText("DeathTitle", banner.transform, theme, "Bạn đã kiệt sức", 17f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, title: true, outlined: true);
            ArenaUiStyle.Stretch(title.rectTransform, 18, 4, 18, 4);

            var buttonsRoot = ArenaUiStyle.CreateRect("DeathButtons", bg.transform);
            buttonsRoot.anchorMin = new Vector2(0f, 0f);
            buttonsRoot.anchorMax = new Vector2(1f, 0f);
            buttonsRoot.pivot = new Vector2(0.5f, 0f);
            buttonsRoot.anchoredPosition = new Vector2(0f, 16f);
            buttonsRoot.sizeDelta = new Vector2(-28f, 62f);
            var hlg = buttonsRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            reviveHereBtn = ArenaUiStyle.CreateButton("DeathAction_0", buttonsRoot, theme, "Hồi phục tại chỗ", 164f, 56f, 13.5f, () =>
            {
                if (router != null) router.ReviveAtPlaceFromDeath(); else revive?.Invoke();
            });
            reviveLabel = reviveHereBtn.GetComponentInChildren<TMP_Text>();

            returnBtn = ArenaUiStyle.CreateButton("DeathAction_1", buttonsRoot, theme, "Về nơi an toàn", 154f, 56f, 14f, () =>
            {
                if (router != null) router.ReturnToSafeSpawnFromDeath(); else village?.Invoke();
            });

            observeBtn = ArenaUiStyle.CreateButton("DeathAction_2", buttonsRoot, theme, "Quan sát", 132f, 56f, 14f, () =>
            {
                if (router != null) router.EnterDeathObserveMode(); else observe?.Invoke();
            });

            var buttons = new List<Button> { reviveHereBtn, returnBtn, observeBtn };
            for (int i = 0; i < buttons.Count; i++)
            {
                buttons[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = buttons[(i - 1 + buttons.Count) % buttons.Count],
                    selectOnRight = buttons[(i + 1) % buttons.Count]
                };
            }

            var observeChipBtn = ArenaUiStyle.CreateButton("ObserveReopenBtn", transform, theme, "Hồi phục [1]", 164f, 38f, 13.5f, () =>
            {
                if (router != null) router.ReopenDeathModalFromObserve(); else reopen?.Invoke();
            });
            var chipRect = (RectTransform)observeChipBtn.transform;
            chipRect.anchorMin = chipRect.anchorMax = new Vector2(0.5f, 0f);
            chipRect.pivot = new Vector2(0.5f, 0f);
            chipRect.anchoredPosition = new Vector2(0f, 52f);
            observeChipObject = observeChipBtn.gameObject;
            observeChipObject.SetActive(false);
        }

        public void Refresh(bool observing)
        {
            EnsureBuilt();
            RefreshReviveLabel();
            SetObserving(observing);
        }

        private void RefreshReviveLabel()
        {
            if (reviveHereBtn != null)
            {
                bool inPractice = router != null && router.Combat != null && router.Combat.InPractice;
                reviveHereBtn.gameObject.SetActive(!inPractice);
            }
            if (reviveLabel == null) return;
            int scrolls = router != null && router.Economy != null ? router.Economy.CountItem("util_hoi_sinh_phu") : onlineScrolls;
            reviveLabel.text = $"Hồi phục tại chỗ\n<size=11>(Phù ×{scrolls})</size>";
            reviveLabel.color = scrolls > 0 ? ArenaUiStyle.TextLight : ArenaUiStyle.TextMuted;
        }
    }
}

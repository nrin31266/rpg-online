using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static HuyenLo.Probes.BambooProbeInput;

namespace HuyenLo.Probes.UI
{
    // Only the serialized visuals survive admission. This component remains
    // disabled so its offline lifecycle, QuestSession and auto-input never run.
    public sealed partial class ArenaHudView
    {
        CanvasGroup onlineHudGroup;
        CanvasGroup[] onlinePeripheralHud;

        public void SetOnlineWindow(bool open)
        {
            if (!onlineHudGroup || onlineHudGroup.blocksRaycasts != open) return;
            onlineHudGroup.blocksRaycasts = !open;
            foreach (var group in onlinePeripheralHud)
                if (group) group.alpha = open ? 0 : 1;
        }

        public RectTransform TrackerCard => (RectTransform)questTrackerRoot.transform;

        public void SetOnlineTracker(string body)
        {
            if (lastTrackerBody == body) return;
            lastTrackerBody = body;
            questTrackerBodyText.text = body;
            ResizeQuestTrackerCard();
        }

        public RectTransform MiniFrame => localMapFrame ? (RectTransform)localMapFrame.transform : null;
        public ArenaTravelChart MiniChart => miniMap;

        public void BindOnline(ArenaUiTheme theme, string zoneName, bool duel, bool canHunt, System.Action<Shortcut> open,
            System.Action diagnostics, System.Action<int> cast, System.Action<int> use)
        {
            enabled = false;
            router = null;
            if (!TryGetComponent(out onlineHudGroup)) onlineHudGroup = gameObject.AddComponent<CanvasGroup>();
            PlaceMapInfoAfterQuest();
            foreach (var title in mapInfoRoot.GetComponentsInChildren<TMP_Text>(true))
                if (title.name == "Title") title.text = zoneName;
            var ownCanvas = GetComponent<Canvas>();
            if (ownCanvas) ownCanvas.overrideSorting = false;
            foreach (var b in GetComponentsInChildren<Button>(true))
                b.onClick = new Button.ButtonClickedEvent();
            EnsureDevDockButton();
            if (!transform.Find("LocalMapFrame"))
                BuildTravelControls(theme, () => open(Shortcut.Atlas), () => open(Shortcut.Hunt));
            utilBagBtn.onClick.AddListener(() => open(Shortcut.Gear));
            utilMenuBtn.onClick.AddListener(() => open(Shortcut.None));
            utilChatBtn.onClick.AddListener(() => open(Shortcut.Chat));
            utilSettingsBtn.onClick.AddListener(() => open(Shortcut.Settings));
            utilDevBtn.onClick.AddListener(() => diagnostics());
            var map = utilChatBtn.transform.parent.Find("UtilMap");
            if (map)
            {
                var button = map.GetComponent<Button>();
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(() => open(Shortcut.Atlas));
            }
            questTrackerToggleBtn.onClick.AddListener(() =>
            {
                ToggleQuestTrackerExpanded();
                if (questTrackerPinIcon) questTrackerPinIcon.sprite = trackerExpanded ? theme.trackerPinOn : theme.trackerPinOff;
            });
            trackerExpanded = true;
            lastTrackerBody = null;
            questTrackerRoot.SetActive(!duel);
            questTrackerBodyText.fontSize = 14.5f;
            questTrackerBodyText.color = new Color(1f, .96f, .87f);
            questTrackerBodyText.text = "";
            questTrackerBodyText.gameObject.SetActive(true);
            targetRoot.SetActive(false);
            mapInfoRoot.SetActive(false);
            if (foodBuffRoot) foodBuffRoot.SetActive(false);
            SetBottomHudVisible(true);
            if (feedbackText) feedbackText.enabled = false;
            var local = transform.Find("LocalMapFrame");
            if (local)
            {
                localMapFrame = local.gameObject;
                localMapFrame.SetActive(true);
                miniMap = local.GetComponentInChildren<ArenaTravelChart>(true);
                local.Find("MiniMapTitle").GetComponent<TMP_Text>().text = zoneName;
            }
            CanvasGroup Peripheral(Transform t)
            {
                if (!t) return null;
                return t.TryGetComponent(out CanvasGroup group) ? group : t.gameObject.AddComponent<CanvasGroup>();
            }
            onlinePeripheralHud = new[] { Peripheral(local), Peripheral(executeButton.transform.parent),
                Peripheral(quickHp.button.transform.parent), Peripheral(selectedSkillPillText.transform.parent) };
            var hunt = transform.Find("AutoHunt");
            if (hunt)
            {
                huntButton = hunt.GetComponent<Button>();
                huntButton.gameObject.SetActive(canHunt);
                huntButton.onClick = new Button.ButtonClickedEvent();
                huntButton.onClick.AddListener(() => open(Shortcut.Hunt));
                huntLabel = hunt.GetComponentInChildren<TMP_Text>(true);
            }
            var status = transform.Find("AutoStatusPill");
            if (status)
            {
                autoStatusPill = status.gameObject;
                autoStatusText = status.GetComponentInChildren<TMP_Text>(true);
                autoStatusPill.SetActive(false);
            }
            for (int i = 0; i < skillSlots.Length; i++)
            {
                int index = i;
                skillSlots[i].button.onClick.AddListener(() => cast(index));
            }
            executeButton.onClick.AddListener(() => cast(-1));
            if (executeButtonText) executeButtonText.text = "Đánh [E]";
            if (autoButton)
            {
                autoButton.gameObject.SetActive(!duel);
                autoButton.onClick.AddListener(() => cast(-2));
            }
            quickHp.button.onClick.AddListener(() => use(0));
            quickMp.button.onClick.AddListener(() => use(1));
            quickFood.button.onClick.AddListener(() => use(2));
            quickFood.button.gameObject.SetActive(!duel);
            if (quickFood.keyText) quickFood.keyText.text = "R";
        }

        public void PresentOnlineFocus(ArenaUiTheme theme, string label, string mode = "", string action = "",
            bool pinned = false, int hp = 0, int max = 0, int effects = 0, bool ice = false)
        {
            bool show = !string.IsNullOrEmpty(label);
            if (targetRoot.activeSelf != show) targetRoot.SetActive(show);
            if (!show) return;
            bool health = max > 0;
            bool resize = targetNameText.text != label || targetModeText.text != mode ||
                targetStatusText.text != action || targetHpBarRoot.activeSelf != health;
            if (resize)
            {
                targetHpBarRoot.SetActive(health);
                targetNameText.text = label;
                targetNameText.color = ArenaUiStyle.TextLight;
                targetModeText.text = mode;
                targetStatusText.text = action;
                ResizeTargetFrame(health);
            }
            targetFocusIcon.sprite = pinned && theme.focusPinned ? theme.focusPinned : theme.focusAuto;
            var icon = (effects & 2) != 0 ? theme.statusFreeze : (effects & 4) != 0 ? theme.statusSlow :
                (effects & 1) != 0 ? theme.statusBurn : null;
            targetStatusIcon.enabled = icon != null;
            if (icon) targetStatusIcon.sprite = icon;
            if (!health) return;
            targetHpFill.sprite = ice ? (theme.meterMobIce ? theme.meterMobIce : theme.meterMp) :
                (theme.meterMobFire ? theme.meterMobFire : theme.meterHp);
            targetHpFill.fillAmount = Mathf.Clamp01((float)hp / max);
            if (lastTargetHp != hp || lastTargetMaxHp != max)
            {
                lastTargetHp = hp;
                lastTargetMaxHp = max;
                targetHpText.text = $"{hp} / {max}";
            }
        }

        public void PresentMapCount(string text)
        {
            if (mapInfoRoot.activeSelf != (text != null)) mapInfoRoot.SetActive(text != null);
            if (text != null) mapInfoBodyText.text = text;
        }

        public void PresentOnlineAuto(AttackMode mode, bool hunting, string species, bool rare)
        {
            if (autoStatusPill)
            {
                if (autoStatusPill.activeSelf != hunting) autoStatusPill.SetActive(hunting);
                if (hunting && (!lastHuntPillActive || lastHuntSpecies != species || lastHuntLinhActive != rare))
                    autoStatusText.text = "Auto · " + (species ?? "Tất cả quái") + (rare ? " · Linh Biến" : "");
                lastHuntPillActive = hunting;
                lastHuntSpecies = species;
                lastHuntLinhActive = rare;
            }
            if (lastAutoMode == mode) return;
            lastAutoMode = mode;
            executeButtonText.text = mode == AttackMode.Manual ? "Đánh [E]" : "Dừng [E]";
            if (autoModeText)
            {
                autoModeText.text = mode switch { AttackMode.Stationary => "Tự: Chỗ", AttackMode.Approach => "Tự: Sát", _ => "Tự [T]" };
                autoModeText.color = mode == AttackMode.Manual ? ArenaUiStyle.TextMuted : ArenaUiStyle.TextGold;
            }
        }

        public void PresentQuick(int slot, int count, Sprite icon, float remaining)
        {
            var item = slot == 0 ? quickHp : slot == 1 ? quickMp : quickFood;
            UpdateQuickVisual(item, count, icon, remaining, slot == 2 ? 1800f : ArenaEconomySession.PotionCooldownSeconds);
        }

        public void PresentSkills(ArenaUiTheme theme, int cls, bool armed, int learned, int mp, int selected,
            float[] ready, float now, bool hunting)
        {
            if (lastPlayerClass != cls)
            {
                lastPlayerClass = cls;
                if (classBadge) classBadge.sprite = cls == 2 ? theme.classBow : theme.classSword;
                if (classLabel) classLabel.text = cls == 0 ? "Tân Lữ" : cls == 1 ? "Kiếm" : "Cung";
            }
            if (lastSelectedSkill != selected && (uint)selected < BambooProbeCombatSession.Skills.Length)
            {
                lastSelectedSkill = selected;
                var spec = BambooProbeCombatSession.Skills[selected];
                if (selectedSkillPillText) selectedSkillPillText.text = $"{SkillNames[selected]} · {spec.mp} Linh lực · {spec.cooldown:0.#}s";
            }
            for (int slot = 0; slot < skillSlots.Length; slot++)
            {
                int index = cls == 0 ? (slot == 0 ? 0 : -1) : (cls == 1 ? 1 : 4) + slot;
                bool valid = (uint)index < ready.Length;
                float cd = valid ? Mathf.Max(0, ready[index] - now) : 0;
                var skill = BambooProbeCombatSession.Skills[valid ? index : 0];
                PresentSkillSlot(skillSlots[slot], slot, index, valid, valid && (learned & (1 << index)) != 0,
                    valid && selected == index, cd, Mathf.Max(.01f, skill.cooldown), !valid || mp >= skill.mp,
                    armed, Mathf.CeilToInt(cd * 10), theme);
            }
            if (huntLabel && hunting != lastHunting)
            {
                lastHunting = hunting;
                huntLabel.color = hunting ? ArenaUiStyle.TextGreen : ArenaUiStyle.TextGold;
                huntLabel.text = hunting ? "Dừng [G]" : "Auto [G]";
            }
        }
    }
}

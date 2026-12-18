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
            var ownCanvas = GetComponent<Canvas>();
            if (ownCanvas) ownCanvas.overrideSorting = false;
            foreach (var b in GetComponentsInChildren<Button>(true))
                b.onClick = new Button.ButtonClickedEvent();
            EnsureDevDockButton();
            if (!transform.Find("LocalMapFrame"))
                BuildTravelControls(theme, () => open(Shortcut.Atlas), () => open(Shortcut.Hunt));
            utilBagBtn.onClick.AddListener(() => open(Shortcut.Gear));
            utilMenuBtn.onClick.AddListener(() => open(Shortcut.Settings));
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
            questTrackerToggleBtn.onClick.AddListener(() => open(Shortcut.Quest));
            trackerExpanded = true;
            lastTrackerBody = null;
            questTrackerRoot.SetActive(!duel);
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
            if (status) status.gameObject.SetActive(false);
            for (int i = 0; i < skillSlots.Length; i++)
            {
                int index = i;
                skillSlots[i].button.onClick.AddListener(() => cast(index));
            }
            executeButton.onClick.AddListener(() => cast(-1));
            if (executeButtonText) executeButtonText.text = "Đánh [E]";
            if (autoButton) autoButton.gameObject.SetActive(false);
            quickHp.button.onClick.AddListener(() => use(0));
            quickMp.button.onClick.AddListener(() => use(1));
            quickFood.button.onClick.AddListener(() => use(2));
            quickFood.button.gameObject.SetActive(!duel);
            if (quickFood.keyText) quickFood.keyText.text = "R";
        }

        public void PresentNpc(string label, ArenaUiTheme theme)
        {
            if (targetRoot.activeSelf == (label != null) && (label == null || targetNameText.text == label)) return;
            targetRoot.SetActive(label != null);
            if (label == null) return;
            targetHpBarRoot.SetActive(false);
            targetNameText.text = label;
            targetNameText.color = ArenaUiStyle.TextLight;
            targetFocusIcon.sprite = theme.focusAuto;
            targetModeText.text = "NPC";
            targetStatusIcon.enabled = false;
            targetStatusText.text = "[E] Tương tác";
            ResizeTargetFrame(false);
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
                huntLabel.text = hunting ? "Dừng [G]" : "Auto [G]";
            }
        }
    }
}

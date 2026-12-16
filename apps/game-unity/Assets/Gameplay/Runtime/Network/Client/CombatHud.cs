using System;
using System.Collections.Generic;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Combat = HuyenLo.Probes.BambooProbeCombatSession;
using static HuyenLo.Probes.UI.ArenaUiStyle;

namespace HuyenLo.Probes.Network
{
    public sealed partial class FishNetRuntimeBridge
    {
        sealed partial class CombatView
        {
            readonly List<(TMP_Text label, Vector2 origin, float born)> popups = new();
            readonly float[] ready = new float[7];
            readonly Button[] actions = new Button[7];
            readonly TMP_Text[] labels = new TMP_Text[7];
            readonly RectTransform[] hazards = new RectTransform[3];
            static readonly string[] Patterns = { "Đòn thường", "Nham Trảo", "Địa Chấn", "Nham Thạch Rơi" };
            TMP_Text vitals, focus, warning, hunt, priorityText, speciesText, count;
            RectTransform controls, marker, hpBar, hpFill;
            BossPatternEvent pattern;
            int species = -1, skill, selected = -1, selectedLife;
            bool hunting, priority, showCount, countDirty = true;
            float locked, nextHunt, warnUntil, hintUntil;
            string hint;

            static void Place(RectTransform rect, float anchorX, float anchorY, float x, float y)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(anchorX, anchorY);
                rect.anchoredPosition = new Vector2(x, y);
            }

            TMP_Text Label(string id, int width, int height, float x, float y, float anchor, Color color)
            {
                var text = CreateText(id, controls, zone.theme, "", 15, color, TextAlignmentOptions.Center,
                    bold: true, outlined: true);
                text.raycastTarget = false;
                text.rectTransform.sizeDelta = new Vector2(width, height);
                Place(text.rectTransform, anchor, 1, x, y);
                return text;
            }

            TMP_Text ButtonText(string caption, float x, float width, Action clicked)
            {
                var b = CreateButton(caption, controls, zone.theme, caption, width, 36, 14, clicked);
                Place((RectTransform)b.transform, 0, 0, x, 30);
                return b.GetComponentInChildren<TMP_Text>();
            }

            bool Arena => zone.id == Simulation.ArenaMockZoneManager.LuanVoDaiZoneId;
            bool NoCombat => samples.Length == 0 && !Arena;
            internal void StopHunt() => Toggle(false);

            void BuildHud()
            {
                controls = CreateRect("Combat", canvas);
                controls.SetAsFirstSibling();
                Stretch(controls);
                vitals = Label("Vitals", 320, 58, 165, -33, 0, Color.white);
                focus = Label("Target", 340, 54, 0, -32, .5f, TextGold);
                warning = Label("Warning", 460, 38, 0, -76, .5f, new Color(1, .52f, .3f));
                count = Label("MapInfo", 250, 140, -130, -78, 1, Color.white);
                marker = Label("Focus", 40, 25, 0, 0, .5f, TextGold).rectTransform;
                marker.GetComponent<TMP_Text>().text = "▼";
                var track = CreateSlicedImage("TargetHP", controls, null);
                track.color = new Color(.1f, .05f, .06f, .85f);
                track.raycastTarget = false;
                hpBar = track.rectTransform;
                hpBar.sizeDelta = new Vector2(230, 8);
                Place(hpBar, .5f, 1, 0, -54);
                var fill = CreateSlicedImage("Value", hpBar, null);
                fill.raycastTarget = false;
                fill.color = new Color(.9f, .25f, .18f);
                hpFill = fill.rectTransform;
                Stretch(hpFill, 1, 1, 1, 1);
                hpFill.pivot = new Vector2(0, .5f);
                if (NoCombat) return;
                for (int i = 0; i < hazards.Length; i++)
                {
                    var h = CreateSlicedImage("Danger", controls, null);
                    h.color = new Color(1, .12f, 0, .38f);
                    h.raycastTarget = false;
                    hazards[i] = h.rectTransform;
                    hazards[i].gameObject.SetActive(false);
                }
                for (int i = 0; i < actions.Length; i++)
                {
                    int index = i;
                    actions[i] = CreateButton("Skill" + i, controls, zone.theme, "", 112, 42, 15, () => Manual(index));
                    labels[i] = actions[i].GetComponentInChildren<TMP_Text>();
                    actions[i].gameObject.SetActive(false);
                }
                if (Arena || !zone.species.Any(d => !d.boss && !d.dummy)) return;
                hunt = ButtonText("Tự săn [Shift+H]", 95, 166, () => Toggle(!hunting));
                speciesText = ButtonText("Mọi loài", 253, 146, CycleSpecies);
                priorityText = ButtonText("Bỏ qua Linh Biến", 409, 154, TogglePriority);
                ButtonText("Bản đồ [M]", 545, 106, () => showCount = !showCount);
            }

            bool Learned(int i) => (uint)i < 7 && (self.skills & (1 << i)) != 0;

            void RefreshHud()
            {
                vitals.text = $"Cấp {self.level}   <color=#FF9986>HP {self.hp}/{self.maxHp}</color>   <color=#91DFFF>MP {self.mp}/{self.maxMp}</color>\n" +
                    $"EXP {self.exp}    Vàng {self.gold}    Hành trình {self.journey}";
                if (NoCombat) return;
                int n = 0;
                for (int i = 6; i >= 0; i--)
                {
                    actions[i].gameObject.SetActive(Learned(i));
                    if (Learned(i)) Place((RectTransform)actions[i].transform, 1, 0, -68 - 116 * n++, 31);
                }
            }

            void Toggle(bool value)
            {
                hunting = value && hunt && self.hp > 0;
                if (hunt) hunt.text = hunting ? "Dừng [Shift+H]" : "Tự săn [Shift+H]";
            }

            void CycleSpecies()
            {
                do { species = species + 1 >= zone.species.Length ? -1 : species + 1; }
                while (species >= 0 && (zone.species[species].boss || zone.species[species].dummy));
                speciesText.text = species < 0 ? "Mọi loài" : zone.species[species].displayName;
            }

            void TogglePriority()
            {
                priority = !priority;
                priorityText.text = priority ? "Ưu tiên Linh Biến" : "Bỏ qua Linh Biến";
            }

            int Nearest(Vector2 from, float limit)
            {
                int best = -1;
                foreach (var s in samples)
                {
                    if (s.hp <= 0) continue;
                    float d = Vector2.Distance(from, s.position);
                    if (d >= limit) continue;
                    limit = d;
                    best = s.slot;
                }
                return best;
            }

            void Select(int index)
            {
                selected = index;
                selectedLife = index >= 0 ? samples[index].life : 0;
                bridge.network.ClientManager.Broadcast(new SelectFocusIntent {
                    epoch = bridge.epoch, slot = selected, life = selectedLife });
            }

            void Manual(int index)
            {
                Toggle(false);
                if (!Learned(index) || self.hp <= 0) return;
                skill = index;
                if (Arena) { bridge.economy.DuelAction(DuelOp.Cast, index); return; }
                if (selected < 0) Select(Nearest(bridge.prediction.Position, 15));
                if (selected < 0) { Hint("Không có mục tiêu"); return; }
                if (self.mp < Combat.Skills[skill].mp) { Hint("Không đủ MP"); return; }
                if (Vector2.Distance(bridge.prediction.Position, samples[selected].position) > Combat.Skills[skill].range)
                    Hint("Ngoài tầm đánh");
                bridge.network.ClientManager.Broadcast(new CastSkillIntent {
                    epoch = bridge.epoch, slot = selected, life = selectedLife, skill = skill });
            }

            void Hint(string text) { hint = text; hintUntil = Time.unscaledTime + 1; }

            internal void Input(Keyboard keys, ref MoveInputPayload input)
            {
                if (self.hp <= 0 || bridge.hud.Inspecting || NoCombat) return;
                float now = Time.unscaledTime;
                if (input.horizontal != 0 || input.jump || input.drop) Toggle(false);
                if (now < locked) input = default;
                if (keys != null)
                {
                    if (keys.shiftKey.isPressed && keys.hKey.wasPressedThisFrame) Toggle(!hunting);
                    if (keys.mKey.wasPressedThisFrame) showCount = !showCount;
                    if (keys.fKey.wasPressedThisFrame) Select(Nearest(bridge.prediction.Position, 15));
                    int first = Learned(0) ? 0 : Learned(1) ? 1 : 4;
                    if (keys.digit1Key.wasPressedThisFrame) Manual(first);
                    if (first != 0 && keys.digit2Key.wasPressedThisFrame) Manual(first + 1);
                    if (first != 0 && keys.digit3Key.wasPressedThisFrame) Manual(first + 2);
                    if (keys.aKey.isPressed && Learned(skill) && now >= ready[skill] && now >= locked && now >= nextHunt)
                    {
                        Manual(skill);
                        nextHunt = now + .16f;
                    }
                }
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
                    (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject()))
                {
                    Vector2 point = bridge.view.ScreenToWorldPoint(mouse.position.ReadValue());
                    Select(Nearest(point - Vector2.up * .65f, 1.1f));
                }
                if (!hunting || now < nextHunt || !Learned(skill) || now < ready[skill]) return;
                if (self.mp < Combat.Skills[skill].mp) { Toggle(false); Hint("Không đủ MP"); return; }
                nextHunt = now + .25f;
                bridge.network.ClientManager.Broadcast(new AutoHuntStepIntent {
                    epoch = bridge.epoch, skill = skill, priority = priority, species = species });
            }

            internal void Warn(BossPatternEvent ev)
            {
                pattern = ev;
                warnUntil = Time.unscaledTime + ev.remaining;
#if HUYENLO_SMOKE
                Debug.Log($"PATTERN id={ev.pattern} life={ev.life} duration={ev.remaining:F2}");
#endif
            }

            Vector2 Screen(Vector2 feet) => Vector2.Scale(canvas.rect.size,
                (Vector2)bridge.view.WorldToViewportPoint(feet) - Vector2.one * .5f);

            void Danger(int index, Vector2 center, float width, float height)
            {
                var h = hazards[index];
                h.gameObject.SetActive(true);
                h.anchoredPosition = Screen(center);
                h.sizeDelta = new Vector2(width, height) * canvas.rect.height / (2 * bridge.view.orthographicSize);
            }

            void DrawHud(float now)
            {
                controls.gameObject.SetActive(!bridge.hud.Inspecting);
                for (int i = popups.Count - 1; i >= 0; i--)
                {
                    var item = popups[i];
                    float age = now - item.born;
                    if (age > .82f) { Destroy(item.label.gameObject); popups.RemoveAt(i); continue; }
                    item.label.rectTransform.anchoredPosition = Screen(item.origin + Vector2.up * (1 + age));
                    item.label.alpha = Mathf.Clamp01(3 - 3.6f * age);
                }
                if (selected >= 0 && (samples[selected].life != selectedLife || samples[selected].hp <= 0)) selected = -1;
                int target = hunting ? self.focus : selected;
                bool focused = self.epoch != 0 && target >= 0 && target < samples.Length && samples[target].hp > 0;
                marker.gameObject.SetActive(focused);
                hpBar.gameObject.SetActive(focused);
                if (!focused) focus.text = !Arena && self.epoch != 0 && self.hp == 0 ? "Đã gục ngã" : "";
                if (focused)
                {
                    var m = samples[target];
                    marker.anchoredPosition = Screen(m.position + Vector2.up * 2);
                    var d = definitions[target];
                    string status = ((m.effects & 1) != 0 ? " Bỏng" : "") + ((m.effects & 2) != 0 ? " Đóng băng" : "") +
                        ((m.effects & 4) != 0 ? " Chậm" : "") + ((m.effects & 8) != 0 ? " Cuồng Mạch" : "");
                    int max = m.maxHp;
                    hpFill.localScale = new Vector3(Mathf.Clamp01((float)m.hp / Mathf.Max(1, max)), 1, 1);
                    focus.text = $"{d.displayName}{(m.linh ? " Linh Biến" : "")}   HP {m.hp}/{max}{status}";
                }
                if (NoCombat) return;
                for (int i = 0; i < labels.Length; i++)
                {
                    if (!Learned(i)) continue;
                    float wait = ready[i] - now;
                    labels[i].text = wait > 0 ? $"{wait:F1}s" : i == 0 ? "Đánh [A]" : $"[{(i - 1) % 3 + 1}] {Combat.Skills[i].mp} MP";
                    actions[i].interactable = (!Arena || bridge.economy.CanFight) && self.hp > 0 && wait <= 0;
                }
                count.gameObject.SetActive(showCount);
                if (showCount && countDirty)
                {
                    int ordinary = 0, rare = 0, bosses = 0;
                    foreach (var m in samples)
                    {
                        if (m.hp <= 0) continue;
                        var def = definitions[m.slot];
                        if (def.boss) bosses++;
                        else if (!def.dummy)
                        {
                            ordinary++;
                            if (m.linh) rare++;
                        }
                    }
                    count.text = $"Quái {ordinary} (Linh Biến {rare})\nNPC {zone.npcs.Length}   Thủ lĩnh {bosses}";
                    countDirty = false;
                }
                foreach (var h in hazards) h.gameObject.SetActive(false);
                warning.text = now < hintUntil ? hint : "";
                if (now >= warnUntil || samples[pattern.slot].life != pattern.life || samples[pattern.slot].hp <= 0) return;
                warning.text = $"{Patterns[pattern.pattern]}   {warnUntil - now:F1}s";
                if (pattern.pattern == (int)BossPattern.NhamThachRoi)
                {
                    Danger(0, pattern.rock0, 3.2f, 3.2f);
                    Danger(1, pattern.rock1, 3.2f, 3.2f);
                    Danger(2, pattern.rock2, 3.2f, 3.2f);
                }
                else if (pattern.pattern == (int)BossPattern.DiaChan)
                    Danger(0, pattern.origin + Vector2.up * .2f, 11, .7f);
                else Danger(0, pattern.origin + new Vector2(pattern.facing * 1.3f, .65f), 3.3f, 1.5f);
            }

#if HUYENLO_SMOKE
            internal void Drive(string command)
            {
                var args = command.Split(':');
                if (args[0] == "auto")
                {
                    if (priority != (args[1] == "1") && priorityText) TogglePriority();
                    skill = int.Parse(args[2]);
                    species = int.Parse(args[3]);
                    if (speciesText && species >= 0) speciesText.text = zone.species[species].displayName;
                    Toggle(true);
                }
                if (args[0] == "stop") Toggle(false);
                if (args[0] == "cast")
                {
                    int i = int.Parse(args[1]);
                    bridge.network.ClientManager.Broadcast(new CastSkillIntent {
                        epoch = bridge.epoch + int.Parse(args[4]), slot = i, skill = int.Parse(args[2]),
                        life = int.Parse(args[3]) });
                }
            }

            internal void Observe()
            {
                Debug.Log($"VITALS hp={self.hp} mp={self.mp} level={self.level} exp={self.exp} gold={self.gold} journey={self.journey} skills={self.skills}");
                foreach (var s in samples)
                    if (s.life > 0 && (s.slot < 2 || s.slot == self.focus || s.effects != 0 || s.hp == 0 ||
                        Vector2.Distance(bridge.prediction.Position, s.position) < 6))
                        Debug.Log($"MOB slot={s.slot} life={s.life} hp={s.hp} state={s.state} effects={s.effects} linh={s.linh} x={s.position.x:F2} y={s.position.y:F2} target={s.target} mob={zone.mobs[s.slot].definitionId}");
            }
#endif
        }
    }
}

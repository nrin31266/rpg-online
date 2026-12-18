using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Simulation;
using HuyenLo.Probes.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using static HuyenLo.Probes.UI.ArenaUiStyle;

namespace HuyenLo.Probes.Network
{
    public sealed partial class FishNetRuntimeBridge
    {
        // Retain sprite references only. NPC objects, offline scripts, triggers
        // and colliders must never be copied into the prediction physics scene.
        readonly Dictionary<int, (Sprite[] frames, Vector3 scale, int layer, int order, bool flip)> villagers = new();
        void RememberNpcs(BambooProbeArena.Npc[] npcs)
        {
            for (int i = 0; i < npcs.Length; i++)
            {
                var npc = npcs[i];
                if (npc?.view == null || npc.frames == null || npc.frames.Length == 0) continue;
                villagers[i] = (npc.frames, npc.view.transform.lossyScale, npc.view.sortingLayerID,
                    npc.view.sortingOrder, npc.view.flipX);
            }
        }

        sealed partial class EconomyHud
        {
            readonly List<(SpriteRenderer view, Sprite[] frames)> actors = new();
            readonly Dictionary<int, TMP_Text> names = new();
            int lastPose = -1;
            RectTransform dialogue;
            string questSpeech;
            uint speechRequest;
            int speechNpc;
            TMP_Text speech;
            float speechEnds;
            Vector2 speaker;

            void Speak(int id, string line)
            {
                if (string.IsNullOrEmpty(line) || !names.TryGetValue(id, out var label)) return;
                if (!speech) speech = ArenaWorldHudOverlay.CreateNpcSpeech(label.transform, Zone.theme);
                var bubble = (RectTransform)speech.transform.parent;
                bubble.SetParent(label.transform, false);
                bubble.anchoredPosition = Vector2.up * 27;
                bubble.gameObject.SetActive(true);
                ArenaWorldHudOverlay.MeasureNpcSpeech(speech, HighlightForLightParchment(line), line.Length, canvas);
                bubble.localScale = Vector3.one * .85f;
                speaker = shops.Find(n => n.npc == id).point;
                speechEnds = Time.unscaledTime + Mathf.Clamp(8.5f + line.Length * .035f, 8.5f, 14f);
            }

            void CreateVillagers()
            {
                foreach (var npc in Zone.npcs)
                {
                    int id = (int)npc.npcId;
                    if (id < 0 || id >= People.Length) continue;
                    if (bridge.villagers.TryGetValue(id, out var art))
                    {
                        var actor = new GameObject(People[id]).AddComponent<SpriteRenderer>();
                        actor.transform.position = npc.position;
                        actor.transform.localScale = art.scale;
                        actor.sortingLayerID = art.layer;
                        actor.sortingOrder = art.order;
                        actor.flipX = art.flip;
                        actors.Add((actor, art.frames));
                    }
                    var hit = CreateRect("Npc_" + id, canvas);
                    hit.sizeDelta = new Vector2(70, 75);
                    hit.gameObject.AddComponent<Image>().color = Color.clear;
                    hit.gameObject.AddComponent<Button>().onClick.AddListener(() => Approach(npc.position, hit, () => TalkTo(id)));
                    names[id] = Label(hit, People[id], 0, 45, 128, 42, 13, TextGold);
                    shops.Add((id, npc.position, hit));
                }
            }

            void DrawVillagers()
            {
                if (bridge.sharedHud)
                {
                    int nearby = bridge.hud.Focused == 0 && !bridge.combat.HasTarget ? NearbyNpc() : -1;
                    bridge.sharedHud.PresentNpc(nearby >= 0 ? People[nearby] : null, Zone.theme);
                }
                int pose = Time.time % BambooProbeArena.NpcIdleCycleSeconds < BambooProbeArena.NpcIdleFirstFrameSeconds ? 0 : 1;
                if (pose != lastPose)
                {
                    lastPose = pose;
                    foreach (var actor in actors)
                        actor.view.sprite = actor.frames[Math.Min(pose, actor.frames.Length - 1)];
                }
                foreach (var npc in shops)
                    Position(npc.root, npc.point + Vector2.up, 0);
                if (speech && speech.transform.parent.gameObject.activeSelf &&
                    (Open || Time.unscaledTime >= speechEnds || (bridge.prediction.Position - speaker).sqrMagnitude > 6.5f * 6.5f))
                    speech.transform.parent.gameObject.SetActive(false);
                DrawGuide();
            }

            void UpdateMarkers()
            {
                foreach (var pair in names)
                {
                    bool target = quest.npc == pair.Key;
                    string marker = target && quest.state == 1 ? "!\n" : target && quest.state == 3 ? "?\n" :
                        target && quest.state == 2 ? "!\n" : "";
                    pair.Value.text = marker + People[pair.Key];
                }
            }

            int NearbyNpc()
            {
                float distance = 4;
                int nearest = -1;
                foreach (var npc in shops)
                {
                    float d = (bridge.prediction.Position - npc.point).sqrMagnitude;
                    if (d > distance) continue;
                    nearest = npc.npc;
                    distance = d;
                }
                return nearest;
            }

            // A click may request ordinary walking input, never a teleport or
            // an optimistic pickup. Cancel if the original target disappears.
            Action onArrival;
            DropView huntWalk;
            RectTransform approachTarget;
            Vector2 approachPoint;
            float approachRange, deadline, progressAt, progressX;
            int approachFrame;

            void ClearApproach()
            {
                onArrival = null;
                approachTarget = null;
                huntWalk = null;
            }

            void Approach(Vector2 point, RectTransform target, Action arrive, float range = 2, DropView huntDrop = null)
            {
                if (Open || modal || Editing || showDeath || bridge.hud.Inspecting || bridge.combat.Status.hp <= 0) return;
                huntWalk = huntDrop;
                if (huntWalk == null)
                {
                    bridge.combat.StopHunt();
                    bridge.hud.Focus(0);
                }
#if HUYENLO_SMOKE
                else Debug.Log($"HUNT_APPROACH id={huntWalk.item.id} distance={Vector2.Distance(bridge.prediction.Position, point):F3}");
#endif
                approachTarget = target;
                approachPoint = point;
                approachRange = range;
                onArrival = arrive;
                approachFrame = Time.frameCount;
                progressX = bridge.prediction.Position.x;
                progressAt = Time.unscaledTime;
                deadline = progressAt + 3.5f;
            }

            internal bool WalkToTarget(Keyboard keys, ref MoveInputPayload input)
            {
                if (onArrival == null) return false;
                bool cancel = huntWalk == null
                    ? keys == null || keys.anyKey.isPressed
                    : !bridge.combat.Hunting || !CanCollect || (!Application.isBatchMode && keys == null) ||
                      input.horizontal != 0 || input.pressed || input.jump || input.drop ||
                      keys != null && keys.anyKey.wasPressedThisFrame;
                if (!approachTarget || !approachTarget.gameObject.activeInHierarchy || cancel ||
                    bridge.hud.Focused != 0 || bridge.combat.Status.hp <= 0 ||
                    // A short click can press and release within the same input
                    // update. Only a subsequent press should cancel this walk.
                    Time.frameCount != approachFrame && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                {
                    ClearApproach();
                    return false;
                }
                var prediction = bridge.prediction;
                float now = Time.unscaledTime;
                if (now <= deadline)
                {
                    float distance = (prediction.Position - approachPoint).sqrMagnitude;
                    float limit = approachRange * approachRange;
                    if (distance <= limit && (prediction.ConfirmedPosition - approachPoint).sqrMagnitude <= limit)
                    {
                        var arrive = onArrival;
                        ClearApproach();
                        arrive();
                        return true;
                    }
                    // Wait for the authoritative position before sending a single request.
                    if (distance <= (approachRange - .1f) * (approachRange - .1f)) return true;
                    if (Mathf.Abs(prediction.Position.x - progressX) > .05f)
                    {
                        progressAt = now;
                        progressX = prediction.Position.x;
                    }
                    if (now - progressAt <= .35f && prediction.CanWalkTo(approachPoint, approachRange))
                    {
                        input.horizontal = (sbyte)Math.Sign(approachPoint.x - prediction.Position.x);
                        return true;
                    }
                }
                if (huntWalk != null) huntWalk.huntAttempted = true;
                ClearApproach();
                Toast("Đường bị chặn hoặc quá xa. Hãy đến gần hơn.");
                return true;
            }

            void TalkTo(int id)
            {
                if (Open || modal || Editing || showDeath || bridge.hud.Inspecting) return;
                if (!shops.Exists(n => n.npc == id && (bridge.prediction.Position - n.point).sqrMagnitude <= 4)) { Toast("Hãy đến gần " + People[id]); return; }
                bridge.combat.StopHunt();
                bridge.hud.Focus(0);
                CloseChat();
                if (frame) frame.gameObject.SetActive(false);
                if (bagPanel) bagPanel.gameObject.SetActive(false);
                overlay.gameObject.SetActive(true);
                overlay.SetAsLastSibling();
                dialogue = CreateRect("OnlineDialogue", overlay);
                Stretch(dialogue);
                var options = new List<(string, Action)>();
                var q = quest;
                void Offer(string label, QuestOp op)
                {
                    options.Add((label, () => {
                        CloseWindow();
                        ActQuest(op, id, id: q.questId);
                        if (op is QuestOp.Accept or QuestOp.TurnIn)
                        {
                            var kind = op == QuestOp.Accept ? QuestNpcMenuOptionKind.AcceptQuest : QuestNpcMenuOptionKind.TurnInQuest;
                            questSpeech = QuestSession.QuestReply(new QuestNpcMenuOption(kind, q.questId, label),
                                (NpcId)id, owner.playerClass == 1);
                            speechNpc = id;
                            speechRequest = bridge.economyRequest;
                        }
                    }));
                }
                if (q.npc == id && q.state == 1) Offer("Nhận nhiệm vụ", QuestOp.Accept);
                else if (q.npc == id && q.state == 3) Offer("Trả nhiệm vụ", QuestOp.TurnIn);
                else if (q.state == 2 && (q.npc == id && q.questId is "Q1" or "Q11" ||
                    q.questId == "Q6" && q.group == 0 && id is 4 or 5)) Offer("Nhiệm vụ", QuestOp.Talk);
                else if (id is 4 or 5 && q.questId == "Q6" && q.group == 2)
                    options.Add(("Nhập phái", () => { CloseWindow(); ToggleJournal(); }));
                void Service(string label, int tab) => options.Add((label, () => {
                    CloseWindow();
                    ToggleWindow(BambooProbeInput.Shortcut.Gear);
                    SelectTab(tab);
                }));
                if (id == (int)NpcId.MocAn)
                {
                    Service("Kho đồ", 1);
                    options.Add(("Nghỉ ngơi", () => { CloseWindow(); Trade(EconomyOp.Rest); }));
                    Service("Tiện ích", 3);
                }
                else if (id is (int)NpcId.YenThao or (int)NpcId.BachLuyen) Service("Cửa hàng", 3);
                if (id == 6) options.Add(("Tỷ thí", () => { CloseWindow(); Challenge(true); }));
                options.Add(("Trò chuyện", () => { CloseWindow(); Speak(id, ArenaNpcDialogueWindow.NpcAmbientReply((NpcId)id)); }));
                options.Add(("Đóng", CloseWindow));
                dialogue.gameObject.AddComponent<ArenaNpcDialogueWindow>().OpenOnline(Zone.theme, (NpcId)id, options);
            }
        }
    }
}

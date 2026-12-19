using System;
using System.Linq;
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

            RectTransform worldPin;
            Vector2 pinnedPoint;
            string pinLabel;
            Image worldMarker;
            internal bool HasWorldPin => worldPin && worldPin.gameObject.activeInHierarchy;

            internal void ClearWorldPin()
            {
                pinnedDrop = null;
                worldPin = null;
                pinLabel = null;
            }

            // One ordered ring for all visible, actionable actors. Keep stable object identity,
            // never an index into last frame's reordered list of network objects.
            void CycleTarget(int direction)
            {
                if (bridge.combat.Hunting) return;
                var feet = bridge.prediction.Position;
                var candidates = new List<(float x, int mob, uint peer, RectTransform root, Vector2 point, string label)>();
                void Add(RectTransform root, Vector2 point, string label, float range)
                {
                    if (root && root.gameObject.activeInHierarchy && (feet - point).sqrMagnitude <= range * range)
                        candidates.Add((point.x, -1, 0, root, point, label));
                }
                foreach (var npc in shops) Add(npc.root, npc.point, People[npc.npc], 5);
                long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                foreach (var drop in drops.Values)
                    if (drop.item.unlock <= utc && utc < drop.item.expires &&
                        Time.unscaledTime - drop.born >= GroundLootSession.DropLandDelaySeconds)
                        Add(drop.root, drop.item.position, drop.caption, 6);
                if (rack && Zone.TryRack(out var point)) Add(rack, point, "Hòm Binh Khí", 6);
                if (CanPlaceSeal) Add(seal, sealPoint, "Trấn Ấn", 6);
                foreach (var mob in bridge.combat.Samples)
                    if (mob.hp > 0 && Vector2.Distance(feet, mob.position) <= 12)
                        candidates.Add((mob.position.x, mob.slot, 0, null, mob.position, null));
                foreach (var peer in bridge.peers)
                    if (Vector2.Distance(feet, peer.Value.Position) <= 6)
                        candidates.Add((peer.Value.Position.x, -1, peer.Key, null, peer.Value.Position, null));
                if (candidates.Count == 0) return;
                candidates.Sort((a,b) => a.x != b.x ? a.x.CompareTo(b.x) : a.peer != b.peer ? a.peer.CompareTo(b.peer) :
                    a.mob != b.mob ? a.mob.CompareTo(b.mob) : a.root && b.root ? a.root.GetSiblingIndex().CompareTo(b.root.GetSiblingIndex()) : 0);
                int index = candidates.FindIndex(t => bridge.hud.Focused != 0 ? t.peer == bridge.hud.Focused :
                    HasWorldPin ? t.root == worldPin : t.mob >= 0 && t.mob == bridge.combat.FocusSlot);
                if (index < 0 && direction < 0) index = 0;
                var target = candidates[(index + direction + candidates.Count) % candidates.Count];
                ClearApproach();
                bridge.combat.StopHunt();
                bridge.hud.Focus(target.peer);
                bridge.combat.FocusMob(target.mob, target.mob >= 0);
                ClearWorldPin();
                worldPin = target.root;
                if (worldPin)
                    foreach (var drop in drops.Values)
                        if (drop.root == worldPin) { pinnedDrop = drop; break; }
                pinnedPoint = target.point;
                pinLabel = target.label;
            }

            internal void UpdateProximity()
            {
                if (bridge.hud.Focused != 0 || (worldPin && (pinnedPoint - bridge.prediction.Position).sqrMagnitude > 36))
                    ClearWorldPin();
                var feet = bridge.prediction.Position;
                long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (pinnedDrop != null && pinnedDrop.item.expires <= utc) ClearWorldPin();
                bool free = !Open && !modal && !Editing && !showDeath && !bridge.hud.Inspecting &&
                    bridge.hud.Focused == 0 && !HasWorldPin;
                int npc = NearbyNpc();
                pickupFocus = default;
                if (free && drops.Count > 0)
                {
                    var owned = new OnlinePickupFocus();
                    var any = new OnlinePickupFocus();
                    foreach (var drop in drops.Values)
                    {
                        if (!drop.Landed) continue;
                        if (drop.item.owned) owned.Consider(drop.item, feet, utc);
                        any.Consider(drop.item, feet, utc);
                    }
                    float mobDist = bridge.combat.AutoMobDistanceSquared(feet);
                    float npcDist = npc < 0 ? float.PositiveInfinity : (shops.Find(s => s.npc == npc).point - feet).sqrMagnitude;
                    if (owned.WinsProximity(true, mobDist, npcDist)) pickupFocus = owned;
                    else if (any.WinsProximity(false, mobDist, npcDist)) pickupFocus = any;
                }
                bool allow = free && npc < 0 && !NearRack &&
                    !(CanPlaceSeal && (bridge.prediction.Position - sealPoint).sqrMagnitude <= 4) && pickupFocus.Id == null;
                if (bridge.hud.Focused != 0 && bridge.combat.HasPinnedTarget) bridge.combat.FocusMob(-1, false);
                if (!showDeath) bridge.combat.NearbyFocus(allow);
            }

            internal void DrawWorldFocus()
            {
                if (!bridge.sharedHud) return;
                if (worldMarker) worldMarker.gameObject.SetActive(false);
                if (InArena)
                {
                    bridge.sharedHud.PresentOnlineFocus(Zone.theme,
                        CanMoveInDuel ? $"{duel.opponent} · Lv.{duel.level}" : null,
                        "Đối thủ", CanFight ? "[E] Tấn công" : "Chuẩn bị", true, duel.opponentHp, duel.maxHp);
                    return;
                }
                if (bridge.combat.HasTarget) return;
                int npc = NearbyNpc();
                RectTransform focusRoot = null;
                string label = null, mode = "Tự chọn", action = "[E] Tương tác";
                float y = 30;
                if (bridge.hud.Focused != 0 && bridge.peers.TryGetValue(bridge.hud.Focused, out var peer))
                {
                    bridge.sharedHud.PresentOnlineFocus(Zone.theme, peer.player.name, "Khóa", "[E] Xem thông tin",
                        true, peer.Hp, peer.player.maxHp);
                    return;
                }
                if (HasWorldPin)
                {
                    label = pinLabel;
                    focusRoot = worldPin;
                    mode = "Khóa";
                    if (worldPin.name.StartsWith("Npc_")) y = 79;
                    if (pinnedDrop != null) { y = 14; action = "[E] Nhặt"; }
                }
                else if (npc >= 0 && pickupFocus.Id == null)
                {
                    label = People[npc];
                    mode = "NPC";
                    focusRoot = shops.Find(s => s.npc == npc).root;
                    y = quest.npc == npc ? 87 : 71;
                }
                else if (pickupFocus.Id != null && drops.TryGetValue(pickupFocus.Id, out var drop))
                {
                    label = drop.caption;
                    action = "[E] Nhặt";
                    focusRoot = drop.root;
                    y = 14;
                }
                else if (NearRack) { label = "Hòm Binh Khí"; focusRoot = rack; }
                else if (CanPlaceSeal && Vector2.Distance(sealPoint, bridge.prediction.Position) <= 2)
                { label = "Trấn Ấn"; focusRoot = seal; }
                bridge.sharedHud.PresentOnlineFocus(Zone.theme, label, mode, action, HasWorldPin);
                if (!focusRoot || Open || modal || showDeath || Editing) return;
                if (!worldMarker)
                {
                    worldMarker = CreateSlicedImage("WorldFocus", canvas, Zone.theme.focusAuto);
                    worldMarker.raycastTarget = false;
                    worldMarker.preserveAspect = true;
                }
                worldMarker.gameObject.SetActive(true);
                worldMarker.sprite = HasWorldPin && Zone.theme.focusPinned ? Zone.theme.focusPinned : Zone.theme.focusAuto;
                worldMarker.rectTransform.sizeDelta = HasWorldPin ? new Vector2(22,19) : new Vector2(15,13);
                worldMarker.rectTransform.anchoredPosition = focusRoot.anchoredPosition + Vector2.up * (y + 2 * Mathf.Sin(Time.unscaledTime * 5));
            }

            void DrawVillagers()
            {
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
                    ? Time.frameCount != approachFrame && (keys == null || keys.anyKey.wasPressedThisFrame ||
                        input.horizontal != 0 || input.jump || input.pressed)
                    : !bridge.combat.Hunting || !CanCollect ||
                      input.horizontal != 0 || input.pressed || input.jump || input.down ||
                      keys != null && keys.gKey.wasPressedThisFrame;
                if (!approachTarget || !approachTarget.gameObject.activeInHierarchy || cancel ||
                    huntWalk == null && bridge.hud.Focused != 0 || bridge.combat.Status.hp <= 0 ||
                    // A short click can press and release within the same input
                    // update. Only a subsequent press should cancel this walk.
                    huntWalk == null && Time.frameCount != approachFrame && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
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
                bridge.combat.EndManualAssist();
                bridge.hud.Focus(0);
                CloseChat();
                if (frame) frame.gameObject.SetActive(false);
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
                if (id == (int)NpcId.MocAn)
                {
                    options.Add(("Kho đồ", () => OpenService(ArenaModalKind.Storage)));
                    options.Add(("Nghỉ ngơi", () => { CloseWindow(); Trade(EconomyOp.Rest); }));
                    options.Add(("Tiện ích", () => OpenMerchant(id)));
                }
                else if (id is (int)NpcId.YenThao or (int)NpcId.BachLuyen)
                    options.Add(("Cửa hàng", () => OpenMerchant(id)));
                if (id == (int)NpcId.BachLuyen)
                {
                    var sample = Items.FirstOrDefault(i => i.location == 0 && i.templateId == "mat_nam_suong" && i.binding == 2);
                    if (q.questId == "Q4" && q.group == 4 && sample.id > 0)
                        options.Add(("Bán mẫu Nấm Sương · 2 V", () => ConfirmAction("Bán mẫu Nấm Sương với giá 2 vàng?",
                            () => { CloseWindow(); Trade(EconomyOp.Sell, sample.id, npc: id); })));
                    options.Add(("Cường hóa", () => OpenService(ArenaModalKind.Enhance)));
                    options.Add(("Chuyển cấp", () => OpenService(ArenaModalKind.Transfer)));
                }
                if (id == 6) options.Add(("Tỷ thí", () => { CloseWindow(); Challenge(true); }));
                options.Add(("Trò chuyện", () => { CloseWindow(); Speak(id, ArenaNpcDialogueWindow.NpcAmbientReply((NpcId)id)); }));
                options.Add(("Đóng", CloseWindow));
                dialogue.gameObject.AddComponent<ArenaNpcDialogueWindow>().OpenOnline(Zone.theme, (NpcId)id, options);
            }
        }
    }
}

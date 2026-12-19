using System;
using System.Linq;
using HuyenLo.Probes.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static HuyenLo.Probes.UI.ArenaUiStyle;
using static HuyenLo.Probes.Simulation.ArenaMockZoneManager;

namespace HuyenLo.Probes.Network
{
    public sealed partial class FishNetRuntimeBridge
    {
        sealed partial class EconomyHud
        {
            DuelView duel;
            RectTransform modal;
            TMP_Text opponent, terms, clock;
            Button challenge, surrender;
            bool choosing, viaNpc, conceding;
            int wager = 1000;
            uint candidate;
            internal bool InArena => Zone.id == LuanVoDaiZoneId;
            internal bool CanMoveInDuel => duel.phase.AllowsMovement();
            internal bool CanFight => duel.phase == DuelPhase.Active;

            void CreateSocial()
            {
                void Anchor(Button button, Vector2 anchor)
                {
                    var r = (RectTransform)button.transform;
                    r.anchorMin = r.anchorMax = anchor;
                }
                if (!bridge.sharedHud) Anchor(Btn(canvas, "Chat [H]", 237, -132, 116, OpenChat), Vector2.up);
                if (Zone.id == VanKheZoneId)
                {
                    challenge = Btn(canvas, "Tỷ thí [V]", -86, -110, 136, () => Challenge(false));
                    Anchor(challenge, Vector2.one);
                    challenge.gameObject.SetActive(false);
                }
                if (!InArena) return;
                // BindOnline handles both controls on the shared HUD.
                if (!bridge.sharedHud)
                {
                    tracker.gameObject.SetActive(false);
                    quick[2].transform.parent.gameObject.SetActive(false);
                }
                var score = Panel(canvas, "DuelScore", 372, bridge.sharedHud ? 58 : 80);
                score.GetComponent<Image>().raycastTarget = false;
                score.anchorMin = score.anchorMax = new Vector2(.5f, .81f);
                score.anchoredPosition = Vector2.zero;
                clock = Label(score, "Đang vào đài…", 0, 0, 356, bridge.sharedHud ? 54 : 76, 15, TextGold);
                surrender = Btn(canvas, "Đầu hàng [Esc]", -92, -154, 158, AskSurrender);
                Anchor(surrender, Vector2.one);
                surrender.gameObject.SetActive(false);
            }

            void AskSurrender()
            {
                if (!CanFight || modal) return;
                conceding = true;
                Dialog("Xác nhận đầu hàng", "Đối thủ nhận 90% quỹ. Trận này không tính Q9.",
                    "Đánh tiếp", ClearDialog, "Đầu hàng", () => DuelAction(DuelOp.Surrender));
            }

            void ClearDialog()
            {
                if (modal) { modal.gameObject.SetActive(false); Destroy(modal.gameObject); }
                modal = null;
                conceding = choosing = false;
            }

            RectTransform Dialog(string title, string detail, string yes, Action accept,
                string no = null, Action decline = null)
            {
                CloseChat();
                CloseWindow();
                bridge.hud.Focus(0);
                bridge.combat.StopHunt();
                modal = CreateRect("Duel", canvas);
                Stretch(modal);
                modal.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .48f);
                var box = Panel(modal, "Terms", 534, 298);
                opponent = Label(box, title, 0, 107, 480, 40, 21, TextGold);
                terms = Label(box, detail, 0, 4, 488, 152, 17, Color.white);
                if (yes != null) Btn(box, yes, no == null ? 0 : -104, -104, 184, accept);
                if (no != null) Btn(box, no, yes == null ? 0 : 104, -104, 184, decline);
                return box;
            }

            void Challenge(bool npc)
            {
                if (modal || duel.phase != DuelPhase.None || Zone.id != VanKheZoneId) return;
                if (npc && !shops.Any(s => s.npc == 6 && (bridge.prediction.Position - s.point).sqrMagnitude <= 4))
                { Toast("Hãy đến gần Hạo Vũ"); return; }
                candidate = npc ? bridge.peers.Keys.FirstOrDefault() : bridge.hud.Focused;
                if (!bridge.peers.ContainsKey(candidate)) { Toast("Chưa có đối thủ"); return; }
                viaNpc = npc;
                choosing = true;
                var box = Dialog("", "", "Mời tỷ thí", () => {
                    DuelAction(viaNpc ? DuelOp.ViaHaoVu : DuelOp.Invite);
                    ClearDialog();
                }, "Hủy", ClearDialog);
                if (npc)
                {
                    Btn(box, "‹", -220, 107, 44, () => Choose(-1));
                    Btn(box, "›", 220, 107, 44, () => Choose(1));
                }
                Btn(box, "−", -212, 34, 48, () => Stake(-1000));
                Btn(box, "+", 212, 34, 48, () => Stake(1000));
                Choose(0);
            }

            void Stake(int delta)
            {
                wager = Mathf.Clamp(wager + delta, 1000, 10000);
                terms.text = $"Mỗi bên   {wager:N0} Vàng\nQuỹ   {2*wager:N0}    ·    Phí   {wager/5:N0} (10%)\nChỉ tạm giữ khi cả hai đồng ý.";
            }

            void Choose(int delta)
            {
                var ids = bridge.peers.Keys.ToList();
                if (ids.Count == 0) { ClearDialog(); return; }
                candidate = ids[(ids.IndexOf(candidate) + delta + ids.Count) % ids.Count];
                var peer = bridge.peers[candidate].player;
                opponent.text = $"Tỷ thí   ·   {peer.name}   ·   Cấp {peer.level}";
                Stake(0);
            }

            internal void DuelAction(DuelOp op, int skill = 0)
            {
                bool send = op is DuelOp.Invite or DuelOp.ViaHaoVu;
                bridge.network.ClientManager.Broadcast(new DuelIntent { op = op, epoch = bridge.epoch,
                    skill = skill, target = candidate, stake = send ? wager : duel.stake, invite = duel.invite });
            }

            internal void DuelState(DuelView next)
            {
#if HUYENLO_SMOKE
                Debug.Log($"DUEL phase={next.phase} seconds={next.seconds} stake={next.stake} outcome={next.outcome} won={next.won} payout={next.payout} fee={next.fee} hp={next.hpUsed} mp={next.mpUsed} q9={next.q9Ready} slow={next.slowed} peerHp={next.opponentHp}");
#endif
                bool changed = next.phase != duel.phase || next.invite != duel.invite;
                if (next.slowed != duel.slowed) bridge.prediction.SetSpeed(owner.speed * (next.slowed ? .75f : 1));
                duel = next;
                if (changed)
                {
                    ClearDialog();
                    switch (next.phase)
                    {
                        case DuelPhase.Sent:
                        case DuelPhase.Received:
                            bool received = next.phase == DuelPhase.Received;
                            Dialog("", "", received ? "Nhận lời" : null, () => DuelAction(DuelOp.Accept),
                                received ? "Từ chối" : "Rút lời mời", () => DuelAction(DuelOp.Decline));
                            terms.text = $"Mỗi bên   {next.stake:N0} Vàng\nQuỹ   {2*next.stake:N0}    ·    Phí   {next.stake/5:N0} (10%)\nTạm giữ khi nhận lời. Hòa nhận lại 90% tiền cược.";
                            break;
                        case DuelPhase.Holding: Dialog("Đang giữ tiền cược", "Chờ xác nhận số dư của cả hai bên…", null, null); break;
                        case DuelPhase.Loading: Dialog("Đã tạm giữ " + next.stake.ToString("N0") + " Vàng", "Chờ cả hai vào Luận Võ Đài…", null, null); break;
                        case DuelPhase.Active:
                            if (InArena) bridge.cues.PlayCue(ArenaAudioCue.DuelStart);
                            break;
                        case DuelPhase.Settling: Dialog("Đang xác nhận kết quả", "Chờ cập nhật Vàng và điểm Hành Trình…", null, null); break;
                        case DuelPhase.Result:
                            if (InArena && next.outcome != "SYSTEM_ABORT") bridge.cues.PlayCue(ArenaAudioCue.DuelEnd);
                            string result = next.outcome switch {
                                "DRAW" => "Hòa", "SYSTEM_ABORT" => "Hủy trận · Hoàn đủ", "FORFEIT" => next.won ? "Đối thủ bỏ cuộc" : "Bỏ cuộc",
                                _ => next.won ? "Chiến thắng" : "Thất bại"
                            };
                            Dialog(result, "", "Về thôn", () => DuelAction(DuelOp.Return));
                            break;
                    }
                }
                if (!string.IsNullOrEmpty(next.message)) Toast(next.message);
                if (next.phase is DuelPhase.Sent or DuelPhase.Received)
                    opponent.text = (next.phase == DuelPhase.Sent ? "Đã mời " : "Lời mời từ ") +
                        $"{next.opponent}  ·  Cấp {next.level}  ·  {next.seconds}s";
                if (next.phase == DuelPhase.Result)
                    terms.text = $"Nhận {next.payout:N0} Vàng    ·    Phí cả trận {next.fee:N0}\nHành Trình +{(next.won ? 200 : 0)}" +
                        (next.q9Ready ? "    ·    Q9 có thể trả tại Hạo Vũ" : "") + $"\nTự về thôn sau {next.seconds}s";
                if (!InArena) return;
                surrender.gameObject.SetActive(CanFight);
                clock.transform.parent.gameObject.SetActive(next.phase is not (DuelPhase.Settling or DuelPhase.Result));
                string stage = CanFight ? $"Luận Võ Đài · {next.seconds}s · Cược {next.stake:N0} vàng" :
                    next.phase == DuelPhase.Prepare ? $"Chuẩn bị · {next.seconds}s · Di chuyển tự do" : "Đang chờ xác nhận";
                string fallback = bridge.sharedHud ? "" : $"{next.opponent}   HP {next.opponentHp}/{next.maxHp}\n";
                clock.text = $"{stage}\n{fallback}" + (CanFight
                    ? $"Đã dùng  HP {next.hpUsed}/3 · MP {next.mpUsed}/3" + (next.slowed ? " · Chậm" : "")
                    : "Chưa thể tấn công hoặc dùng bình");
            }

            internal bool HandleSocial(Keyboard k)
            {
                if (modal)
                {
                    if (k != null && (k.escapeKey.wasPressedThisFrame || k.digit2Key.wasPressedThisFrame))
                    {
                        if (choosing || conceding) ClearDialog();
                        else if (duel.phase is DuelPhase.Sent or DuelPhase.Received) DuelAction(DuelOp.Decline);
                    }
                    else cursor.Handle(k, modal, Zone.theme);
                    return true;
                }
                if (closedFrame == Time.frameCount) return true;
                if (k == null) return chat && chat.gameObject.activeSelf;
                if (chat && chat.gameObject.activeSelf)
                {
                    if (k.escapeKey.wasPressedThisFrame) CloseChat();
                    else if (k.enterKey.wasPressedThisFrame && !composing) SendChat();
                    return true;
                }
                if (Open) return false;
                if (InArena && CanFight && k.escapeKey.wasPressedThisFrame && !bridge.hud.Inspecting && bridge.hud.Focused == 0)
                { AskSurrender(); return true; }
                if (k.vKey.wasPressedThisFrame && bridge.hud.Focused != 0 && challenge) { Challenge(false); return true; }
                if (!bridge.hud.Inspecting && k.hKey.wasPressedThisFrame && !k.shiftKey.isPressed)
                { OpenChat(); return true; }
                return false;
            }

            internal void DrawSocial()
            {
                DrawBubbles();
                if (challenge) challenge.gameObject.SetActive(!modal && !Open && bridge.hud.Focused != 0);
                if (choosing && !bridge.peers.ContainsKey(candidate)) ClearDialog();
            }

#if HUYENLO_SMOKE
            internal void DriveSocial(string command)
            {
                if (command == "history") { OpenChat(); return; }
                if (command == "dismiss") { CloseChat(); return; }
                if (command.StartsWith("chat:", StringComparison.Ordinal))
                    bridge.network.ClientManager.Broadcast(new ChatIntent { epoch = bridge.epoch, text = command.Substring(5) });
                var a = command.Split(':');
                if (a.Length < 2 || a[0] != "duel" || !Enum.TryParse(a[1], out DuelOp op)) return;
                if (op is DuelOp.Invite or DuelOp.ViaHaoVu)
                {
                    candidate = bridge.peers.Values.FirstOrDefault(x => x.player.id == long.Parse(a[2]))?.player.spawn ?? 0;
                    wager = int.Parse(a[3]);
                }
                DuelAction(op, op == DuelOp.Cast ? int.Parse(a[2]) : 0);
            }
#endif
        }
    }
}

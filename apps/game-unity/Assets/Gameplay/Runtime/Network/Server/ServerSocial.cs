#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Globalization;
using System.Linq;
using FishNet.Connection;
using HuyenLo.Probes.Economy;
using HuyenLo.Gameplay.Domain;
using UnityEngine;
using static HuyenLo.Probes.Simulation.ArenaMockZoneManager;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        sealed partial class Player
        {
            public Duel invite, duel;
            public int hpUsed, mpUsed, beforeHp, beforeMp;
            public float slowUntil, nextInvite;
            public bool leave;
        }

        readonly System.Collections.Generic.Dictionary<long, float> chatUntil = new();

        void Chat(NetworkConnection c, ChatIntent msg)
        {
            float now = Time.realtimeSinceStartup;
            if (!players.TryGetValue(c.ClientId, out var p) || !Active(p) || p.epoch != msg.epoch ||
                string.IsNullOrEmpty(msg.text) || msg.text.Length > 320 ||
                chatUntil.TryGetValue(p.Id, out float until) && now < until) return;
            string line;
            try { line = msg.text.Normalize(); }
            catch (ArgumentException) { return; }
            if (line.Any(ch => char.IsControl(ch) || char.GetUnicodeCategory(ch) is
                UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)) return;
            line = line.Trim();
            if (line.Length == 0 || new StringInfo(line).LengthInTextElements > 80) return;
            chatUntil[p.Id] = now + 2;
            foreach (var viewer in players.Values)
                if (viewer == p || Visible(viewer, p))
                    NetworkManager.ServerManager.Broadcast(viewer.connection, new MapLine {
                        epoch = viewer.epoch, sender = p.state.character.name, spawn = p.profile.player.spawn, text = line
                    });
        }

        static bool Eligible(Player p, int stake) => Active(p) && p.Alive && p.zone.id == VanKheZoneId &&
            !p.isolated && !p.Busy && !p.use.HasValue && !p.writing && p.duel == null &&
            Time.realtimeSinceStartup < p.leaseUntil && p.state.character.gold >= stake;

        static bool ValidPair(Duel d) => Visible(d.a, d.b) && Eligible(d.a, d.stake) && Eligible(d.b, d.stake) &&
            OnlineDuelRules.CanStake(d.stake, d.a.state.character.level - d.b.state.character.level) &&
            (!d.npc || Near(d.a, (int)NpcId.HaoVu));

        void CancelInvite(Player p, string reason = "Lời mời đã hủy")
        {
            var d = p.invite;
            if (d == null) return;
            d.a.invite = d.b.invite = null;
            d.phase = DuelPhase.None;
            d.note = reason;
            Publish(d);
        }

        void DuelCommand(NetworkConnection c, DuelIntent msg)
        {
            if (!players.TryGetValue(c.ClientId, out var p) || !Active(p) || msg.epoch != p.epoch) return;
            float now = Time.realtimeSinceStartup;
            if (p.duel is Duel fight)
            {
                if (fight.id != msg.invite) return;
                if (fight.phase == DuelPhase.Result && msg.op == DuelOp.Return) p.leave = true;
                if (fight.phase != DuelPhase.Active || !fight.Connected || fight.end <= now) return;
                if (msg.op == DuelOp.Surrender) Finish(fight, "FORFEIT", fight.Other(p));
                if (msg.op == DuelOp.Cast) Attack(p, fight.Other(p), msg.skill);
                return;
            }
            if (msg.op is DuelOp.Invite or DuelOp.ViaHaoVu)
            {
                if (p.invite != null || p.nextInvite > now) return;
                p.nextInvite = now + 1;
                var peer = players.Values.FirstOrDefault(x => Visible(p, x) && x.profile.player.spawn == msg.target);
                var d = new Duel { a = p, b = peer, stake = msg.stake, phase = DuelPhase.Sent,
                    end = now + 20, npc = msg.op == DuelOp.ViaHaoVu };
                if (peer == null || peer.invite != null || !ValidPair(d))
                {
                    NetworkManager.ServerManager.Broadcast(c, new DuelView { epoch = p.epoch,
                        message = "Kiểm tra Vàng, vị trí, trạng thái và chênh lệch cấp (≤ 5)" });
                    return;
                }
                p.invite = peer.invite = d;
                Publish(d);
                return;
            }
            var offer = p.invite;
            if (offer == null || msg.invite != offer.id) return;
            if (msg.op == DuelOp.Decline) { CancelInvite(p); return; }
            if (msg.op != DuelOp.Accept || p != offer.b || msg.stake != offer.stake) return;
            if (now >= offer.end || !ValidPair(offer))
            { CancelInvite(p, "Không còn đủ điều kiện tỷ thí"); return; }

            offer.arena = host.Maps.Values.FirstOrDefault(z => z.id == LuanVoDaiZoneId &&
                duels.All(other => other.arena != z));
            if (!offer.arena || !offer.arena.Ground(offer.arena.safe, out offer.left) ||
                !offer.arena.Ground(offer.arena.entry, out offer.right) || (offer.left - offer.right).sqrMagnitude < 1)
            { CancelInvite(p, "Đài đang bận, hãy thử lại sau"); return; }
            foreach (var actor in offer.Pair)
            {
                actor.invite = null;
                actor.duel = offer;
                actor.beforeHp = actor.state.checkpoint.hp;
                actor.beforeMp = actor.state.checkpoint.mp;
                actor.hpUsed = actor.mpUsed = 0;
                actor.leave = false;
            }
            duels.Add(offer);
            StartCoroutine(OpenDuel(offer));
        }
    }
}
#endif

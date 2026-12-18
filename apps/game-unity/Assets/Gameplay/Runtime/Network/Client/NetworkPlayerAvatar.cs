using UnityEngine;

namespace HuyenLo.Probes.Network
{
    // Remote players are presentation only. No Rigidbody, input, AI or local authority.
    internal sealed class NetworkPlayerAvatar
    {
        readonly NetworkPlayerSnapshot[] frames = new NetworkPlayerSnapshot[12];
        internal readonly PlayerActorRig rig;
        float deathAt;
        int first, count;
        float renderTick;
        internal PublicPlayer player;
        internal Vector3 Position => rig.transform.position;
        internal int Hp { get; private set; }
        internal uint Latest => frames[(first + count - 1) % frames.Length].tick;
#if HUYENLO_SMOKE
        internal int Facing => frames[first].facing;
#endif

        internal NetworkPlayerAvatar(OnlineZone zone, PlayerPresence join)
        {
            player = join.player;
            rig = new GameObject("Peer_" + player.id).AddComponent<PlayerActorRig>();
            rig.transform.SetParent(zone.transform, false);
            rig.transform.position = join.initial.position;
            Dress(zone, player);
            Append(join.initial);
        }

        internal void Dress(OnlineZone zone, PublicPlayer next)
        {
            player = next;
            var mat = zone.avatar.GetComponentInChildren<SpriteRenderer>(true)?.sharedMaterial;
            rig.Configure(zone.avatar.Appearances, zone.skills, mat, player.outfit, player.head, player.bow, player.armed);
        }

        internal bool Append(NetworkPlayerSnapshot sample)
        {
            if (count > 0 && sample.tick <= Latest) return false;
            bool placed = count > 0 && frames[(first + count - 1) % frames.Length].huntSequence != sample.huntSequence;
            // A hunt changes lanes instantly. Never interpolate through the terrain between them.
            if (placed) count = 0;
            if (count == frames.Length) Pop();
            if (count == 0 || sample.tick - Latest > 15) renderTick = sample.tick - 5f;
            frames[(first + count++) % frames.Length] = sample;
            if (sample.hp <= 0 && Hp > 0) deathAt = Time.unscaledTime;
            Hp = sample.hp;
            return placed;
        }

        void Pop()
        {
            first = (first + 1) % frames.Length;
            count--;
        }

        internal void Present(float dt)
        {
            // Five 50 Hz simulation ticks of delay. Hold the last pose on starvation.
            renderTick = Mathf.Clamp(renderTick + dt * 50, Latest - 7f, Latest);
            while (count > 1 && frames[(first + 1) % frames.Length].tick <= renderTick) Pop();
            var a = frames[first];
            var b = count == 1 ? a : frames[(first + 1) % frames.Length];
            float blend = Mathf.InverseLerp(a.tick, b.tick, renderTick);
            rig.transform.position = Vector2.Lerp(a.position, b.position, blend);
            var v = Vector2.Lerp(a.velocity, b.velocity, blend);
            rig.PresentNetwork(Time.unscaledTime, a.facing, Mathf.Abs(v.x) > .1f, Hp <= 0, Time.unscaledTime - deathAt,
                !a.grounded, v.y);
        }

        internal void Remove() => Object.Destroy(rig.gameObject);
    }
}

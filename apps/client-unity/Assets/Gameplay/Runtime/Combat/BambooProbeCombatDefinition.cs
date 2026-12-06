using System;
using UnityEngine;

namespace HuyenLo.Probes
{
    public sealed class BambooProbeCombatDefinition : ScriptableObject
    {
        [Serializable] public sealed class Fighter
        {
            public string id;
            public int level;
            public int hp, attack, defense, accuracy, evasion;
            public float speed, melee, ranged, interval;
            public float rangedHit = .3f;
        }
        public Fighter player, wolf, bandit;
        public float playerRange = 1.2f, playerCooldown = .7f, playerHit = .1f, playerLock = .32f;
        public float mobHit = .3f, mobLock = .8f, respawn = 25, detect = 6, leash = 12;
        public Sprite[] projectile;
        public Sprite[] hitSplash;
        public Sprite[] swordImpact;
        public Sprite shadow;
        public Sprite critIcon;
        public Sprite freeze;
        public Sprite[] burn;
        public Sprite[] linhOrnament;
        public Sprite[] rangedSpark;
        [Header("Revive & Invulnerability VFX")]
        public Sprite[] reviveRing;
        public Sprite[] reviveSparkles;
    }
}

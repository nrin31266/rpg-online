using System;
using UnityEngine;

namespace HuyenLo.Probes
{
    public sealed class BambooProbeAppearances : ScriptableObject
    {
        [Serializable]
        public sealed class Head
        {
            public string id;
            public Sprite idle, action, hit;
        }

        [Serializable]
        public sealed class Pose
        {
            public int id;
            public Sprite body, front, hand;
            public bool actionHead;
            public Vector2[] headTopLeft;
            public Vector2 swordTopLeft, bowTopLeft;
        }

        [Serializable]
        public sealed class Outfit
        {
            public string id, displayName;
            public Pose[] poses;
            public AttackSample[] groundAttack, airAttack;
        }

        [Serializable] public sealed class AttackSample
        {
            public int pose;
            public Sprite weapon;
            public Vector2 topLeft;
            public bool hand;
        }

        public Head[] heads;
        public Outfit[] outfits;
        public Sprite sword, bow;
        public Sprite deathBlinkOpen, deathBlinkClosed;
    }
}

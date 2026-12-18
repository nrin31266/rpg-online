using System;
using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuyenLo.Probes
{
    public struct PlayerVisualLayers
    {
        public Transform figure;
        public SpriteRenderer body;
        public SpriteRenderer head;
        public SpriteRenderer front;
        public SpriteRenderer weapon;
        public SpriteRenderer actionWeapon;
        public SpriteRenderer weaponHand;
    }

    /// <summary>
    /// Single source of truth for player character sprite-layer composition, canonical sorting order,
    /// head anchors, death animation, and gear-to-appearance resolution across Local Player,
    /// Practice Duel Rival, Ambient AI Players, and future networked remote players.
    /// </summary>
    public static class PlayerVisualCore
    {
        // Canonical layer orders matching VoPhucH01_LocalMovement.prefab
        public const int SortingOrderWeaponBack = 0;
        public const int SortingOrderBody = 10;
        public const int SortingOrderHead = 20;
        public const int SortingOrderFront = 30;
        public const int SortingOrderActionWeapon = 40;
        public const int SortingOrderWeaponHand = 50;

        public const int NetworkMobOrder = 80;
        public const int RearSkillOrder = 90;
        public const int LocalPlayerGroupOrder = 100;
        public const int FrontSkillOrder = 180;
        public const int RemotePlayerGroupOrder = 95;
        public const float DefaultDeathBlinkScale = 1.22f;

        public static void ApplyCanonicalSorting(in PlayerVisualLayers layers, int groupOrder)
        {
            if (layers.figure != null)
            {
                var sg = layers.figure.GetComponent<SortingGroup>();
                if (sg == null) sg = layers.figure.gameObject.AddComponent<SortingGroup>();
                sg.sortingOrder = groupOrder;
                sg.sortAtRoot = false;
                sg.enabled = true;
            }
            if (layers.weapon != null) layers.weapon.sortingOrder = SortingOrderWeaponBack;
            if (layers.body != null) layers.body.sortingOrder = SortingOrderBody;
            if (layers.head != null) layers.head.sortingOrder = SortingOrderHead;
            if (layers.front != null) layers.front.sortingOrder = SortingOrderFront;
            if (layers.actionWeapon != null) layers.actionWeapon.sortingOrder = SortingOrderActionWeapon;
            if (layers.weaponHand != null) layers.weaponHand.sortingOrder = SortingOrderWeaponHand;
        }

        public static int ResolveOutfitIndex(BambooProbeAppearances appearances, string outfitId)
        {
            if (appearances == null || appearances.outfits == null || appearances.outfits.Length == 0)
                return 0;
            if (string.IsNullOrEmpty(outfitId))
                return 0;
            for (int i = 0; i < appearances.outfits.Length; i++)
            {
                if (appearances.outfits[i] != null && string.Equals(appearances.outfits[i].id, outfitId, StringComparison.Ordinal))
                    return i;
            }
            return 0;
        }

        public static void ResolveAppearanceFromGear(
            IReadOnlyDictionary<EquipmentSlot, ItemInstance> gear,
            ArenaItemCatalog catalog,
            BambooProbeAppearances appearances,
            int fallbackClass,
            out int outfitIndex,
            out bool useBow,
            out bool hasWeapon)
        {
            string outfitId = "vo-phuc";
            hasWeapon = false;
            useBow = fallbackClass == 2;

            if (gear != null && catalog != null)
            {
                if (gear.TryGetValue(EquipmentSlot.Armor, out var armor) && armor != null)
                {
                    var armorDef = catalog.Get(armor.templateId);
                    if (armorDef != null && !string.IsNullOrEmpty(armorDef.armorVisualId))
                        outfitId = armorDef.armorVisualId;
                }
                if (gear.TryGetValue(EquipmentSlot.Weapon, out var wpn) && wpn != null)
                {
                    var wpnDef = catalog.Get(wpn.templateId);
                    if (wpnDef != null)
                    {
                        hasWeapon = true;
                        useBow = wpnDef.classGate == WeaponClassGate.Bow;
                    }
                }
            }

            outfitIndex = ResolveOutfitIndex(appearances, outfitId);
        }

        public static void ApplyCharacterPose(
            in PlayerVisualLayers layers,
            BambooProbeAppearances appearances,
            int outfitIndex,
            int headIndex,
            int poseId,
            bool useBow,
            bool hasWeapon,
            bool stowed,
            bool hand,
            bool hit,
            int facing,
            Sprite actionWeaponSprite = null,
            Vector2 actionWeaponTopLeft = default)
        {
            if (appearances == null || appearances.outfits == null || appearances.outfits.Length == 0 ||
                appearances.heads == null || appearances.heads.Length == 0)
                return;

            int clampedOutfit = Mathf.Clamp(outfitIndex, 0, appearances.outfits.Length - 1);
            int clampedHead = Mathf.Clamp(headIndex, 0, appearances.heads.Length - 1);
            var outfit = appearances.outfits[clampedOutfit];
            BambooProbeAppearances.Pose pose = null;
            if (outfit.poses != null && outfit.poses.Length > 0)
            {
                for (int i = 0; i < outfit.poses.Length; i++)
                {
                    if (outfit.poses[i] != null && outfit.poses[i].id == poseId)
                    {
                        pose = outfit.poses[i];
                        break;
                    }
                }
                if (pose == null) pose = outfit.poses[0];
            }
            if (pose == null) return;
            int dir = facing < 0 ? -1 : 1;

            if (layers.figure != null)
                layers.figure.localScale = new Vector3(dir, 1f, 1f);

            if (layers.body != null)
            {
                layers.body.transform.localScale = Vector3.one;
                layers.body.sprite = pose.body;
                if (pose.body != null)
                    layers.body.transform.localPosition = BambooProbeVisual.Position(Vector2.zero, pose.body);
            }

            if (layers.front != null)
            {
                layers.front.sprite = pose.front;
                if (pose.front != null)
                    layers.front.transform.localPosition = BambooProbeVisual.Position(Vector2.zero, pose.front);
            }

            if (layers.head != null)
            {
                var selectedHead = appearances.heads[clampedHead];
                bool useHitHead = hit && selectedHead.hit != null;
                layers.head.sprite = useHitHead ? selectedHead.hit : pose.actionHead ? selectedHead.action : selectedHead.idle;
                if (layers.head.sprite != null && pose.headTopLeft != null && clampedHead < pose.headTopLeft.Length)
                {
                    BambooProbeVisual.ComputeHeadPose(selectedHead.id, layers.head.sprite, pose.headTopLeft[clampedHead],
                        pose.actionHead, useHitHead, out var hPos, out var hScale, out float hRot);
                    layers.head.transform.SetLocalPositionAndRotation(hPos, Quaternion.Euler(0f, 0f, hRot));
                    layers.head.transform.localScale = hScale;
                }
            }

            if (layers.weapon != null)
            {
                layers.weapon.sprite = (hasWeapon && stowed && !hit) ? (useBow ? appearances.bow : appearances.sword) : null;
                if (layers.weapon.sprite != null)
                    layers.weapon.transform.localPosition = BambooProbeVisual.Position(useBow ? pose.bowTopLeft : pose.swordTopLeft, layers.weapon.sprite);
            }

            if (layers.actionWeapon != null)
            {
                layers.actionWeapon.sprite = actionWeaponSprite;
                if (actionWeaponSprite != null)
                    layers.actionWeapon.transform.localPosition = BambooProbeVisual.Position(actionWeaponTopLeft, actionWeaponSprite);
            }

            if (layers.weaponHand != null)
            {
                layers.weaponHand.sprite = hand ? pose.hand : null;
                if (layers.weaponHand.sprite != null)
                    layers.weaponHand.transform.localPosition = BambooProbeVisual.Position(Vector2.zero, layers.weaponHand.sprite);
            }
        }

        public static bool ApplyDeathPose(
            in PlayerVisualLayers layers,
            BambooProbeAppearances appearances,
            float deathAge,
            int outfitIndex,
            int headIndex,
            int facing,
            float deathBlinkScale = DefaultDeathBlinkScale)
        {
            if (appearances == null) return false;
            float lift = BambooProbeVisual.DeathLift(deathAge);
            bool landed = deathAge >= 7f / 30f && lift == 0f;
            int dir = facing < 0 ? -1 : 1;

            if (landed && appearances.deathBlinkOpen != null)
            {
                if (layers.figure != null)
                {
                    layers.figure.localPosition = Vector3.zero;
                    layers.figure.localScale = new Vector3(dir, 1f, 1f);
                }
                float holdAge = Mathf.Max(0f, deathAge - 0.5f);
                float cycle = Mathf.Repeat(holdAge, 2.6f);
                bool eyesClosed = cycle >= 2.42f && appearances.deathBlinkClosed != null;
                if (layers.body != null)
                {
                    layers.body.sprite = eyesClosed ? appearances.deathBlinkClosed : appearances.deathBlinkOpen;
                    layers.body.transform.localScale = new Vector3(deathBlinkScale, deathBlinkScale, 1f);
                    if (layers.body.sprite != null)
                        layers.body.transform.localPosition = BambooProbeVisual.Position(Vector2.zero, layers.body.sprite) * deathBlinkScale;
                }
                if (layers.head != null) layers.head.sprite = null;
                if (layers.front != null) layers.front.sprite = null;
                if (layers.weapon != null) layers.weapon.sprite = null;
                if (layers.actionWeapon != null) layers.actionWeapon.sprite = null;
                if (layers.weaponHand != null) layers.weaponHand.sprite = null;
                return true;
            }

            ApplyCharacterPose(layers, appearances, outfitIndex, headIndex, 21,
                useBow: false, hasWeapon: false, stowed: false, hand: false, hit: true, facing: dir);
            if (layers.figure != null)
                layers.figure.localPosition = Vector3.up * lift;
            return false;
        }
    }
}

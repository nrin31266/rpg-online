using System;
using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuyenLo.Probes
{
    /// <summary>
    /// Shared visual & skill-VFX mold for all non-local player actors (Practice Duel rival,
    /// ambient town/academy AI players, and future networked remote players), built on top of
    /// the exact same BambooProbeAppearances & BambooProbeSkillPreview data as the local player.
    /// </summary>
    public sealed class PlayerActorRig : MonoBehaviour
    {
        private BambooProbeAppearances appearances;
        private BambooProbeSkillPreview.Catalog skillCatalog;
        private Sprite[] skillFragments;
        private Material sharedMaterial;

        private Transform figure;
        private SpriteRenderer body;
        private SpriteRenderer head;
        private SpriteRenderer front;
        private SpriteRenderer weapon;
        private SpriteRenderer actionWeapon;
        private SpriteRenderer weaponHand;
        private SpriteRenderer[] vfxLayers;
        private SortingGroup[] vfxGroups;
        private SpriteRenderer arrowRenderer;

        private int outfitIndex;
        private int headIndex;
        private bool useBow;
        private bool hasWeapon = true;

        private bool skillPlaying;
        private int activeSkillIndex;
        private int skillFacing = 1;
        private BambooProbeSkillPreview.Profile activeProfile;
        private BambooProbeSkillPreview.Frame[] activeFrames;
        private float skillStartedAt;
        private float skillHitDelay;
        private float skillActionLock;
        private Vector2 skillCastOrigin;
        private Vector2 skillTargetCenter;
        private int lastPoseFrame;
        private int lastBowPose;
        private int contactFrame;
        private int releaseFrame = -1;
        private bool bodyReleased;
        private Sprite arrowSprite;
        private Vector2 projectileOrigin;

        public int OutfitIndex => outfitIndex;
        public int HeadIndex => headIndex;
        public bool UseBow => useBow;
        public bool HasWeapon => hasWeapon;
        public bool HasSkillPlayback => skillPlaying;
        public Transform FigureTransform => figure;
        public SpriteRenderer WeaponBackRenderer => weapon;
        public SpriteRenderer BodyRenderer => body;
        public SpriteRenderer HeadRenderer => head;
        public SpriteRenderer FrontRenderer => front;

        private PlayerVisualLayers Layers => new PlayerVisualLayers
        {
            figure = figure,
            body = body,
            head = head,
            front = front,
            weapon = weapon,
            actionWeapon = actionWeapon,
            weaponHand = weaponHand
        };

        private int figureOrder = PlayerVisualCore.RemotePlayerGroupOrder;

        public void Configure(
            BambooProbeAppearances appearancesAsset,
            BambooProbeSkillPreview skillSource,
            Material spriteMaterial,
            int outfitIdx,
            int headIdx,
            bool bow,
            bool armed = true, bool localPlayer = false)
        {
            figureOrder = localPlayer ? PlayerVisualCore.LocalPlayerGroupOrder : PlayerVisualCore.RemotePlayerGroupOrder;
            appearances = appearancesAsset;
            sharedMaterial = spriteMaterial;
            transform.localScale = Vector3.one;
            outfitIndex = appearances != null && appearances.outfits.Length > 0
                ? Mathf.Clamp(outfitIdx, 0, appearances.outfits.Length - 1)
                : 0;
            headIndex = appearances != null && appearances.heads.Length > 0
                ? Mathf.Clamp(headIdx, 0, appearances.heads.Length - 1)
                : 0;
            useBow = bow;
            hasWeapon = armed;

            if (skillSource != null && skillSource.TryGetSkillSources(out var srcText, out var atlas, out var fallbackMat))
            {
                BambooProbeSkillPreview.TryGetSharedAssets(srcText, atlas, out skillCatalog, out skillFragments);
                if (sharedMaterial == null) sharedMaterial = fallbackMat;
            }

            EnsureHierarchy();
            PresentLocomotion(0f, 1, moving: false, dead: false, deathAge: 0f, hitAge: 99f);
        }

        public void ApplyGearAppearance(IReadOnlyDictionary<EquipmentSlot, ItemInstance> gear, ArenaItemCatalog catalog, int fallbackClass)
        {
            PlayerVisualCore.ResolveAppearanceFromGear(gear, catalog, appearances, fallbackClass,
                out outfitIndex, out useBow, out hasWeapon);
        }

        public bool SetOutfitById(string outfitId)
        {
            if (appearances == null || appearances.outfits == null || appearances.outfits.Length == 0) return false;
            outfitIndex = PlayerVisualCore.ResolveOutfitIndex(appearances, outfitId);
            for (int i = 0; i < appearances.outfits.Length; i++)
            {
                if (appearances.outfits[i] != null && string.Equals(appearances.outfits[i].id, outfitId, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private void EnsureHierarchy()
        {
            if (figure == null)
            {
                var existing = transform.Find("Figure");
                figure = existing != null ? existing : new GameObject("Figure").transform;
                figure.SetParent(transform, false);
            }
            figure.localScale = Vector3.one;

            SpriteRenderer MakeLayer(string label, int order)
            {
                var child = figure.Find(label);
                var go = child != null ? child.gameObject : new GameObject(label);
                go.transform.SetParent(figure, false);
                var sr = go.GetComponent<SpriteRenderer>();
                if (sr == null) sr = go.AddComponent<SpriteRenderer>();
                if (sharedMaterial != null) sr.sharedMaterial = sharedMaterial;
                sr.sortingOrder = order;
                return sr;
            }

            if (weapon == null) weapon = MakeLayer("WeaponBack", PlayerVisualCore.SortingOrderWeaponBack);
            if (body == null) body = MakeLayer("Body", PlayerVisualCore.SortingOrderBody);
            if (head == null) head = MakeLayer("Head", PlayerVisualCore.SortingOrderHead);
            if (front == null) front = MakeLayer("Front", PlayerVisualCore.SortingOrderFront);
            if (actionWeapon == null) actionWeapon = MakeLayer("ActionWeapon", PlayerVisualCore.SortingOrderActionWeapon);
            if (weaponHand == null) weaponHand = MakeLayer("WeaponHand", PlayerVisualCore.SortingOrderWeaponHand);
            PlayerVisualCore.ApplyCanonicalSorting(Layers, figureOrder);

            int neededLayers = 0;
            if (skillCatalog?.profiles != null)
            {
                foreach (var p in skillCatalog.profiles)
                    foreach (var seq in new[] { p.stand, p.fly })
                        if (seq != null)
                            foreach (var f in seq)
                                if (f.outfits != null)
                                    foreach (var o in f.outfits)
                                        neededLayers = Mathf.Max(neededLayers, (f.draws?.Length ?? 0) + (o.draws?.Length ?? 0));
            }
            if (neededLayers > 0 && (vfxLayers == null || vfxLayers.Length < neededLayers))
            {
                vfxLayers = new SpriteRenderer[neededLayers];
                vfxGroups = new SortingGroup[neededLayers];
                for (int i = 0; i < neededLayers; i++)
                {
                    var sr = MakeLayer("ActorSkillVfx" + i, 190);
                    sr.sprite = null;
                    var sg = sr.GetComponent<SortingGroup>();
                    if (sg == null) sg = sr.gameObject.AddComponent<SortingGroup>();
                    sg.sortAtRoot = true;
                    sg.enabled = false;
                    vfxLayers[i] = sr;
                    vfxGroups[i] = sg;
                }
            }

            if (arrowRenderer == null)
            {
                var arrChild = transform.Find("ActorCombatArrow");
                var arrGo = arrChild != null ? arrChild.gameObject : new GameObject("ActorCombatArrow");
                arrGo.transform.SetParent(transform, false);
                arrowRenderer = arrGo.GetComponent<SpriteRenderer>();
                if (arrowRenderer == null) arrowRenderer = arrGo.AddComponent<SpriteRenderer>();
                if (sharedMaterial != null) arrowRenderer.sharedMaterial = sharedMaterial;
                arrowRenderer.sortingOrder = 200;
                arrowRenderer.sprite = null;
            }
        }

        public void StopSkill()
        {
            skillPlaying = false;
            if (arrowRenderer != null) arrowRenderer.sprite = null;
            if (vfxLayers != null)
            {
                for (int i = 0; i < vfxLayers.Length; i++)
                    if (vfxLayers[i] != null) vfxLayers[i].sprite = null;
            }
        }

        public void PlaySkill(int skillIndex, int facing, Vector2 origin, Vector2 targetCenter, float hitDelay, float actionLock, float now = -1f)
        {
            if (skillCatalog?.profiles == null || skillFragments == null || skillIndex < 0 || skillIndex >= skillCatalog.profiles.Length)
                return;
            StopSkill();
            EnsureHierarchy();
            activeSkillIndex = skillIndex;
            activeProfile = skillCatalog.profiles[skillIndex];
            activeFrames = activeProfile.stand;
            if (activeFrames == null || activeFrames.Length == 0) return;
            skillFacing = facing < 0 ? -1 : 1;
            skillCastOrigin = origin;
            skillTargetCenter = targetCenter;
            skillStartedAt = now >= 0f ? now : Time.time;
            skillHitDelay = Mathf.Max(0.05f, hitDelay);
            skillActionLock = Mathf.Max(0.1f, actionLock);
            skillPlaying = true;
            bodyReleased = false;
            arrowSprite = null;
            lastPoseFrame = 0;
            contactFrame = 0;
            releaseFrame = -1;

            bool foundProjectile = false;
            for (int i = 0; i < activeFrames.Length; i++)
            {
                if (activeFrames[i].hasPose) lastPoseFrame = i;
                var draws = activeFrames[i].draws;
                if (draws == null) continue;
                for (int d = 0; d < draws.Length; d++)
                {
                    if (!foundProjectile && draws[d].role == "projectile")
                    {
                        arrowSprite = skillFragments[draws[d].sprite];
                        foundProjectile = true;
                        releaseFrame = i;
                    }
                    if (contactFrame == 0 && draws[d].role == "target-impact")
                        contactFrame = i;
                }
            }

            lastBowPose = 0;
            if (activeProfile.bow)
            {
                for (int i = 0; i <= lastPoseFrame; i++)
                {
                    var draws = activeFrames[i].outfits[0].draws;
                    for (int d = 0; d < draws.Length; d++)
                        if (draws[d].order == 230) lastBowPose = i;
                }
            }

            projectileOrigin = skillCastOrigin + new Vector2(0.2f * skillFacing, 0.55f);
            var muzzle = skillCatalog.profiles[4].stand[0];
            string targetOutfitId = appearances.outfits[outfitIndex].id;
            if (muzzle.outfits != null)
            {
                foreach (var o in muzzle.outfits)
                {
                    if (!string.Equals(o.id, targetOutfitId, StringComparison.Ordinal)) continue;
                    foreach (var d in o.draws)
                    {
                        if (d.order == 230)
                        {
                            var p = BambooProbeVisual.Position(new Vector2(d.x, d.y), skillFragments[d.sprite]);
                            projectileOrigin = skillCastOrigin + new Vector2(p.x * skillFacing, p.y);
                            break;
                        }
                    }
                }
            }
        }

        private float ProjectileReleaseAt => BambooProbeCombatSession.BowReleaseDelay(activeSkillIndex);

        private float BowStowAt => Mathf.Max(skillHitDelay + .10f,
            ProjectileReleaseAt + (Mathf.Max(0, lastBowPose - releaseFrame) + 1) * BambooProbeSkillPreview.CombatSampleSeconds(activeSkillIndex));

        private float PoseEndAt => activeProfile != null && activeProfile.bow && releaseFrame >= 0
            ? BowStowAt + BambooProbeSkillPreview.CombatSampleSeconds(activeSkillIndex)
            : Mathf.Max(skillHitDelay + .12f, skillActionLock - .04f);

        private float SourceFrameAt(float age)
        {
            age = Mathf.Max(0f, age);
            if (activeProfile.bow && releaseFrame >= 0 && age < ProjectileReleaseAt)
                return age / ProjectileReleaseAt * releaseFrame;
            if (age < skillHitDelay)
            {
                if (activeProfile.bow && releaseFrame >= 0)
                    return releaseFrame + (age - ProjectileReleaseAt) / Mathf.Max(0.01f, skillHitDelay - ProjectileReleaseAt) * (contactFrame - releaseFrame);
                return age / Mathf.Max(0.01f, skillHitDelay) * contactFrame;
            }
            return contactFrame + (age - skillHitDelay) / BambooProbeSkillPreview.CombatSampleSeconds(activeSkillIndex);
        }

        public void PresentMob(BambooProbeCombatSession.Mob mob, float now, Vector2 targetCenter)
        {
            if (mob == null || appearances == null) return;
            skillTargetCenter = targetCenter;
            bool dead = mob.hp <= 0 || mob.state == BambooProbeCombatSession.MobState.Dead;
            if (dead) StopSkill();
            float deathAge = dead ? Mathf.Max(0f, now - mob.deathAt) : 0f;
            float hitAge = mob.hitAt > 0f ? now - mob.hitAt : 100f;
            bool moving = mob.state == BambooProbeCombatSession.MobState.Chase ||
                          mob.state == BambooProbeCombatSession.MobState.Patrol ||
                          mob.state == BambooProbeCombatSession.MobState.Return;
            bool hurtFlash = !dead && hitAge >= 0f && hitAge < 0.11f;
            Color tint = hurtFlash ? Color.Lerp(new Color(1f, 0.56f, 0.52f, 1f), Color.white, hitAge / 0.11f) : Color.white;

            if (skillPlaying && !dead && TrySampleSkill(now, mob.position, moving, tint))
                return;

            PresentLocomotion(now, mob.facing, moving, dead, deathAge, hitAge, tint: tint);
        }

        float networkHitAt = float.NegativeInfinity;

        SpriteRenderer victimImpact;
        Sprite[] victimFrames;
        float victimImpactAt;

        public void NetworkHit(float now, Sprite[] impact = null)
        {
            networkHitAt = now;
            if (impact == null || impact.Length == 0) return;
            if (!victimImpact)
            {
                victimImpact = new GameObject("VictimImpact").AddComponent<SpriteRenderer>();
                victimImpact.transform.SetParent(transform, false);
                if (sharedMaterial) victimImpact.sharedMaterial = sharedMaterial;
                victimImpact.sortingOrder = 200;
            }
            victimFrames = impact;
            victimImpactAt = now;
            SampleImpact(now);
        }

        private void SampleImpact(float now)
        {
            if (victimFrames == null) return;
            int frame = Mathf.FloorToInt((now - victimImpactAt) / .04f);
            if ((uint)frame >= victimFrames.Length)
            {
                victimImpact.sprite = null;
                victimFrames = null;
                return;
            }
            var sprite = victimFrames[frame];
            victimImpact.sprite = sprite;
            if (sprite) victimImpact.transform.localPosition = Vector3.up * (sprite.bounds.size.y * .5f);
        }

        public void PresentNetwork(float now, int facing, bool moving, bool dead, float deathAge, bool airborne, float velY)
        {
            if (dead)
            {
                StopSkill();
                networkHitAt = float.NegativeInfinity;
            }
            // The victim can still be casting. Keep the hit separate from its own VFX.
            SampleImpact(now);
            float hitAge = now - networkHitAt;
            var tint = Color.Lerp(new Color(1f, .56f, .52f), Color.white, hitAge / .11f);
            // Keep an active skill's release and projectile, flash even during its wind-up.
            if (skillPlaying && TrySampleSkill(now, transform.position, moving, tint)) return;
            PresentLocomotion(now, facing, moving, dead, deathAge, hitAge, airborne, velY, tint);
        }

        private bool TrySampleSkill(float now, Vector2 currentPos, bool moving, Color tint)
        {
            if (!skillPlaying || activeFrames == null || activeProfile == null || vfxLayers == null)
                return false;
            float age = now - skillStartedAt;
            if (age >= skillActionLock && moving) bodyReleased = true;
            int idx = Mathf.FloorToInt(SourceFrameAt(age));
            if (idx < 0 || idx >= activeFrames.Length)
            {
                StopSkill();
                return false;
            }

            if (arrowRenderer != null)
            {
                bool showArrow = activeProfile.bow && arrowSprite != null && age >= ProjectileReleaseAt && age < skillHitDelay;
                arrowRenderer.sprite = showArrow ? arrowSprite : null;
                if (showArrow)
                {
                    float flightTime = Mathf.Max(0.01f, skillHitDelay - ProjectileReleaseAt);
                    float elapsed = Mathf.Clamp(age - ProjectileReleaseAt, 0f, flightTime);
                    float progress = (1f - Mathf.Pow(.68f, elapsed * 30f)) / Mathf.Max(1e-4f, 1f - Mathf.Pow(.68f, flightTime * 30f));
                    Vector2 arrowPos = Vector2.Lerp(projectileOrigin, skillTargetCenter, progress);
                    arrowRenderer.transform.position = arrowPos;
                    Vector2 dir = skillTargetCenter - projectileOrigin;
                    arrowRenderer.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                }
            }

            bool overridesPose = !bodyReleased && age < PoseEndAt;
            if (!overridesPose)
            {
                for (int i = 0; i < vfxLayers.Length; i++) if (vfxLayers[i] != null) vfxLayers[i].sprite = null;
                PresentLocomotion(now, skillFacing, moving, dead: false, deathAge: 0f, hitAge: 99f, tint: tint);
                return true;
            }

            var frame = activeFrames[idx];
            string outfitId = appearances.outfits[outfitIndex].id;
            BambooProbeSkillPreview.Outfit fitOutfit = null;
            if (frame.outfits != null)
                foreach (var o in frame.outfits)
                    if (o.id == outfitId) { fitOutfit = o; break; }
            if (fitOutfit == null && frame.outfits != null && frame.outfits.Length > 0)
                fitOutfit = frame.outfits[0];

            int poseIndex = activeProfile.bow && releaseFrame >= 0 && age >= ProjectileReleaseAt
                ? releaseFrame + Mathf.FloorToInt((age - ProjectileReleaseAt) / BambooProbeSkillPreview.CombatSampleSeconds(activeSkillIndex))
                : idx;
            bool stowBow = false;
            if (activeProfile.bow && age >= ProjectileReleaseAt)
            {
                stowBow = age >= BowStowAt;
                poseIndex = stowBow ? lastPoseFrame : Mathf.Min(poseIndex, lastBowPose);
            }

            var poseFrame = activeFrames[Mathf.Clamp(poseIndex, 0, lastPoseFrame)];
            BambooProbeSkillPreview.Outfit poseFit = fitOutfit;
            if (poseFrame.outfits != null)
                foreach (var o in poseFrame.outfits)
                    if (o.id == outfitId) { poseFit = o; break; }

            if (poseFrame.hasPose && poseFit != null)
                SamplePose(poseFrame.pose, poseFit.hand, skillFacing, stowed: stowBow, hit: false);

            int layerCursor = 0;
            if (!stowBow && poseFit?.draws != null)
            {
                for (int d = 0; d < poseFit.draws.Length && layerCursor < vfxLayers.Length; d++)
                    PaintDraw(layerCursor++, poseFit.draws[d], skillCastOrigin);
            }
            if (frame.draws != null)
            {
                for (int d = 0; d < frame.draws.Length && layerCursor < vfxLayers.Length; d++)
                {
                    var dr = frame.draws[d];
                    if (dr.role == "mob" || dr.role == "target-impact" || dr.role == "projectile" ||
                        (activeSkillIndex == 5 && (dr.role == "source-vfx-1" || dr.role == "source-vfx-2"))) continue;
                    PaintDraw(layerCursor++, dr, currentPos);
                }
            }
            for (; layerCursor < vfxLayers.Length; layerCursor++)
                if (vfxLayers[layerCursor] != null) vfxLayers[layerCursor].sprite = null;

            ApplyTint(tint);
            return true;
        }

        private void PaintDraw(int slot, BambooProbeSkillPreview.Draw draw, Vector2 anchorPos)
        {
            var sr = vfxLayers[slot];
            var sg = vfxGroups[slot];
            bool sourceVfx = draw.role != null && draw.role.StartsWith("source-vfx", StringComparison.Ordinal);
            sg.enabled = sourceVfx;
            sg.sortingOrder = draw.role == "source-vfx-0" ? PlayerVisualCore.RearSkillOrder : PlayerVisualCore.FrontSkillOrder;
            sr.sprite = draw.sprite >= 0 && draw.sprite < skillFragments.Length ? skillFragments[draw.sprite] : null;
            sr.sortingOrder = draw.order;
            if (sr.sprite == null) return;
            if (draw.world || sourceVfx)
            {
                int figScale = figure.localScale.x < 0 ? -1 : 1;
                sr.transform.localScale = new Vector3(skillFacing * figScale, 1f, 1f);
                var local = BambooProbeVisual.Position(new Vector2(draw.x, draw.y), sr.sprite);
                sr.transform.position = skillCastOrigin + new Vector2(local.x * skillFacing, local.y);
            }
            else
            {
                sr.transform.localScale = Vector3.one;
                sr.transform.localPosition = BambooProbeVisual.Position(new Vector2(draw.x, draw.y), sr.sprite);
            }
        }

        public void PresentLocomotion(float now, int facing, bool moving, bool dead, float deathAge, float hitAge, bool airborne = false, float velY = 0f, Color? tint = null)
        {
            if (appearances == null) return;
            EnsureHierarchy();
            if (arrowRenderer != null) arrowRenderer.sprite = null;
            if (vfxLayers != null)
            {
                for (int i = 0; i < vfxLayers.Length; i++)
                    if (vfxLayers[i] != null) vfxLayers[i].sprite = null;
            }

            int dir = facing < 0 ? -1 : 1;
            figure.localPosition = Vector3.zero;
            figure.localScale = new Vector3(dir, 1f, 1f);
            body.transform.localScale = Vector3.one;

            if (dead)
            {
                PlayerVisualCore.ApplyDeathPose(Layers, appearances, deathAge, outfitIndex, headIndex, dir);
                ApplyTint(tint ?? Color.white);
                return;
            }

            int poseId;
            if (hitAge >= 0f && hitAge < 0.12f)
                poseId = 21;
            else if (airborne)
                poseId = velY > 0.1f ? 7 : 12;
            else if (moving)
                poseId = 2 + Mathf.Min(4, (int)(Mathf.Repeat(now, 0.4f) / 0.08f));
            else
                poseId = BambooProbeVisual.IdlePoseAt(now);

            SamplePose(poseId, hand: false, dir, stowed: true, hit: poseId == 21);
            ApplyTint(tint ?? Color.white);
        }

        private void SamplePose(int id, bool hand, int dir, bool stowed, bool hit)
        {
            PlayerVisualCore.ApplyCharacterPose(Layers, appearances, outfitIndex, headIndex, id,
                useBow, hasWeapon, stowed, hand, hit, dir);
        }

        private void ApplyTint(Color c)
        {
            if (body != null) body.color = c;
            if (head != null) head.color = c;
            if (front != null) front.color = c;
            if (weapon != null) weapon.color = c;
            if (actionWeapon != null) actionWeapon.color = c;
            if (weaponHand != null) weaponHand.color = c;
        }
    }
}

using TMPro;
using UnityEngine;

namespace HuyenLo.Probes.UI
{
    public sealed class ArenaUiTheme : ScriptableObject
    {
        [Header("Fonts & Materials")]
        public TMP_FontAsset bodyRegular;
        public TMP_FontAsset bodyMedium;
        public TMP_FontAsset bodyBold;
        public TMP_FontAsset titleBold;
        public TMP_FontAsset fallbackFont;
        public Material hudOutlinedMaterial;
        public Material hudMediumOutlinedMaterial;
        public Material hudBoldOutlinedMaterial;
        public Material titleOutlinedMaterial;
        public Material panelCleanMaterial;

        public Material GetOutlinedMaterial(TMP_FontAsset font)
        {
            if (font == null) return hudOutlinedMaterial;
            if (font == titleBold && titleOutlinedMaterial != null) return titleOutlinedMaterial;
            if (font == bodyBold && hudBoldOutlinedMaterial != null) return hudBoldOutlinedMaterial;
            if (font == bodyMedium && hudMediumOutlinedMaterial != null) return hudMediumOutlinedMaterial;
            if (font == bodyRegular && hudOutlinedMaterial != null) return hudOutlinedMaterial;
            return null;
        }

        [Header("Frames, Buttons & Scroll")]
        public Sprite panel;
        public Sprite tooltip;
        public Sprite tooltipTail;
        public Sprite banner;
        public Sprite divider;
        public Sprite hudBarBg;
        public Sprite hudBarFrame;
        public Sprite hudSlotBg;
        public Sprite hudSlotFrameOverlay;
        public Sprite hudPillBg;
        public Sprite hudSubpanel;
        public Sprite hudUtilBtn;
        public Sprite hudActionSquare;
        public Sprite buttonNormal;
        public Sprite buttonHover;
        public Sprite buttonPressed;
        public Sprite buttonDisabled;
        public Sprite tabActive;
        public Sprite tabIdle;
        public Sprite scrollTrack;
        public Sprite scrollThumb;

        [Header("Meters & HUD")]
        public Sprite meterTrack;
        public Sprite meterHp;
        public Sprite meterMp;
        public Sprite meterExp;
        public Sprite meterExpBright;
        public Sprite meterMobFire;
        public Sprite meterMobIce;
        public Sprite hudLevelBadge;
        public Sprite keycap;
        public Sprite classSword;
        public Sprite classBow;
        public Sprite cooldownRing;
        public Sprite menuIcon;
        public Sprite focusAuto;
        public Sprite focusPinned;

        [Header("Slots, Rarity & Selection")]
        public Sprite slotItem;
        public Sprite slotSkill;
        public Sprite slotSelection;
        public Sprite keyboardFocus;
        public Sprite arenaFocus;
        public Sprite slotUnavailableOverlay;
        public Sprite rarityCommon;
        public Sprite rarityUncommon;
        public Sprite rarityRare;
        public Sprite rarityEpic;

        [Header("Equipment Slot Glyphs")]
        public Sprite equipWeapon;
        public Sprite equipArmor;
        public Sprite equipRing;
        public Sprite equipNecklace;
        public Sprite equipJadeCharm;
        public Sprite equipSpiritSeal;

        [Header("Glyphs & Status")]
        public Sprite arrowLeft;
        public Sprite arrowRight;
        public Sprite arrowDouble;
        public Sprite questGuideArrow;
        public Sprite check;
        public Sprite cross;
        public Sprite lockIcon;
        public Sprite unlockIcon;
        public Sprite enhanceStarOn;
        public Sprite enhanceStarOff;
        public Sprite questBound;
        public Sprite pending;
        [Header("Utilities & Status")]
        public Sprite mapInfoIcon;
        public Sprite worldMapSprite;
        public Sprite startMenuBackdrop;
        public Sprite chatIcon;
        public Sprite trackerPinOn;
        public Sprite trackerPinOff;
        public Sprite questAvailable;
        public Sprite questReady;
        public Sprite specialGate;
        public Sprite utilBag;
        public Sprite utilSettings;
        public Sprite utilAuto;
        public Sprite npcTalk;
        public Sprite arenaKey;
        public Sprite arenaQuantity;
        public Sprite goldIcon;
        public Sprite statusBurn;
        public Sprite statusFreeze;
        public Sprite statusSlow;
        public Sprite[] skillIcons;   // 0: Tan Lu, 1..3: Kiem S1..S3, 4..6: Cung S1..S3
        public Sprite[] passiveIcons; // 0: Kiem Cot, 1: Kiem Y, 2: Linh Muc, 3: Xuyen Duong

        public Sprite RarityFrame(int rarityIndex) => rarityIndex switch
        {
            1 => rarityUncommon,
            2 => rarityRare,
            3 => rarityEpic,
            _ => rarityCommon
        };
    }
}

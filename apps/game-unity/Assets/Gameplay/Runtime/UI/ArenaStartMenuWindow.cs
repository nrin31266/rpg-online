using System;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Online;
using HuyenLo.Probes.Profile;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    /// <summary>
    /// Full-screen Start Menu with online accounts and an explicit offline path:
    /// Full-screen Title Landing (Continue as last account / Login / Register)
    /// -> Login / Register -> Create Character (Name + Hair preview via PlayerPortraitPreview)
    /// -> Select Character -> Request a ticket (online) or enter the local world (offline).
    /// </summary>
    public sealed class ArenaStartMenuWindow : MonoBehaviour
    {
        public enum ScreenMode
        {
            Landing = 0,
            Login = 1,
            Register = 2,
            CreateCharacter = 3,
            SelectCharacter = 4
        }

        private static readonly string[] HairNames = { "Tóc Búi", "Đuôi Ngựa", "Tóc Xõa" };

        private ArenaUiRouter router;
        private Canvas hostCanvas;
        private bool built;
        private ScreenMode mode;
        private OfflineAccountRecord activeAccount;
        private int chosenHeadIndex;
        private float openedAt;
        private bool useOnlineMode;
        private bool requestInFlight;
        private int requestVersion;
        private int healthVersion;
        private CanvasGroup inputGroup;
        private const int CharacterLimit = 5;
        private static OnlineSessionState Session => OnlineRuntimeRegistry.ActiveSession;
        private bool? backendReachable;
        private DateTimeOffset ticketExpiry;

        private Image backdropImage;
        private Image vignetteImage;
        private TMP_Text serverBadgeText;
        private TMP_Text landingTaglineText;
        private Button modeSwitchBtn;
        private TMP_Text modeSwitchLabel;

        // Landing full-screen title + dock
        private GameObject landingPane;
        private RectTransform landingDockRect;
        private Button continueBtn;
        private TMP_Text continueLabel;
        private Button goLoginBtn;
        private Button goRegisterBtn;

        // Centered framed card for Auth / Create / Select
        private GameObject cardRoot;
        private RectTransform cardRect;
        private TMP_Text subtitleText;
        private TMP_Text errorText;

        // Auth controls
        private GameObject authPane;
        private TMP_Text authHeaderText;
        private TMP_Text authRuleText;
        const string LastOnlineUser = "huyenlo_last_online_user";
        private TMP_InputField usernameField;
        private TMP_InputField passwordField;
        private Button authBackBtn;
        private Button authSubmitBtn;
        private TMP_Text authSubmitLabel;

        // Create / Select controls using shared PlayerPortraitPreview
        private GameObject characterPane;
        private TMP_Text charPaneTitle;
        private PlayerPortraitPreview portraitPreview;

        // Create right side
        private GameObject createRightPane;
        private TMP_InputField charNameField;
        private readonly Button[] hairBtns = new Button[3];
        private Button createBackBtn;
        private Button createStartBtn;

        // Select right side
        private GameObject selectRightPane;
        private TMP_Text selectCharNameText;
        private TMP_Text selectCharMetaText;
        private TMP_Text selectAccountMetaText;
        private Button selectEnterBtn;
        private Button selectExitBtn;
        private Button previousBtn;
        private Button nextBtn;
        private Button addCharacterBtn;

        private RectTransform focusFrameRect;
        private float modeChangedAt;

        public ScreenMode CurrentMode => mode;
        public bool IsOpen => gameObject.activeSelf;

        public void Initialize(ArenaUiRouter owner)
        {
            router = owner;
        }

        public void Open(bool forceLanding = false)
        {
            EnsureBuilt();
            gameObject.SetActive(true);
            openedAt = Time.unscaledTime;
            CancelRequest();
            useOnlineMode = !OnlineConfig.ForceOfflineCli &&
                (OnlineConfig.ForceOnlineCli || (!ArenaUiRouter.IsAutomatedTestRun() && PlayerPrefs.GetInt("huyenlo_prefer_offline", 0) == 0));
            string api = useOnlineMode ? OnlineConfig.ApiBaseUrl : null;
            if (!useOnlineMode || Session.apiBaseUrl != api) Session.Clear();
            Session.isOnlineMode = useOnlineMode;
            Session.apiBaseUrl = api;
            activeAccount = null;
            chosenHeadIndex = 0;
            UpdateModeBadge();
            if (useOnlineMode) _ = ProbeBackendHealthAsync();
            ShowMode(ScreenMode.Landing, clearError: true);
        }

        public void Close()
        {
            if (focusFrameRect != null) focusFrameRect.gameObject.SetActive(false);
            if (gameObject != null) gameObject.SetActive(false);
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            var theme = router != null ? router.Theme : null;

            var rootRt = (RectTransform)transform;
            ArenaUiStyle.Stretch(rootRt);
            hostCanvas = gameObject.AddComponent<Canvas>();
            hostCanvas.overrideSorting = true;
            hostCanvas.sortingOrder = 600;
            gameObject.AddComponent<GraphicRaycaster>();
            inputGroup = gameObject.AddComponent<CanvasGroup>();

            // 1. Full-screen pixelated game-world key art backdrop (covers any aspect ratio via EnvelopeParent)
            var bgHost = ArenaUiStyle.CreateRect("StartMenuBackdropHost", transform);
            ArenaUiStyle.Stretch(bgHost);
            var bgMask = bgHost.gameObject.AddComponent<RectMask2D>();
            bgMask.enabled = true;
            var fallbackFill = bgHost.gameObject.AddComponent<Image>();
            fallbackFill.color = new Color(0.06f, 0.11f, 0.13f, 1f);
            fallbackFill.raycastTarget = true;

            var bgGo = ArenaUiStyle.CreateRect("StartMenuBackdrop", bgHost);
            backdropImage = bgGo.gameObject.AddComponent<Image>();
            backdropImage.raycastTarget = false;
            backdropImage.preserveAspect = false;
            var bgSprite = theme != null ? theme.startMenuBackdrop : null;
            if (bgSprite != null)
            {
                backdropImage.sprite = bgSprite;
                backdropImage.color = Color.white;
                var fitter = bgGo.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = bgSprite.rect.width / Mathf.Max(1f, bgSprite.rect.height);
            }
            else
            {
                ArenaUiStyle.Stretch(bgGo);
                backdropImage.color = new Color(0.08f, 0.14f, 0.16f, 1f);
            }

            // Soft ink vignette so UI text & cards always maintain crisp contrast
            var vigRt = ArenaUiStyle.CreateRect("BackdropVignette", transform);
            ArenaUiStyle.Stretch(vigRt);
            vignetteImage = vigRt.gameObject.AddComponent<Image>();
            vignetteImage.color = new Color(0.04f, 0.06f, 0.08f, 0.24f);
            vignetteImage.raycastTarget = false;

            // Subtle server & mode toggle bar in bottom-left
            serverBadgeText = ArenaUiStyle.CreateText("ServerBadge", transform, theme,
                "Máy chủ: Nội bộ (Offline) · Huyền Lộ", 11.5f, new Color(0.86f, 0.89f, 0.85f, 0.85f),
                TextAlignmentOptions.BottomLeft, outlined: true);
            serverBadgeText.rectTransform.anchorMin = serverBadgeText.rectTransform.anchorMax = new Vector2(0f, 0f);
            serverBadgeText.rectTransform.pivot = new Vector2(0f, 0f);
            serverBadgeText.rectTransform.anchoredPosition = new Vector2(16f, 10f);
            serverBadgeText.rectTransform.sizeDelta = new Vector2(440f, 22f);

            modeSwitchBtn = ArenaUiStyle.CreateButton("ModeSwitchBtn", transform, theme, "Chế độ: Online", 136f, 24f, 11f, ToggleOnlineOfflineMode);
            var modeRt = (RectTransform)modeSwitchBtn.transform;
            modeRt.anchorMin = modeRt.anchorMax = new Vector2(1f, 0f);
            modeRt.pivot = new Vector2(1f, 0f);
            modeRt.anchoredPosition = new Vector2(-16f, 10f);
            modeSwitchLabel = modeSwitchBtn.GetComponentInChildren<TMP_Text>();

            BuildLandingPane(transform, theme);
            BuildModalCard(transform, theme);

            var focusSprite = theme != null ? (theme.keyboardFocus != null ? theme.keyboardFocus : theme.slotSelection) : null;
            var focusImg = ArenaUiStyle.CreateSlicedImage("StartMenuFocusFrame", transform, focusSprite, 1.0f);
            focusImg.color = new Color(1.00f, 0.88f, 0.42f, 0.96f);
            focusImg.raycastTarget = false;
            focusFrameRect = focusImg.rectTransform;
            focusFrameRect.gameObject.SetActive(false);
        }

        private void BuildLandingPane(Transform parent, ArenaUiTheme theme)
        {
            var rt = ArenaUiStyle.CreateRect("LandingPane", parent);
            ArenaUiStyle.Stretch(rt);
            landingPane = rt.gameObject;

            // Upper-center floating RPG title crest over the misty sky
            var crest = ArenaUiStyle.CreateRect("TitleCrest", rt);
            crest.anchorMin = crest.anchorMax = new Vector2(0.5f, 0.81f);
            crest.pivot = new Vector2(0.5f, 0.5f);
            crest.anchoredPosition = Vector2.zero;
            crest.sizeDelta = new Vector2(560f, 118f);

            var mainTitle = ArenaUiStyle.CreateText("GameTitle", crest, theme, "HUYỀN LỘ", 44f,
                ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, title: true, outlined: true);
            mainTitle.rectTransform.anchorMin = mainTitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            mainTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            mainTitle.rectTransform.anchoredPosition = Vector2.zero;
            mainTitle.rectTransform.sizeDelta = new Vector2(540f, 54f);

            var divImg = ArenaUiStyle.CreateRect("TitleDivider", crest).gameObject.AddComponent<Image>();
            divImg.sprite = theme != null ? theme.divider : null;
            divImg.color = new Color(0.92f, 0.78f, 0.44f, 0.85f);
            divImg.raycastTarget = false;
            divImg.rectTransform.anchorMin = divImg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            divImg.rectTransform.pivot = new Vector2(0.5f, 1f);
            divImg.rectTransform.anchoredPosition = new Vector2(0f, -58f);
            divImg.rectTransform.sizeDelta = new Vector2(260f, 3f);

            landingTaglineText = ArenaUiStyle.CreateText("GameTagline", crest, theme,
                "Giang Hồ Khởi Nguyên · Bản Thử Nghiệm Offline", 14f,
                new Color(0.96f, 0.94f, 0.88f, 0.96f), TextAlignmentOptions.Center, bold: true, outlined: true);
            landingTaglineText.rectTransform.anchorMin = landingTaglineText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            landingTaglineText.rectTransform.pivot = new Vector2(0.5f, 1f);
            landingTaglineText.rectTransform.anchoredPosition = new Vector2(0f, -68f);
            landingTaglineText.rectTransform.sizeDelta = new Vector2(540f, 24f);

            // Lower-center sleek translucent action dock over the stone courtyard
            var dock = ArenaUiStyle.CreateSlicedImage("LandingDock", rt, theme != null ? theme.panel : null, 1f);
            dock.color = new Color(0.92f, 0.90f, 0.88f, 0.94f);
            landingDockRect = dock.rectTransform;
            landingDockRect.anchorMin = landingDockRect.anchorMax = new Vector2(0.5f, 0.09f);
            landingDockRect.pivot = new Vector2(0.5f, 0f);
            landingDockRect.anchoredPosition = Vector2.zero;
            landingDockRect.sizeDelta = new Vector2(390f, 186f);

            var vlg = dock.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(24, 24, 18, 18);
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            continueBtn = ArenaUiStyle.CreateButton("ContinueBtn", dock.transform, theme, "Chơi tiếp", 330f, 44f, 15f, OnContinueClicked);
            continueLabel = continueBtn.GetComponentInChildren<TMP_Text>();
            if (continueLabel != null) continueLabel.color = ArenaUiStyle.TextGold;

            goLoginBtn = ArenaUiStyle.CreateButton("OpenLoginBtn", dock.transform, theme, "Đăng nhập", 330f, 42f, 14.5f,
                () => ShowMode(ScreenMode.Login, clearError: true));
            goRegisterBtn = ArenaUiStyle.CreateButton("OpenRegisterBtn", dock.transform, theme, "Đăng ký tài khoản", 330f, 42f, 14.5f,
                () => ShowMode(ScreenMode.Register, clearError: true));
        }

        private void BuildModalCard(Transform parent, ArenaUiTheme theme)
        {
            var card = ArenaUiStyle.CreateSlicedImage("StartCard", parent, theme != null ? theme.panel : null, 1f);
            cardRoot = card.gameObject;
            cardRect = card.rectTransform;
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(560f, 380f);

            var banner = ArenaUiStyle.CreateSlicedImage("TitleBanner", card.transform, theme != null ? theme.banner : null, 1f);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            banner.rectTransform.anchoredPosition = new Vector2(0f, -2f);
            banner.rectTransform.sizeDelta = new Vector2(260f, 40f);
            var title = ArenaUiStyle.CreateText("GameTitle", banner.transform, theme, "HUYỀN LỘ", 19f,
                ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, title: true, outlined: true);
            ArenaUiStyle.Stretch(title.rectTransform, 12f, 4f, 12f, 4f);

            subtitleText = ArenaUiStyle.CreateText("Subtitle", card.transform, theme, "", 12.5f,
                ArenaUiStyle.TextMuted, TextAlignmentOptions.Center, bold: false);
            subtitleText.rectTransform.anchorMin = subtitleText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            subtitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            subtitleText.rectTransform.anchoredPosition = new Vector2(0f, -32f);
            subtitleText.rectTransform.sizeDelta = new Vector2(480f, 22f);

            errorText = ArenaUiStyle.CreateText("ErrorBanner", card.transform, theme, "", 12.5f,
                ArenaUiStyle.TextRed, TextAlignmentOptions.Center, bold: true);
            errorText.rectTransform.anchorMin = errorText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            errorText.rectTransform.pivot = new Vector2(0.5f, 0f);
            errorText.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            errorText.rectTransform.sizeDelta = new Vector2(510f, 28f);
            errorText.richText = false;
            errorText.enableAutoSizing = true;
            errorText.fontSizeMin = 10f;
            errorText.fontSizeMax = 12.5f;

            BuildAuthPane(card.transform, theme);
            BuildCharacterPane(card.transform, theme);
        }

        private void BuildAuthPane(Transform parent, ArenaUiTheme theme)
        {
            var rt = ArenaUiStyle.CreateRect("AuthPane", parent);
            ArenaUiStyle.Stretch(rt, 36f, 40f, 36f, 60f);
            authPane = rt.gameObject;

            authHeaderText = ArenaUiStyle.CreateText("AuthHeader", rt, theme, "", 16f, ArenaUiStyle.TextGold,
                TextAlignmentOptions.Center, bold: true);
            authHeaderText.rectTransform.anchorMin = authHeaderText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            authHeaderText.rectTransform.pivot = new Vector2(0.5f, 1f);
            authHeaderText.rectTransform.anchoredPosition = Vector2.zero;
            authHeaderText.rectTransform.sizeDelta = new Vector2(440f, 24f);

            authRuleText = ArenaUiStyle.CreateText("AuthRules", rt, theme,
                "Tài khoản & mật khẩu tối thiểu 4 ký tự, chỉ gồm chữ thường (a-z) và số (0-9).",
                11.5f, ArenaUiStyle.TextMuted, TextAlignmentOptions.Center);
            authRuleText.rectTransform.anchorMin = authRuleText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            authRuleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            authRuleText.rectTransform.anchoredPosition = new Vector2(0f, -26f);
            authRuleText.rectTransform.sizeDelta = new Vector2(468f, 22f);

            var uLbl = ArenaUiStyle.CreateText("UserLabel", rt, theme, "Tên tài khoản", 13f, ArenaUiStyle.TextLight);
            uLbl.rectTransform.anchorMin = uLbl.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            uLbl.rectTransform.pivot = new Vector2(0.5f, 1f);
            uLbl.rectTransform.anchoredPosition = new Vector2(0f, -58f);
            uLbl.rectTransform.sizeDelta = new Vector2(360f, 20f);

            usernameField = ArenaUiStyle.CreateInputField("UsernameField", rt, theme, "vd: nguyenvana01", 360f, 36f, 14f);
            usernameField.characterLimit = 20;
            usernameField.onValidateInput += ValidateCredentialChar;
            var uRt = usernameField.GetComponent<RectTransform>();
            uRt.anchorMin = uRt.anchorMax = new Vector2(0.5f, 1f);
            uRt.pivot = new Vector2(0.5f, 1f);
            uRt.anchoredPosition = new Vector2(0f, -80f);

            var pLbl = ArenaUiStyle.CreateText("PassLabel", rt, theme, "Mật khẩu", 13f, ArenaUiStyle.TextLight);
            pLbl.rectTransform.anchorMin = pLbl.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            pLbl.rectTransform.pivot = new Vector2(0.5f, 1f);
            pLbl.rectTransform.anchoredPosition = new Vector2(0f, -128f);
            pLbl.rectTransform.sizeDelta = new Vector2(360f, 20f);

            passwordField = ArenaUiStyle.CreateInputField("PasswordField", rt, theme, "Tối thiểu 4 ký tự...", 360f, 36f, 14f, TMP_InputField.ContentType.Password);
            passwordField.characterLimit = 20;
            passwordField.onValidateInput += ValidateCredentialChar;
            var pRt = passwordField.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = new Vector2(0.5f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.anchoredPosition = new Vector2(0f, -150f);

            var btnRow = ArenaUiStyle.CreateRect("AuthButtons", rt);
            btnRow.anchorMin = btnRow.anchorMax = new Vector2(0.5f, 0f);
            btnRow.pivot = new Vector2(0.5f, 0f);
            btnRow.anchoredPosition = new Vector2(0f, 16f);
            btnRow.sizeDelta = new Vector2(360f, 44f);
            var hlg = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            authBackBtn = ArenaUiStyle.CreateButton("AuthBackBtn", btnRow, theme, "Quay lại", 150f, 42f, 14f,
                () => ShowMode(ScreenMode.Landing, clearError: true));
            authSubmitBtn = ArenaUiStyle.CreateButton("AuthSubmitBtn", btnRow, theme, "Xác nhận", 190f, 42f, 14.5f, OnAuthSubmitted);
            authSubmitLabel = authSubmitBtn.GetComponentInChildren<TMP_Text>();
        }

        private void BuildCharacterPane(Transform parent, ArenaUiTheme theme)
        {
            var rt = ArenaUiStyle.CreateRect("CharacterPane", parent);
            ArenaUiStyle.Stretch(rt, 24f, 42f, 24f, 58f);
            characterPane = rt.gameObject;

            charPaneTitle = ArenaUiStyle.CreateText("CharPaneTitle", rt, theme, "", 15.5f, ArenaUiStyle.TextGold,
                TextAlignmentOptions.Center, bold: true);
            charPaneTitle.rectTransform.anchorMin = charPaneTitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            charPaneTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            charPaneTitle.rectTransform.anchoredPosition = Vector2.zero;
            charPaneTitle.rectTransform.sizeDelta = new Vector2(500f, 24f);

            var cols = ArenaUiStyle.CreateRect("CharColumns", rt);
            ArenaUiStyle.Stretch(cols, 4f, 4f, 4f, 30f);
            var hlg = cols.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 18f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            // Left column: shared live animated actor preview box
            var previewBox = ArenaUiStyle.CreateSlicedImage("PreviewBox", cols, theme != null ? theme.hudSubpanel : null, 1f);
            previewBox.rectTransform.sizeDelta = new Vector2(180f, 0f);
            previewBox.gameObject.AddComponent<RectMask2D>();
            var previewContainer = ArenaUiStyle.CreateRect("PreviewRoot", previewBox.transform);
            ArenaUiStyle.Stretch(previewContainer);
            portraitPreview = PlayerPortraitPreview.Create(previewContainer, 1.24f, new Vector2(0f, -86f));

            // Right column container
            var rightCol = ArenaUiStyle.CreateRect("RightColumn", cols);
            rightCol.sizeDelta = new Vector2(304f, 0f);

            // Create right side
            var createRt = ArenaUiStyle.CreateRect("CreateRight", rightCol);
            ArenaUiStyle.Stretch(createRt);
            createRightPane = createRt.gameObject;

            var nameLbl = ArenaUiStyle.CreateText("CharNameLbl", createRt, theme, "Tên nhân vật (2–16 ký tự)", 13f, ArenaUiStyle.TextLight);
            nameLbl.rectTransform.anchorMin = nameLbl.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            nameLbl.rectTransform.pivot = new Vector2(0.5f, 1f);
            nameLbl.rectTransform.anchoredPosition = new Vector2(0f, -4f);
            nameLbl.rectTransform.sizeDelta = new Vector2(296f, 20f);

            charNameField = ArenaUiStyle.CreateInputField("CharacterNameField", createRt, theme, "Nhập tên hiệp khách...", 296f, 36f, 14f);
            charNameField.characterLimit = 16;
            var cnRt = charNameField.GetComponent<RectTransform>();
            cnRt.anchorMin = cnRt.anchorMax = new Vector2(0.5f, 1f);
            cnRt.pivot = new Vector2(0.5f, 1f);
            cnRt.anchoredPosition = new Vector2(0f, -26f);

            var hairLbl = ArenaUiStyle.CreateText("HairLbl", createRt, theme, "Chọn kiểu tóc", 13f, ArenaUiStyle.TextLight);
            hairLbl.rectTransform.anchorMin = hairLbl.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            hairLbl.rectTransform.pivot = new Vector2(0.5f, 1f);
            hairLbl.rectTransform.anchoredPosition = new Vector2(0f, -72f);
            hairLbl.rectTransform.sizeDelta = new Vector2(296f, 20f);

            var hairRow = ArenaUiStyle.CreateRect("HairRow", createRt);
            hairRow.anchorMin = hairRow.anchorMax = new Vector2(0.5f, 1f);
            hairRow.pivot = new Vector2(0.5f, 1f);
            hairRow.anchoredPosition = new Vector2(0f, -96f);
            hairRow.sizeDelta = new Vector2(296f, 36f);
            var hairHlg = hairRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hairHlg.spacing = 6f;
            hairHlg.childControlWidth = true;
            hairHlg.childControlHeight = true;
            hairHlg.childForceExpandWidth = true;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                hairBtns[i] = ArenaUiStyle.CreateTabButton("Hair_" + i, hairRow, theme, HairNames[i], 92f, 34f, 12.5f, () => SelectHair(idx));
            }

            var createCmds = ArenaUiStyle.CreateRect("CreateCommands", createRt);
            createCmds.anchorMin = createCmds.anchorMax = new Vector2(0.5f, 0f);
            createCmds.pivot = new Vector2(0.5f, 0f);
            createCmds.anchoredPosition = new Vector2(0f, 8f);
            createCmds.sizeDelta = new Vector2(296f, 44f);
            var chlg = createCmds.gameObject.AddComponent<HorizontalLayoutGroup>();
            chlg.spacing = 12f;
            chlg.childAlignment = TextAnchor.MiddleCenter;
            chlg.childControlWidth = false;
            chlg.childControlHeight = false;

            createBackBtn = ArenaUiStyle.CreateButton("CreateSwitchAccountBtn", createCmds, theme, "Quay lại", 134f, 40f, 13.5f,
                BackFromCreation);
            createStartBtn = ArenaUiStyle.CreateButton("StartAdventureBtn", createCmds, theme, "Bắt đầu", 148f, 40f, 14.5f, OnCreateStartClicked);

            // Select right side
            var selRt = ArenaUiStyle.CreateRect("SelectRight", rightCol);
            ArenaUiStyle.Stretch(selRt);
            selectRightPane = selRt.gameObject;

            var cardBox = ArenaUiStyle.CreateSlicedImage("SelectInfoBox", selRt, theme != null ? theme.hudSubpanel : null, 1f);
            ArenaUiStyle.Stretch(cardBox.rectTransform, 0f, 96f, 0f, 4f);

            selectCharNameText = ArenaUiStyle.CreateText("SelectCharName", cardBox.transform, theme, "", 18f, ArenaUiStyle.TextGold,
                TextAlignmentOptions.MidlineLeft, bold: true, title: true);
            selectCharNameText.rectTransform.anchorMin = new Vector2(0f, 1f);
            selectCharNameText.rectTransform.anchorMax = new Vector2(1f, 1f);
            selectCharNameText.rectTransform.pivot = new Vector2(0.5f, 1f);
            selectCharNameText.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            selectCharNameText.rectTransform.sizeDelta = new Vector2(-24f, 26f);

            selectCharMetaText = ArenaUiStyle.CreateText("SelectCharMeta", cardBox.transform, theme, "", 13.5f, ArenaUiStyle.TextLight,
                TextAlignmentOptions.TopLeft);
            ArenaUiStyle.Stretch(selectCharMetaText.rectTransform, 12f, 28f, 12f, 44f);

            selectAccountMetaText = ArenaUiStyle.CreateText("SelectAccountMeta", cardBox.transform, theme, "", 11.5f, ArenaUiStyle.TextMuted,
                TextAlignmentOptions.BottomLeft);
            ArenaUiStyle.Stretch(selectAccountMetaText.rectTransform, 12f, 8f, 12f, 80f);

            selectEnterBtn = ArenaUiStyle.CreateButton("EnterWorldBtn", selRt, theme, "Vào game", 296f, 42f, 15f, OnSelectEnterWorldClicked);
            var enterRt = (RectTransform)selectEnterBtn.transform;
            enterRt.anchorMin = enterRt.anchorMax = new Vector2(0.5f, 0f);
            enterRt.pivot = new Vector2(0.5f, 0f);
            enterRt.anchoredPosition = new Vector2(0f, 48f);

            selectExitBtn = ArenaUiStyle.CreateButton("SelectExitBtn", selRt, theme, "Thoát", 296f, 36f, 13.5f,
                () => ShowMode(ScreenMode.Landing, clearError: true));
            var exitSelectRt = (RectTransform)selectExitBtn.transform;
            exitSelectRt.anchorMin = exitSelectRt.anchorMax = new Vector2(0.5f, 0f);
            exitSelectRt.pivot = new Vector2(0.5f, 0f);
            exitSelectRt.anchoredPosition = new Vector2(0f, 6f);

            addCharacterBtn = ArenaUiStyle.CreateButton("AddCharacterBtn", selRt, theme, "Tạo thêm", 144f, 36f, 13.5f, () =>
            {
                chosenHeadIndex = 0;
                ShowMode(ScreenMode.CreateCharacter, clearError: true);
            });
            var addRt = (RectTransform)addCharacterBtn.transform;
            addRt.anchorMin = addRt.anchorMax = addRt.pivot = new Vector2(0.5f, 0f);
            addRt.anchoredPosition = new Vector2(-76f, 6f);

            previousBtn = ArenaUiStyle.CreateButton("PreviousCharacterBtn", cardBox.transform, theme, "Trước", 82f, 30f, 12f, () => CycleCharacter(-1));
            nextBtn = ArenaUiStyle.CreateButton("NextCharacterBtn", cardBox.transform, theme, "Sau", 82f, 30f, 12f, () => CycleCharacter(1));
            foreach (var button in new[] { previousBtn, nextBtn })
            {
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(button == previousBtn ? -98f : 98f, 8f);
            }
        }

        private void BackFromCreation()
        {
            ShowMode(useOnlineMode && Session.selectedCharacter != null
                ? ScreenMode.SelectCharacter : ScreenMode.Landing, clearError: true);
        }

        private void CycleCharacter(int step)
        {
            if (!useOnlineMode || requestInFlight || Session.characters.Count < 2) return;
            int count = Session.characters.Count;
            int index = Session.characters.IndexOf(Session.selectedCharacter);
            Session.selectedCharacter = Session.characters[(index + step + count) % count];
            ShowMode(ScreenMode.SelectCharacter, clearError: true);
        }

        private char ValidateCredentialChar(string text, int charIndex, char addedChar)
        {
            if (addedChar >= 'A' && addedChar <= 'Z') addedChar = (char)(addedChar + ('a' - 'A'));
            if ((addedChar >= 'a' && addedChar <= 'z') || (addedChar >= '0' && addedChar <= '9'))
                return addedChar;
            return '\0';
        }

        public void ShowMode(ScreenMode nextMode, bool clearError)
        {
            if (requestInFlight) return;
            if (useOnlineMode)
            {
                CancelTicket();
                if (nextMode == ScreenMode.Login || nextMode == ScreenMode.Register)
                {
                    Session.Clear();
                    Session.isOnlineMode = true;
                }
            }
            mode = nextMode;
            modeChangedAt = Time.unscaledTime;
            if (clearError && errorText != null)
            {
                errorText.text = string.Empty;
                errorText.color = ArenaUiStyle.TextRed;
            }
            if (mode != ScreenMode.Login && mode != ScreenMode.Register)
                passwordField.SetTextWithoutNotify(string.Empty);

            bool isLanding = mode == ScreenMode.Landing;
            landingPane.SetActive(isLanding);
            cardRoot.SetActive(!isLanding);
            authPane.SetActive(mode == ScreenMode.Login || mode == ScreenMode.Register);
            characterPane.SetActive(mode == ScreenMode.CreateCharacter || mode == ScreenMode.SelectCharacter);

            if (vignetteImage != null)
                vignetteImage.color = new Color(0.04f, 0.06f, 0.08f, isLanding ? 0.24f : 0.56f);

            bool isCharMode = mode == ScreenMode.CreateCharacter || mode == ScreenMode.SelectCharacter;
            cardRect.sizeDelta = isCharMode ? new Vector2(560f, 384f) : new Vector2(520f, 376f);

            if (isLanding)
            {
                if (useOnlineMode)
                {
                    bool hasOnlineSession = !string.IsNullOrEmpty(Session.accessToken) && !string.IsNullOrEmpty(Session.username);
                    continueBtn.gameObject.SetActive(hasOnlineSession);
                    if (landingDockRect != null)
                        landingDockRect.sizeDelta = new Vector2(390f, hasOnlineSession ? 186f : 134f);
                    if (hasOnlineSession)
                    {
                        string charSuffix = Session.selectedCharacter != null ? $" ({Session.selectedCharacter.name})" : "";
                        continueLabel.text = $"Chơi tiếp · {Session.username}{charSuffix}";
                    }
                    FocusSelectable(hasOnlineSession ? continueBtn : goLoginBtn);
                }
                else
                {
                    activeAccount = OfflineProfileStore.GetLastAccount();
                    bool hasLast = activeAccount != null;
                    continueBtn.gameObject.SetActive(hasLast);
                    if (landingDockRect != null)
                        landingDockRect.sizeDelta = new Vector2(390f, hasLast ? 186f : 134f);
                    if (hasLast)
                    {
                        string charSuffix = activeAccount.hasCharacter && !string.IsNullOrEmpty(activeAccount.characterName)
                            ? $" ({activeAccount.characterName})"
                            : "";
                        continueLabel.text = $"Chơi tiếp · {activeAccount.username}{charSuffix}";
                    }
                    FocusSelectable(hasLast ? continueBtn : goLoginBtn);
                }
            }
            else if (mode == ScreenMode.Login || mode == ScreenMode.Register)
            {
                bool reg = mode == ScreenMode.Register;
                subtitleText.text = reg
                    ? (useOnlineMode ? "Đăng ký tài khoản Online" : "Đăng ký tài khoản mới")
                    : (useOnlineMode ? "Đăng nhập máy chủ Online" : "Đăng nhập tài khoản offline");
                authHeaderText.text = reg ? "TẠO TÀI KHOẢN" : "ĐĂNG NHẬP";
                authSubmitLabel.text = reg ? "Đăng ký" : "Đăng nhập";
                string hint = reg || ArenaUiRouter.IsAutomatedTestRun() ? "" :
                    useOnlineMode ? PlayerPrefs.GetString(LastOnlineUser, "") : activeAccount?.username ?? "";
                usernameField.SetTextWithoutNotify(hint);
                passwordField.SetTextWithoutNotify(string.Empty);
                FocusSelectable(string.IsNullOrEmpty(hint) ? usernameField : passwordField);
            }
            else if (mode == ScreenMode.CreateCharacter)
            {
                string curUser = useOnlineMode ? OnlineRuntimeRegistry.ActiveSession.username : activeAccount?.username;
                subtitleText.text = !string.IsNullOrEmpty(curUser) ? $"Tài khoản: {curUser}" : "Tạo nhân vật";
                charPaneTitle.text = "TẠO HÌNH NHÂN VẬT";
                createStartBtn.GetComponentInChildren<TMP_Text>().text = useOnlineMode ? "Tạo nhân vật" : "Bắt đầu";
                createRightPane.SetActive(true);
                selectRightPane.SetActive(false);
                if (charNameField != null)
                {
                    string defaultName = !useOnlineMode && activeAccount != null && !string.IsNullOrEmpty(activeAccount.characterName)
                        ? activeAccount.characterName
                        : string.Empty;
                    charNameField.SetTextWithoutNotify(defaultName);
                }
                SelectHair(chosenHeadIndex);
                FocusSelectable(charNameField);
            }
            else if (mode == ScreenMode.SelectCharacter)
            {
                string curUser = useOnlineMode ? OnlineRuntimeRegistry.ActiveSession.username : activeAccount?.username;
                subtitleText.text = !string.IsNullOrEmpty(curUser) ? $"Tài khoản: {curUser}" : "Chọn nhân vật";
                charPaneTitle.text = "CHỌN NHÂN VẬT";
                createRightPane.SetActive(false);
                selectRightPane.SetActive(true);
                bool canCreate = useOnlineMode && Session.characters.Count < CharacterLimit;
                addCharacterBtn.gameObject.SetActive(canCreate);
                var exitRect = (RectTransform)selectExitBtn.transform;
                exitRect.sizeDelta = new Vector2(canCreate ? 144f : 296f, 36f);
                exitRect.anchoredPosition = new Vector2(canCreate ? 76f : 0f, 6f);
                bool multiple = useOnlineMode && Session.characters.Count > 1;
                previousBtn.gameObject.SetActive(multiple);
                nextBtn.gameObject.SetActive(multiple);
                selectAccountMetaText.alignment = useOnlineMode ? TextAlignmentOptions.Center : TextAlignmentOptions.BottomLeft;
                ArenaUiStyle.Stretch(selectAccountMetaText.rectTransform, 12f, 8f, 12f, useOnlineMode ? 110f : 80f);
                if (useOnlineMode && Session.selectedCharacter != null)
                {
                    var ch = Session.selectedCharacter;
                    chosenHeadIndex = ch.headIndex;
                    selectCharNameText.text = ch.name;
                    string cls = ch.classId == 1 ? "Phái Kiếm" : ch.classId == 2 ? "Phái Cung" : "Tân Lữ";
                    string zoneLabel = ResolveZoneDisplayName(ch.lastMapId);
                    selectCharMetaText.text = $"Cấp {Mathf.Max(1, ch.level)} · {cls}\nKiểu tóc: {HairNames[Mathf.Clamp(chosenHeadIndex, 0, HairNames.Length - 1)]}\nKhu vực: {zoneLabel}";
                    selectAccountMetaText.text = $"Nhân vật {Session.characters.IndexOf(ch) + 1} / {Session.characters.Count}";
                }
                else if (!useOnlineMode && activeAccount != null)
                {
                    chosenHeadIndex = activeAccount.headIndex;
                    selectCharNameText.text = string.IsNullOrEmpty(activeAccount.characterName) ? "Huyền Khách" : activeAccount.characterName;
                    string cls = activeAccount.lastClass == 1 ? "Phái Kiếm" : activeAccount.lastClass == 2 ? "Phái Cung" : "Tân Lữ";
                    selectCharMetaText.text = $"Cấp {Mathf.Max(1, activeAccount.lastLevel)} · {cls}\nKiểu tóc: {HairNames[Mathf.Clamp(chosenHeadIndex, 0, HairNames.Length - 1)]}\nKhu vực: {activeAccount.lastZoneName}";
                    selectAccountMetaText.text = $"Tài khoản: {activeAccount.username} · Sẵn sàng vào giang hồ";
                }
                BindCharacterPreview();
                FocusSelectable(selectEnterBtn);
            }
            UpdateFocusVisual();
        }

        private void SelectHair(int idx)
        {
            var theme = router != null ? router.Theme : null;
            chosenHeadIndex = Mathf.Clamp(idx, 0, HairNames.Length - 1);
            for (int i = 0; i < hairBtns.Length; i++)
                ArenaUiStyle.SetTabActive(hairBtns[i], theme, i == chosenHeadIndex);
            BindCharacterPreview();
        }

        private void BindCharacterPreview()
        {
            if (portraitPreview == null || router == null || router.Combat == null) return;
            var visual = router.Combat.GetComponent<BambooProbeVisual>();
            if (visual == null) return;
            var wpnInst = router.Economy != null ? router.Economy.GetEquipped(EquipmentSlot.Weapon) : null;
            var wpnDef = wpnInst != null && router.Economy.Catalog != null ? router.Economy.Catalog.Get(wpnInst.templateId) : null;
            bool bowWeapon = wpnDef != null && wpnDef.classGate == WeaponClassGate.Bow;
            int outfitIdx = visual.OutfitIndex;
            portraitPreview.Bind(visual, outfitIdx, chosenHeadIndex, bowWeapon, visual.HasWeapon, Time.unscaledTime - openedAt);
        }

        public static string ResolveZoneDisplayName(string mapId) => mapId switch
        {
            "mock_thanhtrucvien" => "Thanh Trúc Viện",
            "mock_suonghoa" => "Sương Hoa Nguyên",
            "mock_trucanhlam" => "Trúc Ảnh Lâm",
            "mock_bachvannhai" => "Bạch Vân Nhai",
            "mock_xichnhamcoc" => "Xích Nham Cốc",
            "mock_coancamdia" => "Cổ Ấn Cấm Địa",
            "mock_luanvodai" => "Luận Võ Đài",
            _ => "Vân Khê Thôn"
        };

        private void ToggleOnlineOfflineMode()
        {
            if (requestInFlight) return;
            if (OnlineConfig.ForceOfflineCli || OnlineConfig.ForceOnlineCli) return;
            CancelTicket();
            Session.Clear();
            activeAccount = null;
            chosenHeadIndex = 0;
            useOnlineMode = !useOnlineMode;
            if (!ArenaUiRouter.IsAutomatedTestRun())
            {
                PlayerPrefs.SetInt("huyenlo_prefer_offline", useOnlineMode ? 0 : 1);
                PlayerPrefs.Save();
            }
            Session.isOnlineMode = useOnlineMode;
            Session.apiBaseUrl = useOnlineMode ? OnlineConfig.ApiBaseUrl : null;
            UpdateModeBadge();
            if (useOnlineMode) _ = ProbeBackendHealthAsync();
            ShowMode(ScreenMode.Landing, clearError: true);
        }

        private string readinessError;
        private async System.Threading.Tasks.Task ProbeBackendHealthAsync()
        {
            int probe = ++healthVersion;
            backendReachable = null;
            UpdateModeBadge();
            string error = await OnlineBackendClient.ReadinessErrorAsync(Session.apiBaseUrl);
            if (!this || !gameObject.activeInHierarchy || !useOnlineMode || probe != healthVersion) return;
            readinessError = error;
            backendReachable = error == null;
            UpdateModeBadge();
        }

        private void UpdateModeBadge()
        {
            if (modeSwitchBtn != null)
                modeSwitchBtn.gameObject.SetActive(!ArenaUiRouter.IsAutomatedTestRun() && !OnlineConfig.ForceOfflineCli && !OnlineConfig.ForceOnlineCli);
            if (modeSwitchLabel != null)
                modeSwitchLabel.text = useOnlineMode ? "Đổi sang Offline" : "Đổi sang Online";
            if (landingTaglineText != null)
                landingTaglineText.text = useOnlineMode
                    ? "Giang Hồ Khởi Nguyên · Phiên Bản Online MVP"
                    : "Giang Hồ Khởi Nguyên · Bản Thử Nghiệm Offline";
            if (serverBadgeText == null) return;
            if (!useOnlineMode)
            {
                serverBadgeText.text = "Máy chủ: Nội bộ (Offline) · Huyền Lộ";
                serverBadgeText.color = new Color(0.86f, 0.89f, 0.85f, 0.85f);
                return;
            }
            string status = backendReachable == true
                ? "Sẵn sàng"
                : backendReachable == false
                    ? readinessError ?? "Chưa kết nối API"
                    : "Đang kiểm tra...";
            serverBadgeText.richText = false;
            string world = OnlineConfig.Installed?.world ?? Session.apiBaseUrl;
            serverBadgeText.text = OnlineConfig.IsValidApiUrl(Session.apiBaseUrl)
                ? $"Máy chủ Online ({world}) · {status}"
                : "Địa chỉ API không hợp lệ.";
            serverBadgeText.color = backendReachable == false
                ? new Color(1.00f, 0.72f, 0.56f, 0.95f)
                : new Color(0.68f, 0.96f, 0.76f, 0.95f);
        }

        private void OnContinueClicked()
        {
            if (useOnlineMode)
            {
                _ = ContinueOnlineAsync();
                return;
            }
            activeAccount = OfflineProfileStore.GetLastAccount();
            if (activeAccount == null)
            {
                ShowMode(ScreenMode.Landing, clearError: true);
                return;
            }
            chosenHeadIndex = activeAccount.headIndex;
            ShowMode(activeAccount.hasCharacter ? ScreenMode.SelectCharacter : ScreenMode.CreateCharacter, clearError: true);
        }

        private async System.Threading.Tasks.Task ContinueOnlineAsync()
        {
            if (requestInFlight) return;
            int version = BeginRequest("Đang tải danh sách nhân vật...");
            var result = await Session.AuthorizedAsync(token => OnlineBackendClient.ListCharactersAsync(token, Session.apiBaseUrl));
            if (!FinishRequest(version, result)) return;
            if (!result.ok)
            {
                if (result.statusCode == 401) ShowFailure(result);
                else serverBadgeText.text = result.errorMessage;
                return;
            }
            Session.SetCharacters(result.data);
            ShowCharacters();
        }

        private void OnAuthSubmitted()
        {
            if (useOnlineMode)
            {
                _ = SubmitAuthOnlineAsync();
                return;
            }
            string u = (usernameField.text ?? string.Empty).Trim();
            string p = passwordField.text ?? string.Empty;
            bool ok = mode == ScreenMode.Register
                ? OfflineProfileStore.Register(u, p, out var acc, out string err)
                : OfflineProfileStore.Login(u, p, out acc, out err);
            if (!ok)
            {
                errorText.text = err;
                return;
            }
            activeAccount = acc;
            chosenHeadIndex = acc.headIndex;
            ShowMode(acc.hasCharacter ? ScreenMode.SelectCharacter : ScreenMode.CreateCharacter, clearError: true);
        }

        private async System.Threading.Tasks.Task SubmitAuthOnlineAsync()
        {
            if (requestInFlight) return;
            string u = (usernameField.text ?? string.Empty).Trim();
            string p = passwordField.text ?? string.Empty;
            if (!ProfileValidation.ValidateCredential(u, "Tên tài khoản", out string err) ||
                !ProfileValidation.ValidateCredential(p, "Mật khẩu", out err))
            {
                errorText.text = err;
                return;
            }

            int version = BeginRequest("Đang xác thực...");
            if (OnlineConfig.Installed != null)
            {
                string reason = await OnlineBackendClient.ReadinessErrorAsync(Session.apiBaseUrl);
                if (!this || !isActiveAndEnabled || version != requestVersion) return;
                readinessError = reason;
                if (reason != null)
                {
                    FinishRequest(version, new OnlineApiResult<OnlineAuthResponse> { networkUnreachable = true });
                    errorText.text = reason + ". Hãy thử lại.";
                    return;
                }
            }
            var res = mode == ScreenMode.Register
                ? await OnlineBackendClient.RegisterAsync(u, p, Session.apiBaseUrl)
                : await OnlineBackendClient.LoginAsync(u, p, Session.apiBaseUrl);
            if (!FinishRequest(version, res)) return;
            if (!res.ok)
            {
                errorText.text = res.errorMessage;
                return;
            }
            Session.ApplyLogin(res.data);
            if (!ArenaUiRouter.IsAutomatedTestRun())
            {
                PlayerPrefs.SetString(LastOnlineUser, Session.username);
                PlayerPrefs.Save();
            }
            ShowCharacters();
        }

        private void ShowCharacters()
        {
            chosenHeadIndex = Session.selectedCharacter?.headIndex ?? 0;
            ShowMode(Session.selectedCharacter != null ? ScreenMode.SelectCharacter : ScreenMode.CreateCharacter, clearError: true);
        }

        private void OnCreateStartClicked()
        {
            if (useOnlineMode)
            {
                _ = CreateOnlineCharacterAsync();
                return;
            }
            if (!OfflineProfileStore.ValidateCharacterName(charNameField.text, out string charName, out string err))
            {
                errorText.text = err;
                return;
            }
            int lv = router != null && router.Combat != null ? router.Combat.PlayerLevel : 1;
            int cls = router != null && router.Combat != null ? router.Combat.PlayerClass : 0;
            string zoneName = router?.ZoneManager?.CurrentZoneName ?? "Vân Khê Thôn";
            if (activeAccount != null)
            {
                activeAccount = OfflineProfileStore.SaveCharacter(
                    activeAccount.username, charName, chosenHeadIndex, cls, lv, zoneName) ?? activeAccount;
            }
            EnterWorld(activeAccount?.username ?? string.Empty, charName, chosenHeadIndex);
        }

        private async System.Threading.Tasks.Task CreateOnlineCharacterAsync()
        {
            if (requestInFlight) return;
            if (!ProfileValidation.ValidateCharacterName(charNameField.text, out string name, out string err))
            {
                errorText.text = err;
                return;
            }

            int head = chosenHeadIndex;
            int version = BeginRequest("Đang tạo nhân vật...");
            var created = await Session.AuthorizedAsync(token =>
                OnlineBackendClient.CreateCharacterAsync(token, name, head, Session.apiBaseUrl));
            if (!FinishRequest(version, created)) return;
            if (!created.ok)
            {
                ShowFailure(created);
                return;
            }
            Session.characters.Add(created.data);
            Session.selectedCharacter = created.data;
            ShowCharacters();
        }

        private void OnSelectEnterWorldClicked()
        {
            if (useOnlineMode)
            {
                _ = EnterSelectedOnlineAsync();
                return;
            }
            string uname = activeAccount != null ? activeAccount.username : string.Empty;
            string cname = activeAccount != null && !string.IsNullOrEmpty(activeAccount.characterName)
                ? activeAccount.characterName
                : "Huyền Khách";
            int hIdx = activeAccount != null ? activeAccount.headIndex : chosenHeadIndex;
            EnterWorld(uname, cname, hIdx);
        }

        private async System.Threading.Tasks.Task EnterSelectedOnlineAsync()
        {
            if (requestInFlight || Session.selectedCharacter == null) return;
            var bridge = OnlineRuntimeRegistry.Bridge;
            if (bridge?.IsConnectionActive == true)
            {
                errorText.text = "Đang có kết nối tới máy chủ. Vui lòng chờ.";
                return;
            }
            var character = Session.selectedCharacter;
            Session.activeTicket = null;
            int version = BeginRequest("Đang xin vé vào game...");
            var result = await Session.AuthorizedAsync(token =>
                OnlineBackendClient.RequestTicketAsync(token, character.characterId, Session.apiBaseUrl));
            if (!FinishRequest(version, result) || Session.selectedCharacter != character) return;
            if (!result.ok)
            {
                ShowFailure(result);
                return;
            }
            if (!result.data.IsValidFor(character.characterId, DateTimeOffset.UtcNow, out ticketExpiry))
            {
                errorText.text = "Vé không hợp lệ hoặc đã hết hạn. Vui lòng thử lại.";
                return;
            }

            // A ticket is only an invitation to connect. Admission belongs to the game server.
            Session.activeTicket = result.data;
            bridge = OnlineRuntimeRegistry.Bridge;
            if (bridge == null)
            {
                errorText.color = ArenaUiStyle.TextGold;
                errorText.text = "Đã nhận vé. Chưa có kết nối tới máy chủ trò chơi.";
                return;
            }
            if (!bridge.TryStartConnection(result.data, character, out var error))
            {
                Session.activeTicket = null;
                errorText.text = error;
                return;
            }
            errorText.color = ArenaUiStyle.TextGold;
            errorText.text = "Đang chờ máy chủ xác nhận. Chọn Thoát để hủy.";
            selectEnterBtn.interactable = false;
        }

        private void ShowFailure<T>(OnlineApiResult<T> result)
        {
            if (result.statusCode == 401)
            {
                ShowMode(ScreenMode.Login, clearError: true);
                errorText.text = "Phiên đã hết hạn. Vui lòng đăng nhập lại.";
                return;
            }
            errorText.text = result.errorMessage;
        }

        private int BeginRequest(string status)
        {
            ++healthVersion;
            requestInFlight = true;
            inputGroup.interactable = false;
            errorText.color = ArenaUiStyle.TextGold;
            errorText.text = status;
            if (mode == ScreenMode.Landing) serverBadgeText.text = status;
            return ++requestVersion;
        }

        private bool FinishRequest<T>(int version, OnlineApiResult<T> response)
        {
            if (!this || !isActiveAndEnabled || version != requestVersion) return false;
            requestInFlight = false;
            inputGroup.interactable = true;
            errorText.color = ArenaUiStyle.TextRed;
            errorText.text = string.Empty;
            backendReachable = response.ok || (!response.networkUnreachable && response.statusCode >= 400 && response.statusCode < 500);
            UpdateModeBadge();
            return true;
        }

        private void CancelRequest()
        {
            ++healthVersion;
            ++requestVersion;
            if (requestInFlight) Session.Clear();
            requestInFlight = false;
            if (inputGroup != null) inputGroup.interactable = true;
        }

        private void CancelTicket()
        {
            if (Session.activeTicket == null) return;
            if (!selectEnterBtn.interactable && OnlineRuntimeRegistry.Bridge?.IsConnectionActive == true)
                OnlineRuntimeRegistry.Bridge.Disconnect();
            Session.activeTicket = null;
            selectEnterBtn.interactable = true;
        }

        private void OnDisable()
        {
            if (built && useOnlineMode) CancelTicket();
            CancelRequest();
        }

        private void EnterWorld(string username, string characterName, int headIndex)
        {
            router?.CompleteStartMenu(username, characterName, headIndex);
        }

        private void Update()
        {
            if (!built || !gameObject.activeInHierarchy) return;
            if (mode == ScreenMode.CreateCharacter || mode == ScreenMode.SelectCharacter)
                portraitPreview?.Tick(Time.unscaledTime - openedAt);
            UpdateFocusVisual();
            if (useOnlineMode && mode == ScreenMode.SelectCharacter && Session.activeTicket != null &&
                (DateTimeOffset.UtcNow >= ticketExpiry || (!selectEnterBtn.interactable && OnlineRuntimeRegistry.Bridge?.IsConnectionActive != true)))
            {
                CancelTicket();
                errorText.color = ArenaUiStyle.TextRed;
                errorText.text = DateTimeOffset.UtcNow >= ticketExpiry
                    ? "Vé hết hạn. Hãy vào lại."
                    : "Đã kết nối API nhưng chưa vào được thế giới. Kiểm tra UDP hoặc phiên đang mở.";
            }

            if (Time.unscaledTime - openedAt < 0.18f || Time.unscaledTime - modeChangedAt < 0.14f) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;

            Vector2 arrows = new Vector2(
                (kb.rightArrowKey.wasPressedThisFrame ? 1f : 0f) - (kb.leftArrowKey.wasPressedThisFrame ? 1f : 0f),
                (kb.upArrowKey.wasPressedThisFrame ? 1f : 0f) - (kb.downArrowKey.wasPressedThisFrame ? 1f : 0f));
            bool tab = kb.tabKey.wasPressedThisFrame;
            bool shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            bool enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            bool escape = kb.escapeKey.wasPressedThisFrame;
            if (tab || enter || escape || arrows != Vector2.zero)
                StepKeyboardNavigation(tab, shift, enter, escape, arrows);
        }

        public void StepKeyboardNavigation(bool tab, bool shift, bool enter, bool escape, Vector2 arrows = default)
        {
            if (!built || !gameObject.activeInHierarchy) return;

            if (requestInFlight) return;
            if (escape)
            {
                if (mode == ScreenMode.CreateCharacter) BackFromCreation();
                else if (mode != ScreenMode.Landing)
                    ShowMode(ScreenMode.Landing, clearError: true);
                return;
            }

            var es = EventSystem.current;
            GameObject curGo = es != null ? es.currentSelectedGameObject : null;
            bool curInInput = curGo != null && curGo.TryGetComponent<TMP_InputField>(out _);

            if (tab)
            {
                CycleFocus(shift ? -1 : 1, curGo);
                return;
            }

            if (enter)
            {
                ActivateCurrentOrSubmit(curGo);
                return;
            }

            if (arrows.y != 0f)
            {
                MoveVertical(arrows.y < 0f ? 1 : -1, curGo);
                return;
            }

            if (arrows.x != 0f && !curInInput)
            {
                MoveHorizontal(arrows.x > 0f ? 1 : -1, curGo);
            }
        }

        private void FocusSelectable(Selectable target)
        {
            if (target == null || !target.gameObject.activeInHierarchy) return;
            var es = EventSystem.current;
            if (es != null)
            {
                if (es.currentSelectedGameObject != null &&
                    es.currentSelectedGameObject != target.gameObject &&
                    es.currentSelectedGameObject.TryGetComponent<TMP_InputField>(out var prevField))
                    prevField.DeactivateInputField();
                es.SetSelectedGameObject(target.gameObject);
            }
            if (target is TMP_InputField field)
                field.ActivateInputField();
            UpdateFocusVisual();
        }

        private int GetActiveFocusChain(Selectable[] buffer)
        {
            int count = 0;
            if (mode == ScreenMode.Landing)
            {
                if (continueBtn != null && continueBtn.gameObject.activeSelf) buffer[count++] = continueBtn;
                if (goLoginBtn != null) buffer[count++] = goLoginBtn;
                if (goRegisterBtn != null) buffer[count++] = goRegisterBtn;
            }
            else if (mode == ScreenMode.Login || mode == ScreenMode.Register)
            {
                if (usernameField != null) buffer[count++] = usernameField;
                if (passwordField != null) buffer[count++] = passwordField;
                if (authSubmitBtn != null) buffer[count++] = authSubmitBtn;
                if (authBackBtn != null) buffer[count++] = authBackBtn;
            }
            else if (mode == ScreenMode.CreateCharacter)
            {
                if (charNameField != null) buffer[count++] = charNameField;
                var hairBtn = hairBtns[Mathf.Clamp(chosenHeadIndex, 0, hairBtns.Length - 1)];
                if (hairBtn != null) buffer[count++] = hairBtn;
                if (createStartBtn != null) buffer[count++] = createStartBtn;
                if (createBackBtn != null) buffer[count++] = createBackBtn;
            }
            else if (mode == ScreenMode.SelectCharacter)
            {
                if (selectEnterBtn != null && selectEnterBtn.interactable) buffer[count++] = selectEnterBtn;
                if (addCharacterBtn.gameObject.activeSelf) buffer[count++] = addCharacterBtn;
                if (previousBtn.gameObject.activeSelf) buffer[count++] = previousBtn;
                if (nextBtn.gameObject.activeSelf) buffer[count++] = nextBtn;
                if (selectExitBtn != null) buffer[count++] = selectExitBtn;
            }
            return count;
        }

        private readonly Selectable[] focusChainBuffer = new Selectable[6];

        private void CycleFocus(int delta, GameObject curGo)
        {
            int count = GetActiveFocusChain(focusChainBuffer);
            if (count == 0) return;
            int idx = -1;
            for (int i = 0; i < count; i++)
            {
                if (curGo != null && focusChainBuffer[i] != null && focusChainBuffer[i].gameObject == curGo)
                {
                    idx = i;
                    break;
                }
                if (mode == ScreenMode.CreateCharacter && curGo != null)
                {
                    for (int h = 0; h < hairBtns.Length; h++)
                        if (hairBtns[h] != null && hairBtns[h].gameObject == curGo && focusChainBuffer[i] == hairBtns[chosenHeadIndex])
                            idx = i;
                }
            }
            int next = idx < 0 ? 0 : (idx + delta + count) % count;
            FocusSelectable(focusChainBuffer[next]);
        }

        private void MoveVertical(int step, GameObject curGo)
        {
            if (mode == ScreenMode.Landing || mode == ScreenMode.SelectCharacter)
            {
                CycleFocus(step, curGo);
                return;
            }
            if (mode == ScreenMode.Login || mode == ScreenMode.Register)
            {
                if (curGo == usernameField.gameObject) FocusSelectable(step > 0 ? passwordField : authSubmitBtn);
                else if (curGo == passwordField.gameObject) FocusSelectable(step > 0 ? authSubmitBtn : usernameField);
                else FocusSelectable(step > 0 ? usernameField : passwordField);
                return;
            }
            if (mode == ScreenMode.CreateCharacter)
            {
                bool onHair = IsHairButton(curGo);
                if (curGo == charNameField.gameObject)
                    FocusSelectable(step > 0 ? hairBtns[chosenHeadIndex] : createStartBtn);
                else if (onHair)
                    FocusSelectable(step > 0 ? createStartBtn : charNameField);
                else
                    FocusSelectable(step > 0 ? charNameField : hairBtns[chosenHeadIndex]);
            }
        }

        private void MoveHorizontal(int dir, GameObject curGo)
        {
            if (mode == ScreenMode.SelectCharacter && useOnlineMode)
            {
                CycleCharacter(dir);
                return;
            }
            if (mode == ScreenMode.Login || mode == ScreenMode.Register)
            {
                if (curGo == authBackBtn.gameObject) FocusSelectable(authSubmitBtn);
                else if (curGo == authSubmitBtn.gameObject) FocusSelectable(authBackBtn);
                return;
            }
            if (mode == ScreenMode.CreateCharacter)
            {
                if (IsHairButton(curGo))
                {
                    int nextHair = (chosenHeadIndex + dir + hairBtns.Length) % hairBtns.Length;
                    SelectHair(nextHair);
                    FocusSelectable(hairBtns[nextHair]);
                }
                else if (curGo == createBackBtn.gameObject) FocusSelectable(createStartBtn);
                else if (curGo == createStartBtn.gameObject) FocusSelectable(createBackBtn);
            }
        }

        private void ActivateCurrentOrSubmit(GameObject curGo)
        {
            if (curGo != null && curGo.TryGetComponent<Button>(out var btn))
            {
                if (btn.IsInteractable()) btn.onClick.Invoke();
                return;
            }
            if (mode == ScreenMode.Login || mode == ScreenMode.Register)
            {
                if (curGo == usernameField.gameObject && string.IsNullOrEmpty(passwordField.text))
                    FocusSelectable(passwordField);
                else
                    OnAuthSubmitted();
            }
            else if (mode == ScreenMode.CreateCharacter)
            {
                OnCreateStartClicked();
            }
            else if (mode == ScreenMode.SelectCharacter)
            {
                OnSelectEnterWorldClicked();
            }
        }

        private bool IsHairButton(GameObject go)
        {
            if (go == null) return false;
            for (int i = 0; i < hairBtns.Length; i++)
                if (hairBtns[i] != null && hairBtns[i].gameObject == go) return true;
            return false;
        }

        private void UpdateFocusVisual()
        {
            if (focusFrameRect == null) return;
            var es = EventSystem.current;
            var sel = es != null ? es.currentSelectedGameObject : null;
            if (sel == null || !sel.activeInHierarchy || !sel.transform.IsChildOf(transform))
            {
                if (focusFrameRect.gameObject.activeSelf) focusFrameRect.gameObject.SetActive(false);
                return;
            }
            var targetRt = sel.transform as RectTransform;
            if (targetRt == null) return;
            if (!focusFrameRect.gameObject.activeSelf) focusFrameRect.gameObject.SetActive(true);
            focusFrameRect.SetAsLastSibling();
            focusFrameRect.pivot = new Vector2(0.5f, 0.5f);
            focusFrameRect.position = targetRt.TransformPoint(targetRt.rect.center);
            focusFrameRect.sizeDelta = targetRt.rect.size + new Vector2(8f, 8f);
        }
    }
}

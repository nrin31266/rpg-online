using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace HuyenLo.Probes.Editor
{
    public static class BambooProbeUiAuthoring
    {
        private const string KitFolder = "Assets/GameArt/UI/Kit";
        private const string SkillIconFolder = "Assets/GameArt/UI/SkillIcons";
        private const string ItemIconFolder = "Assets/GameArt/Items/Icons";
        private const string FontFolder = "Assets/GameArt/UI/Fonts";
        private const string ThemePath = "Assets/GameArt/UI/ArenaUiTheme.asset";

        private const string PrewarmChars =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư" +
            "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ" +
            "·−–—×÷±∞◆▼▲▶◀•…₫";

        [MenuItem("Huyen Lo/Probes/1. Import UI Kit, Icons & Fonts")]
        public static void ImportUiKitIconsAndFonts()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Dừng Play mode trước khi import UI assets.");

            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
            string manifestPath = Path.Combine(repoRoot, "art/non-map/ui/manifest.json");
            if (!File.Exists(manifestPath))
                throw new FileNotFoundException("Không tìm thấy UI manifest", manifestPath);

            EnsureTmpEssentialResources();

            Directory.CreateDirectory(KitFolder);
            Directory.CreateDirectory(SkillIconFolder);
            Directory.CreateDirectory(ItemIconFolder);

            WriteProvenance(KitFolder, "UI Kit Arena", "art/non-map/ui/sprites/ và art/non-map/ui/manifest.json", "Point filter, alpha nhị phân, nine-slice & pivot theo manifest.");
            WriteProvenance(SkillIconFolder, "Skill / Status / Gold Icons (15 PNG, 48x48 pixel hóa mức 3)", "art/non-map/skills/icons/ qua art/non-map/tools/pixelize_icons_for_unity.py", "Point filter, alpha nhị phân, 48x48 mức 3 NSO, Uncompressed.");
            WriteProvenance(ItemIconFolder, "Item Icons (50 PNG: 22 trang bị + 28 vật phẩm, 48x48 pixel hóa mức 3)", "art/non-map/items/ qua art/non-map/tools/pixelize_icons_for_unity.py", "Point filter, alpha nhị phân, 48x48 mức 3 NSO, Uncompressed.");

            RunPixelizeIcons(repoRoot);
            var kitSprites = ImportUiKitFromManifest(repoRoot, File.ReadAllText(manifestPath));
            var skillIcons = ImportPixelIconsFromUnityFolder(SkillIconFolder);
            ImportPixelIconsFromUnityFolder(ItemIconFolder);

            var fonts = BuildFontAssets(out var outlinedMats, out var panelMat);
            BuildThemeAsset(kitSprites, skillIcons, fonts, outlinedMats, panelMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[HuyenLo UI] Imported {kitSprites.Count} UI kit sprites, {skillIcons.Count} skill/status/gold icons, 50 item icons and Vietnamese TMP fonts.");
        }

        private static void EnsureTmpEssentialResources()
        {
            if (TMP_Settings.instance != null && File.Exists(Path.Combine(Application.dataPath, "TextMesh Pro/Resources/TMP Settings.asset")))
                return;

            string packageCache = Path.Combine(Application.dataPath, "../Library/PackageCache");
            if (Directory.Exists(packageCache))
            {
                string[] hits = Directory.GetFiles(packageCache, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
                if (hits.Length > 0)
                {
                    AssetDatabase.ImportPackage(hits[0], false);
                    AssetDatabase.Refresh();
                }
            }
        }

        private static void RunPixelizeIcons(string repoRoot)
        {
            string scriptPath = Path.Combine(repoRoot, "art/non-map/tools/pixelize_icons_for_unity.py");
            if (!File.Exists(scriptPath))
                throw new FileNotFoundException("Thiếu script pixel hóa icon", scriptPath);
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "python3",
                Arguments = $"-B \"{scriptPath}\"",
                WorkingDirectory = repoRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = System.Diagnostics.Process.Start(psi);
            string stdout = proc.StandardOutput.ReadToEnd();
            string stderr = proc.StandardError.ReadToEnd();
            proc.WaitForExit();
            if (proc.ExitCode != 0)
                throw new InvalidOperationException($"pixelize_icons_for_unity.py thất bại (exit {proc.ExitCode}): {stderr}\n{stdout}");
        }

        private static Dictionary<string, Sprite> ImportUiKitFromManifest(string repoRoot, string manifestJson)
        {
            var result = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            int spritesKey = manifestJson.IndexOf("\"sprites\"", StringComparison.Ordinal);
            if (spritesKey < 0) throw new InvalidOperationException("Manifest thiếu block sprites.");
            int blockStart = manifestJson.IndexOf('{', spritesKey);
            if (blockStart < 0) throw new InvalidOperationException("Manifest thiếu '{' cho block sprites.");

            // Parse top-level entries inside "sprites": { "<key>": { ... }, ... } cleanly.
            var entries = new List<(string key, string body)>();
            int pos = blockStart + 1;
            while (pos < manifestJson.Length)
            {
                while (pos < manifestJson.Length && (char.IsWhiteSpace(manifestJson[pos]) || manifestJson[pos] == ',')) pos++;
                if (pos >= manifestJson.Length || manifestJson[pos] == '}') break;
                if (manifestJson[pos] != '"') { pos++; continue; }
                int keyEnd = manifestJson.IndexOf('"', pos + 1);
                string key = manifestJson.Substring(pos + 1, keyEnd - pos - 1);
                int objStart = manifestJson.IndexOf('{', keyEnd);
                int depth = 1, objEnd = objStart + 1;
                while (objEnd < manifestJson.Length && depth > 0)
                {
                    if (manifestJson[objEnd] == '{') depth++;
                    else if (manifestJson[objEnd] == '}') depth--;
                    objEnd++;
                }
                entries.Add((key, manifestJson.Substring(objStart + 1, objEnd - objStart - 2)));
                pos = objEnd;
            }

            var fileRegex = new Regex("\"file\"\\s*:\\s*\"([^\"]+)\"");
            var borderRegex = new Regex("\"nine_slice_ltrb\"\\s*:\\s*\\[\\s*(\\d+)\\s*,\\s*(\\d+)\\s*,\\s*(\\d+)\\s*,\\s*(\\d+)\\s*\\]");
            var pivotRegex = new Regex("\"pivot\"\\s*:\\s*\"([^\"]+)\"");

            foreach (var (key, body) in entries)
            {
                var fm = fileRegex.Match(body);
                if (!fm.Success) continue;

                string relFile = fm.Groups[1].Value; // sprites/<name>.png
                string src = Path.Combine(repoRoot, "art/non-map/ui", relFile);
                if (!File.Exists(src)) throw new FileNotFoundException("Thiếu UI sprite nguồn", src);

                string dst = $"{KitFolder}/{Path.GetFileName(relFile)}";
                CopyIfChanged(src, dst);
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);

                var importer = (TextureImporter)AssetImporter.GetAtPath(dst);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.sRGBTexture = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 2048;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;

                var pm = pivotRegex.Match(body);
                if (pm.Success && pm.Groups[1].Value == "bottom-center")
                {
                    settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                    settings.spritePivot = new Vector2(0.5f, 0f);
                }
                else
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Center;
                    settings.spritePivot = new Vector2(0.5f, 0.5f);
                }
                importer.SetTextureSettings(settings);

                var bm = borderRegex.Match(body);
                if (bm.Success)
                {
                    int left = int.Parse(bm.Groups[1].Value);
                    int top = int.Parse(bm.Groups[2].Value);
                    int right = int.Parse(bm.Groups[3].Value);
                    int bottom = int.Parse(bm.Groups[4].Value);
                    // Unity spriteBorder uses (left, bottom, right, top) while manifest uses LTRB.
                    importer.spriteBorder = new Vector4(left, bottom, right, top);
                }
                else
                {
                    importer.spriteBorder = Vector4.zero;
                }

                importer.SaveAndReimport();
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(dst);
                if (sprite == null) throw new InvalidOperationException($"Không load được sprite sau import: {dst}");
                result[key] = sprite;
            }
            return result;
        }

        private static Dictionary<string, Sprite> ImportPixelIconsFromUnityFolder(string assetDir)
        {
            var result = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            string fullDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetDir));
            if (!Directory.Exists(fullDir)) throw new DirectoryNotFoundException(fullDir);
            AssetDatabase.Refresh();

            foreach (string fullFile in Directory.GetFiles(fullDir, "*.png", SearchOption.TopDirectoryOnly))
            {
                string fileName = Path.GetFileName(fullFile);
                string dst = $"{assetDir}/{fileName}";
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);

                var importer = (TextureImporter)AssetImporter.GetAtPath(dst);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.sRGBTexture = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 64;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(0.5f, 0.5f);
                importer.SetTextureSettings(settings);
                importer.spriteBorder = Vector4.zero;

                importer.SaveAndReimport();
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(dst);
                result[Path.GetFileNameWithoutExtension(fileName)] = sprite;
            }
            return result;
        }

        private static Dictionary<string, TMP_FontAsset> BuildFontAssets(out Dictionary<string, Material> outlinedMats, out Material panelCleanMat)
        {
            AssetDatabase.Refresh();
            var created = new Dictionary<string, TMP_FontAsset>(StringComparer.Ordinal);
            outlinedMats = new Dictionary<string, Material>(StringComparer.Ordinal);

            TMP_FontAsset CreateOrUpdateFont(string ttfName, TMP_FontAsset fallback = null)
            {
                string ttfPath = $"{FontFolder}/{ttfName}.ttf";
                string assetPath = $"{FontFolder}/{ttfName} SDF.asset";
                var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
                if (sourceFont == null) throw new FileNotFoundException($"Thiếu file font {ttfPath}");

                var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
                if (existing != null)
                {
                    created[ttfName] = existing;
                    return existing;
                }

                var fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont, 64, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
                fontAsset.name = $"{ttfName} SDF";
                AssetDatabase.CreateAsset(fontAsset, assetPath);

                if (fontAsset.atlasTextures != null)
                {
                    for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                    {
                        var tex = fontAsset.atlasTextures[i];
                        if (tex == null) continue;
                        tex.name = $"{fontAsset.name} Atlas {i}";
                        AssetDatabase.AddObjectToAsset(tex, fontAsset);
                    }
                }
                if (fontAsset.material != null)
                {
                    fontAsset.material.name = $"{fontAsset.name} Material";
                    AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                }

                fontAsset.TryAddCharacters(PrewarmChars, out _);
                if (fallback != null)
                    fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };

                EditorUtility.SetDirty(fontAsset);
                created[ttfName] = fontAsset;
                return fontAsset;
            }

            var noto = CreateOrUpdateFont("NotoSans-Regular");
            var regular = CreateOrUpdateFont("BeVietnamPro-Regular", noto);
            var medium = CreateOrUpdateFont("BeVietnamPro-Medium", noto);
            var bold = CreateOrUpdateFont("BeVietnamPro-Bold", noto);
            var titleBold = CreateOrUpdateFont("Philosopher-Bold", noto);

            Material MakeOutlinedMaterial(TMP_FontAsset fontAsset, string matName)
            {
                string matPath = $"{FontFolder}/{matName}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (m == null)
                {
                    m = new Material(fontAsset.material) { name = matName };
                    AssetDatabase.CreateAsset(m, matPath);
                }
                m.EnableKeyword("OUTLINE_ON");
                m.SetColor("_OutlineColor", new Color(0.06f, 0.04f, 0.03f, 0.96f));
                m.SetFloat("_OutlineWidth", 0.14f);
                m.EnableKeyword("UNDERLAY_ON");
                m.SetColor("_UnderlayColor", new Color(0.04f, 0.03f, 0.02f, 0.92f));
                m.SetFloat("_UnderlayOffsetX", 0.5f);
                m.SetFloat("_UnderlayOffsetY", -0.5f);
                m.SetFloat("_UnderlayDilate", 0.25f);
                m.SetFloat("_UnderlaySoftness", 0.08f);
                EditorUtility.SetDirty(m);
                return m;
            }

            outlinedMats["regular"] = MakeOutlinedMaterial(regular, "HUD_Text_Outlined");
            outlinedMats["medium"] = MakeOutlinedMaterial(medium, "HUD_Medium_Outlined");
            outlinedMats["bold"] = MakeOutlinedMaterial(bold, "HUD_Bold_Outlined");
            outlinedMats["title"] = MakeOutlinedMaterial(titleBold, "HUD_Title_Outlined");

            string cleanMatPath = $"{FontFolder}/Panel_Text_Clean.mat";
            panelCleanMat = AssetDatabase.LoadAssetAtPath<Material>(cleanMatPath);
            if (panelCleanMat == null)
            {
                panelCleanMat = new Material(regular.material) { name = "Panel_Text_Clean" };
                panelCleanMat.DisableKeyword("UNDERLAY_ON");
                AssetDatabase.CreateAsset(panelCleanMat, cleanMatPath);
            }

            if (TMP_Settings.instance != null)
            {
                var settingsSo = new SerializedObject(TMP_Settings.instance);
                settingsSo.FindProperty("m_defaultFontAsset").objectReferenceValue = regular;
                var fallbacks = settingsSo.FindProperty("m_fallbackFontAssets");
                fallbacks.arraySize = 1;
                fallbacks.GetArrayElementAtIndex(0).objectReferenceValue = noto;
                settingsSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(TMP_Settings.instance);
            }

            return created;
        }

        private static void BuildThemeAsset(
            Dictionary<string, Sprite> kit,
            Dictionary<string, Sprite> skillIcons,
            Dictionary<string, TMP_FontAsset> fonts,
            Dictionary<string, Material> outlinedMats,
            Material panelMat)
        {
            var theme = AssetDatabase.LoadAssetAtPath<ArenaUiTheme>(ThemePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<ArenaUiTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }

            theme.bodyRegular = fonts["BeVietnamPro-Regular"];
            theme.bodyMedium = fonts["BeVietnamPro-Medium"];
            theme.bodyBold = fonts["BeVietnamPro-Bold"];
            theme.titleBold = fonts["Philosopher-Bold"];
            theme.fallbackFont = fonts["NotoSans-Regular"];
            theme.hudOutlinedMaterial = outlinedMats["regular"];
            theme.hudMediumOutlinedMaterial = outlinedMats["medium"];
            theme.hudBoldOutlinedMaterial = outlinedMats["bold"];
            theme.titleOutlinedMaterial = outlinedMats["title"];
            theme.panelCleanMaterial = panelMat;

            Sprite S(string key) => skillIcons.TryGetValue(key, out var s) ? s : throw new KeyNotFoundException($"Missing skill/status sprite: {key}");

            ApplyKitSprites(theme, kit);

            theme.goldIcon = S("SKILL-015_vang");
            theme.statusBurn = S("SKILL-012_bong");
            theme.statusFreeze = S("SKILL-013_dong-bang");
            theme.statusSlow = S("SKILL-014_lam-cham");
            theme.skillIcons = new[]
            {
                S("SKILL-001_chem-thuong-tan-lu"),
                S("SKILL-002_thanh-phong-tram"),
                S("SKILL-003_phan-viem-tram"),
                S("SKILL-004_thien-cuong-kiem-khi"),
                S("SKILL-005_linh-vu-tien"),
                S("SKILL-006_tam-tinh-tien"),
                S("SKILL-007_huyen-bang-tien")
            };
            theme.passiveIcons = new[]
            {
                S("SKILL-008_kiem-cot"),
                S("SKILL-009_kiem-y"),
                S("SKILL-010_linh-muc"),
                S("SKILL-011_xuyen-duong")
            };

            EditorUtility.SetDirty(theme);
        }

        private static Dictionary<string, Sprite> LoadKitSpritesFromUnityFolder()
        {
            var result = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { KitFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) result[Path.GetFileNameWithoutExtension(path)] = sp;
            }
            return result;
        }

        private static void ApplyKitSprites(ArenaUiTheme theme, IReadOnlyDictionary<string, Sprite> kit)
        {
            Sprite K(string key) => kit.TryGetValue(key, out var s) ? s : throw new KeyNotFoundException($"Missing UI kit sprite: {key}");

            theme.panel = K("panel");
            theme.tooltip = K("tooltip");
            theme.tooltipTail = K("tooltip-tail");
            theme.banner = K("banner");
            theme.divider = K("divider");
            theme.hudBarBg = K("hud-bar-bg");
            theme.hudBarFrame = K("hud-bar-frame");
            theme.hudSlotBg = K("hud-slot-bg");
            theme.hudSlotFrameOverlay = K("hud-slot-frame-overlay");
            theme.hudPillBg = K("hud-pill-bg");
            theme.hudSubpanel = K("hud-subpanel");
            theme.hudUtilBtn = K("hud-util-btn");
            theme.hudActionSquare = K("hud-action-square");
            theme.buttonNormal = K("button-normal");
            theme.buttonHover = K("button-hover");
            theme.buttonPressed = K("button-pressed");
            theme.buttonDisabled = K("button-disabled");
            theme.tabActive = K("tab-active");
            theme.tabIdle = K("tab-idle");
            theme.scrollTrack = K("scroll-track");
            theme.scrollThumb = K("scroll-thumb");

            theme.meterTrack = K("meter-track");
            theme.meterHp = K("meter-hp");
            theme.meterMp = K("meter-mp");
            theme.meterExp = K("meter-exp");
            theme.meterExpBright = K("meter-exp-bright");
            theme.meterMobFire = K("meter-mob-fire");
            theme.meterMobIce = K("meter-mob-ice");
            theme.hudLevelBadge = K("hud-level-badge");
            theme.keycap = K("keycap");
            theme.classSword = K("class-sword");
            theme.classBow = K("class-bow");
            theme.cooldownRing = K("cooldown-ring");
            theme.menuIcon = K("menu");
            theme.focusAuto = K("focus-auto");
            theme.focusPinned = K("focus-pinned");

            theme.slotItem = K("slot-item");
            theme.slotSkill = K("slot-skill");
            theme.slotSelection = K("slot-selection");
            theme.keyboardFocus = K("keyboard-focus");
            theme.arenaFocus = K("arena-focus");
            theme.slotUnavailableOverlay = K("slot-unavailable-overlay");
            theme.rarityCommon = K("rarity-common");
            theme.rarityUncommon = K("rarity-uncommon");
            theme.rarityRare = K("rarity-rare");
            theme.rarityEpic = K("rarity-epic");

            theme.equipWeapon = K("equip-weapon");
            theme.equipArmor = K("equip-armor");
            theme.equipRing = K("equip-ring");
            theme.equipNecklace = K("equip-necklace");
            theme.equipJadeCharm = K("equip-jade-charm");
            theme.equipSpiritSeal = K("equip-spirit-seal");

            theme.arrowLeft = K("arrow-left");
            theme.arrowRight = K("arrow-right");
            theme.arrowDouble = K("arrow-double");
            theme.questGuideArrow = K("quest-guide-arrow");
            theme.check = K("check");
            theme.cross = K("cross");
            theme.lockIcon = K("lock");
            theme.unlockIcon = K("unlock");
            theme.enhanceStarOn = K("enhance-star-on");
            theme.enhanceStarOff = K("enhance-star-off");
            theme.questBound = K("quest-bound");
            theme.pending = K("pending");

            theme.mapInfoIcon = K("map-info");
            theme.chatIcon = K("chat");
            theme.trackerPinOn = K("tracker-pin-on");
            theme.trackerPinOff = K("tracker-pin-off");
            theme.questAvailable = K("quest-available");
            theme.questReady = K("quest-ready");
            theme.specialGate = K("special-gate");
            theme.utilBag = K("util-bag");
            theme.utilSettings = K("util-settings");
            theme.utilAuto = K("util-auto");
            theme.npcTalk = K("npc-talk");
            theme.arenaKey = K("arena-key");
            theme.arenaQuantity = K("arena-quantity");
            theme.startMenuBackdrop = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/GameArt/UI/StartMenu/StartMenuBackdrop.png");
        }

        private static void CopyIfChanged(string src, string assetRelativeDst)
        {
            string fullDst = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetRelativeDst));
            if (File.Exists(fullDst))
            {
                byte[] a = File.ReadAllBytes(src);
                byte[] b = File.ReadAllBytes(fullDst);
                if (a.Length == b.Length)
                {
                    bool same = true;
                    for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) { same = false; break; }
                    if (same) return;
                }
            }
            File.Copy(src, fullDst, true);
        }

        private static void WriteProvenance(string assetFolder, string title, string sourceRef, string importNotes)
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetFolder, "source.md"));
            File.WriteAllText(path,
                $"# {title}\n\n" +
                $"- Nguồn chọn: `{sourceRef}` (nhánh `codex/ui-kit-six-slot-gear`, commit `5e7ea94`).\n" +
                $"- Provenance chung: [art/non-map/source.md](../../../../../art/non-map/source.md).\n" +
                $"- Chuẩn import Unity: {importNotes}\n");
        }

        private const string CatalogPath = "Assets/Gameplay/Data/ArenaItemCatalog.asset";
        private const string PrefabFolder = "Assets/Gameplay/Prefabs";
        private const string UiRootPrefabPath = "Assets/Gameplay/Prefabs/ArenaUiRoot.prefab";
        private const string ArenaScenePath = "Assets/Gameplay/Scenes/CombatArena.unity";

        [MenuItem("Huyen Lo/Probes/2. Build Arena Catalog, UI Prefabs & Wire Scene")]
        public static void BuildArenaCatalogPrefabsAndWireScene()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Dừng Play mode trước khi dựng Catalog/Prefab/Scene.");
            var scene = SceneManager.GetActiveScene();
            if (Application.isBatchMode && string.IsNullOrEmpty(scene.path) && !scene.isDirty)
                scene = EditorSceneManager.OpenScene(ArenaScenePath);
            if (scene.path != ArenaScenePath || scene.isDirty)
                throw new InvalidOperationException("Mở Arena đã lưu trước khi nối lại UI vào scene.");

            var theme = AssetDatabase.LoadAssetAtPath<ArenaUiTheme>(ThemePath);
            if (theme == null)
                throw new InvalidOperationException($"Thiếu {ThemePath}. Chạy bước 1 trước.");

            ApplyKitSprites(theme, LoadKitSpritesFromUnityFolder());
            EditorUtility.SetDirty(theme);

            var catalog = BuildCatalogAsset();
            Directory.CreateDirectory(PrefabFolder);
            var uiPrefab = BuildUiRootPrefab(theme);
            WireIntoArenaScene(scene, catalog, uiPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[HuyenLo UI] Built {catalog.items.Length} ItemDefinitions, updated {UiRootPrefabPath} and wired {ArenaScenePath}.");
        }

        internal static ArenaItemCatalog BuildCatalogAsset()
        {
            var icons = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { ItemIconFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) icons[Path.GetFileNameWithoutExtension(path)] = sp;
            }
            Sprite Icon(string fileNoExt) => icons.TryGetValue(fileNoExt, out var sp) ? sp : throw new KeyNotFoundException($"Thiếu item icon sprite: {fileNoExt}");

            ItemDefinition Eq(string id, string iconKey, string name, string desc, EquipmentSlot slot, int tier, int reqLv,
                WeaponClassGate gate, int buy, int sell, PriceStatus pStatus,
                float hp, float mp, float atk, float def, float acc, float eva, float crit = 0f, float spd = 0f, string armorVis = "", float atkPct = 0f,
                ItemRarity defaultRarity = ItemRarity.Common)
            {
                bool starter = id == "wpn_khuyet_nhan_kiem";
                return new ItemDefinition
                {
                    id = id,
                    artCode = iconKey.Split('_')[0],
                    displayName = name,
                    description = desc,
                    category = ItemCategory.Equipment,
                    equipSlot = slot,
                    tier = tier,
                    requiredLevel = reqLv,
                    classGate = gate,
                    defaultRarity = defaultRarity,
                    stackable = false,
                    canSell = !starter && sell > 0,
                    canEnhance = !starter,
                    canStoreInStorage = !starter,
                    canTransfer = !starter,
                    priceStatus = pStatus,
                    buyPrice = buy,
                    sellPriceCommon = sell,
                    armorVisualId = armorVis,
                    baseHp = hp,
                    baseMp = mp,
                    baseAtk = atk,
                    baseAtkPct = atkPct,
                    baseDef = def,
                    baseAcc = acc,
                    baseEva = eva,
                    baseCritPct = crit,
                    baseMoveSpeedPct = spd,
                    icon = Icon(iconKey)
                };
            }

            ItemDefinition Sup(string id, string iconKey, string name, string desc, ItemCategory cat, int tier, int reqLv,
                int buy, int sell, PriceStatus pStatus, bool stackable = true, bool canSell = true, bool canStore = true,
                WeaponClassGate gate = WeaponClassGate.Any, int skillIdx = -1,
                int fHp = 0, int fMp = 0, float fDur = 0f, float potPct = 0f,
                ItemRarity defaultRarity = ItemRarity.Common)
            {
                return new ItemDefinition
                {
                    id = id,
                    artCode = iconKey.Split('_')[0],
                    displayName = name,
                    description = desc,
                    category = cat,
                    tier = tier,
                    requiredLevel = reqLv,
                    classGate = gate,
                    defaultRarity = defaultRarity,
                    stackable = stackable,
                    canSell = canSell,
                    canEnhance = false,
                    canStoreInStorage = canStore,
                    canTransfer = false,
                    priceStatus = pStatus,
                    buyPrice = buy,
                    sellPriceCommon = sell,
                    unlockSkillIndex = skillIdx,
                    foodHpPerTick = fHp,
                    foodMpPerTick = fMp,
                    foodDurationSeconds = fDur,
                    potionRestorePct = potPct,
                    icon = Icon(iconKey)
                };
            }

            var list = new List<ItemDefinition>
            {
                // 22 Equipment
                Eq("wpn_khuyet_nhan_kiem", "ITM-EQ-001_khuyet-nhan-kiem", "Khuyết Nhận Kiếm", "Thanh kiếm sắt cũ, lưỡi cùn và mẻ nhẹ. Vũ khí nhập môn Tân Lữ.", EquipmentSlot.Weapon, 0, 1, WeaponClassGate.Novice, 0, 0, PriceStatus.Unsellable, 4, 3, 10, 0, 0, 0, defaultRarity: ItemRarity.Common),
                Eq("wpn_kiem_1_bach_hac", "ITM-EQ-002_bach-hac-kiem", "Bạch Hạc Kiếm", "Kiếm bậc I dành cho đệ tử phái Kiếm.", EquipmentSlot.Weapon, 1, 5, WeaponClassGate.Sword, 300, 75, PriceStatus.Canonical, 8, 10, 15, 0, 0, 0, crit: 0.5f, atkPct: 8f, defaultRarity: ItemRarity.Common),
                Eq("wpn_kiem_2_tran_ma", "ITM-EQ-003_tran-ma-kiem", "Trấn Ma Kiếm", "Kiếm bậc II tinh rèn cho phái Kiếm.", EquipmentSlot.Weapon, 2, 11, WeaponClassGate.Sword, 650, 162, PriceStatus.Canonical, 18, 18, 28, 0, 0, 0, crit: 0.5f, atkPct: 15f, defaultRarity: ItemRarity.Uncommon),
                Eq("wpn_kiem_3_huyen_diem", "ITM-EQ-004_huyen-diem-kiem", "Huyền Diễm Kiếm", "Kiếm bậc III hỏa luyện từ Xích Nham, rơi Boss/Q11.", EquipmentSlot.Weapon, 3, 17, WeaponClassGate.Sword, 0, 450, PriceStatus.DropOnly, 28, 26, 40, 0, 0, 0, crit: 1.5f, atkPct: 24f, defaultRarity: ItemRarity.Epic),
                Eq("wpn_cung_1_linh_vu", "ITM-EQ-005_linh-vu-cung", "Linh Vũ Cung", "Cung bậc I dành cho đệ tử phái Cung.", EquipmentSlot.Weapon, 1, 5, WeaponClassGate.Bow, 300, 75, PriceStatus.Canonical, 8, 10, 15, 0, 10, 0, atkPct: 8f, defaultRarity: ItemRarity.Common),
                Eq("wpn_cung_2_pha_van", "ITM-EQ-006_pha-van-cung", "Phá Vân Cung", "Cung bậc II xé gió dành cho phái Cung.", EquipmentSlot.Weapon, 2, 11, WeaponClassGate.Bow, 650, 162, PriceStatus.Canonical, 18, 18, 28, 0, 18, 0, atkPct: 15f, defaultRarity: ItemRarity.Uncommon),
                Eq("wpn_cung_3_tru_ta", "ITM-EQ-007_tru-ta-cung", "Tru Tà Cung", "Cung bậc III trầm uất lực đạo mạnh, rơi Boss/Q11.", EquipmentSlot.Weapon, 3, 17, WeaponClassGate.Bow, 0, 450, PriceStatus.DropOnly, 28, 26, 40, 0, 26, 0, atkPct: 24f, defaultRarity: ItemRarity.Epic),

                Eq("arm_1_hac_giap", "ITM-CL-002_ao-hac-giap", "Hắc Giáp", "Giáp bậc I, đổi toàn bộ trang phục sang Hắc Giáp.", EquipmentSlot.Armor, 1, 1, WeaponClassGate.Any, 220, 55, PriceStatus.Canonical, 85, 32, 0, 8, 0, 0, spd: 2f, armorVis: "hac-giap", defaultRarity: ItemRarity.Common),
                Eq("arm_2_xich_diem", "ITM-CL-003_ao-xich-diem", "Xích Diệm", "Giáp bậc II, đổi trang phục sang Xích Diệm.", EquipmentSlot.Armor, 2, 11, WeaponClassGate.Any, 500, 125, PriceStatus.Canonical, 180, 60, 0, 16, 0, 0, spd: 4f, armorVis: "xich-diem", defaultRarity: ItemRarity.Uncommon),
                Eq("arm_3_kim_long", "ITM-CL-004_ao-kim-long", "Kim Long", "Giáp bậc III, đổi trang phục sang Kim Long.", EquipmentSlot.Armor, 3, 17, WeaponClassGate.Any, 0, 350, PriceStatus.DropOnly, 260, 96, 0, 24, 0, 0, spd: 6f, armorVis: "kim-long", defaultRarity: ItemRarity.Epic),

                Eq("ring_1_thanh_phong", "ITM-EQ-011_thanh-phong-gioi", "Thanh Phong Giới", "Nhẫn bậc I tăng chính xác và chí mạng.", EquipmentSlot.Ring, 1, 1, WeaponClassGate.Any, 140, 35, PriceStatus.Canonical, 6, 8, 0, 0, 6, 0, crit: 1f, defaultRarity: ItemRarity.Common),
                Eq("ring_2_lang_van", "ITM-EQ-012_lang-van-gioi", "Lăng Vân Giới", "Nhẫn bậc II tăng chính xác và chí mạng.", EquipmentSlot.Ring, 2, 11, WeaponClassGate.Any, 330, 82, PriceStatus.Canonical, 14, 14, 0, 0, 10, 0, crit: 1.5f, defaultRarity: ItemRarity.Uncommon),
                Eq("ring_3_huyen_an", "ITM-EQ-013_huyen-an-gioi", "Huyền Ấn Giới", "Nhẫn bậc III cổ văn tăng chính xác và chí mạng.", EquipmentSlot.Ring, 3, 17, WeaponClassGate.Any, 0, 225, PriceStatus.DropOnly, 22, 22, 0, 0, 15, 0, crit: 2f, defaultRarity: ItemRarity.Epic),

                Eq("neck_1_thanh_phong", "ITM-EQ-014_thanh-phong-lien", "Thanh Phong Liên", "Dây chuyền bậc I tăng linh lực và né tránh.", EquipmentSlot.Necklace, 1, 1, WeaponClassGate.Any, 160, 40, PriceStatus.Canonical, 10, 22, 0, 0, 0, 5, defaultRarity: ItemRarity.Common),
                Eq("neck_2_lang_van", "ITM-EQ-015_lang-van-lien", "Lăng Vân Liên", "Dây chuyền bậc II tăng linh lực và né tránh.", EquipmentSlot.Necklace, 2, 11, WeaponClassGate.Any, 330, 82, PriceStatus.Canonical, 22, 40, 0, 0, 0, 8, defaultRarity: ItemRarity.Uncommon),
                Eq("neck_3_huyen_an", "ITM-EQ-016_huyen-an-lien", "Huyền Ấn Liên", "Dây chuyền bậc III tăng linh lực và né tránh.", EquipmentSlot.Necklace, 3, 17, WeaponClassGate.Any, 0, 225, PriceStatus.DropOnly, 34, 60, 0, 0, 0, 12, defaultRarity: ItemRarity.Rare),

                Eq("jade_1_thanh_phong", "ITM-JS-001_thanh-phong-ngoc-boi", "Thanh Phong Ngọc Bội", "Ngọc bội bậc I hộ tâm tăng Máu và Phòng thủ.", EquipmentSlot.JadeCharm, 1, 1, WeaponClassGate.Any, 150, 37, PriceStatus.ProbeOpenEstimate, 20, 6, 0, 2, 0, 0, defaultRarity: ItemRarity.Common),
                Eq("jade_2_lang_van", "ITM-JS-002_lang-van-ngoc-boi", "Lăng Vân Ngọc Bội", "Ngọc bội bậc II hộ tâm tăng Máu và Phòng thủ.", EquipmentSlot.JadeCharm, 2, 11, WeaponClassGate.Any, 330, 82, PriceStatus.ProbeOpenEstimate, 45, 12, 0, 4, 0, 0, defaultRarity: ItemRarity.Uncommon),
                Eq("jade_3_huyen_an", "ITM-JS-003_huyen-an-ngoc-boi", "Huyền Ấn Ngọc Bội", "Ngọc bội bậc III cổ ngọc tăng Máu và Phòng thủ.", EquipmentSlot.JadeCharm, 3, 17, WeaponClassGate.Any, 0, 225, PriceStatus.ProbeOpenEstimate, 70, 18, 0, 6, 0, 0, defaultRarity: ItemRarity.Rare),

                Eq("seal_1_thanh_phong", "ITM-JS-004_thanh-phong-phap-an", "Thanh Phong Pháp Ấn", "Pháp ấn bậc I tụ linh tăng Linh lực và Chính xác.", EquipmentSlot.SpiritSeal, 1, 1, WeaponClassGate.Any, 150, 37, PriceStatus.ProbeOpenEstimate, 8, 14, 0, 0, 4, 0, defaultRarity: ItemRarity.Common),
                Eq("seal_2_lang_van", "ITM-JS-005_lang-van-phap-an", "Lăng Vân Pháp Ấn", "Pháp ấn bậc II tụ linh tăng Linh lực và Chính xác.", EquipmentSlot.SpiritSeal, 2, 11, WeaponClassGate.Any, 330, 82, PriceStatus.ProbeOpenEstimate, 18, 26, 0, 0, 8, 0, defaultRarity: ItemRarity.Uncommon),
                Eq("seal_3_huyen_nguyen", "ITM-JS-006_huyen-nguyen-phap-an", "Huyền Nguyên Pháp Ấn", "Pháp ấn bậc III tụ linh tăng Linh lực và Chính xác.", EquipmentSlot.SpiritSeal, 3, 17, WeaponClassGate.Any, 0, 225, PriceStatus.ProbeOpenEstimate, 28, 38, 0, 0, 12, 0, defaultRarity: ItemRarity.Rare),

                // 11 Consumables & Utilities
                Sup("food_1_mach_huong_binh", "ITM-SUP-001_mach-huong-binh", "Mạch Hương Bính", "Hồi 10 Máu và 6 Linh lực mỗi giây trong 30 phút.", ItemCategory.Food, 1, 1, 150, 37, PriceStatus.Canonical, fHp: 10, fMp: 6, fDur: 1800f, defaultRarity: ItemRarity.Common),
                Sup("food_2_ngu_huong_nhuc", "ITM-SUP-002_ngu-huong-nhuc", "Ngũ Hương Nhục", "Hồi 20 Máu và 12 Linh lực mỗi giây trong 30 phút.", ItemCategory.Food, 2, 10, 400, 100, PriceStatus.Canonical, fHp: 20, fMp: 12, fDur: 1800f, defaultRarity: ItemRarity.Uncommon),
                Sup("food_3_linh_thao_phan", "ITM-SUP-003_linh-thao-phan", "Linh Thảo Phạn", "Hồi 32 Máu và 18 Linh lực mỗi giây trong 30 phút.", ItemCategory.Food, 3, 15, 700, 175, PriceStatus.Canonical, fHp: 32, fMp: 18, fDur: 1800f, defaultRarity: ItemRarity.Rare),

                Sup("pot_hp_1", "ITM-SUP-004_hoi-nguyen-dich-i", "Hồi Nguyên Dịch I", "Hồi 55% Máu (hồi ngay 35% + hồi dần trong 3s, khóa 0,5s).", ItemCategory.HpPotion, 1, 1, 80, 20, PriceStatus.Canonical, potPct: 0.55f, defaultRarity: ItemRarity.Common),
                Sup("pot_hp_2", "ITM-SUP-005_hoi-nguyen-dich-ii", "Hồi Nguyên Dịch II", "Hồi 75% Máu (hồi ngay 35% + hồi dần trong 3s, khóa 0,5s).", ItemCategory.HpPotion, 2, 10, 220, 55, PriceStatus.Canonical, potPct: 0.75f, defaultRarity: ItemRarity.Uncommon),
                Sup("pot_hp_3", "ITM-SUP-006_hoi-nguyen-dich-iii", "Hồi Nguyên Dịch III", "Hồi 100% Máu (hồi ngay 35% + hồi dần trong 3s, khóa 0,5s).", ItemCategory.HpPotion, 3, 15, 480, 120, PriceStatus.Canonical, potPct: 1.00f, defaultRarity: ItemRarity.Rare),

                Sup("pot_mp_1", "ITM-SUP-007_tu-linh-dich-i", "Tụ Linh Dịch I", "Hồi dần 30% Linh lực trong 4s (khóa 1s sau khi hết).", ItemCategory.MpPotion, 1, 1, 80, 20, PriceStatus.Canonical, potPct: 0.30f, defaultRarity: ItemRarity.Common),
                Sup("pot_mp_2", "ITM-SUP-008_tu-linh-dich-ii", "Tụ Linh Dịch II", "Hồi dần 45% Linh lực trong 4s (khóa 1s sau khi hết).", ItemCategory.MpPotion, 2, 10, 220, 55, PriceStatus.Canonical, potPct: 0.45f, defaultRarity: ItemRarity.Uncommon),
                Sup("pot_mp_3", "ITM-SUP-009_tu-linh-dich-iii", "Tụ Linh Dịch III", "Hồi dần 60% Linh lực trong 4s (khóa 1s sau khi hết).", ItemCategory.MpPotion, 3, 15, 480, 120, PriceStatus.Canonical, potPct: 0.60f, defaultRarity: ItemRarity.Rare),

                Sup("util_hoi_sinh_phu", "ITM-SUP-010_hoi-sinh-phu", "Hồi Sinh Phù", "Hồi sinh tại chỗ với 50% Máu/Linh lực và 2s bất tử.", ItemCategory.Utility, 1, 1, 1000, 250, PriceStatus.Canonical, defaultRarity: ItemRarity.Uncommon),
                Sup("util_tay_mach_phu", "ITM-SUP-011_tay-mach-phu", "Tẩy Mạch Phù", "Hoàn trả toàn bộ điểm thuộc tính đã cộng.", ItemCategory.Utility, 1, 1, 1200, 300, PriceStatus.Canonical, defaultRarity: ItemRarity.Rare),

                // 10 Stone / Materials / Gold Ingot
                Sup("mat_huyen_tinh_thach", "ITM-SUP-012_huyen-tinh-thach", "Huyền Tinh Thạch", "Đá rèn dùng để cường hóa trang bị và chuyển giao nâng bậc.", ItemCategory.EnhanceStone, 1, 1, 800, 200, PriceStatus.Canonical, defaultRarity: ItemRarity.Rare),
                Sup("mat_nam_suong", "ITM-SUP-013_nam-suong", "Nấm Sương", "Vật liệu giao dịch — có thể bán tại Bách Luyện.", ItemCategory.Material, 1, 1, 0, 2, PriceStatus.DropOnly, defaultRarity: ItemRarity.Common),
                Sup("mat_suong_lang_nha", "ITM-SUP-014_suong-lang-nha", "Sương Lang Nha", "Vật liệu giao dịch — có thể bán tại Bách Luyện.", ItemCategory.Material, 1, 1, 0, 3, PriceStatus.DropOnly, defaultRarity: ItemRarity.Common),
                Sup("mat_truc_tam", "ITM-SUP-015_truc-tam", "Trúc Tâm", "Vật liệu giao dịch — có thể bán tại Bách Luyện.", ItemCategory.Material, 1, 1, 0, 4, PriceStatus.DropOnly, defaultRarity: ItemRarity.Common),
                Sup("mat_phong_duc", "ITM-SUP-016_phong-duc", "Phong Dực", "Vật liệu giao dịch — có thể bán tại Bách Luyện.", ItemCategory.Material, 2, 1, 0, 4, PriceStatus.DropOnly, defaultRarity: ItemRarity.Uncommon),
                Sup("mat_van_thach", "ITM-SUP-017_van-thach", "Vân Thạch", "Vật liệu giao dịch — có thể bán tại Bách Luyện.", ItemCategory.Material, 2, 1, 0, 6, PriceStatus.DropOnly, defaultRarity: ItemRarity.Uncommon),
                Sup("mat_doat_mach_lenh_bai", "ITM-SUP-018_doat-mach-lenh-bai", "Đoạt Mạch Lệnh Bài", "Vật liệu giao dịch — có thể bán tại Bách Luyện.", ItemCategory.Material, 2, 1, 0, 6, PriceStatus.DropOnly, defaultRarity: ItemRarity.Uncommon),
                Sup("mat_xich_nham_khoang", "ITM-SUP-019_xich-nham-khoang", "Xích Nham Khoáng", "Vật liệu giao dịch — có thể bán tại Bách Luyện.", ItemCategory.Material, 2, 1, 0, 9, PriceStatus.DropOnly, defaultRarity: ItemRarity.Uncommon),
                Sup("mat_manh_co_an", "ITM-SUP-020_manh-co-an", "Mảnh Cổ Ấn", "Vật liệu giao dịch — có thể bán tại Bách Luyện.", ItemCategory.Material, 3, 1, 0, 12, PriceStatus.DropOnly, defaultRarity: ItemRarity.Rare),
                Sup("ingot_kim_nguyen_bao", "ITM-SUP-021_kim-nguyen-bao", "Kim Nguyên Bảo", "Chiến lợi phẩm World Boss — bán lấy 250 Vàng.", ItemCategory.GoldIngot, 3, 1, 0, 250, PriceStatus.DropOnly, defaultRarity: ItemRarity.Epic),

                // 6 Skill Manuals + 1 Quest Item
                Sup("man_thanh_phong_kiem_pho", "ITM-SUP-022_thanh-phong-kiem-pho", "Thanh Phong Kiếm Phổ", "Bí kíp phái Kiếm — mở Thanh Phong Trảm (Q6).", ItemCategory.SkillManual, 1, 5, 0, 0, PriceStatus.Unsellable, stackable: false, canSell: false, canStore: false, gate: WeaponClassGate.Sword, skillIdx: 1, defaultRarity: ItemRarity.Uncommon),
                Sup("man_phan_viem_kiem_pho", "ITM-SUP-023_phan-viem-kiem-pho", "Phần Viêm Kiếm Phổ", "Bí kíp phái Kiếm — mở Phần Viêm Trảm.", ItemCategory.SkillManual, 2, 10, 0, 0, PriceStatus.Unsellable, stackable: false, canSell: false, canStore: false, gate: WeaponClassGate.Sword, skillIdx: 2, defaultRarity: ItemRarity.Rare),
                Sup("man_thien_cuong_kiem_quyet", "ITM-SUP-024_thien-cuong-kiem-quyet", "Thiên Cương Kiếm Quyết", "Bí kíp phái Kiếm — mở Thiên Cương Kiếm Khí.", ItemCategory.SkillManual, 3, 15, 0, 0, PriceStatus.Unsellable, stackable: false, canSell: false, canStore: false, gate: WeaponClassGate.Sword, skillIdx: 3, defaultRarity: ItemRarity.Epic),
                Sup("man_linh_vu_cung_pho", "ITM-SUP-025_linh-vu-cung-pho", "Linh Vũ Cung Phổ", "Bí kíp phái Cung — mở Linh Vũ Tiễn (Q6).", ItemCategory.SkillManual, 1, 5, 0, 0, PriceStatus.Unsellable, stackable: false, canSell: false, canStore: false, gate: WeaponClassGate.Bow, skillIdx: 4, defaultRarity: ItemRarity.Uncommon),
                Sup("man_tam_tinh_cung_pho", "ITM-SUP-026_tam-tinh-cung-pho", "Tam Tinh Cung Phổ", "Bí kíp phái Cung — mở Tam Tinh Tiễn.", ItemCategory.SkillManual, 2, 10, 0, 0, PriceStatus.Unsellable, stackable: false, canSell: false, canStore: false, gate: WeaponClassGate.Bow, skillIdx: 5, defaultRarity: ItemRarity.Rare),
                Sup("man_huyen_bang_tien_quyet", "ITM-SUP-027_huyen-bang-tien-quyet", "Huyền Băng Tiễn Quyết", "Bí kíp phái Cung — mở Huyền Băng Tiễn.", ItemCategory.SkillManual, 3, 15, 0, 0, PriceStatus.Unsellable, stackable: false, canSell: false, canStore: false, gate: WeaponClassGate.Bow, skillIdx: 6, defaultRarity: ItemRarity.Epic),

                Sup("q_vai_boc_chuoi", "ITM-SUP-028_vai-boc-chuoi", "Vải Bọc Chuôi", "Vật phẩm nhiệm vụ Q2 — ràng buộc nhiệm vụ (không bán/gửi kho).", ItemCategory.QuestItem, 0, 1, 0, 0, PriceStatus.Unsellable, stackable: true, canSell: false, canStore: false, defaultRarity: ItemRarity.Rare),
                Sup("q_nam_suong", "ITM-SUP-013_nam-suong", "Nấm Sương", "Vật phẩm nhiệm vụ Q4 từ Nấm Yêu — ràng buộc nhiệm vụ (không bán/gửi kho).", ItemCategory.QuestItem, 0, 1, 0, 0, PriceStatus.Unsellable, stackable: true, canSell: false, canStore: false, defaultRarity: ItemRarity.Uncommon),
                Sup("q_dau_troc_khi", "ITM-SUP-015_truc-tam", "Dấu Trọc Khí", "Vật phẩm nhiệm vụ Q8 từ Trúc Giáp Thú — ràng buộc nhiệm vụ (không bán/gửi kho).", ItemCategory.QuestItem, 0, 1, 0, 0, PriceStatus.Unsellable, stackable: true, canSell: false, canStore: false, defaultRarity: ItemRarity.Rare),
                Sup("q_vat_chung_doat_mach", "ITM-SUP-018_doat-mach-lenh-bai", "Vật Chứng Đoạt Mạch", "Vật phẩm nhiệm vụ Q10 từ Đoạt Mạch Tặc — ràng buộc nhiệm vụ (không bán/gửi kho).", ItemCategory.QuestItem, 0, 1, 0, 0, PriceStatus.Unsellable, stackable: true, canSell: false, canStore: false, defaultRarity: ItemRarity.Rare),
                Sup("q_nguyen_lieu_co_an", "ITM-SUP-020_manh-co-an", "Nguyên Liệu Cổ Ấn", "Vật phẩm nhiệm vụ Q11 từ Xích Nham Lực Sĩ — ràng buộc nhiệm vụ (không bán/gửi kho).", ItemCategory.QuestItem, 0, 1, 0, 0, PriceStatus.Unsellable, stackable: true, canSell: false, canStore: false, defaultRarity: ItemRarity.Epic),
                Sup("q_manh_tran_an_1", "ITM-SUP-020_manh-co-an", "Mảnh Trấn Ấn · Trúc Lâm", "Trấn ấn Bách Luyện rèn phục hồi — đặt tại Trúc Ảnh Lâm (Q11).", ItemCategory.QuestItem, 0, 1, 0, 0, PriceStatus.Unsellable, stackable: false, canSell: false, canStore: false, defaultRarity: ItemRarity.Rare),
                Sup("q_manh_tran_an_2", "ITM-SUP-020_manh-co-an", "Mảnh Trấn Ấn · Vân Nhai", "Trấn ấn Bách Luyện rèn phục hồi — đặt tại Bạch Vân Nhai (Q11).", ItemCategory.QuestItem, 0, 1, 0, 0, PriceStatus.Unsellable, stackable: false, canSell: false, canStore: false, defaultRarity: ItemRarity.Rare),
                Sup("q_manh_tran_an_3", "ITM-SUP-020_manh-co-an", "Mảnh Trấn Ấn · Xích Nham", "Trấn ấn Bách Luyện rèn phục hồi — đặt tại Xích Nham Cốc (Q11).", ItemCategory.QuestItem, 0, 1, 0, 0, PriceStatus.Unsellable, stackable: false, canSell: false, canStore: false, defaultRarity: ItemRarity.Rare)
            };

            AssetDatabase.ImportAsset("Assets/Gameplay/Runtime/Economy/ArenaItemCatalog.cs", ImportAssetOptions.ForceUpdate);
            var catalog = AssetDatabase.LoadAssetAtPath<ArenaItemCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ArenaItemCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.items = list.ToArray();
            catalog.RebuildIndex();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static GameObject BuildUiRootPrefab(ArenaUiTheme theme)
        {
            var root = new GameObject("ArenaUiRoot", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();
            var router = root.AddComponent<ArenaUiRouter>();

            Canvas AddSubCanvas(GameObject go, int order, bool raycast)
            {
                var c = go.AddComponent<Canvas>();
                c.overrideSorting = true;
                c.sortingOrder = order;
                if (raycast) go.AddComponent<GraphicRaycaster>();
                return c;
            }

            // 1. World Overlay (isolated sub-canvas, no raycaster -> zero interference & zero dirtying of HUD/Modals)
            var worldRect = ArenaUiStyle.CreateRect("WorldOverlay", root.transform);
            ArenaUiStyle.Stretch(worldRect);
            AddSubCanvas(worldRect.gameObject, 505, raycast: false);
            var mobLayer = ArenaUiStyle.CreateRect("Mobs", worldRect);
            ArenaUiStyle.Stretch(mobLayer);
            var npcLayer = ArenaUiStyle.CreateRect("Npcs", worldRect);
            ArenaUiStyle.Stretch(npcLayer);

            var focusImg = ArenaUiStyle.CreateRect("FocusMarker", worldRect).gameObject.AddComponent<Image>();
            focusImg.sprite = theme.focusAuto;
            focusImg.preserveAspect = true;
            focusImg.rectTransform.pivot = new Vector2(0.5f, 0f);
            focusImg.rectTransform.sizeDelta = new Vector2(15f, 13f);
            focusImg.raycastTarget = false;
            focusImg.gameObject.SetActive(false);

            var worldOverlay = worldRect.gameObject.AddComponent<ArenaWorldHudOverlay>();
            SetSerializedRefs(worldOverlay, so =>
            {
                so.FindProperty("router").objectReferenceValue = router;
                so.FindProperty("mobContainer").objectReferenceValue = mobLayer;
                so.FindProperty("npcContainer").objectReferenceValue = npcLayer;
                so.FindProperty("focusMarker").objectReferenceValue = focusImg;
            });

            // 2. Open NSO HUD (isolated sub-canvas)
            var hudRect = ArenaUiStyle.CreateRect("HudView", root.transform);
            ArenaUiStyle.Stretch(hudRect);
            AddSubCanvas(hudRect.gameObject, 510, raycast: true);
            var hudView = hudRect.gameObject.AddComponent<ArenaHudView>();
            BuildHudLayout(hudRect, theme, router, hudView);

            // 3. Modals Layer (isolated sub-canvas)
            var modalsRect = ArenaUiStyle.CreateRect("ModalsLayer", root.transform);
            ArenaUiStyle.Stretch(modalsRect);
            AddSubCanvas(modalsRect.gameObject, 520, raycast: true);

            var invRect = ArenaUiStyle.CreateRect("InventoryWindow", modalsRect);
            ArenaUiStyle.Stretch(invRect);
            var inventoryWindow = invRect.gameObject.AddComponent<ArenaInventoryWindow>();
            SetSerializedRefs(inventoryWindow, so => so.FindProperty("router").objectReferenceValue = router);

            var dlgRect = ArenaUiStyle.CreateRect("DialogueWindow", modalsRect);
            ArenaUiStyle.Stretch(dlgRect);
            var dialogueWindow = dlgRect.gameObject.AddComponent<ArenaNpcDialogueWindow>();
            SetSerializedRefs(dialogueWindow, so => so.FindProperty("router").objectReferenceValue = router);

            var shopRect = ArenaUiStyle.CreateRect("ShopWindow", modalsRect);
            ArenaUiStyle.Stretch(shopRect);
            var shopWindow = shopRect.gameObject.AddComponent<ArenaShopWindow>();
            SetSerializedRefs(shopWindow, so => so.FindProperty("router").objectReferenceValue = router);

            var enhRect = ArenaUiStyle.CreateRect("EnhanceWindow", modalsRect);
            ArenaUiStyle.Stretch(enhRect);
            var enhanceWindow = enhRect.gameObject.AddComponent<ArenaEnhanceWindow>();
            SetSerializedRefs(enhanceWindow, so => so.FindProperty("router").objectReferenceValue = router);

            var trRect = ArenaUiStyle.CreateRect("TransferWindow", modalsRect);
            ArenaUiStyle.Stretch(trRect);
            var transferWindow = trRect.gameObject.AddComponent<ArenaTransferWindow>();
            SetSerializedRefs(transferWindow, so => so.FindProperty("router").objectReferenceValue = router);

            var storRect = ArenaUiStyle.CreateRect("StorageWindow", modalsRect);
            ArenaUiStyle.Stretch(storRect);
            var storageWindow = storRect.gameObject.AddComponent<ArenaStorageWindow>();
            SetSerializedRefs(storageWindow, so => so.FindProperty("router").objectReferenceValue = router);

            var utilPopRect = ArenaUiStyle.CreateRect("UtilityPopovers", modalsRect);
            ArenaUiStyle.Stretch(utilPopRect);
            var utilityPopovers = utilPopRect.gameObject.AddComponent<ArenaUtilityPopovers>();
            SetSerializedRefs(utilityPopovers, so => so.FindProperty("router").objectReferenceValue = router);

            var deathRect = ArenaUiStyle.CreateRect("DeathWindow", modalsRect);
            ArenaUiStyle.Stretch(deathRect);
            var deathWindow = deathRect.gameObject.AddComponent<ArenaDeathModalWindow>();
            SetSerializedRefs(deathWindow, so => so.FindProperty("router").objectReferenceValue = router);

            // 4. DEV Panel (left-docked isolated sub-canvas)
            var devRect = ArenaUiStyle.CreateRect("DevPanel", root.transform);
            ArenaUiStyle.Stretch(devRect);
            AddSubCanvas(devRect.gameObject, 530, raycast: true);
            var devPanel = devRect.gameObject.AddComponent<ArenaDevPanelView>();
            SetSerializedRefs(devPanel, so => so.FindProperty("router").objectReferenceValue = router);

            // 5. Toast Banner (isolated sub-canvas, no raycaster)
            var toastHost = ArenaUiStyle.CreateRect("ToastLayer", root.transform);
            ArenaUiStyle.Stretch(toastHost);
            AddSubCanvas(toastHost.gameObject, 540, raycast: false);

            var toastImg = ArenaUiStyle.CreateSlicedImage("ToastBanner", toastHost, theme.banner, 1.0f);
            toastImg.rectTransform.anchorMin = toastImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            toastImg.rectTransform.pivot = new Vector2(0.5f, 0f);
            toastImg.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            toastImg.rectTransform.sizeDelta = new Vector2(500f, 36f);
            toastImg.raycastTarget = false;

            var toastViewport = ArenaUiStyle.CreateRect("TextViewport", toastImg.transform);
            ArenaUiStyle.Stretch(toastViewport, 18f, 4f, 18f, 4f);
            toastViewport.gameObject.AddComponent<RectMask2D>();

            var tText = ArenaUiStyle.CreateText("Message", toastViewport, theme, "", 13.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineLeft, bold: true, outlined: true);
            tText.richText = true;
            tText.textWrappingMode = TextWrappingModes.NoWrap;
            tText.overflowMode = TextOverflowModes.Overflow;
            tText.rectTransform.anchorMin = tText.rectTransform.anchorMax = tText.rectTransform.pivot = new Vector2(0f, 0.5f);
            tText.rectTransform.anchoredPosition = Vector2.zero;
            tText.rectTransform.sizeDelta = new Vector2(464f, 28f);
            toastImg.gameObject.SetActive(false);

            SetSerializedRefs(router, so =>
            {
                so.FindProperty("theme").objectReferenceValue = theme;
                so.FindProperty("hudView").objectReferenceValue = hudView;
                so.FindProperty("worldOverlay").objectReferenceValue = worldOverlay;
                so.FindProperty("inventoryWindow").objectReferenceValue = inventoryWindow;
                so.FindProperty("dialogueWindow").objectReferenceValue = dialogueWindow;
                so.FindProperty("shopWindow").objectReferenceValue = shopWindow;
                so.FindProperty("enhanceWindow").objectReferenceValue = enhanceWindow;
                so.FindProperty("transferWindow").objectReferenceValue = transferWindow;
                so.FindProperty("storageWindow").objectReferenceValue = storageWindow;
                so.FindProperty("utilityPopovers").objectReferenceValue = utilityPopovers;
                so.FindProperty("deathWindow").objectReferenceValue = deathWindow;
                so.FindProperty("devPanel").objectReferenceValue = devPanel;
                so.FindProperty("toastRoot").objectReferenceValue = toastImg.gameObject;
                so.FindProperty("toastIcon").objectReferenceValue = null;
                so.FindProperty("toastText").objectReferenceValue = tText;
            });

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, UiRootPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildHudLayout(RectTransform hudRoot, ArenaUiTheme theme, ArenaUiRouter router, ArenaHudView hudView)
        {
            // Helper for crisp 3-layer meters: hudBarBg (back) -> full-fill clipped (middle) -> hollow hudBarFrame (TOP) -> text!
            (Image fill, TMP_Text txt) MakeLayeredBar(string name, Transform parent, float width, float height, Sprite fillSprite, Color txtColor, float fontSize)
            {
                var bg = ArenaUiStyle.CreateSlicedImage(name, parent, theme.hudBarBg, 1.0f);
                bg.rectTransform.sizeDelta = new Vector2(width, height);
                bg.raycastTarget = false;

                var clip = ArenaUiStyle.CreateRect("FillClip", bg.transform);
                ArenaUiStyle.Stretch(clip, 8, 4, 8, 4);

                var fill = ArenaUiStyle.CreateRect("Fill", clip).gameObject.AddComponent<Image>();
                ArenaUiStyle.Stretch(fill.rectTransform);
                fill.sprite = fillSprite;
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.raycastTarget = false;

                var rim = ArenaUiStyle.CreateSlicedImage("Frame", bg.transform, theme.hudBarFrame, 1.0f);
                ArenaUiStyle.Stretch(rim.rectTransform);
                rim.raycastTarget = false;

                var label = ArenaUiStyle.CreateText("Value", bg.transform, theme, "", fontSize, txtColor, TextAlignmentOptions.Center, bold: true, outlined: true);
                ArenaUiStyle.Stretch(label.rectTransform, 8, 1, 8, 1);
                return (fill, label);
            }

            // 0. Top-Edge Sleek Full-Width EXP Strip (no Lv text clutter)
            var expBg = ArenaUiStyle.CreateRect("TopExpStrip", hudRoot).gameObject.AddComponent<Image>();
            expBg.color = new Color32(27, 22, 32, 245);
            expBg.rectTransform.anchorMin = new Vector2(0f, 1f);
            expBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            expBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            expBg.rectTransform.anchoredPosition = Vector2.zero;
            expBg.rectTransform.sizeDelta = new Vector2(0f, 5f);
            expBg.raycastTarget = false;
            var expClip = ArenaUiStyle.CreateRect("FillClip", expBg.transform);
            ArenaUiStyle.Stretch(expClip, 0, 1, 0, 1);
            var expFill = ArenaUiStyle.CreateRect("Fill", expClip).gameObject.AddComponent<Image>();
            ArenaUiStyle.Stretch(expFill.rectTransform);
            expFill.sprite = theme.meterExpBright != null ? theme.meterExpBright : theme.meterExp;
            expFill.type = Image.Type.Filled;
            expFill.fillMethod = Image.FillMethod.Horizontal;
            expFill.raycastTarget = false;

            // 1. Open Floating Top-Left Player Cluster (below TopExpStrip)
            var badge = ArenaUiStyle.CreateRect("LevelBadge", hudRoot).gameObject.AddComponent<Image>();
            badge.sprite = theme.hudLevelBadge;
            badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = new Vector2(0f, 1f);
            badge.rectTransform.pivot = new Vector2(0f, 1f);
            badge.rectTransform.anchoredPosition = new Vector2(12f, -16f);
            badge.rectTransform.sizeDelta = new Vector2(50f, 50f);
            badge.raycastTarget = false;
            var lvText = ArenaUiStyle.CreateText("Level", badge.transform, theme, "1", 19f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, outlined: true);
            ArenaUiStyle.Stretch(lvText.rectTransform);

            var (hpFill, hpText) = MakeLayeredBar("PlayerHpBar", hudRoot, 204f, 20f, theme.meterHp, Color.white, 11.5f);
            var hpBarRt = (RectTransform)hpFill.transform.parent.parent;
            hpBarRt.anchorMin = hpBarRt.anchorMax = new Vector2(0f, 1f);
            hpBarRt.pivot = new Vector2(0f, 1f);
            hpBarRt.anchoredPosition = new Vector2(66f, -16f);

            var (mpFill, mpText) = MakeLayeredBar("PlayerMpBar", hudRoot, 204f, 19f, theme.meterMp, Color.white, 11f);
            var mpBarRt = (RectTransform)mpFill.transform.parent.parent;
            mpBarRt.anchorMin = mpBarRt.anchorMax = new Vector2(0f, 1f);
            mpBarRt.pivot = new Vector2(0f, 1f);
            mpBarRt.anchoredPosition = new Vector2(66f, -38f);

            var goldPill = ArenaUiStyle.CreateSlicedImage("GoldPill", hudRoot, theme.hudPillBg, 1.0f);
            goldPill.rectTransform.anchorMin = goldPill.rectTransform.anchorMax = new Vector2(0f, 1f);
            goldPill.rectTransform.pivot = new Vector2(0f, 1f);
            goldPill.rectTransform.anchoredPosition = new Vector2(66f, -60f);
            goldPill.rectTransform.sizeDelta = new Vector2(128f, 24f);
            goldPill.raycastTarget = false;
            var gIcon = ArenaUiStyle.CreateRect("Icon", goldPill.transform).gameObject.AddComponent<Image>();
            gIcon.sprite = theme.goldIcon;
            gIcon.rectTransform.anchorMin = gIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            gIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
            gIcon.rectTransform.anchoredPosition = new Vector2(7f, 0f);
            gIcon.rectTransform.sizeDelta = new Vector2(16f, 16f);
            var goldTxt = ArenaUiStyle.CreateText("Gold", goldPill.transform, theme, "0", 12.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineLeft, bold: true, outlined: true);
            ArenaUiStyle.Stretch(goldTxt.rectTransform, 26, 2, 8, 2);

            var foodPill = ArenaUiStyle.CreateSlicedImage("FoodBuffPill", hudRoot, theme.hudPillBg, 1.0f);
            foodPill.rectTransform.anchorMin = foodPill.rectTransform.anchorMax = new Vector2(0f, 1f);
            foodPill.rectTransform.pivot = new Vector2(0f, 1f);
            foodPill.rectTransform.anchoredPosition = new Vector2(198f, -60f);
            foodPill.rectTransform.sizeDelta = new Vector2(82f, 24f);
            foodPill.raycastTarget = false;
            var fIcon = ArenaUiStyle.CreateRect("Icon", foodPill.transform).gameObject.AddComponent<Image>();
            fIcon.rectTransform.anchorMin = fIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            fIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
            fIcon.rectTransform.anchoredPosition = new Vector2(6f, 0f);
            fIcon.rectTransform.sizeDelta = new Vector2(16f, 16f);
            var foodTxt = ArenaUiStyle.CreateText("Timer", foodPill.transform, theme, "00:00", 11.5f, ArenaUiStyle.TextGreen, TextAlignmentOptions.MidlineLeft, bold: true, outlined: true);
            ArenaUiStyle.Stretch(foodTxt.rectTransform, 24, 2, 4, 2);
            foodPill.gameObject.SetActive(false);

            // 2. Floating Top-Center Target Frame (Mob or Focused NPC)
            var targetBg = ArenaUiStyle.CreateSlicedImage("TargetFrame", hudRoot, theme.hudPillBg, 1.0f);
            targetBg.rectTransform.anchorMin = targetBg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            targetBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            targetBg.rectTransform.anchoredPosition = new Vector2(0f, -16f);
            targetBg.rectTransform.sizeDelta = new Vector2(316f, 64f);
            targetBg.raycastTarget = false;

            var tHdr = ArenaUiStyle.CreateRect("Header", targetBg.transform);
            tHdr.anchorMin = new Vector2(0, 1); tHdr.anchorMax = new Vector2(1, 1);
            tHdr.pivot = new Vector2(0.5f, 1);
            tHdr.anchoredPosition = new Vector2(0, -6);
            tHdr.sizeDelta = new Vector2(-18, 20);
            var tHlg = tHdr.gameObject.AddComponent<HorizontalLayoutGroup>();
            tHlg.spacing = 6; tHlg.childAlignment = TextAnchor.MiddleLeft;
            tHlg.childControlWidth = true; tHlg.childControlHeight = true; tHlg.childForceExpandWidth = false; tHlg.childForceExpandHeight = false;

            var tFocusImg = ArenaUiStyle.CreateRect("FocusIcon", tHdr).gameObject.AddComponent<Image>();
            tFocusImg.sprite = theme.focusAuto;
            tFocusImg.preserveAspect = true;
            tFocusImg.rectTransform.sizeDelta = new Vector2(16, 16);
            var tfLe = tFocusImg.gameObject.AddComponent<LayoutElement>(); tfLe.minWidth = 16; tfLe.preferredWidth = 16; tfLe.minHeight = 16; tfLe.preferredHeight = 16;

            var tNameTxt = ArenaUiStyle.CreateText("TargetName", tHdr, theme, "Mục tiêu", 13f, ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineLeft, bold: true, outlined: true);
            tNameTxt.richText = true;
            tNameTxt.enableAutoSizing = true; tNameTxt.fontSizeMin = 10.5f; tNameTxt.fontSizeMax = 13.5f;
            tNameTxt.maxVisibleLines = 1; tNameTxt.overflowMode = TextOverflowModes.Ellipsis;
            tNameTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            tNameTxt.rectTransform.sizeDelta = new Vector2(0, 18);

            var tModeTxt = ArenaUiStyle.CreateText("FocusMode", tHdr, theme, "Tự chọn", 10.5f, ArenaUiStyle.TextMuted, TextAlignmentOptions.MidlineRight, bold: true, outlined: true);
            var tmLe = tModeTxt.gameObject.AddComponent<LayoutElement>(); tmLe.minWidth = 54; tmLe.preferredWidth = 58; tmLe.minHeight = 18; tmLe.preferredHeight = 18;
            tModeTxt.rectTransform.sizeDelta = new Vector2(58, 18);

            var (tHpFill, tHpTxt) = MakeLayeredBar("TargetHpBar", targetBg.transform, 298f, 18f, theme.meterHp, Color.white, 11f);
            var tHpBarRt = (RectTransform)tHpFill.transform.parent.parent;
            tHpBarRt.anchorMin = tHpBarRt.anchorMax = new Vector2(0.5f, 1f);
            tHpBarRt.pivot = new Vector2(0.5f, 1f);
            tHpBarRt.anchoredPosition = new Vector2(0f, -26f);

            var tStatusIcon = ArenaUiStyle.CreateRect("StatusIcon", targetBg.transform).gameObject.AddComponent<Image>();
            tStatusIcon.rectTransform.anchorMin = tStatusIcon.rectTransform.anchorMax = new Vector2(0f, 0f);
            tStatusIcon.rectTransform.pivot = new Vector2(0f, 0f);
            tStatusIcon.rectTransform.anchoredPosition = new Vector2(10f, 4f);
            tStatusIcon.rectTransform.sizeDelta = new Vector2(14f, 14f);
            tStatusIcon.enabled = false;
            var tStatusTxt = ArenaUiStyle.CreateText("StatusText", targetBg.transform, theme, "", 11f, new Color(0.75f, 0.92f, 1f), TextAlignmentOptions.MidlineLeft, bold: true, outlined: true);
            tStatusTxt.rectTransform.anchorMin = tStatusTxt.rectTransform.anchorMax = new Vector2(0f, 0f);
            tStatusTxt.rectTransform.pivot = new Vector2(0f, 0f);
            tStatusTxt.rectTransform.anchoredPosition = new Vector2(28f, 4f);
            tStatusTxt.rectTransform.sizeDelta = new Vector2(260f, 16f);

            // 3. Top-Right Utility Dock + Real Map Info Card + Collapsible Mock Quest Tracker
            var topRightCol = ArenaUiStyle.CreateRect("TopRightStack", hudRoot);
            topRightCol.anchorMin = topRightCol.anchorMax = new Vector2(1f, 1f);
            topRightCol.pivot = new Vector2(1f, 1f);
            topRightCol.anchoredPosition = new Vector2(-10f, -12f);
            topRightCol.sizeDelta = new Vector2(364f, 300f);
            var trVlg = topRightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            trVlg.spacing = 6; trVlg.childAlignment = TextAnchor.UpperRight;
            trVlg.childControlWidth = true; trVlg.childControlHeight = true;
            trVlg.childForceExpandWidth = false; trVlg.childForceExpandHeight = false;

            var dock = ArenaUiStyle.CreateRect("UtilityDock", topRightCol);
            dock.sizeDelta = new Vector2(192f, 34f);
            var dockLe = dock.gameObject.AddComponent<LayoutElement>();
            dockLe.minWidth = dockLe.preferredWidth = 192f;
            dockLe.minHeight = dockLe.preferredHeight = 34f;
            var dockHlg = dock.gameObject.AddComponent<HorizontalLayoutGroup>();
            dockHlg.spacing = 5; dockHlg.childAlignment = TextAnchor.MiddleCenter;
            dockHlg.childControlWidth = false; dockHlg.childControlHeight = false;
            dockHlg.childForceExpandWidth = false; dockHlg.childForceExpandHeight = false;

            Button MakeUtilBtn(string name, Sprite iconSp, string hotkey)
            {
                var utilFrame = theme.hudUtilBtn != null ? theme.hudUtilBtn : theme.hudSlotBg;
                var bImg = ArenaUiStyle.CreateSlicedImage(name, dock, utilFrame, 1.0f);
                bImg.rectTransform.sizeDelta = new Vector2(34f, 34f);
                var b = bImg.gameObject.AddComponent<Button>();
                b.targetGraphic = bImg;
                var ic = ArenaUiStyle.CreateRect("Icon", bImg.transform).gameObject.AddComponent<Image>();
                ic.sprite = iconSp; ic.preserveAspect = true; ic.raycastTarget = false;
                ArenaUiStyle.Stretch(ic.rectTransform, 4, 4, 4, 4);
                if (!string.IsNullOrEmpty(hotkey))
                {
                    var keyBg = ArenaUiStyle.CreateRect("KeyBg", bImg.transform).gameObject.AddComponent<Image>();
                    keyBg.color = new Color(0.08f, 0.06f, 0.11f, 0.86f);
                    keyBg.raycastTarget = false;
                    keyBg.rectTransform.anchorMin = keyBg.rectTransform.anchorMax = new Vector2(1f, 0f);
                    keyBg.rectTransform.pivot = new Vector2(1f, 0f);
                    keyBg.rectTransform.anchoredPosition = new Vector2(-2f, 2f);
                    keyBg.rectTransform.sizeDelta = new Vector2(hotkey.Length >= 3 ? 22f : hotkey.Length > 1 ? 18f : 13f, 12f);
                    var kTxt = ArenaUiStyle.CreateText("Key", keyBg.transform, theme, hotkey, 9f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, outlined: true);
                    ArenaUiStyle.Stretch(kTxt.rectTransform);
                }
                return b;
            }

            var uDev = MakeUtilBtn("UtilDev", theme.utilSettings, "F12");
            var uMenu = MakeUtilBtn("UtilMenu", theme.menuIcon, "1");
            var uBag = MakeUtilBtn("UtilBag", theme.utilBag, "F");
            var uChat = MakeUtilBtn("UtilChat", theme.npcTalk ?? theme.chatIcon, "H");
            var uSettings = MakeUtilBtn("UtilSettings", theme.utilSettings, "O");

            // Real Arena Map Info Card
            var mapCard = ArenaUiStyle.CreateSlicedImage("MapInfoCard", topRightCol, theme.hudPillBg, 1.0f);
            mapCard.rectTransform.sizeDelta = new Vector2(236f, 60f);
            var mapLe = mapCard.gameObject.AddComponent<LayoutElement>();
            mapLe.minWidth = mapLe.preferredWidth = 236f;
            mapLe.minHeight = mapLe.preferredHeight = 60f;
            var mapVlg = mapCard.gameObject.AddComponent<VerticalLayoutGroup>();
            mapVlg.padding = new RectOffset(10, 10, 6, 8);
            mapVlg.spacing = 2; mapVlg.childControlWidth = true; mapVlg.childControlHeight = false;
            mapVlg.childForceExpandWidth = false; mapVlg.childForceExpandHeight = false;
            var mapTitle = ArenaUiStyle.CreateText("Title", mapCard.transform, theme, "Đấu Trường Thanh Trúc", 12f, ArenaUiStyle.TextGold, TextAlignmentOptions.Left, bold: true, outlined: true);
            mapTitle.rectTransform.sizeDelta = new Vector2(0, 16);
            var mapBody = ArenaUiStyle.CreateText("Counts", mapCard.transform, theme, "", 11f, ArenaUiStyle.TextLight, TextAlignmentOptions.Left, outlined: true);
            mapBody.rectTransform.sizeDelta = new Vector2(0, 28);

            // Collapsible Mock Quest Tracker (auto-sizing width & height)
            var trackerCard = ArenaUiStyle.CreateSlicedImage("QuestTrackerCard", topRightCol, theme.hudPillBg, 1.0f);
            trackerCard.rectTransform.sizeDelta = new Vector2(246f, 64f);
            var trkLe = trackerCard.gameObject.AddComponent<LayoutElement>();
            trkLe.minWidth = 204f; trkLe.preferredWidth = 246f;
            var trkVlg = trackerCard.gameObject.AddComponent<VerticalLayoutGroup>();
            trkVlg.padding = new RectOffset(10, 10, 5, 6);
            trkVlg.spacing = 3; trkVlg.childControlWidth = true; trkVlg.childControlHeight = true;
            trkVlg.childForceExpandWidth = true; trkVlg.childForceExpandHeight = false;

            var trkHdr = ArenaUiStyle.CreateRect("Hdr", trackerCard.transform);
            trkHdr.sizeDelta = new Vector2(0, 18);
            var hdrLe = trkHdr.gameObject.AddComponent<LayoutElement>();
            hdrLe.minHeight = hdrLe.preferredHeight = 18f;
            var trkHlg = trkHdr.gameObject.AddComponent<HorizontalLayoutGroup>();
            trkHlg.spacing = 4; trkHlg.childAlignment = TextAnchor.MiddleLeft;
            trkHlg.childControlWidth = true; trkHlg.childControlHeight = true; trkHlg.childForceExpandWidth = false; trkHlg.childForceExpandHeight = false;

            var qIcon = ArenaUiStyle.CreateRect("QIcon", trkHdr).gameObject.AddComponent<Image>();
            qIcon.sprite = theme.questAvailable; qIcon.preserveAspect = true;
            qIcon.rectTransform.sizeDelta = new Vector2(10, 14);
            var qLe = qIcon.gameObject.AddComponent<LayoutElement>(); qLe.minWidth = 10; qLe.preferredWidth = 10; qLe.minHeight = 14; qLe.preferredHeight = 14;
            var trkTitle = ArenaUiStyle.CreateText("Title", trkHdr, theme, "Nhiệm vụ [Q]", 11.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineLeft, bold: true, outlined: true);
            trkTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            trkTitle.rectTransform.sizeDelta = new Vector2(0, 18);

            var pinImg = ArenaUiStyle.CreateRect("PinBtn", trkHdr).gameObject.AddComponent<Image>();
            pinImg.sprite = theme.trackerPinOn;
            pinImg.preserveAspect = true;
            pinImg.rectTransform.sizeDelta = new Vector2(16, 16);
            var pinLe = pinImg.gameObject.AddComponent<LayoutElement>(); pinLe.minWidth = 16; pinLe.preferredWidth = 16; pinLe.minHeight = 16; pinLe.preferredHeight = 16;
            var trkToggleBtn = pinImg.gameObject.AddComponent<Button>(); trkToggleBtn.targetGraphic = pinImg;

            var trkBody = ArenaUiStyle.CreateText("TrackerBody", trackerCard.transform, theme,
                "Đang cập nhật nhiệm vụ...", 10.5f, ArenaUiStyle.TextLight, TextAlignmentOptions.TopLeft, outlined: true);
            trkBody.rectTransform.sizeDelta = new Vector2(0, 30);
            var bodyLe = trkBody.gameObject.AddComponent<LayoutElement>();
            bodyLe.minHeight = 20f; bodyLe.preferredHeight = -1f;

            // 4. Split Bottom NSO Controls (Bottom-Left: Potions/Food; Bottom-Right: Skills + Square Đánh [E])
            var selectedPill = ArenaUiStyle.CreateSlicedImage("SelectedSkillPill", hudRoot, theme.hudPillBg, 1.0f);
            selectedPill.rectTransform.anchorMin = selectedPill.rectTransform.anchorMax = new Vector2(1f, 0f);
            selectedPill.rectTransform.pivot = new Vector2(1f, 0f);
            selectedPill.rectTransform.anchoredPosition = new Vector2(-14f, 76f);
            selectedPill.rectTransform.sizeDelta = new Vector2(276f, 20f);
            selectedPill.raycastTarget = false;
            var selectedSkillTxt = ArenaUiStyle.CreateText("Label", selectedPill.transform, theme, "", 11f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, outlined: true);
            ArenaUiStyle.Stretch(selectedSkillTxt.rectTransform, 8, 2, 8, 2);

            var feedbackTxt = ArenaUiStyle.CreateText("Feedback", hudRoot, theme, "", 12f, ArenaUiStyle.TextLight, TextAlignmentOptions.Center, bold: true, outlined: true);
            feedbackTxt.rectTransform.anchorMin = feedbackTxt.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            feedbackTxt.rectTransform.pivot = new Vector2(0.5f, 0f);
            feedbackTxt.rectTransform.anchoredPosition = new Vector2(0f, 22f);
            feedbackTxt.rectTransform.sizeDelta = new Vector2(460f, 20f);
            feedbackTxt.enabled = false;

            // Bottom-Left: Quick Consumables [4 / 5 / R]
            var quickRow = ArenaUiStyle.CreateRect("QuickConsumableRow", hudRoot);
            quickRow.anchorMin = quickRow.anchorMax = new Vector2(0f, 0f);
            quickRow.pivot = new Vector2(0f, 0f);
            quickRow.anchoredPosition = new Vector2(14f, 14f);
            quickRow.sizeDelta = new Vector2(164f, 52f);
            var qRowHlg = quickRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            qRowHlg.spacing = 8; qRowHlg.childAlignment = TextAnchor.LowerLeft;
            qRowHlg.childControlWidth = false; qRowHlg.childControlHeight = false;
            qRowHlg.childForceExpandWidth = false; qRowHlg.childForceExpandHeight = false;

            // Bottom-Right: Class Badge + 3 Full-Bleed Skill Slots + NSO Square Đánh [E]
            var barRow = ArenaUiStyle.CreateRect("ActionRow", hudRoot);
            barRow.anchorMin = barRow.anchorMax = new Vector2(1f, 0f);
            barRow.pivot = new Vector2(1f, 0f);
            barRow.anchoredPosition = new Vector2(-14f, 14f);
            barRow.sizeDelta = new Vector2(304f, 58f);

            var barHlg = barRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            barHlg.spacing = 7;
            barHlg.childAlignment = TextAnchor.LowerRight;
            barHlg.childControlWidth = false;
            barHlg.childControlHeight = false;
            barHlg.childForceExpandWidth = false;
            barHlg.childForceExpandHeight = false;

            // Floating Class Badge
            var classCol = ArenaUiStyle.CreateRect("ClassCol", barRow);
            classCol.sizeDelta = new Vector2(40f, 54f);
            var clsImg = ArenaUiStyle.CreateRect("Badge", classCol).gameObject.AddComponent<Image>();
            clsImg.sprite = theme.classSword;
            clsImg.rectTransform.anchorMin = clsImg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            clsImg.rectTransform.pivot = new Vector2(0.5f, 1f);
            clsImg.rectTransform.anchoredPosition = Vector2.zero;
            clsImg.rectTransform.sizeDelta = new Vector2(36f, 36f);
            var clsLbl = ArenaUiStyle.CreateText("ClassName", classCol, theme, "Kiếm", 11f, ArenaUiStyle.TextGold, TextAlignmentOptions.Bottom, bold: true, outlined: true);
            clsLbl.rectTransform.anchorMin = new Vector2(0f, 0f); clsLbl.rectTransform.anchorMax = new Vector2(1f, 0f);
            clsLbl.rectTransform.pivot = new Vector2(0.5f, 0f);
            clsLbl.rectTransform.anchoredPosition = Vector2.zero;
            clsLbl.rectTransform.sizeDelta = new Vector2(0f, 18f);

            // 3 Full-Bleed Skill Slots (54x54 slot with edge-to-edge artwork + thin hollow frame OVER TOP)
            var skillSlotArr = new ArenaHudView.SkillSlotUi[3];
            for (int i = 0; i < 3; i++)
            {
                var bgSlot = ArenaUiStyle.CreateSlicedImage($"SkillSlot_{i + 1}", barRow, theme.hudSlotBg, 1.0f);
                bgSlot.rectTransform.sizeDelta = new Vector2(54f, 54f);
                var btn = bgSlot.gameObject.AddComponent<Button>();
                btn.targetGraphic = bgSlot;

                var icon = ArenaUiStyle.CreateRect("Icon", bgSlot.transform).gameObject.AddComponent<Image>();
                ArenaUiStyle.Stretch(icon.rectTransform, 4, 4, 4, 4);
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                var cdRing = ArenaUiStyle.CreateRect("CdRing", bgSlot.transform).gameObject.AddComponent<Image>();
                cdRing.sprite = theme.cooldownRing;
                cdRing.type = Image.Type.Filled;
                cdRing.fillMethod = Image.FillMethod.Radial360;
                cdRing.fillOrigin = (int)Image.Origin360.Top;
                cdRing.fillClockwise = false;
                cdRing.color = new Color(0f, 0f, 0f, 0.58f);
                ArenaUiStyle.Stretch(cdRing.rectTransform, 4, 4, 4, 4);
                cdRing.raycastTarget = false;
                cdRing.enabled = false;

                var unavail = ArenaUiStyle.CreateRect("Unavailable", bgSlot.transform).gameObject.AddComponent<Image>();
                unavail.sprite = theme.slotUnavailableOverlay;
                ArenaUiStyle.Stretch(unavail.rectTransform, 4, 4, 4, 4);
                unavail.raycastTarget = false;
                unavail.enabled = false;

                var frameOverlay = ArenaUiStyle.CreateSlicedImage("FrameOverlay", bgSlot.transform, theme.hudSlotFrameOverlay, 1.0f);
                ArenaUiStyle.Stretch(frameOverlay.rectTransform);
                frameOverlay.raycastTarget = false;

                var sel = ArenaUiStyle.CreateSlicedImage("Selection", bgSlot.transform, theme.slotSelection, 1f);
                ArenaUiStyle.Stretch(sel.rectTransform);
                sel.raycastTarget = false;
                sel.enabled = false;

                var lockImg = ArenaUiStyle.CreateRect("Lock", bgSlot.transform).gameObject.AddComponent<Image>();
                lockImg.sprite = theme.lockIcon;
                lockImg.rectTransform.sizeDelta = new Vector2(18f, 18f);
                lockImg.raycastTarget = false;
                lockImg.enabled = false;

                var keyCap = ArenaUiStyle.CreateSlicedImage("Keycap", bgSlot.transform, theme.keycap, 1f);
                keyCap.rectTransform.anchorMin = keyCap.rectTransform.anchorMax = new Vector2(0f, 1f);
                keyCap.rectTransform.pivot = new Vector2(0f, 1f);
                keyCap.rectTransform.anchoredPosition = new Vector2(2f, -2f);
                keyCap.rectTransform.sizeDelta = new Vector2(18f, 15f);
                keyCap.raycastTarget = false;
                var keyTxt = ArenaUiStyle.CreateText("Key", keyCap.transform, theme, (i + 3).ToString(), 10f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true);
                ArenaUiStyle.Stretch(keyTxt.rectTransform);

                var cdTxt = ArenaUiStyle.CreateText("CD", bgSlot.transform, theme, "", 15f, Color.white, TextAlignmentOptions.Center, bold: true, outlined: true);
                ArenaUiStyle.Stretch(cdTxt.rectTransform);

                skillSlotArr[i] = new ArenaHudView.SkillSlotUi
                {
                    button = btn, icon = icon, selection = sel, cooldownRing = cdRing,
                    unavailable = unavail, lockIcon = lockImg, cooldownText = cdTxt, keyText = keyTxt
                };
            }

            // NSO Chunky Square Đánh [E] Button (with merged Auto [T] indicator inside — no separate Tay [T] tile!)
            var execImg = ArenaUiStyle.CreateSlicedImage("ExecuteBtn", barRow,
                theme.hudActionSquare != null ? theme.hudActionSquare : theme.hudSlotBg, 1.0f);
            execImg.rectTransform.sizeDelta = new Vector2(58f, 58f);
            var execBtn = execImg.gameObject.AddComponent<Button>();
            execBtn.targetGraphic = execImg;

            var execIcon = ArenaUiStyle.CreateRect("Sword", execImg.transform).gameObject.AddComponent<Image>();
            execIcon.sprite = theme.utilAuto;
            execIcon.preserveAspect = true;
            execIcon.raycastTarget = false;
            execIcon.rectTransform.anchorMin = execIcon.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            execIcon.rectTransform.pivot = new Vector2(0.5f, 1f);
            execIcon.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            execIcon.rectTransform.sizeDelta = new Vector2(26f, 26f);

            var execBtnLbl = ArenaUiStyle.CreateText("Label", execImg.transform, theme, "Đánh [E]", 10.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, outlined: true);
            execBtnLbl.rectTransform.anchorMin = new Vector2(0f, 0f); execBtnLbl.rectTransform.anchorMax = new Vector2(1f, 0f);
            execBtnLbl.rectTransform.pivot = new Vector2(0.5f, 0f);
            execBtnLbl.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            execBtnLbl.rectTransform.sizeDelta = new Vector2(-6f, 14f);

            var autoTxt = ArenaUiStyle.CreateText("AutoSub", execImg.transform, theme, "Tự [T]", 8.5f, ArenaUiStyle.TextMuted, TextAlignmentOptions.Center, bold: true, outlined: true);
            autoTxt.rectTransform.anchorMin = new Vector2(0f, 0f); autoTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
            autoTxt.rectTransform.pivot = new Vector2(0.5f, 0f);
            autoTxt.rectTransform.anchoredPosition = new Vector2(0f, 4f);
            autoTxt.rectTransform.sizeDelta = new Vector2(-6f, 11f);

            // 3 Square Quick Consumables in Bottom-Left (6 / 7 / R, clean rivet-free hudUtilBtn frames)
            ArenaHudView.QuickConsumableUi MakeQuickSlot(string name, string keyLabel)
            {
                var frameSp = theme.hudUtilBtn != null ? theme.hudUtilBtn : theme.hudSlotBg;
                var bgSlot = ArenaUiStyle.CreateSlicedImage(name, quickRow, frameSp, 1.0f);
                bgSlot.rectTransform.sizeDelta = new Vector2(48f, 48f);
                var btn = bgSlot.gameObject.AddComponent<Button>();
                btn.targetGraphic = bgSlot;

                var icon = ArenaUiStyle.CreateRect("Icon", bgSlot.transform).gameObject.AddComponent<Image>();
                ArenaUiStyle.Stretch(icon.rectTransform, 5, 5, 5, 5);
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                var cdRing = ArenaUiStyle.CreateRect("CdRing", bgSlot.transform).gameObject.AddComponent<Image>();
                cdRing.sprite = theme.cooldownRing;
                cdRing.type = Image.Type.Filled;
                cdRing.fillMethod = Image.FillMethod.Radial360;
                cdRing.fillOrigin = (int)Image.Origin360.Top;
                cdRing.fillClockwise = false;
                cdRing.color = new Color(0f, 0f, 0f, 0.58f);
                ArenaUiStyle.Stretch(cdRing.rectTransform, 4, 4, 4, 4);
                cdRing.raycastTarget = false;
                cdRing.enabled = false;

                var keyBg = ArenaUiStyle.CreateRect("Keycap", bgSlot.transform).gameObject.AddComponent<Image>();
                keyBg.color = new Color(0.08f, 0.06f, 0.11f, 0.88f);
                keyBg.raycastTarget = false;
                keyBg.rectTransform.anchorMin = keyBg.rectTransform.anchorMax = new Vector2(0f, 1f);
                keyBg.rectTransform.pivot = new Vector2(0f, 1f);
                keyBg.rectTransform.anchoredPosition = new Vector2(3f, -3f);
                keyBg.rectTransform.sizeDelta = new Vector2(15f, 13f);
                var keyTxt = ArenaUiStyle.CreateText("Key", keyBg.transform, theme, keyLabel, 9.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, outlined: true);
                ArenaUiStyle.Stretch(keyTxt.rectTransform);

                var cntTxt = ArenaUiStyle.CreateText("Count", bgSlot.transform, theme, "0", 11.5f, Color.white, TextAlignmentOptions.BottomRight, bold: true, outlined: true);
                ArenaUiStyle.Stretch(cntTxt.rectTransform, 3, 2, 4, 2);

                return new ArenaHudView.QuickConsumableUi { button = btn, icon = icon, cooldownRing = cdRing, keyText = keyTxt, countOrTimerText = cntTxt };
            }

            var qHp = MakeQuickSlot("QuickHP", "6");
            var qMp = MakeQuickSlot("QuickMP", "7");
            var qFood = MakeQuickSlot("QuickFood", "R");

            SetSerializedRefs(hudView, so =>
            {
                so.FindProperty("router").objectReferenceValue = router;
                so.FindProperty("levelText").objectReferenceValue = lvText;
                so.FindProperty("hpFill").objectReferenceValue = hpFill;
                so.FindProperty("hpText").objectReferenceValue = hpText;
                so.FindProperty("mpFill").objectReferenceValue = mpFill;
                so.FindProperty("mpText").objectReferenceValue = mpText;
                so.FindProperty("expFill").objectReferenceValue = expFill;
                so.FindProperty("goldText").objectReferenceValue = goldTxt;
                so.FindProperty("foodBuffRoot").objectReferenceValue = foodPill.gameObject;
                so.FindProperty("foodBuffIcon").objectReferenceValue = fIcon;
                so.FindProperty("foodBuffText").objectReferenceValue = foodTxt;

                so.FindProperty("utilMenuBtn").objectReferenceValue = uMenu;
                so.FindProperty("utilBagBtn").objectReferenceValue = uBag;
                so.FindProperty("utilChatBtn").objectReferenceValue = uChat;
                so.FindProperty("utilSettingsBtn").objectReferenceValue = uSettings;
                so.FindProperty("mapInfoRoot").objectReferenceValue = mapCard.gameObject;
                so.FindProperty("mapInfoBodyText").objectReferenceValue = mapBody;
                so.FindProperty("questTrackerRoot").objectReferenceValue = trackerCard.gameObject;
                so.FindProperty("questTrackerToggleBtn").objectReferenceValue = trkToggleBtn;
                so.FindProperty("questTrackerPinIcon").objectReferenceValue = pinImg;
                so.FindProperty("questTrackerBodyText").objectReferenceValue = trkBody;

                so.FindProperty("targetRoot").objectReferenceValue = targetBg.gameObject;
                so.FindProperty("targetHpBarRoot").objectReferenceValue = tHpBarRt.gameObject;
                so.FindProperty("targetNameText").objectReferenceValue = tNameTxt;
                so.FindProperty("targetHpFill").objectReferenceValue = tHpFill;
                so.FindProperty("targetHpText").objectReferenceValue = tHpTxt;
                so.FindProperty("targetFocusIcon").objectReferenceValue = tFocusImg;
                so.FindProperty("targetModeText").objectReferenceValue = tModeTxt;
                so.FindProperty("targetStatusIcon").objectReferenceValue = tStatusIcon;
                so.FindProperty("targetStatusText").objectReferenceValue = tStatusTxt;

                so.FindProperty("classBadge").objectReferenceValue = clsImg;
                so.FindProperty("classLabel").objectReferenceValue = clsLbl;
                so.FindProperty("selectedSkillPillText").objectReferenceValue = selectedSkillTxt;
                so.FindProperty("feedbackText").objectReferenceValue = feedbackTxt;
                so.FindProperty("executeButton").objectReferenceValue = execBtn;
                so.FindProperty("executeButtonText").objectReferenceValue = execBtnLbl;
                so.FindProperty("autoModeText").objectReferenceValue = autoTxt;

                var slotsProp = so.FindProperty("skillSlots");
                slotsProp.arraySize = 3;
                for (int i = 0; i < 3; i++)
                {
                    var el = slotsProp.GetArrayElementAtIndex(i);
                    el.FindPropertyRelative("button").objectReferenceValue = skillSlotArr[i].button;
                    el.FindPropertyRelative("icon").objectReferenceValue = skillSlotArr[i].icon;
                    el.FindPropertyRelative("selection").objectReferenceValue = skillSlotArr[i].selection;
                    el.FindPropertyRelative("cooldownRing").objectReferenceValue = skillSlotArr[i].cooldownRing;
                    el.FindPropertyRelative("unavailable").objectReferenceValue = skillSlotArr[i].unavailable;
                    el.FindPropertyRelative("lockIcon").objectReferenceValue = skillSlotArr[i].lockIcon;
                    el.FindPropertyRelative("cooldownText").objectReferenceValue = skillSlotArr[i].cooldownText;
                    el.FindPropertyRelative("keyText").objectReferenceValue = skillSlotArr[i].keyText;
                }

                void SetQuick(string propName, ArenaHudView.QuickConsumableUi q)
                {
                    var p = so.FindProperty(propName);
                    p.FindPropertyRelative("button").objectReferenceValue = q.button;
                    p.FindPropertyRelative("icon").objectReferenceValue = q.icon;
                    p.FindPropertyRelative("cooldownRing").objectReferenceValue = q.cooldownRing;
                    p.FindPropertyRelative("keyText").objectReferenceValue = q.keyText;
                    p.FindPropertyRelative("countOrTimerText").objectReferenceValue = q.countOrTimerText;
                }
                SetQuick("quickHp", qHp);
                SetQuick("quickMp", qMp);
                SetQuick("quickFood", qFood);
            });
        }

        private static void WireIntoArenaScene(Scene scene, ArenaItemCatalog catalog, GameObject uiPrefab)
        {
            var combat = UnityEngine.Object.FindAnyObjectByType<BambooProbeCombatSession>();
            if (combat == null) throw new InvalidOperationException("Không tìm thấy BambooProbeCombatSession trong scene.");

            var playerGo = combat.gameObject;
            var economy = playerGo.GetComponent<ArenaEconomySession>();
            if (economy == null) economy = playerGo.AddComponent<ArenaEconomySession>();
            SetSerializedRefs(economy, so => so.FindProperty("catalog").objectReferenceValue = catalog);

            var debugTools = UnityEngine.Object.FindAnyObjectByType<BambooProbeDebugTools>();
            if (debugTools != null) SetSerializedRefs(debugTools, so => so.FindProperty("useExternalHud").boolValue = true);

            var skillPreview = UnityEngine.Object.FindAnyObjectByType<BambooProbeSkillPreview>();
            if (skillPreview != null) SetSerializedRefs(skillPreview, so => so.FindProperty("hideLegacyBar").boolValue = true);

            var arena = UnityEngine.Object.FindAnyObjectByType<BambooProbeArena>();
            if (arena != null) SetSerializedRefs(arena, so => so.FindProperty("useExternalDevUi").boolValue = true);

            var oldRouter = UnityEngine.Object.FindAnyObjectByType<ArenaUiRouter>();
            var uiInstance = oldRouter != null ? oldRouter.gameObject : GameObject.Find("ArenaUiRoot");
            if (uiInstance == null || PrefabUtility.GetCorrespondingObjectFromSource(uiInstance) != uiPrefab)
            {
                if (uiInstance != null) UnityEngine.Object.DestroyImmediate(uiInstance);
                uiInstance = (GameObject)PrefabUtility.InstantiatePrefab(uiPrefab, scene);
            }
            uiInstance.name = "ArenaUiRoot";

            // Ensure EventSystem + InputSystemUIInputModule wired to InputSystem_Actions.inputactions
            var es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
            }
            var uiMod = es.GetComponent<InputSystemUIInputModule>();
            if (uiMod == null) uiMod = es.gameObject.AddComponent<InputSystemUIInputModule>();

            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/InputSystem_Actions.inputactions");
            if (actions != null)
            {
                var allSubs = AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/InputSystem_Actions.inputactions");
                InputActionReference Ref(string fullName)
                {
                    foreach (var o in allSubs)
                        if (o is InputActionReference r && r.action != null && $"{r.action.actionMap.name}/{r.action.name}" == fullName)
                            return r;
                    return null;
                }
                uiMod.actionsAsset = actions;
                uiMod.point = Ref("UI/Point");
                uiMod.leftClick = Ref("UI/Click");
                uiMod.rightClick = Ref("UI/RightClick");
                uiMod.middleClick = Ref("UI/MiddleClick");
                uiMod.scrollWheel = Ref("UI/ScrollWheel");
                uiMod.move = Ref("UI/Navigate");
                uiMod.submit = Ref("UI/Submit");
                uiMod.cancel = Ref("UI/Cancel");
            }
            else
            {
                uiMod.AssignDefaultActions();
            }

            EditorUtility.SetDirty(economy);
            if (debugTools != null) EditorUtility.SetDirty(debugTools);
            if (skillPreview != null) EditorUtility.SetDirty(skillPreview);
            if (arena != null) EditorUtility.SetDirty(arena);
            EditorUtility.SetDirty(uiInstance);
            EditorUtility.SetDirty(es.gameObject);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("Huyen Lo/Probes/Sync Refinements (Death, Crit, Motor, Camera)")]
        public static void SyncPreMergeRefinements()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Dừng Play mode trước khi sync.");

            Sprite ConfigurePixelSprite(string assetPath, Vector2 pivot)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 96f;
                    importer.filterMode = FilterMode.Point;
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = true;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    var impSo = new SerializedObject(importer);
                    impSo.FindProperty("m_Alignment").intValue = (int)SpriteAlignment.Custom;
                    impSo.ApplyModifiedPropertiesWithoutUndo();
                    importer.spritePivot = pivot;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            }

            ConfigurePixelSprite(KitFolder + "/combat-crit.png", new Vector2(0.5f, 0.5f));
            var blinkOpen = ConfigurePixelSprite("Assets/GameArt/Characters/Player/death-blink-open.png", new Vector2(0.5f, 0.5f));
            var blinkClosed = ConfigurePixelSprite("Assets/GameArt/Characters/Player/death-blink-closed.png", new Vector2(0.5f, 0.5f));

            var appearances = AssetDatabase.LoadAssetAtPath<BambooProbeAppearances>("Assets/Gameplay/Data/BambooProbeAppearances.asset");
            if (appearances != null)
            {
                SetSerializedRefs(appearances, so =>
                {
                    so.FindProperty("deathBlinkOpen").objectReferenceValue = blinkOpen;
                    so.FindProperty("deathBlinkClosed").objectReferenceValue = blinkClosed;
                });
            }

            const string playerPrefabPath = "Assets/Gameplay/Prefabs/VoPhucH01_LocalMovement.prefab";
            var playerRoot = PrefabUtility.LoadPrefabContents(playerPrefabPath);
            try
            {
                var prefabMotor = playerRoot.GetComponent<BambooProbeMotor>();
                if (prefabMotor != null)
                {
                    SetSerializedRefs(prefabMotor, so =>
                    {
                        so.FindProperty("airAcceleration").floatValue = 105f;
                        so.FindProperty("airDeceleration").floatValue = 55f;
                        so.FindProperty("launchSpeed").floatValue = 10.2f;
                        so.FindProperty("airJumpSpeed").floatValue = 7.4f;
                        so.FindProperty("airJumpAutoThreshold").floatValue = 4.1f;
                        so.FindProperty("gravity").floatValue = 24f;
                        so.FindProperty("terminalSpeed").floatValue = 19f;
                        so.FindProperty("apexVelocityThreshold").floatValue = 1.8f;
                        so.FindProperty("apexGravityMultiplier").floatValue = 0.78f;
                        so.FindProperty("lowJumpGravityMultiplier").floatValue = 1.15f;
                        so.FindProperty("fallGravityMultiplier").floatValue = 1.12f;
                        so.FindProperty("waterSurfaceGrace").floatValue = 0.18f;
                        so.FindProperty("waterSurfaceDip").floatValue = 0.075f;
                        so.FindProperty("waterFallGravityMultiplier").floatValue = 0.95f;
                        so.FindProperty("waterTerminalSpeed").floatValue = 11.5f;
                    });
                }
                PrefabUtility.SaveAsPrefabAsset(playerRoot, playerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(playerRoot);
            }

            BuildArenaCatalogPrefabsAndWireScene();

            var scene = SceneManager.GetActiveScene();
            var camProbe = UnityEngine.Object.FindAnyObjectByType<BambooProbeCamera>();
            if (camProbe != null)
            {
                SetSerializedRefs(camProbe, so =>
                {
                    so.FindProperty("lookAheadHoldDelay").floatValue = 0.14f;
                    so.FindProperty("lookAheadSmoothTime").floatValue = 0.16f;
                    so.FindProperty("viewportDivisor").floatValue = 3.6f;
                });
                if (camProbe.TryGetComponent<Unity.Cinemachine.CinemachinePositionComposer>(out var composer))
                {
                    SetSerializedRefs(composer, so =>
                    {
                        so.FindProperty("Damping").vector3Value = new Vector3(0.18f, 0.22f, 0f);
                        var dz = so.FindProperty("Composition.DeadZone.Size");
                        if (dz != null) dz.vector2Value = new Vector2(0.04f, 0.14f);
                    });
                }
            }

            var sceneMotor = UnityEngine.Object.FindAnyObjectByType<BambooProbeMotor>();
            if (sceneMotor != null)
            {
                var mods = new List<PropertyModification>(PrefabUtility.GetPropertyModifications(sceneMotor) ?? Array.Empty<PropertyModification>());
                mods.RemoveAll(m => m.propertyPath == "holdThreshold" || m.propertyPath == "extensionHeight" || m.propertyPath == "minimumAscentSpeed");
                PrefabUtility.SetPropertyModifications(sceneMotor, mods.ToArray());
                EditorUtility.SetDirty(sceneMotor);
            }

            var combatDef = AssetDatabase.LoadAssetAtPath<BambooProbeCombatDefinition>("Assets/Gameplay/Data/BambooProbeCombat.asset");
            if (combatDef != null)
            {
                Sprite[] SliceStrip(string assetPath, int count, int cellW, int cellH, Vector2 pivot)
                {
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                    var imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
                    if (imp != null)
                    {
                        imp.textureType = TextureImporterType.Sprite;
                        imp.spriteImportMode = SpriteImportMode.Multiple;
                        imp.spritePixelsPerUnit = 96;
                        imp.filterMode = FilterMode.Point;
                        imp.mipmapEnabled = false;
                        imp.alphaIsTransparency = true;
                        imp.textureCompression = TextureImporterCompression.Uncompressed;
                        var impSo = new SerializedObject(imp);
                        var spritesProp = impSo.FindProperty("m_SpriteSheet.m_Sprites");
                        spritesProp.arraySize = count;
                        string baseName = Path.GetFileNameWithoutExtension(assetPath);
                        for (int i = 0; i < count; i++)
                        {
                            var elem = spritesProp.GetArrayElementAtIndex(i);
                            elem.FindPropertyRelative("m_Name").stringValue = $"{baseName}_{i}";
                            elem.FindPropertyRelative("m_Rect").rectValue = new Rect(i * cellW, 0, cellW, cellH);
                            elem.FindPropertyRelative("m_Alignment").intValue = (int)SpriteAlignment.Custom;
                            elem.FindPropertyRelative("m_Pivot").vector2Value = pivot;
                            var sid = elem.FindPropertyRelative("m_SpriteID");
                            if (string.IsNullOrEmpty(sid.stringValue))
                                sid.stringValue = GUID.Generate().ToString();
                        }
                        impSo.ApplyModifiedPropertiesWithoutUndo();
                        imp.SaveAndReimport();
                    }
                    return AssetDatabase.LoadAllAssetsAtPath(assetPath)
                        .OfType<Sprite>()
                        .OrderBy(s => s.rect.x)
                        .ToArray();
                }

                var reviveRingSprites = SliceStrip("Assets/GameArt/VFX/Revive/nso-revive-ring.png", 8, 96, 48, new Vector2(0.5f, 0f));
                var reviveSparkleSprites = SliceStrip("Assets/GameArt/VFX/Revive/nso-revive-sparkles.png", 6, 24, 90, new Vector2(0.5f, 0.5f));

                SetSerializedRefs(combatDef, so =>
                {
                    so.FindProperty("leash").floatValue = 12f;
                    var wolfRanged = so.FindProperty("wolf.ranged");
                    if (wolfRanged != null) wolfRanged.floatValue = 6.2f;
                    var banditRanged = so.FindProperty("bandit.ranged");
                    if (banditRanged != null) banditRanged.floatValue = 6.2f;
                    var ringProp = so.FindProperty("reviveRing");
                    if (ringProp != null)
                    {
                        ringProp.arraySize = reviveRingSprites.Length;
                        for (int i = 0; i < reviveRingSprites.Length; i++)
                            ringProp.GetArrayElementAtIndex(i).objectReferenceValue = reviveRingSprites[i];
                    }
                    var sparkProp = so.FindProperty("reviveSparkles");
                    if (sparkProp != null)
                    {
                        sparkProp.arraySize = reviveSparkleSprites.Length;
                        for (int i = 0; i < reviveSparkleSprites.Length; i++)
                            sparkProp.GetArrayElementAtIndex(i).objectReferenceValue = reviveSparkleSprites[i];
                    }
                });
            }

            AssetDatabase.ForceReserializeAssets(new[] { "Assets/Gameplay" });
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[HuyenLo Sync] Refinements applied cleanly.");
        }

        private static void SetSerializedRefs(UnityEngine.Object obj, Action<SerializedObject> setter)
        {
            var so = new SerializedObject(obj);
            setter(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(obj);
        }
    }
}

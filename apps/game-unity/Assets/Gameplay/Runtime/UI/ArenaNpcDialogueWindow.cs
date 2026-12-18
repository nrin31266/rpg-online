using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public sealed class ArenaNpcDialogueWindow : MonoBehaviour
    {
        [SerializeField] private ArenaUiRouter router;
        private bool built;
        private RectTransform panelRect;
        private TMP_Text npcNameText;
        private RectTransform buttonsRoot;
        private NpcId currentNpc;
        private Simulation.RemotePlayerActor currentRemotePlayer;
        private bool confirmingPractice;

        public void Open(NpcId npcId)
        {
            EnsureBuilt();
            confirmingPractice = false;
            currentRemotePlayer = null;
            currentNpc = npcId;
            Refresh();
        }

        public void OpenForRemotePlayer(Simulation.RemotePlayerActor actor)
        {
            EnsureBuilt();
            confirmingPractice = false;
            currentRemotePlayer = actor;
            RefreshRemotePlayer();
        }

        private void RefreshRemotePlayer()
        {
            if (currentRemotePlayer == null) return;
            var oldRules = panelRect.Find("Rules");
            if (oldRules != null) Destroy(oldRules.gameObject);
            npcNameText.text = currentRemotePlayer.displayName;
            panelRect.sizeDelta = new Vector2(420f, 112f);

            for (int i = buttonsRoot.childCount - 1; i >= 0; i--)
            {
                var old = buttonsRoot.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }

            var theme = router.Theme;
            var target = currentRemotePlayer;
            var inspectBtn = ArenaUiStyle.CreateButton("NpcAction_0", buttonsRoot, theme, "Xem thông tin", 142f, 54f, 14f,
                () => router.OpenPlayerInspect(target));
            var closeBtn = ArenaUiStyle.CreateButton("NpcAction_1", buttonsRoot, theme, "Đóng", 116f, 54f, 14f,
                () => router.CloseTopModal());

            inspectBtn.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = closeBtn, selectOnRight = closeBtn };
            closeBtn.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = inspectBtn, selectOnRight = inspectBtn };
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            BuildFrame(router.Theme);
        }

        public void OpenOnline(ArenaUiTheme theme, NpcId npc, List<(string label, Action click)> options)
        {
            BuildFrame(theme);
            npcNameText.text = NpcDisplayName(npc);
            // Six actions at Mộc An during Q1/Q2 must fit at 115% HUD scale.
            float buttonWidth = options.Count > 5 ? 115f : 138f;
            panelRect.sizeDelta = new Vector2(52 + options.Count * (buttonWidth + 10), 112);
            foreach (var option in options)
                ArenaUiStyle.CreateButton(option.label, buttonsRoot, theme, option.label, buttonWidth, 50, 16, option.click);
        }

        private void BuildFrame(ArenaUiTheme theme)
        {
            var bg = ArenaUiStyle.CreateSlicedImage("DialogueFrame", transform, theme.panel, 1.0f);
            panelRect = bg.rectTransform;
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0, 86);
            panelRect.sizeDelta = new Vector2(520, 112);

            var banner = ArenaUiStyle.CreateSlicedImage("Banner", bg.transform, theme.banner, 1.0f);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            banner.rectTransform.anchoredPosition = new Vector2(0, -4);
            banner.rectTransform.sizeDelta = new Vector2(230, 34);
            npcNameText = ArenaUiStyle.CreateText("NpcName", banner.transform, theme, "", 17f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, title: true, outlined: true);
            ArenaUiStyle.Stretch(npcNameText.rectTransform, 18, 4, 18, 4);

            buttonsRoot = ArenaUiStyle.CreateRect("ServiceButtons", bg.transform);
            buttonsRoot.anchorMin = new Vector2(0f, 0f);
            buttonsRoot.anchorMax = new Vector2(1f, 0f);
            buttonsRoot.pivot = new Vector2(0.5f, 0f);
            buttonsRoot.anchoredPosition = new Vector2(0f, 16f);
            buttonsRoot.sizeDelta = new Vector2(-28f, 60f);
            var hlg = buttonsRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
        }

        private void Refresh()
        {
            var oldRules = panelRect.Find("Rules");
            if (oldRules != null) Destroy(oldRules.gameObject);
            npcNameText.text = NpcDisplayName(currentNpc);
            panelRect.sizeDelta = new Vector2(520f, 112f);

            for (int i = buttonsRoot.childCount - 1; i >= 0; i--)
            {
                var old = buttonsRoot.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }

            var theme = router.Theme;
            var allQuestOptions = router.QuestSession != null
                ? router.QuestSession.GetNpcMenuOptions(currentNpc)
                : Array.Empty<QuestNpcMenuOption>();
            var questOptions = new List<QuestNpcMenuOption>(allQuestOptions.Count);
            for (int i = 0; i < allQuestOptions.Count; i++)
            {
                var opt = allQuestOptions[i];
                var k = opt.Kind;
                if (k == QuestNpcMenuOptionKind.AcceptQuest || k == QuestNpcMenuOptionKind.TurnInQuest)
                {
                    questOptions.Add(opt);
                }
                else if (k == QuestNpcMenuOptionKind.QuestAction &&
                         opt.ActionId != "ChooseClass" &&
                         opt.ActionId != "BuyFood" && opt.ActionId != "BuyHp" && opt.ActionId != "BuyMp" &&
                         opt.ActionId != "EnhanceRingPlus1" &&
                         opt.ActionId != "CompletePvpMatch")
                {
                    questOptions.Add(opt);
                }
            }

            var actions = new List<(string label, Action onClick)>();
            void ShowTalk(string line)
            {
                if (router.QuestSession != null && router.QuestSession.TryAdvanceNpcTalk(currentNpc, out string questLine))
                {
                    router.Speak(currentNpc, questLine);
                    return;
                }
                for (int i = 0; i < questOptions.Count; i++)
                {
                    if (questOptions[i].Kind == QuestNpcMenuOptionKind.TurnInQuest)
                    {
                        router.Speak(currentNpc, "Con đã hoàn thành mục tiêu rồi! Hãy mở lại và bấm “Trả nhiệm vụ” để báo cáo.");
                        return;
                    }
                }
                router.Speak(currentNpc, line);
            }

            switch (currentNpc)
            {
                case NpcId.BachLuyen:
                    actions.Add(("Mua · Bán", () => router.OpenShop(NpcId.BachLuyen)));
                    actions.Add(("Cường hóa", () => router.OpenEnhance()));
                    actions.Add(("Chuyển cấp", () => router.OpenTransfer()));
                    actions.Add(("Trò chuyện", () => ShowTalk("“Lửa lò chẳng đợi kẻ lười. Muốn đồ tốt thì đem Huyền Tinh Thạch lại đây.”")));
                    break;
                case NpcId.YenThao:
                    actions.Add(("Mua · Bán", () => router.OpenShop(NpcId.YenThao)));
                    actions.Add(("Trò chuyện", () => ShowTalk("“Ăn trước khi đi. Thuốc để dành lúc cần, đừng đợi cạn khí huyết mới tìm.”")));
                    break;
                case NpcId.MocAn:
                    actions.Add(("Kho đồ", () => router.OpenStorage()));
                    actions.Add(("Nghỉ ngơi", () =>
                    {
                        var res = router.Economy.TryRestAtMocAn();
                        router.ShowToast(res);
                        if (res.ok) router.CloseAllModals();
                    }));
                    actions.Add(("Tiện ích", () => router.OpenShop(NpcId.MocAn)));
                    actions.Add(("Trò chuyện", () => ShowTalk("“Đồ nặng cứ gửi ở đây. Mệt thì nghỉ một lát rồi hãy quay lại bãi.”")));
                    break;
                case NpcId.PhongDu:
                    if (router.QuestSession != null && router.QuestSession.Machine.IsQuestActive("Q6") &&
                        router.QuestSession.Machine.GetActiveStepIndex("Q6") == 2)
                    {
                        actions.Add(("Nhập môn Kiếm", () =>
                        {
                            var res = router.Economy.TrySwitchClass(1);
                            router.ShowToast(res);
                            if (res.ok)
                            {
                                router.Speak(NpcId.PhongDu, "Chào mừng nhập môn Kiếm Phái! Hãy mở Túi [B] trang bị Bạch Hạc Kiếm và học bí kíp.");
                                return;
                            }
                            Refresh();
                        }));
                    }
                    actions.Add(("Trò chuyện", () => ShowTalk(NpcAmbientReply(currentNpc))));
                    break;
                case NpcId.DiepLam:
                    if (router.QuestSession != null && router.QuestSession.Machine.IsQuestActive("Q6") &&
                        router.QuestSession.Machine.GetActiveStepIndex("Q6") == 2)
                    {
                        actions.Add(("Nhập môn Cung", () =>
                        {
                            var res = router.Economy.TrySwitchClass(2);
                            router.ShowToast(res);
                            if (res.ok)
                            {
                                router.Speak(NpcId.DiepLam, "Chào mừng nhập môn Cung Phái! Hãy mở Túi [B] trang bị Linh Vũ Cung và học bí kíp.");
                                return;
                            }
                            Refresh();
                        }));
                    }
                    actions.Add(("Trò chuyện", () => ShowTalk(NpcAmbientReply(currentNpc))));
                    break;
                case NpcId.HaoVu:
                    if (FindAnyObjectByType<Simulation.ArenaMockZoneManager>() is { } zmHao &&
                        zmHao.CurrentZoneId == Simulation.ArenaMockZoneManager.LuanVoDaiZoneId)
                    {
                        actions.Add(("Về Vân Khê Thôn", () =>
                        {
                            router.CloseAllModals();
                            zmHao.SwitchZone(Simulation.ArenaMockZoneManager.VanKheZoneId);
                        }));
                    }
                    else if (router.QuestSession != null && router.QuestSession.Machine.IsQuestActive("Q9") &&
                        router.QuestSession.Machine.GetActiveStepIndex("Q9") == 0)
                    {
                        if (confirmingPractice) questOptions.Clear();
                        actions.Add((confirmingPractice ? "Lên đài" : "Tỷ thí luyện tập", () =>
                        {
                            if (!confirmingPractice)
                            {
                                confirmingPractice = true;
                                Refresh();
                                panelRect.sizeDelta = new Vector2(560, 170);
                                var rules = ArenaUiStyle.CreateText("Rules", panelRect, router.Theme,
                                    "Tỷ thí 90 giây. Thắng, thua hay hòa đều tính.\nRời đài sớm thì phải đấu lại. Con sẵn sàng chưa?",
                                    16f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center);
                                ArenaUiStyle.Stretch(rules.rectTransform, 12, 80, 12, 20);
                                if (EventSystem.current != null)
                                    EventSystem.current.SetSelectedGameObject(buttonsRoot.GetChild(buttonsRoot.childCount - 1).gameObject);
                                return;
                            }
                            router.CloseAllModals();
                            if (!router.QuestSession.StartPractice())
                                router.ShowToast(false, "Hãy trang bị binh khí và đứng gần Hạo Vũ để tỷ thí.");
                        }));
                    }
                    if (!confirmingPractice) actions.Add(("Trò chuyện", () => ShowTalk(NpcAmbientReply(currentNpc))));
                    break;
                default:
                    actions.Add(("Trò chuyện", () => ShowTalk(NpcAmbientReply(currentNpc))));
                    break;
            }
            actions.Add(("Đóng", () => router.CloseTopModal()));

            int totalCount = questOptions.Count + actions.Count;
            float totalW = Mathf.Clamp(Mathf.Max(400f, totalCount * 108f + 40f), 400f, 1080f);
            panelRect.sizeDelta = new Vector2(totalW, 112f);

            var created = new List<Button>(totalCount);
            for (int i = 0; i < questOptions.Count; i++)
            {
                var opt = questOptions[i];
                string qLabel = opt.Kind switch
                {
                    QuestNpcMenuOptionKind.TurnInQuest => questOptions.Count > 1 ? $"Trả nhiệm vụ ({opt.QuestId})" : "Trả nhiệm vụ",
                    QuestNpcMenuOptionKind.AcceptQuest => questOptions.Count > 1 ? $"Nhận nhiệm vụ ({opt.QuestId})" : "Nhận nhiệm vụ",
                    _ => !string.IsNullOrEmpty(opt.Label) ? opt.Label : $"Nhiệm vụ ({opt.QuestId})"
                };
                var qBtn = ArenaUiStyle.CreateButton("QuestOpt_" + i, buttonsRoot, theme, qLabel, 124f, 54f, 13f, () =>
                {
                    if (router.QuestSession == null) return;
                    var res = router.QuestSession.ExecuteNpcQuestOption(opt, currentNpc);
                    router.ShowToast(res);
                    if (res.ok)
                    {
                        string speechHint = router.QuestSession.GetPostQuestActionSpeechHint(opt, currentNpc);
                        router.Speak(currentNpc, speechHint);
                        return;
                    }
                    Refresh();
                    if (buttonsRoot.childCount > 0 && EventSystem.current != null)
                        EventSystem.current.SetSelectedGameObject(buttonsRoot.GetChild(0).gameObject);
                });
                var qTxt = qBtn.GetComponentInChildren<TMP_Text>(true);
                if (qTxt != null)
                    qTxt.color = opt.Kind == QuestNpcMenuOptionKind.TurnInQuest
                        ? new Color(0.46f, 0.95f, 0.64f)
                        : opt.Kind == QuestNpcMenuOptionKind.QuestAction
                            ? new Color(0.55f, 0.92f, 1.00f)
                            : ArenaUiStyle.TextGold;
                created.Add(qBtn);
            }
            for (int i = 0; i < actions.Count; i++)
            {
                var (label, callback) = actions[i];
                created.Add(ArenaUiStyle.CreateButton("NpcAction_" + i, buttonsRoot, theme, label, 100f, 54f, 14f, callback));
            }
            for (int i = 0; i < created.Count; i++)
            {
                var nav = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = created[(i - 1 + created.Count) % created.Count],
                    selectOnRight = created[(i + 1) % created.Count]
                };
                created[i].navigation = nav;
            }
        }

        private static string NpcDisplayName(NpcId id) => id switch
        {
            NpcId.LamBa => "Lâm Bá",
            NpcId.YenThao => "Yên Thảo",
            NpcId.BachLuyen => "Bách Luyện",
            NpcId.MocAn => "Mộc An",
            NpcId.PhongDu => "Phong Du",
            NpcId.DiepLam => "Diệp Lam",
            NpcId.HaoVu => "Hạo Vũ",
            _ => id.ToString()
        };

        public static string NpcAmbientReply(NpcId id) => id switch
        {
            NpcId.LamBa => "“Khí vận Vân Khê và cổ ấn đang dao động. Đủ căn cơ rồi hãy tiến sang đông luyện tập.”",
            NpcId.PhongDu => "“Kiếm xuất như phong, thế không lùi nửa bước — từ Thanh Phong Trảm đến Phần Viêm đều phải dứt khoát.”",
            NpcId.DiepLam => "“Cung thủ quý ở tĩnh tâm và cự ly; Tam Tinh Liên Tiễn sẽ tự phát uy khi giữ đúng tầm.”",
            NpcId.HaoVu => "“Tu hành mà thiếu thực chiến thì chẳng khác gì múa gió. Muốn tỷ thí vài chiêu cứ tìm ta.”",
            _ => "“Chào bằng hữu.”"
        };
    }
}

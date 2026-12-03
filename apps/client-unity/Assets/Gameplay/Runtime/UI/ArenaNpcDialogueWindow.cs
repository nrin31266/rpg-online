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

        public void Open(NpcId npcId)
        {
            EnsureBuilt();
            currentNpc = npcId;
            Refresh();
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            var theme = router.Theme;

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
                var k = allQuestOptions[i].Kind;
                if (k == QuestNpcMenuOptionKind.AcceptQuest || k == QuestNpcMenuOptionKind.TurnInQuest)
                    questOptions.Add(allQuestOptions[i]);
            }

            var actions = new List<(string label, Action onClick)>();
            void ShowTalk(string line)
            {
                if (router.QuestSession != null && router.QuestSession.TryAdvanceNpcTalk(currentNpc, out string questLine))
                {
                    router.Speak(currentNpc, questLine);
                    return;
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
                string baseAction = opt.Kind == QuestNpcMenuOptionKind.TurnInQuest ? "[?] Trả nhiệm vụ" : "[!] Nhận nhiệm vụ";
                string qLabel = questOptions.Count > 1 ? $"{baseAction} ({opt.QuestId})" : baseAction;
                created.Add(ArenaUiStyle.CreateButton("QuestOpt_" + i, buttonsRoot, theme, qLabel, 114f, 54f, 13f, () =>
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
                }));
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

        private static string NpcAmbientReply(NpcId id) => id switch
        {
            NpcId.LamBa => "“Trấn ấn quanh thôn đang rạn nứt. Khi đủ thực lực, hãy qua bãi thử phía đông.”",
            NpcId.PhongDu => "“Kiếm giữ thế áp sát, dứt khoát từ Thanh Phong Trảm tới Phần Viêm.”",
            NpcId.DiepLam => "“Cung giữ khoảng cách và đường ngắm; Tam Tinh sẽ tự phát huy khi đủ cự ly.”",
            NpcId.HaoVu => "“Có đồng môn thì thử vài đường. Thắng thua rõ ràng mới tiến bộ.”",
            _ => "“Chào bằng hữu.”"
        };
    }
}

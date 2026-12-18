using System.Collections.Generic;

namespace HuyenLo.Gameplay.Domain
{
    /// <summary>
    /// Canonical data-driven Q1-Q12 quest definitions derived from docs/01-design/quests-and-narrative.md.
    /// </summary>
    public static class QuestCatalog
    {
        public const int Q5AdvanceGold = 320;
        public const int QuestJourneyPoints = 150;
        public const int ChapterJourneyPoints = 300;

        // Awarded only by the successful turn-in, independent of viewing the recap.
        public static bool EndsChapter(string id) => id is "Q7" or "Q11" or "Q12";
        public static int JourneyForTurnIn(string id) =>
            QuestJourneyPoints + (EndsChapter(id) ? ChapterJourneyPoints : 0);

        public static readonly QuestDefinition[] All =
        {
            new QuestDefinition
            {
                id = "Q1",
                order = 1,
                title = "Sơ Nhập Vân Khê",
                description = "Đấu khí mới khai, hãy bái kiến Yên Thảo, Bách Luyện và Mộc An trong Vân Khê Thôn trước khi báo lại cho Lâm Bá.",
                giverNpcId = "LamBa",
                turnInNpcId = "LamBa",
                requiredLevel = 1,
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q1_S1", summary = "Gặp Dược Sư Yên Thảo tại dược điếm Vân Khê Thôn", objectiveKind = QuestObjectiveKind.Talk, targetId = "YenThao", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q1_S2", summary = "Gặp Luyện Khí Sư Bách Luyện tại lò rèn Vân Khê Thôn", objectiveKind = QuestObjectiveKind.Talk, targetId = "BachLuyen", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q1_S3", summary = "Gặp Quản Khố Mộc An tại thương khố Vân Khê Thôn", objectiveKind = QuestObjectiveKind.Talk, targetId = "MocAn", targetMapId = "VanKheThon" }
                },
                reward = new QuestRewardDefinition { catchUpTargetLevel = 2, gold = 60 }
            },
            new QuestDefinition
            {
                id = "Q2",
                order = 2,
                title = "Sơ Luyện Thân Pháp",
                description = "Xuất thôn qua lối phía tây Vân Khê Thôn để sang Thanh Trúc Viện, mở Hòm Binh Khí lấy Vải Bọc Chuôi rồi đem về cho Mộc An.",
                giverNpcId = "MocAn",
                turnInNpcId = "MocAn",
                requiredLevel = 2,
                prerequisiteQuestIds = new[] { "Q1" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q2_S1", summary = "Qua lối tây sang Thanh Trúc Viện, mở Hòm Binh Khí", objectiveKind = QuestObjectiveKind.Interact, targetId = "HV_Q2_SupplyRack", targetMapId = "ThanhTrucVien", grantsItemId = "q_vai_boc_chuoi", grantsItemQuantity = 1 },
                    new QuestStepDefinition { stepId = "Q2_S2", summary = "Nhặt Vải Bọc Chuôi rơi tại Thanh Trúc Viện", objectiveKind = QuestObjectiveKind.Collect, targetId = "q_vai_boc_chuoi", targetMapId = "ThanhTrucVien", consumesItemId = "q_vai_boc_chuoi", consumesItemQuantity = 1 }
                },
                reward = new QuestRewardDefinition { catchUpTargetLevel = 3, gold = 90 }
            },
            new QuestDefinition
            {
                id = "Q3",
                order = 3,
                title = "Sơ Thức Kiếm Phong",
                description = "Trang bị Khuyết Nhận Kiếm do Bách Luyện rèn thử, tới Thanh Trúc Viện trảm 4 Bù Nhìn luyện chiêu rồi về phục mệnh.",
                giverNpcId = "BachLuyen",
                turnInNpcId = "BachLuyen",
                requiredLevel = 3,
                prerequisiteQuestIds = new[] { "Q2" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q3_S1", summary = "Trang bị Khuyết Nhận Kiếm từ hành trang [F]", objectiveKind = QuestObjectiveKind.Equip, targetId = "wpn_khuyet_nhan_kiem", targetMapId = "VanKheThon", grantsItemId = "wpn_khuyet_nhan_kiem", grantsItemQuantity = 1 },
                    new QuestStepDefinition { stepId = "Q3_S2", summary = "Đến sân tập Thanh Trúc Viện phá 4 Bù Nhìn", objectiveKind = QuestObjectiveKind.Kill, targetId = "arena-0", requiredCount = 4, targetMapId = "ThanhTrucVien" }
                },
                reward = new QuestRewardDefinition { exp = 0 }
            },
            new QuestDefinition
            {
                id = "Q4",
                order = 4,
                title = "Trừ Yêu Luyện Kiếm",
                description = "Mua và ăn Mạch Hương Bính tại tiệm Yên Thảo, rồi sang Sương Hoa Nguyên diệt Nấm Yêu, thu thập 5 Nấm Sương mang về giao Yên Thảo để nhận Hắc Giáp hộ thân.",
                giverNpcId = "YenThao",
                turnInNpcId = "YenThao",
                requiredLevel = 3,
                prerequisiteQuestIds = new[] { "Q3" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q4_Buy", summary = "Mua Mạch Hương Bính tại tiệm Yên Thảo", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "BuyFood", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q4_Eat", summary = "Ăn Mạch Hương Bính để hồi phục khi đi săn", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "UseFood", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q4_S1", summary = "Thu Nấm Sương từ Nấm Yêu ở Sương Hoa Nguyên", objectiveKind = QuestObjectiveKind.Collect, targetId = "q_nam_suong", targetMapId = "SuongHoaNguyen", requiredCount = 5, dropMobId = "arena-53", dropChance = .40f, consumesItemId = "q_nam_suong", consumesItemQuantity = 5 }
                },
                reward = new QuestRewardDefinition
                {
                    catchUpTargetLevel = 4,
                    gold = 50,
                    itemIds = new[] { "arm_1_hac_giap" },
                    itemQuantities = new[] { 1 }
                }
            },
            new QuestDefinition
            {
                id = "Q5",
                order = 5,
                title = "Hành Trang Xuất Sơn",
                description = "Mặc Hắc Giáp vừa nhận, mua 2 Hồi Nguyên Dịch I và 2 Tụ Linh Dịch I rồi ra Sương Hoa Nguyên săn 8 Sương Lang.",
                giverNpcId = "YenThao",
                turnInNpcId = "YenThao",
                requiredLevel = 4,
                prerequisiteQuestIds = new[] { "Q4" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q5_S1", summary = "Mặc Hắc Giáp từ hành trang [F]", objectiveKind = QuestObjectiveKind.Equip, targetId = "arm_1_hac_giap", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q5_S2", summary = "Mua Hồi Nguyên Dịch I tại tiệm Yên Thảo", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "BuyHp", targetMapId = "VanKheThon", requiredCount = 2 },
                    new QuestStepDefinition { stepId = "Q5_S3", summary = "Mua Tụ Linh Dịch I tại tiệm Yên Thảo", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "BuyMp", targetMapId = "VanKheThon", requiredCount = 2 },
                    new QuestStepDefinition { stepId = "Q5_S4", summary = "Đến Sương Hoa Nguyên hạ 8 Sương Lang", objectiveKind = QuestObjectiveKind.Kill, targetId = "arena-178", requiredCount = 8, targetMapId = "SuongHoaNguyen" }
                },
                reward = new QuestRewardDefinition { catchUpTargetLevel = 5, gold = 80 }
            },
            new QuestDefinition
            {
                id = "Q6",
                order = 6,
                title = "Bái Sư Nhập Môn",
                description = "Đến Thanh Trúc Viện thỉnh giáo Phong Du và Diệp Lam, chọn môn phái, trang bị binh khí bậc I, học bí kíp và cộng điểm. Dùng chiêu nhập môn phá 3 Bù Nhìn rồi hạ 6 Sương Lang.",
                giverNpcId = "PhongDu",
                turnInNpcId = QuestDefinition.ClassMentorNpcId,
                requiredLevel = 5,
                prerequisiteQuestIds = new[] { "Q5" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q6_S1", summary = "Đến Thanh Trúc Viện thỉnh giáo Phong Du về Kiếm phái", objectiveKind = QuestObjectiveKind.Talk, targetId = "PhongDu", targetMapId = "ThanhTrucVien" },
                    new QuestStepDefinition { stepId = "Q6_S2", summary = "Đến Thanh Trúc Viện thỉnh giáo Diệp Lam về Cung phái", objectiveKind = QuestObjectiveKind.Talk, targetId = "DiepLam", targetMapId = "ThanhTrucVien" },
                    new QuestStepDefinition { stepId = "Q6_S3", summary = "Chọn Kiếm hoặc Cung nhập môn (tháo Khuyết Nhận Kiếm trước)", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "ChooseClass", targetMapId = "ThanhTrucVien", grantsItemId = "pot_mp_1", grantsItemQuantity = 1 },
                    new QuestStepDefinition { stepId = "Q6_S4", summary = "Trang bị binh khí bậc I từ hành trang [F]", objectiveKind = QuestObjectiveKind.Equip, targetId = "ClassWeapon1", targetMapId = "ThanhTrucVien" },
                    new QuestStepDefinition { stepId = "Q6_S5", summary = "Dùng bí kíp nhập môn trong túi [F] để lĩnh ngộ chiêu thức", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "LearnIntroManual", targetMapId = "ThanhTrucVien" },
                    new QuestStepDefinition { stepId = "Q6_S6", summary = "Phân bổ ít nhất 1 điểm căn cốt (Thuộc tính [C])", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "AllocateAttribute", targetMapId = "ThanhTrucVien" },
                    new QuestStepDefinition { stepId = "Q6_S7", summary = "Dùng chiêu nhập môn phá Bù Nhìn ở Thanh Trúc Viện", objectiveKind = QuestObjectiveKind.Kill, targetId = "arena-0", targetMapId = "ThanhTrucVien", requiresIntroSkill = true, requiredCount = 3 },
                    new QuestStepDefinition { stepId = "Q6_S8", summary = "Dùng chiêu nhập môn hạ Sương Lang ở Sương Hoa Nguyên", objectiveKind = QuestObjectiveKind.Kill, targetId = "arena-178", targetMapId = "SuongHoaNguyen", requiresIntroSkill = true, requiredCount = 6 }
                },
                reward = new QuestRewardDefinition
                {
                    catchUpTargetLevel = 7,
                    itemIds = new[] { "pot_mp_1" },
                    itemQuantities = new[] { 1 },
                    unlocksAreaIds = new[] { "TrucAnhLam" }
                }
            },
            new QuestDefinition
            {
                id = "Q7",
                order = 7,
                title = "Tinh Luyện Sơ Thành",
                description = "Nhận Thanh Phong Giới và Huyền Tinh Thạch từ Bách Luyện, rèn nhẫn lên +1, đeo vào người rồi phục mệnh.",
                giverNpcId = "BachLuyen",
                turnInNpcId = "BachLuyen",
                requiredLevel = 7,
                prerequisiteQuestIds = new[] { "Q6" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q7_S1", summary = "Tại Vân Khê Thôn cường hóa Thanh Phong Giới lên +1", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "EnhanceRingPlus1", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q7_S2", summary = "Trang bị Thanh Phong Giới vào ô nhẫn", objectiveKind = QuestObjectiveKind.Equip, targetId = "ring_1_thanh_phong", targetMapId = "VanKheThon" }
                },
                reward = new QuestRewardDefinition { exp = 83, catchUpTargetLevel = 8, itemIds = new[] { "pot_hp_1", "pot_mp_1" }, itemQuantities = new[] { 6, 3 } }
            },
            new QuestDefinition
            {
                id = "Q8",
                order = 8,
                title = "Trúc Lâm Dị Biến",
                description = "Tiến sâu vào Trúc Ảnh Lâm thu 5 Dấu Trọc Khí từ Trúc Giáp Thú, sau đó trảm 1 Trúc Giáp Thú Linh Biến đang bạo tẩu.",
                giverNpcId = QuestDefinition.ClassMentorNpcId,
                turnInNpcId = QuestDefinition.ClassMentorNpcId,
                requiredLevel = 8,
                prerequisiteQuestIds = new[] { "Q7" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q8_S1", summary = "Đến Trúc Ảnh Lâm thu 5 Dấu Trọc Khí từ Trúc Giáp Thú", objectiveKind = QuestObjectiveKind.Collect, targetId = "q_dau_troc_khi", dropMobId = "arena-131", dropChance = .35f, requiredCount = 5, targetMapId = "TrucAnhLam", consumesItemId = "q_dau_troc_khi", consumesItemQuantity = 5 },
                    new QuestStepDefinition { stepId = "Q8_S2", summary = "Tại Trúc Ảnh Lâm hạ 1 Trúc Giáp Thú Linh Biến", objectiveKind = QuestObjectiveKind.Kill, targetId = "arena-131", requiresLinhBien = true, requiredCount = 1, targetMapId = "TrucAnhLam" }
                },
                reward = new QuestRewardDefinition
                {
                    exp = 108,
                    catchUpTargetLevel = 13,
                    itemIds = new[] { "mat_huyen_tinh_thach", "arm_2_xich_diem", "pot_hp_2", "pot_mp_2" },
                    itemQuantities = new[] { 2, 1, 6, 4 },
                    classRewardSwordItemId = "wpn_kiem_2_tran_ma",
                    classRewardBowItemId = "wpn_cung_2_pha_van",
                    classRewardManualSwordItemId = "man_phan_viem_kiem_pho",
                    classRewardManualBowItemId = "man_tam_tinh_cung_pho",
                    unlocksAreaIds = new[] { "BachVanNhai", "XichNhamCoc" }
                }
            },
            new QuestDefinition
            {
                id = "Q9",
                order = 9,
                title = "Luận Võ Đồng Môn",
                description = "Gặp Hạo Vũ trong thôn, lên đài tỷ thí với đồng môn rồi về báo kết quả. Thắng, thua hay hòa đều tính.",
                giverNpcId = "HaoVu",
                turnInNpcId = "HaoVu",
                requiredLevel = 12,
                prerequisiteQuestIds = new[] { "Q8" },
                isOptional = true,
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q9_S1", summary = "Gặp Hạo Vũ, chọn Tỷ thí luyện tập rồi Lên đài", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "CompletePvpMatch", targetMapId = "LuanVoDai" }
                },
                reward = new QuestRewardDefinition { exp = 270, gold = 200 }
            },
            new QuestDefinition
            {
                id = "Q10",
                order = 10,
                title = "Xích Nham Tặc Ảnh",
                description = "Lên Bạch Vân Nhai rồi sang Xích Nham Cốc truy quét Đoạt Mạch Tặc, thu 3 Vật Chứng Đoạt Mạch ở mỗi nơi để báo Hạo Vũ.",
                giverNpcId = "HaoVu",
                turnInNpcId = "HaoVu",
                requiredLevel = 13,
                prerequisiteQuestIds = new[] { "Q8" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q10_S1", summary = "Thu Vật Chứng từ Đoạt Mạch Tặc ở Bạch Vân Nhai", objectiveKind = QuestObjectiveKind.Collect, targetId = "q_vat_chung_doat_mach", targetMapId = "BachVanNhai", requiredCount = 3, dropMobId = "arena-222", dropChance = .4f },
                    new QuestStepDefinition { stepId = "Q10_S2", summary = "Theo dấu Đoạt Mạch Tặc, thu Vật Chứng ở Xích Nham Cốc", objectiveKind = QuestObjectiveKind.Collect, targetId = "q_vat_chung_doat_mach", targetMapId = "XichNhamCoc", requiredCount = 3, dropMobId = "arena-222", dropChance = .4f, consumesItemId = "q_vat_chung_doat_mach", consumesItemQuantity = 6 }
                },
                reward = new QuestRewardDefinition
                {
                    exp = 480,
                    catchUpTargetLevel = 15,
                    itemIds = new[] { "mat_huyen_tinh_thach", "pot_hp_2", "pot_mp_2" },
                    itemQuantities = new[] { 3, 4, 2 }
                }
            },
            new QuestDefinition
            {
                id = "Q11",
                order = 11,
                title = "Tái Lập Trấn Ấn",
                description = "Săn Xích Nham Lực Sĩ tại Xích Nham Cốc lấy 6 Nguyên Liệu Cổ Ấn, giao Lâm Bá, nhờ Bách Luyện rèn 3 Mảnh Trấn Ấn rồi đặt tại 3 cấm điểm để mở thẳng đường vào Cổ Ấn Cấm Địa.",
                giverNpcId = "BachLuyen",
                turnInNpcId = "BachLuyen",
                requiredLevel = 15,
                prerequisiteQuestIds = new[] { "Q10" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q11_S1", summary = "Đến Xích Nham Cốc đoạt 6 Nguyên Liệu Cổ Ấn từ Xích Nham Lực Sĩ", objectiveKind = QuestObjectiveKind.Collect, targetId = "q_nguyen_lieu_co_an", dropMobId = "arena-203", dropChance = .35f, requiredCount = 6, targetMapId = "XichNhamCoc", consumesItemId = "q_nguyen_lieu_co_an", consumesItemQuantity = 6 },
                    new QuestStepDefinition { stepId = "Q11_S2", summary = "Về Vân Khê Thôn trình Nguyên Liệu Cổ Ấn cho Lâm Bá", objectiveKind = QuestObjectiveKind.Talk, targetId = "LamBa", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q11_S3", summary = "Nhờ Bách Luyện rèn phục hồi 3 Mảnh Trấn Ấn", objectiveKind = QuestObjectiveKind.Talk, targetId = "BachLuyen", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q11_S4", summary = "Đến Trúc Ảnh Lâm đặt Mảnh Trấn Ấn thứ nhất", objectiveKind = QuestObjectiveKind.Interact, targetId = "SealPlacement_1", targetMapId = "TrucAnhLam", consumesItemId = "q_manh_tran_an_1", consumesItemQuantity = 1 },
                    new QuestStepDefinition { stepId = "Q11_S5", summary = "Đến Bạch Vân Nhai đặt Mảnh Trấn Ấn thứ hai", objectiveKind = QuestObjectiveKind.Interact, targetId = "SealPlacement_2", targetMapId = "BachVanNhai", consumesItemId = "q_manh_tran_an_2", consumesItemQuantity = 1 },
                    new QuestStepDefinition { stepId = "Q11_S6", summary = "Đến Xích Nham Cốc đặt Mảnh Trấn Ấn thứ ba", objectiveKind = QuestObjectiveKind.Interact, targetId = "SealPlacement_3", targetMapId = "XichNhamCoc", consumesItemId = "q_manh_tran_an_3", consumesItemQuantity = 1 }
                },
                reward = new QuestRewardDefinition
                {
                    exp = 670,
                    catchUpTargetLevel = 17,
                    itemIds = new[] { "pot_hp_3", "pot_mp_3" },
                    itemQuantities = new[] { 6, 4 },
                    classRewardSwordItemId = "wpn_kiem_3_huyen_diem",
                    classRewardBowItemId = "wpn_cung_3_tru_ta",
                    classRewardManualSwordItemId = "man_thien_cuong_kiem_quyet",
                    classRewardManualBowItemId = "man_huyen_bang_tien_quyet",
                    unlocksAreaIds = new[] { "CoAnCamDia" }
                }
            },
            new QuestDefinition
            {
                id = "Q12",
                order = 12,
                title = "Cổ Ấn Trấn Hồn",
                description = "Tiến thẳng vào Cổ Ấn Cấm Địa, men theo các tầng đá hạ 10 Cổ Ấn Đao Vệ rồi xuống đáy hang dung nham trấn áp Thủ Lĩnh Huyền Nham Cự Thú.",
                giverNpcId = "LamBa",
                turnInNpcId = "LamBa",
                requiredLevel = 17,
                prerequisiteQuestIds = new[] { "Q11" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q12_S1", summary = "Tiến vào Cổ Ấn Cấm Địa", objectiveKind = QuestObjectiveKind.EnterArea, targetId = "CoAnCamDia", targetMapId = "CoAnCamDia" },
                    new QuestStepDefinition { stepId = "Q12_S2", summary = "Tại Cổ Ấn Cấm Địa hạ 10 Cổ Ấn Đao Vệ", objectiveKind = QuestObjectiveKind.Kill, targetId = "arena-218", requiredCount = 10, targetMapId = "CoAnCamDia" },
                    new QuestStepDefinition { stepId = "Q12_S3", summary = "Tại Cổ Ấn Cấm Địa đánh bại Huyền Nham Cự Thú", objectiveKind = QuestObjectiveKind.Kill, targetId = "arena-141", requiredCount = 1, targetMapId = "CoAnCamDia" }
                },
                reward = new QuestRewardDefinition { exp = 0, gold = 1000 }
            }
        };

        private static readonly Dictionary<string, QuestDefinition> ById = BuildIndex();

        private static Dictionary<string, QuestDefinition> BuildIndex()
        {
            var dict = new Dictionary<string, QuestDefinition>(All.Length);
            for (int i = 0; i < All.Length; i++)
                dict[All[i].id] = All[i];
            return dict;
        }

        public static QuestDefinition Get(string questId)
            => !string.IsNullOrEmpty(questId) && ById.TryGetValue(questId, out var def) ? def : null;
    }
}

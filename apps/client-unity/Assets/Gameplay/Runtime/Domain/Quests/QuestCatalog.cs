using System.Collections.Generic;

namespace HuyenLo.Gameplay.Domain
{
    /// <summary>
    /// Canonical data-driven Q1-Q12 quest definitions derived from docs/01-design/quests-and-narrative.md.
    /// </summary>
    public static class QuestCatalog
    {
        public static readonly QuestDefinition[] All =
        {
            new QuestDefinition
            {
                id = "Q1",
                order = 1,
                title = "Sơ Nhập Vân Khê",
                description = "Gặp Yên Thảo, Bách Luyện, Mộc An, quan sát lối ra làng rồi báo Lâm Bá.",
                giverNpcId = "LamBa",
                turnInNpcId = "LamBa",
                requiredLevel = 1,
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q1_S1", summary = "Nói chuyện với Yên Thảo tại khu dược", objectiveKind = QuestObjectiveKind.Talk, targetId = "YenThao", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q1_S2", summary = "Nói chuyện với Bách Luyện tại lò rèn", objectiveKind = QuestObjectiveKind.Talk, targetId = "BachLuyen", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q1_S3", summary = "Nói chuyện với Mộc An tại nhà kho/nghỉ", objectiveKind = QuestObjectiveKind.Talk, targetId = "MocAn", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q1_S4", summary = "Quan sát lối đi ra/về làng", objectiveKind = QuestObjectiveKind.EnterArea, targetId = "VK_VillageExit", targetMapId = "VanKheThon" }
                },
                reward = new QuestRewardDefinition { catchUpTargetLevel = 2, gold = 50 }
            },
            new QuestDefinition
            {
                id = "Q2",
                order = 2,
                title = "Sơ Luyện Thân Pháp",
                description = "Qua Thanh Trúc Viện lấy Vải Bọc Chuôi tại giá vật dụng mang về cho Lâm Bá.",
                giverNpcId = "LamBa",
                turnInNpcId = "LamBa",
                requiredLevel = 2,
                prerequisiteQuestIds = new[] { "Q1" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q2_S1", summary = "Kiểm tra giá vật dụng tại Thanh Trúc Viện", objectiveKind = QuestObjectiveKind.Interact, targetId = "HV_Q2_SupplyRack", targetMapId = "ThanhTrucVien", grantsItemId = "q_vai_boc_chuoi", grantsItemQuantity = 1 },
                    new QuestStepDefinition { stepId = "Q2_S2", summary = "Nhặt Vải Bọc Chuôi", objectiveKind = QuestObjectiveKind.Collect, targetId = "q_vai_boc_chuoi", targetMapId = "ThanhTrucVien", consumesItemId = "q_vai_boc_chuoi", consumesItemQuantity = 1 }
                },
                reward = new QuestRewardDefinition { catchUpTargetLevel = 3, gold = 75 }
            },
            new QuestDefinition
            {
                id = "Q3",
                order = 3,
                title = "Sơ Thức Kiếm Phong",
                description = "Nhận và mặc Khuyết Nhận Kiếm, hạ 4 Bù Nhìn ở sân tập rồi báo Bách Luyện.",
                giverNpcId = "BachLuyen",
                turnInNpcId = "BachLuyen",
                requiredLevel = 3,
                prerequisiteQuestIds = new[] { "Q2" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q3_S1", summary = "Trang bị Khuyết Nhận Kiếm", objectiveKind = QuestObjectiveKind.Equip, targetId = "wpn_khuyet_nhan_kiem", targetMapId = "VanKheThon", grantsItemId = "wpn_khuyet_nhan_kiem", grantsItemQuantity = 1 },
                    new QuestStepDefinition { stepId = "Q3_S2", summary = "Hạ 4 Bù Nhìn tại sân tập", objectiveKind = QuestObjectiveKind.Kill, targetId = "arena-0", requiredCount = 4, targetMapId = "ThanhTrucVien" }
                },
                reward = new QuestRewardDefinition { exp = 0 }
            },
            new QuestDefinition
            {
                id = "Q4",
                order = 4,
                title = "Trừ Yêu Luyện Kiếm",
                description = "Hạ 5 Nấm Yêu, mặc Hắc Giáp và bán mẫu Nấm Sương cho Bách Luyện.",
                giverNpcId = "BachLuyen",
                turnInNpcId = "BachLuyen",
                requiredLevel = 3,
                prerequisiteQuestIds = new[] { "Q3" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q4_S1", summary = "Hạ 5 Nấm Yêu", objectiveKind = QuestObjectiveKind.Kill, targetId = "arena-53", requiredCount = 5, targetMapId = "SuongHoaNguyen", grantsItemId = "arm_1_hac_giap", grantsItemQuantity = 1 },
                    new QuestStepDefinition { stepId = "Q4_S2", summary = "Mặc Hắc Giáp", objectiveKind = QuestObjectiveKind.Equip, targetId = "arm_1_hac_giap", targetMapId = "SuongHoaNguyen" },
                    new QuestStepDefinition { stepId = "Q4_S3", summary = "Bán mẫu Nấm Sương cho Bách Luyện", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "SellQ4Sample", targetMapId = "VanKheThon", consumesItemId = "mat_nam_suong", consumesItemQuantity = 1 }
                },
                reward = new QuestRewardDefinition { catchUpTargetLevel = 4 }
            },
            new QuestDefinition
            {
                id = "Q5",
                order = 5,
                title = "Hành Trang Xuất Sơn",
                description = "Ăn thức ăn chuẩn bị rồi hạ 8 Sương Lang ngoài làng và báo Yên Thảo.",
                giverNpcId = "YenThao",
                turnInNpcId = "YenThao",
                requiredLevel = 4,
                prerequisiteQuestIds = new[] { "Q4" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q5_S1", summary = "Ăn thức ăn trước khi xuất sơn", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "UseFood", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q5_S2", summary = "Hạ 8 Sương Lang", objectiveKind = QuestObjectiveKind.Kill, targetId = "arena-178", requiredCount = 8, targetMapId = "SuongHoaNguyen" }
                },
                reward = new QuestRewardDefinition { catchUpTargetLevel = 5 }
            },
            new QuestDefinition
            {
                id = "Q6",
                order = 6,
                title = "Bái Sư Nhập Môn",
                description = "Gặp cả Phong Du và Diệp Lam tại Thanh Trúc Viện, chọn phái và hoàn tất nhập môn.",
                giverNpcId = "LamBa",
                turnInNpcId = QuestDefinition.ClassMentorNpcId,
                requiredLevel = 5,
                prerequisiteQuestIds = new[] { "Q5" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q6_S1", summary = "Gặp Phong Du tìm hiểu Kiếm phái", objectiveKind = QuestObjectiveKind.Talk, targetId = "PhongDu", targetMapId = "ThanhTrucVien" },
                    new QuestStepDefinition { stepId = "Q6_S2", summary = "Gặp Diệp Lam tìm hiểu Cung phái", objectiveKind = QuestObjectiveKind.Talk, targetId = "DiepLam", targetMapId = "ThanhTrucVien" },
                    new QuestStepDefinition { stepId = "Q6_S3", summary = "Chọn phái nhập môn (tháo Khuyết Nhận Kiếm)", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "ChooseClass", targetMapId = "ThanhTrucVien", grantsItemId = "pot_mp_1", grantsItemQuantity = 1 },
                    new QuestStepDefinition { stepId = "Q6_S4", summary = "Trang bị vũ khí bậc I và học bí kíp", objectiveKind = QuestObjectiveKind.Equip, targetId = "ClassWeapon1", targetMapId = "ThanhTrucVien" },
                    new QuestStepDefinition { stepId = "Q6_S5", summary = "Phân bổ ít nhất 1 điểm thuộc tính", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "AllocateAttribute", targetMapId = "ThanhTrucVien" },
                    new QuestStepDefinition { stepId = "Q6_S6", summary = "Thi triển chiêu nhập môn tại sân tập", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "CastIntroSkill", targetMapId = "ThanhTrucVien" }
                },
                reward = new QuestRewardDefinition
                {
                    exp = 0,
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
                description = "Cường hóa nhẫn bậc I lên +1, trang bị nhẫn rồi báo Bách Luyện.",
                giverNpcId = "BachLuyen",
                turnInNpcId = "BachLuyen",
                requiredLevel = 7,
                prerequisiteQuestIds = new[] { "Q6" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q7_S1", summary = "Cường hóa nhẫn bậc I lên +1", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "EnhanceRingPlus1", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q7_S2", summary = "Trang bị nhẫn bậc I", objectiveKind = QuestObjectiveKind.Equip, targetId = "ring_1_thanh_phong", targetMapId = "VanKheThon" }
                },
                reward = new QuestRewardDefinition { exp = 83 }
            },
            new QuestDefinition
            {
                id = "Q8",
                order = 8,
                title = "Trúc Lâm Dị Biến",
                description = "Thu thập 2 Dấu Trọc Khí từ Trúc Giáp Thú, rồi hạ 1 Trúc Giáp Thú Linh Biến.",
                giverNpcId = "LamBa",
                turnInNpcId = "LamBa",
                requiredLevel = 8,
                prerequisiteQuestIds = new[] { "Q7" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q8_S1", summary = "Thu thập 2 Dấu Trọc Khí từ Trúc Giáp Thú", objectiveKind = QuestObjectiveKind.Collect, targetId = "q_dau_troc_khi", requiredCount = 2, targetMapId = "TrucAnhLam", consumesItemId = "q_dau_troc_khi", consumesItemQuantity = 2 },
                    new QuestStepDefinition { stepId = "Q8_S2", summary = "Hạ 1 Trúc Giáp Thú Linh Biến", objectiveKind = QuestObjectiveKind.Kill, targetId = "arena-131", requiresLinhBien = true, requiredCount = 1, targetMapId = "TrucAnhLam" }
                },
                reward = new QuestRewardDefinition
                {
                    exp = 108,
                    itemIds = new[] { "mat_huyen_tinh_thach" },
                    itemQuantities = new[] { 2 },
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
                description = "Nhiệm vụ tùy chọn: tỷ thí 1v1 cùng đồng môn tại Luận Võ Đài rồi báo Hạo Vũ.",
                giverNpcId = "HaoVu",
                turnInNpcId = "HaoVu",
                requiredLevel = 12,
                prerequisiteQuestIds = new[] { "Q8" },
                isOptional = true,
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q9_S1", summary = "Hoàn thành 1 trận Luận Võ 1v1", objectiveKind = QuestObjectiveKind.TriggerAction, targetId = "CompletePvpMatch", targetMapId = "LuanVoDai" }
                },
                reward = new QuestRewardDefinition { exp = 270, gold = 200 }
            },
            new QuestDefinition
            {
                id = "Q10",
                order = 10,
                title = "Xích Nham Tặc Ảnh",
                description = "Thu thập 3 Vật Chứng từ Đoạt Mạch Tặc tại Bạch Vân Nhai hoặc Xích Nham Cốc.",
                giverNpcId = "LamBa",
                turnInNpcId = "LamBa",
                requiredLevel = 15,
                prerequisiteQuestIds = new[] { "Q8" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q10_S1", summary = "Thu thập 3 Vật Chứng Đoạt Mạch", objectiveKind = QuestObjectiveKind.Collect, targetId = "q_vat_chung_doat_mach", requiredCount = 3, targetMapId = "XichNhamCoc", consumesItemId = "q_vat_chung_doat_mach", consumesItemQuantity = 3 }
                },
                reward = new QuestRewardDefinition
                {
                    exp = 480,
                    itemIds = new[] { "mat_huyen_tinh_thach" },
                    itemQuantities = new[] { 3 }
                }
            },
            new QuestDefinition
            {
                id = "Q11",
                order = 11,
                title = "Tái Lập Trấn Ấn",
                description = "Lấy nguyên liệu từ Xích Nham Lực Sĩ, nhờ Bách Luyện phục hồi 3 mảnh ấn và đặt tại 3 điểm trấn ấn.",
                giverNpcId = "LamBa",
                turnInNpcId = "LamBa",
                requiredLevel = 15,
                prerequisiteQuestIds = new[] { "Q10" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q11_S1", summary = "Thu thập nguyên liệu cổ ấn từ Xích Nham Lực Sĩ", objectiveKind = QuestObjectiveKind.Collect, targetId = "q_nguyen_lieu_co_an", requiredCount = 1, targetMapId = "XichNhamCoc", consumesItemId = "q_nguyen_lieu_co_an", consumesItemQuantity = 1 },
                    new QuestStepDefinition { stepId = "Q11_S2", summary = "Báo tin cho Lâm Bá", objectiveKind = QuestObjectiveKind.Talk, targetId = "LamBa", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q11_S3", summary = "Nhờ Bách Luyện phục hồi 3 mảnh ấn", objectiveKind = QuestObjectiveKind.Talk, targetId = "BachLuyen", targetMapId = "VanKheThon" },
                    new QuestStepDefinition { stepId = "Q11_S4", summary = "Đặt mảnh ấn thứ nhất", objectiveKind = QuestObjectiveKind.Interact, targetId = "SealPlacement_1", targetMapId = "TrucAnhLam" },
                    new QuestStepDefinition { stepId = "Q11_S5", summary = "Đặt mảnh ấn thứ hai", objectiveKind = QuestObjectiveKind.Interact, targetId = "SealPlacement_2", targetMapId = "BachVanNhai" },
                    new QuestStepDefinition { stepId = "Q11_S6", summary = "Đặt mảnh ấn thứ ba", objectiveKind = QuestObjectiveKind.Interact, targetId = "SealPlacement_3", targetMapId = "XichNhamCoc" }
                },
                reward = new QuestRewardDefinition
                {
                    exp = 670,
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
                description = "Tiến vào Cổ Ấn Cấm Địa, hạ 10 Cổ Ấn Đao Vệ và đánh bại Huyền Nham Cự Thú.",
                giverNpcId = "LamBa",
                turnInNpcId = "LamBa",
                requiredLevel = 20,
                prerequisiteQuestIds = new[] { "Q11" },
                steps = new[]
                {
                    new QuestStepDefinition { stepId = "Q12_S1", summary = "Tiến vào Cổ Ấn Cấm Địa", objectiveKind = QuestObjectiveKind.EnterArea, targetId = "CoAnCamDia", targetMapId = "CoAnCamDia" },
                    new QuestStepDefinition { stepId = "Q12_S2", summary = "Hạ 10 Cổ Ấn Đao Vệ", objectiveKind = QuestObjectiveKind.Kill, targetId = "arena-218", requiredCount = 10, targetMapId = "CoAnCamDia" },
                    new QuestStepDefinition { stepId = "Q12_S3", summary = "Đánh bại Huyền Nham Cự Thú", objectiveKind = QuestObjectiveKind.Kill, targetId = "arena-141", requiredCount = 1, targetMapId = "CoAnCamDia" }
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

# Huyền Lộ Online · Tổng kết ONL-01 đến ONL-10

**Ngày đánh giá 16/12/2026** · Mốc gốc `a0ae788` trên `main` sau PR #20. ONL-10 được đánh giá riêng trên nhánh `codex/onl-10-compose-demo`.

## Người chơi làm được gì?

Người chơi có thể tạo nhân vật, gặp nhau trong làng, đi đến vùng khác, cùng đánh quái và Boss, tranh đồ rơi, mua bán và nâng trang bị. Nhiệm vụ, chọn phái và tiến trình gắn với từng nhân vật. Hai người có thể vào đài tỷ thí cược Vàng trong lúc người khác tiếp tục chơi bên ngoài. Khi gián đoạn mạng, kết quả phụ thuộc vào trạng thái phiên và trận đấu.

## Mười gói công việc

| Gói và mã nguồn | Kết quả chính | Điểm cần kiểm tra khi review |
| --- | --- | --- |
| [ONL-01 · #12](https://github.com/nrin31266/rpg-online/pull/12) | ASP.NET Core 8 và PostgreSQL 16 quản lý tài khoản, nhân vật, vé và dữ liệu lâu dài. | Mỗi nhân vật chỉ có một phiên được phép ghi. |
| [ONL-02 · #13](https://github.com/nrin31266/rpg-online/pull/13) | Menu Online/Offline, đăng ký, chọn kiểu tóc và nhân vật. | Vé chưa đủ để vào thế giới khi Dedicated chưa chấp nhận. |
| [ONL-03 · #14](https://github.com/nrin31266/rpg-online/pull/14) | Dedicated Linux tải tám vùng, mỗi vùng có thế giới Physics2D riêng. | Chuyển vùng đúng điểm đến, không lẫn va chạm. |
| [ONL-04 · #15](https://github.com/nrin31266/rpg-online/pull/15) | Đồng bộ người cùng vùng, dự đoán di chuyển và hiệu chỉnh theo server. | Nhảy và rơi qua cầu một chiều độc lập giữa hai người. |
| [ONL-05 · #16](https://github.com/nrin31266/rpg-online/pull/16) | Quái, Linh Biến và Boss có chung trạng thái cho cả nhóm. Dedicated xét chiêu, sát thương và đóng góp. | Một lần chết chỉ phát thưởng một lần. |
| [ONL-06 · #17](https://github.com/nrin31266/rpg-online/pull/17) | Nhặt đồ, túi 60 ô, kho 40 ô, NPC, trang bị, cường hóa, chuyển giao và bình hồi phục. | Một món chỉ có một người nhận. So cả ID, số lượng, vị trí và Vàng sau khi đăng nhập lại. |
| [ONL-07 · #18](https://github.com/nrin31266/rpg-online/pull/18) | Nhiệm vụ Q1–Q10 và Q12, quyền nhặt vật phẩm riêng, chọn phái ở Q6 và học kỹ năng. | Kiểm tra cấp lúc chọn phái và chống nhận lại thưởng. |
| [ONL-08 · #19](https://github.com/nrin31266/rpg-online/pull/19) | Chat theo vùng, tỷ thí 1v1, giữ cược, quyết toán và ghi nhận Q9. | Cược 1.000 mỗi bên tạo quỹ 2.000. Người thắng nhận 1.800 và 200 điểm Hành Trình. Phí là 200 Vàng. |
| [ONL-09 · #20](https://github.com/nrin31266/rpg-online/pull/20) | Nối lại phiên trong 15 giây, xử lý kiệt sức, từ chối phiên cũ và đối soát cược bị bỏ dở. | Mất kết nối khi trận đã bắt đầu áp dụng luật xử thua riêng. Tránh cộng lại phần thưởng khi mất phản hồi. |
| [ONL-10 · Đóng gói](../00-development/setup.md#demo-compose) | Build Client Linux và Windows x64, Dedicated Linux và bản QA riêng. Compose điều phối DB, API và Dedicated. | Chờ cả ba dịch vụ sẵn sàng. Dùng bốn tiến trình game và so DB sau khi dựng lại. |

## Cách đọc kết quả

Client và Dedicated dùng cùng dự án Unity 6000.5.9f1, FishNet 4.7.5 qua Tugboat UDP. Client gửi ý định. Dedicated quyết định kết quả thời gian thực. Backend ghi giao dịch trong PostgreSQL. Offline vẫn chạy độc lập từ cùng định nghĩa gameplay.

Bảng trên tóm tắt chức năng theo mã nguồn từng PR. Bằng chứng chạy lại được ghi riêng dưới đây. Xem [hợp đồng lưu trữ](../02-technical/online-and-persistence.md), [tiến độ](online-handoff-and-backlog.md#online-progress) và [kịch bản demo gốc](online-handoff-and-backlog.md#demo-four).

## Kiểm chứng trên nhánh ONL-10

| Phạm vi | Đã chạy | Kết quả quan sát |
| --- | --- | --- |
| Build | Unity 6000.5.9f1 (`b57deb96f08d`), cùng mã nguồn | Bốn build thành công. Client Linux phát hành, bản QA Linux, Dedicated Linux và Client Windows x64. Đã kiểm tra tệp PE32+ của Windows, chưa chạy trên Windows. |
| Khởi động | `docker compose up -d` sau khi build, trên Docker Desktop Linux | PostgreSQL, Backend và Dedicated đều healthy. Dedicated báo đủ 8 vùng và phục hồi đồ rơi. DB thử dùng cổng 15443, API 15100, game 17800/UDP. |
| Backend | 14 ca tích hợp .NET 8 trên PostgreSQL thật | 14/14 qua, gồm cả gửi trùng giao dịch, hai yêu cầu đồng thời, cấp vé, thu hồi phiên cũ, hồi sinh và đối soát tiền cược. |
| Hồi quy Unity | EditMode và PlayMode chọn theo phạm vi | 50/50 và 36/36 qua, gồm tạo nhân vật Offline, Kiếm, Cung, đổi vùng, túi đồ, Boss và đấu tập. |
| Kết nối | `check_online_recovery.py`, bốn tiến trình Linux QA | Mất UDP 5 giây và 13,5 giây nối lại được. Khi mất mạng 21 giây, thời gian chờ nối lại đã hết. Nhân vật kiệt sức vẫn giữ HP bằng 0, dùng phù đúng một lần. PvP đang đấu xử thua, tổng Vàng hai bên còn 29.800 sau phí. |
| Mất phản hồi giao dịch | Chặn đồng thời ba phản hồi trả Q9 và tranh nhặt, sau đó gửi lại | Vàng của bốn nhân vật sau kết nối lại là 16.000, 14.000, 15.000 và 15.000. Hai nhân vật tranh nhặt nhận tổng cộng hai bình từ một chồng, chỉ một phiên bản túi tăng. Gửi lại không thay đổi số dư và vật phẩm. |
| Kinh tế | `check_online_economy.py` qua ba bước chuẩn bị, chạy và xác minh | Hai chồng đồ bị tranh nhặt, gồm một ca có mất gói. Kho, túi đầy, cộng dồn, bán, chuyển giao, cường hóa và đổi ngoại hình qua kiểm tra. Đăng nhập lại sáu nhân vật sau restart khớp Vàng, phiên bản và 139 ID vật phẩm riêng biệt. |
| Nhiệm vụ | `check_online_quests.py` và `check_online_quest_saves.py` | Hai nhân vật mới làm Q1–Q2. Dùng các mốc chuẩn bị cho các ca tiếp theo, gồm Q6 ở cấp 5 và 9, Q9 tùy chọn và nhận thưởng Q12 một lần. Có bản ghi của cả 11 nhiệm vụ P0 sau khi dựng lại. |
| Di chuyển và chiến đấu | `check_online_players.py --network` và `check_online_combat.py` | Hội tụ vị trí ở 50, 100 và 200 ms, mất gói đến 5%. Server từ chối chiêu ngoài tầm, chưa học và sai phiên. Hai người đánh cùng một quái chỉ nhận một lần thưởng. |
| Dựng lại stack | `docker compose down`, `docker compose up -d` và [truy vấn so sánh](../../tools/online_demo_snapshot.sql) | Cả 9 nhóm có SHA-256 trùng trước và sau. Lần đo gồm 110 nhân vật, 852 vật phẩm, 542 bản ghi nhiệm vụ, 236 biên nhận và 5 trận đã kết thúc. |

### Bốn cửa sổ trong cùng một thế giới

| Chặng | Kết quả |
| --- | --- |
| Vân Khê | Bốn nhân vật mới thấy ba người còn lại, xem thông tin và nhận chat. Một người rơi xuống dưới cầu trong khi người kia đứng trên mặt cầu. Hai người sang Sương Hoa, chat giữa hai vùng tách biệt. |
| Cổ Ấn | Bốn Cung cấp 20 cùng đánh Huyền Nham Cự Thú từ 32.000 HP đến 0. Có trạng thái Cuồng Mạch. Cả bốn nhận 500 điểm Hành Trình mỗi người. Tiếp tục đánh quái thường với lựa chọn ưu tiên Linh Biến bật rồi tắt. |
| Kinh tế | Một chồng hai bình chỉ có một người nhận. Hai bình mua ở shop tốn 160 Vàng. ID kiếm 814 vẫn giữ nguyên khi nâng lên +4. Client bên cạnh thấy đổi giáp và HP tối đa thay đổi từ 454 lên 461 khi trang bị lại kiếm sau cường hóa. |
| Nhập phái và nối lại | Nhân vật chọn Kiếm ở cấp 5, học kỹ năng, đăng xuất rồi vào lại vẫn giữ cấp chọn phái, Vàng và vật phẩm. Một Client khác nối lại sau 5 giây mất phản hồi UDP với cùng phiên bản túi, Vàng và ID đồ. |
| Tỷ thí | Cặp đấu chuẩn bị 10 giây, không gây sát thương trong lúc chờ. Hai Client còn lại vẫn dùng chiêu ở Sương Hoa. Sau trận, hai bên tự về Vân Khê với HP/MP ban đầu 100/50. Từ 15.000 Vàng mỗi bên, người thắng có 15.800 và thêm 200 điểm Hành Trình, người thua có 14.000. |

### Phạm vi của các phép thử

- Bốn cửa sổ là bốn tiến trình Unity QA thật trên một máy Linux, X11 ảo 1600×900. Điều khiển QA gửi thao tác cho Client, các quyết định vẫn đi qua Dedicated và Backend. Chặng gặp mặt dùng tài khoản mới qua API. Các chặng sau dùng nhân vật riêng đã đạt mốc cần thiết. Thời gian demo không phải thời gian tăng cấp từ đầu. Số liệu trong bảng lấy từ các lượt kiểm thử đã đối chiếu với DB, có chạy lại chặng Q6 và tỷ thí.
- Trong lượt chạy liên tiếp, hai nhân vật cần hỗ trợ lùi và nhảy ở bậc thềm trước lò rèn. Công cụ QA sau đó được chỉnh để đi qua tầng trên. Kiểm tra lại riêng đường đi bằng Client Linux thành công 3/3 lần. Không thay đổi va chạm hay vị trí NPC.
- [Phạm vi đã chốt](online-handoff-and-backlog.md#demo-scope) dành Q11 và Na Di Phù cho P1. Các ca Online kiểm tra Q1–Q10 và Q12. Chưa kiểm chứng chơi liên tục trên bốn máy vật lý, trên mạng ngoài hoặc Windows. Không dùng dữ liệu thử làm căn cứ cam kết tải production.
- Trên máy 16 GB RAM, chạy bốn cửa sổ cùng lúc với Editor khiến máy thiếu bộ nhớ và Client quá hạn khởi động. Đóng Editor, mở lần lượt bốn cửa sổ và chạy lại với bộ build hoàn tất. Đây là lý do hướng dẫn chạy tách build khỏi demo. Phép kiểm tra DB so sánh số dòng và SHA-256 theo nhóm dữ liệu khi đã thoát game. Phạm vi không bao gồm vé phiên hay đồ rơi chưa nhặt có thể hết hạn.
- Cảnh báo hiển thị đã có từ trước trong CombatHud. Font BeVietnamPro-Bold SDF thiếu ký tự U+25BC nên dấu tam giác trên mục tiêu có thể không hiện. Chưa thay font hoặc sửa HUD trong gói đóng gói này.

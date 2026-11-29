# Đối chiếu mã NSO local — 2026-11-30

Đã đọc trực tiếp bytecode bằng `javap -c -p` từ `research/NSO_Local_148_TB2.jar`, cùng Java server local. Đây là client sửa MIDlet1.4.8/server NSOACE, không chứng minh parity Teamobi hoặc bản PC. Không chép code Java vào Unity; chỉ thích nghi dữ liệu hình và lifecycle.

| Nguồn/method | Quan sát | Áp vào sân thử |
| --- | --- | --- |
| `nameGH.startApp` → `nameBA.run`, `nameGM._cinitclone` | Vòng lặp chạy update/paint rồi ngủ phần còn lại của `nameGM.g`; mặc định40ms, có thể đổi cấu hình | Đọc thêm `nameCX.a()` gọi repaint/serviceRepaints và menu SPGame0–99.40ms là mặc định JAR mod; sân thử dùng100ms khớp toàn bộ GIF đã chọn theo feedback, chưa chứng minh client live |
| `nameBK.a(nameEV,int)` | Kiểm thời gian CD của skill trước khi bắt đầu; start ghi timestamp, trừ MP; `b(nameEV,int)` reset pose index/channels | Chặn khi CD chưa sẵn sàng; CD xong có thể thay action đang phát như nhánh nguồn. Selection không tự thay cast đã nhận; không giả đã làm MP/combat production |
| `nameER.a(int,int,nameGE)` / kiểm ready | CD dựa trên elapsed realtime riêng từng skill; mask chữ nhật thu dần theo tỷ lệ elapsed/CD | Mask/countdown trên từng icon, start một lần; đổi selection không xoá CD. CD dùng rank tối đa trong SQL NSO local: paint0/1/46/64/17/61/67 lần lượt500/300/300/300/500/350/350ms; ID/point/hash tại [timing-source](timing-source.json) |
| `nameBK.a():nameES[]` | `aU==0` chọn Stand, còn lại Fly; không có fallback Fly trong nhánh này | Chặn mẫu thiếu Fly thay vì tự sinh pose |
| `nameBK.a(nameGE)` | Pose lấy tại index `aK`; effect channels0/1/2 có index/offset riêng, index tăng theo paint; nameCS có painter riêng | Giữ sorting channel riêng; atlas không bake nhân vật. Khi hết pose thì trả locomotion, không giữ stance đến khi impact tan |
| `nameBK.r` | Khi không còn projectile và pose đã hết thì xoá action/channels; đòn không tên dispatch tại `length-length/3` | Cắt attached source-VFX/weapon ở cuối pose; không phát phần effect tail cũ vốn được thêm cho GIF review |
| `nameCS.a()` | Đọc target hiện tại; aim tại footY−height/4, chuyển động fixed-point, dispatch khi vào bounds hoặc timeout; `nameAH` là impact riêng | Dummy fixture đứng cố định theo vị trí/facing lúc phát; projectile/impact không đi theo caster. Theo feedback dùng giữa thân mục tiêu thay lower-quarter; giữ fixed-point và kiểm lệch trục tối đa4px nguồn xuất, terminal sai lệch≤2px và không đổi variant gây méo. Không coi hình bay tới là damage callback |
| `nameAH.a()` / target paint | Trả image theo effect index; impact có tuổi riêng, đặt ở target; không phải một phần của body pose | Impact tiếp tục hết sequence trong world, actor trở về di chuyển; không gây stun/damage hoặc restart cast |
| Server `Skill.isCooldown`, `Char.attackAllType` | Server kiểm CD/weapon/target/MP và phát kết quả; bản local còn stamp CD trước một số validation | Không sao chép thứ tự validation có vấn đề đó; rehearsal vẫn không thay luật gameplay Huyền Lộ |

Những gì còn là fixture: một bù nhìn mẫu, quỹ đạo nguồn precomputed; không homing tới mob thật, không damage/evade/status/progression/online. Timing trúng/lock sản phẩm theo Combat owner, không lấy tick nguồn làm combat Huyền Lộ. Thao tác R/F5 chỉ tác động clock rehearsal/CD thử, E giữ combat cơ bản.

Bằng chứng có thể tái lập: exporter kiểm source pose count, impact step và pixel atlas; PlayMode regression kiểm100ms theo GIF, CD/rank NSO local và recast khi ready, selection snapshot, world target không trôi khi caster di chuyển, không tăng cast/hit/HP và Stand/Fly. Mọi code dump/capture tạm nằm trong `artifacts/nso-skill-audit`, không commit.

# Bộ quái đã chọn — thẩm hình và từng động tác

**ĐÃ DUYỆT REFERENCE ngày 2026-11-07:** roster/tên, đầu đạn vàng/dư ảnh và cách trình bày gần/xa của bộ dưới đây đã được người dùng chốt để học tự vẽ và làm art Huyền Lộ. Đây chưa là nghiệm thu artwork tự vẽ hoặc Unity runtime. Giữ mười mẫu nguồn dưới đây theo hướng kiếm hiệp–tiên hiệp, cổ phong Á Đông. Đã bỏ ảnh/preview của các phương án không chọn và bốn loop quái cũ bị trùng chức năng. PNG rời vẫn nằm ngoài `research/` trong [assets/mobs](../../assets/mobs).

![Mười mẫu đã chọn, xếp theo tiến trình](overview.png)

## Danh sách cho game mình

Tên/loài Huyền Lộ đã đồng bộ tại [World](../../../../../docs/01-design/world-and-content.md): bảy normal identities/bảy body rigs, AI profile có thể reuse. Stats, loot, cấp, số spawn và stable IDs giữ nguyên; cả bảy normal nay có đánh xa theo lựa chọn mới. Hai mẫu 141/204 là hai lựa chọn hình cho **cùng một vai trò WorldBoss Lv20**, chưa phải yêu cầu thêm hai encounter.

| Vai trò / cấp | Identity Huyền Lộ hiện tại | Mẫu NSO đã chọn | Slots ảnh → pose ghép | Xem từng động tác / đủ frame |
| --- | --- | --- | ---: | --- |
| Tập đánh | Bù Nhìn | **0 Bù nhìn** | 3 → 3, chỉ 2 hình khác | [GIF sáu ô](0-actions.gif) · [sheet](0-frames.png) |
| Quái thường Lv2 | Nấm Yêu | **53 Nấm độc** | 3 → 3 | [GIF sáu ô](53-actions.gif) · [sheet](53-frames.png) |
| Quái thường Lv4 | Sương Lang | **178 Sói xanh** | 5 → 5 | [GIF sáu ô](178-actions.gif) · [sheet](178-frames.png) |
| Quái thường Lv8 | Trúc Giáp Thú | **131 Giao long tướng**, `boss=0` | 3 → 3 | [GIF sáu ô](131-actions.gif) · [sheet](131-frames.png) |
| Quái bay Lv10 | Huyền Nhãn Phong | **134 Huyền nhãn phong** | 4 → 4 | [GIF sáu ô](134-actions.gif) · [sheet](134-frames.png) |
| Quái thường Lv13 | Đoạt Mạch Tặc | **222 Đầu lĩnh đạo tặc** | 1 atlas → 15 | [GIF sáu ô](222-actions.gif) · [sheet](222-frames.png) |
| Quái thường Lv16 | Xích Nham Lực Sĩ | **203 Đại Lực Sĩ**; thân lực sĩ nặng, giáp/mạch đá đỏ | 1 atlas → 10 | [GIF sáu ô](203-actions.gif) · [sheet](203-frames.png) |
| Quái thường Lv20 | Cổ Ấn Đao Vệ | **218 Tướng giặc** | 1 atlas → 14 | [GIF sáu ô](218-actions.gif) · [sheet](218-frames.png) |
| Boss Lv20, phương án A | Huyền Nham Cự Thú | **141 Hỏa Kỳ Lân**; dáng thú Á Đông, cần thiết kế lại vật liệu/chiêu | 1 atlas → 14 | [GIF sáu ô](141-actions.gif) · [sheet](141-frames.png) |
| Boss Lv20, phương án B | Huyền Nham Cự Thú | **204 U Minh Khuyển**; thú nanh/vai nặng, mapping nguồn còn thiếu | 1 atlas → 9 + 1 mảnh chết tách riêng | [GIF sáu ô](204-actions.gif) · [sheet](204-frames.png) |

**Boss NSO dùng làm quái thường được:** chỉ mượn dáng/pose, chỉnh tỉ lệ ở camera game, giảm lửa/VFX phô trương và chọn đúng một bộ đòn đã được duyệt. Cờ `boss` trong manifest chỉ chọn cách đọc atlas của NSO, không quyết HP/AI/rank Huyền Lộ. Xích Nham Lực Sĩ giữ anatomy lực sĩ với giáp/mạch đá đỏ; không bắt chuyển thành thạch linh thuần khối. Source level96 của131 không áp lên Lv8 Huyền Lộ.

## Cách đọc GIF và sheet

Mỗi GIF là **hai cột × ba hàng**, cùng lúc xem: **Đứng | Đi/bay; Đánh A | Đánh B; Trúng đòn | Chết / Break / candidate**. Nửa đầu hướng gốc, nửa sau lật cả assembly quanh cùng điểm neo. Dấu cộng là gốc tọa độ; không phải bàn chân nào cũng chạm dấu cộng, nhất là quái bay. Giữ canvas chung cho mọi pose, không trim từng frame làm trôi người/chân.

- `source`: chuỗi đọc được từ source. `visual-review`: nhận diện pose đứng qua hình, không chứng minh nhánh AI. `corrected-review`: có sửa trình bày, xem finding bên dưới. `partial-source`: nguồn thiếu frame, chỉ xem phần có thật.
- `presentation-proposal`: ô Hit luân phiên hai ngữ cảnh mỗi24 sample: **Idle/Move → pose phản ứng ngắn → về pha hiện tại**; **đang Attack → flash trên current attack, giữ clock**. Một raster nguồn có thể dùng cho cả phản ứng và chết nhưng lifecycle khác nhau. Không thêm stun/damage/physics knockback. Xem [Art owner](../../../../../docs/03-art/art-and-visual-production.md#mob-visual).
- Normal Death: pose phản ứng/chết **giữ alpha**, bật lên → nảy thềm một lần → văng/rơi khỏi khung; quỹ đạo là review visual, không mô phỏng map/physics NSO. Bù Nhìn chỉ hiện pose Break candidate tại chỗ, còn thiếu strip gãy/rơm. Boss `visual-candidate` chỉ hiện pose/mảnh có thật, không dựng fade hoặc bịa full Death. Nguồn không có động tác riêng để ô trống. Đầu lĩnh đạo tặc có hai Attack giống nhau: ô B dẫn về A.
- Nhịp **100 ms/sample chỉ để thẩm**. Ô đánh thêm đứng trước/sau để nhìn từng lần ra đòn; ô chết reset theo chu kỳ review. Move giữ đúng thứ tự và độ dài hold; chỉ rút cả chu kỳ lặp nguyên vẹn. Không suy timing authority/FPS từ GIF.
- Sheet chứa đủ mọi index, kể cả pose không thuộc chuỗi chạy/đánh; 204 có thêm mảnh corpse với tên riêng, không giả tạo index9. Metadata nguồn và override tách riêng trong [manifest](manifest.json).
- **218, tư thế chém 6/7/8 — sửa để đọc rõ mặt (2026-11-07):** metadata nguồn dùng thân14 có tóc nhưng không ghép mảnh mặt riêng. Bản tham khảo bổ sung đầu10 từ tư thế lấy đà, đặt sau thân và trước chân; áp dụng cả gần/xa và hai hướng. Đầu ở lại thân, chỉ FX17/18/19 chuyển tới mục tiêu. Giữ nguyên atlas và frames nguồn trong manifest; đây là chỉnh hình theo yêu cầu, chưa khẳng định client NSO gốc có cùng lỗi.

## Đã có gì, còn cần vẽ gì?

**State AI ≠ clip ≠ unique body raster ≠ timeline sample ≠ file PNG.** Bộ này giữ **22 PNG nguồn**, biểu diễn **23 slots** (0/1 Bù Nhìn cùng hình) và **81 ô pose** kể cả mảnh corpse tách riêng. Một atlas chứa nhiều mảnh thân/VFX; pose thay offset hoặc lửa không phải anatomy mới. Move 222 có36 samples nhưng6 pose IDs; Attack12 samples nhưng6 IDs. Dải5–8 body rasters trong Art là điểm bắt đầu probe, không là giới hạn bắt buộc.

| ID | Phần dùng để học | Thiếu hoặc cần thiết kế lại cho Huyền Lộ |
| --- | --- | --- |
| 0 | Đứng0; slot1 trùng0; phản ứng/chết2 | Break nứt→gãy→rơm phải đọc khác Hit. Dùng chung ảnh không đồng nghĩa dùng chung gameplay state |
| 53 | Move1,1,0,0; đánh reuse0; phản ứng/chết2 | Thêm windup nén thân và release gần/xa rõ; recovery reuse Idle; thêm key death nếu pose phản ứng + bật/nảy/văng chưa đọc đủ |
| 178 | Move review0–3; đánh reuse1/0; phản ứng/chết4 | Chưa có lấy đà/cắn rõ: hạ vai→ngoạm→hồi. Chỉ dùng cho Sương Lang đầu game, không còn palette Sói Lv8 |
| 131 | Move1,1,0,0; đánh reuse0; phản ứng/chết2 | Body riêng cho Lv8, không lấy stat/cấp96 nguồn. Thiếu windup/vung tay→release→recovery, chưa có attack raster riêng |
| 134 | Fly0/1, gesture đánh2, phản ứng/chết3 (review sửa) | Thiếu aim/co ngòi→release→recovery, muzzle và đạn/impact rời; death bật/rơi/nảy/văng là presentation, không thêm physics gameplay |
| 222 | Idle0/1; chạy2–7; đánh8,9,11–14; pose10 choáng | Nhiều pose hữu ích nhất cho chạy/chém humanoid; hạ quy mô và bỏ lửa khi không có cơ chế. Death key riêng nếu pose choáng + chuyển động chưa đọc đủ |
| 203 | Idle0/1; Move1–3; A4–7; B review4,8; pose9 phản ứng | Phù hợp học thân nặng, đấm và giữ trọng lượng; giữ khối cơ/thế đấm, thêm giáp đá đỏ/mạch ấn. B thiếu recovery sạch; kiểm pose phản ứng + bật/nảy/văng đọc rõ terminal, thêm key nếu cần |
| 218 | Idle0/1; Move2–4; A5–8, B9–12; phản ứng13 | Đủ học lấy thế/vung vũ khí; chỉnh giáp cổ môn và scale normal. Hai Attack nguồn không tự trở thành hai skill được duyệt |
| 141 | Đứng0–2 qua hình; Move3–5; A6–9, B9–12; phản ứng13 | Đẹp cho silhouette thú Á Đông nhưng chưa có đủ Basic/Nham Trảo/Địa Chấn/Cast đá rơi/Death; lửa không thay được telegraph đá |
| 204 | Đứng0/1; Move1–3; A4–7; B chỉ phần4,8; mảnh corpse riêng | Có pose chỉ hiện fireball, không đủ thân liên tục. Cần author windup/release/recovery hoàn chỉnh, sửa mapping đã duyệt và death nặng; không port thẳng |

Ưu tiên **pose hữu ích sau độ hợp đề tài**: 222/218 giàu động tác; 203 hợp học khối nặng; 141 hợp Boss Á Đông; 204 có anatomy tốt nhưng cần sửa nhiều hơn do thiếu mapping. Nấm/Sói vẫn làm probe đầu để kiểm nét, pivot và camera; sketch Boss song song để biết canvas/telegraph có vừa room. Không đổi thứ tự quest/gate theo số frame NSO.

| Nhu cầu trong docs | Reuse và phần phải author |
| --- | --- |
| Idle / Walk / Chase / Return | Idle + một Move cycle dùng chung đi/đuổi/về, mirror; kiểm nhịp chân/cánh và tốc độ world. Không thêm strip Return chỉ vì có AI state |
| GroundMelee + Ranged | Cả sáu quái đất đánh gần/xa; reuse Attack body nếu đọc rõ aim→release→recovery, thêm đúng key thiếu. Quái gốc phóng Linh Đạn dùng chung; mẫu từ Boss ưu tiên động tác + target impact |
| FlyingRanged | Fly liên tục, aim/muzzle đúng pose; projectile/impact riêng, cao độ melee tiếp cận được |
| Hit / Frozen / Slow | Hit pose ngắn trên Idle/Move, action giữ pose/clock + overlay; Frozen cancel unresolved theo authority; Slow Boss không kéo dài action/telegraph đang chạy. Không vẽ một strip cho mỗi status |
| Death / corpse / respawn | Normal bật/nảy/văng rõ, khác Hit; corpse/exit không quyết loot/respawn và không chờ clip để tính chết. Ong rơi chỉ là presentation |
| Boss | Basic/vuốt có thể reuse motion khi cue rõ; cần nện đất có anticipation, cast đá rơi + ba landing zones rời body, cue Cuồng và sụp chết. Hai Attack NSO chưa đủ bộ này |

Khi tự vẽ: sheet key Idle/Move/Windup/Release/Recovery/Death + chân/socket trước, đánh dấu reuse, rồi thêm in-between đúng chỗ khó đọc. Tách body/weapon khi cần, source VFX/projectile/target impact riêng. Chỉ nghiệm thu sau kiểm scene theo Art/Playtest; số pose trong reference không là bằng chứng hoàn thành artwork/gameplay.

## Sửa preview và lỗi nguồn cần biết

1. **Sói178:** JAR `nameDK.f()` dùng `_cinitclone.a[10]=0..4`, nhưng `e()`/`d()` cũng dùng4 cho phản ứng/chết; artwork4 có mặt vỡ/hạt. Đã bỏ4 khỏi **mọi loop chạy, encounter và master review**, giữ chuỗi nguồn trong bằng chứng. Chưa xác minh lỗi ở bản Teamobi gốc.
2. **Đại Lực Sĩ203:** Attack B nguồn `[4,8,9]` kết bằng hình phản ứng/đầu lâu9. Review chỉ chạy `[4,8]`, dùng9 làm death candidate; chưa có recovery thay thế, không gọi đây là sửa source chính thức.
3. **U Minh Khuyển204:** SQL có slots0–8 nhưng Attack B `[4,8,9]` gọi **9 không tồn tại**. Slot8 còn trộn fireball/đầu/chân với region10 là thân corpse riêng. Review tách region10 ra `death-fragment`, không vẽ bù index9, ô B ghi thiếu nguồn. Các pose chỉ có VFX vẫn giữ để thấy giới hạn; không khẳng định animation nguồn liền mạch.
4. **Mảnh atlas bị lẫn viền:** 57 region có mảnh alpha rời từ ảnh kế bên do lọt vùng ảnh kế bên. Đối chiếu density1 tại đúng vùng thấy alpha=0; review chỉ xóa các hình chữ nhật đã ghi trong `region_alpha_cleanup`, kiểm hash trước/sau. **PNG nguồn giữ nguyên**, không crop thân hay đổi pivot. Giữ thứ tự mảnh `frames`, gồm lửa sau/trước thân141; không đẩy mọi VFX lên trên.
5. **Java local** `MobManager.java:138` còn dùng `frame.get(i)` trong vòng `j` thay vì `get(j)`; dump hiện chỉ có `[50]` ở hàng0 của các `frame_char` không rỗng nên chưa kích hoạt lỗi này. Không sửa research/code game chính.

<a id="source-hit-death"></a>

### Hit / Death trong source NSO local

- **Ong134:** PNG2 là gesture chích/ngòi, PNG3 có mắt lồi/khóc và hạt choáng. `nameDK.d()` generic attack gọi3, `e()` Hit và Death case1 gọi2; `Service.requestMobTemplate` gửi `_0.._3` đúng thứ tự, không remap. Review đổi Attack→2, Hit/Death→3. Đây là bất nhất **JAR local–dump**, chưa chứng minh lỗi ở bản Teamobi chính thức.
- **Hit có pose:** `nameDK.void_a()` đặt state7/timer4 khi HP còn sống; `e()` chọn reaction pose, giảm timer và dịch x theo hướng attacker, rồi về locomotion/death. Không phải chỉ flash. Huyền Lộ dùng pose khi Idle/Move nhưng giữ action ưu tiên, không mang dịch chuyển/hit stun nguồn vào authority.
- **Normal Death:** `b()` đặt HP0/state1, q=−5, r theo hướng; `d()` tăng q, tích phân x/y, nảy khi chạm terrain với guard16tick rồi xóa khi qua biên trái/phải/đáy map.98/99 có nhánh shrink/timer riêng. Review chỉ minh họa pop/bounce/exit, không claim tái tạo cùng timing/terrain.
- **Cờ spawn khác nhau:** bytecode `nameBE.d(nameBH)` (initial map population) truyền bool cuối=false; `nameBE.i(nameBH)` (dynamic addMob) truyền=true. Cuối update, cờ này có thể xóa actor ngay khi HP≤0; vì vậy không thể kết luận mọi normal/Boss đều nảy hay đều tan.
- **Boss mapping chưa khớp:** generic Death dùng10 nhưng141/218 pose10 là Attack,203/204 không có10; Hit203→9,141→13,204→9 nhưng204 thiếu9. Review chỉ dùng reaction13/9/13 cho141/203/218 và tách corpse fragment204; Hit204 overlay-only.203/218 chuyển thành normal trong Huyền Lộ dùng normal visual lifecycle, không kế thừa Boss state NSO. Boss Huyền Nham vẫn cần bespoke Death riêng.

Bằng chứng SQL/JAR/Java và density1 đối chiếu có SHA256 trong manifest. JAR đọc bằng `javap -c -p`/CFR0.152 với `--renamedupmembers true`; tên obfuscated không là API chính thức. Chưa đối chiếu Teamobi nguyên bản/PC2.1.9 hoặc chạy server/client NSO này.

## File rời và dựng lại

- 10 PNG encounter thuộc [manifest pack](../../manifest.json),12 PNG bổ sung thuộc manifest trang này, không copy trùng. Slot Bù Nhìn `0_1` alias `0_0` với hash provenance riêng. Chỉ giữ assets/metadata nguồn đã chọn, không giữ catalog/rejects/cache.
- Normal neo ảnh nguyên bottom-center. Boss crop `(x,y,w,h)×3`, ghép theo thứ tự tại `(dx×3,(dy−1)×3)` của painter old-format; selected flip/onTop đều0. Mirror cả assembly quanh anchor chung. Preview không bake guide vào PNG nguồn.
- `editable/mobs.aseprite` ở pack chính chỉ là master bốn mob dùng encounter; thư viện mười mẫu ở đây dùng atlas rời + metadata + sheet/GIF, không nhân master trùng chức năng.
- Codex kiểm kê/ghép, chủ dự án thẩm. Artwork NSO chưa xác minh quyền phân phối, chưa import Unity; nếu dùng tạm cho demo cần ghi nơi dùng/credit theo [policy](../../../../../docs/00-development/tooling-and-assets.md#demo-art-policy). Không tự nhận là art đã tự vẽ.

Từ root repo, cần Python/Pillow và font DejaVu Sans như builder hiện có; không cần SQL/JAR/network để dựng lại:

```sh
python art-source/references/nso/tools/mob_study.py
python art-source/references/nso/tools/mob_study.py --verify
python -m unittest discover -s art-source/references/nso/tools -p 'test_*.py'
python tools/check_doc_links.py
```

Verifier kiểm hash/size/provenance, alpha cleanup, bounds, indices và full-sheet pixels; GIF decode mọi frame, kiểm tổng thời gian. Test kiểm thứ tự lớp, anchor, tách corpse/slot thiếu, Hit hai ngữ cảnh, mapping134/131 và Death không fade/hướng mirror. Không chứng minh gameplay/feel/FPS hay production animation đã hoàn thành.

<a id="ranged-mapping"></a>

## Bộ đánh gần / xa đã nhân theo hướng được chọn

**ĐÃ DUYỆT REFERENCE ngày2026-11-07:** chọn đầu đạn **vàng g99**, bỏ đầu trắng g132 và cách thử luân phiên hai loại. Đã triển khai đủ **bảy quái thường + hai phương án hình của cùng Boss Lv20**. Bù Nhìn không đánh. Mười sheet/GIF sáu ô hành động vẫn giữ; không đổi rank, encounter, stats hoặc pose nguồn vì thêm bản combat.

[Xem bảng tổng hợp chín mẫu đánh xa](combat-overview.png). Mỗi GIF dưới có **trái đánh gần, phải đánh xa**, nửa đầu hướng phải/nửa sau hướng trái,40 sample/hướng ×100ms =8s. Các nhịp chỉ để thẩm presentation, không là interval gameplay.

| Mẫu | GIF gần / xa | Cách trình bày đã chọn |
| --- | --- | --- |
|53 Nấm Yêu | [Xem Nấm](53-combat.gif) | Nhún/lấy đà→húc hoặc bắn; đầu vàng28px + dư ảnh |
|178 Sương Lang | [Xem Sói](178-combat.gif) | Hạ thế→vồ hoặc phóng; đầu vàng42px + dư ảnh; không dùng pose chết4 |
|131 Trúc Giáp Thú | [Xem Trúc Giáp Thú](131-combat.gif) | Nhún→húc hoặc phóng; đầu vàng28px + dư ảnh |
|134 Huyền Nhãn Phong | [Xem Ong](134-combat.gif) | Hover→hạ thấp đâm gần hoặc pose2 phóng xa; đầu vàng28px; không lấy pose khóc3 đánh |
|222 Đoạt Mạch Tặc | [Xem Đạo Tặc](222-combat.gif) | Giữ motion8→9→11→12→13→14; xa chuyển cột lửa/đất đá25/26/27/29/30/31 tới mục tiêu; giữ tay/kiếm và lửa nạp21 tại caster |
|203 Xích Nham Lực Sĩ | [Xem Lực Sĩ](203-combat.gif) | Giữ4→5→6→7; xa chuyển riêng vệt chém/đất đá17/18 tới người |
|218 Cổ Ấn Đao Vệ | [Xem Đao Vệ](218-combat.gif) | Giữ5→6→7→8; xa chuyển riêng vệt chém17/18/19; giữ chuôi/lưỡi đao và cơ thể tại caster |
|141 PA Hỏa Kỳ Lân — Boss Lv20 | [Xem Kỳ Lân](141-combat.gif) | Giữ6→7→8→9 và aura lửa10–13 quanh thân; xa chuyển các tia lửa15 tại pose7 tới người |
|204 PA U Minh Khuyển — Boss Lv20 | [Xem U Minh Khuyển](204-combat.gif) | Giữ4→5→6→7; pose6 nguồn chỉ có mảnh9 là mặt lửa. Giữ body5 ở caster, đặt mảnh9 tại người khi xa; không để quái mất thân |

**Đạn và dư ảnh:** `g99` native1 có bốn frame14×14. Mẫu được chọn dùng frame0 đầy hình làm đầu vàng; Sói nearest×3, ba normal gốc còn lại nearest×2. Các frame1→2→3 là dư ảnh **đứng tại vị trí đạn đã đi qua**, mỗi frame giữ hai sample rồi mất; không cho cả chùm đuổi theo đầu hoặc thu nhỏ đầu đạn theo tuổi trail. Dư ảnh cuối tan hết sau contact tối đa sáu sample, không gây Hit thêm. Đã bỏ g132 khỏi kho chọn và builder. Đây là cách phối lại g99 đã chọn cho Huyền Lộ; binding gốc NSO ở dưới phân biệt rõ.

**Quỹ đạo:** phát chếch lên (300° sang phải/240° sang trái), tăng tốc rồi bẻ hướng từng15° về người; không parabol/trọng lực giả. Builder dùng dịch fixed-point kiểu `nameBM`, hai lượt dịch/update, speed256 cộng1024 khi còn<8192 rồi phân bố vào sample12..20. Đầu đường bay cong nhẹ, sau đó hướng vào người. Preview dùng một điểm ngắm ngực, `atan2` làm tròn thay lookup `nameDN` và contact band; không phải emulator client.

**Động tác và lớp vẽ:** Nấm/Sói/Trúc Giáp Thú nguồn reuse pose, chưa có đủ Windup/Release raster riêng; lean/nhún/vồ/follow-through là bổ sung visual để thẩm, không tăng số body rasters. Ong dùng mapping2 đã review và tiếp cận theo chiều dọc khi gần. Với atlas, cận chiến giữ assembly/thứ tự nguồn; xa giữ thân, tay, vũ khí và aura ở caster, chuyển đúng các mảnh hiệu ứng riêng rồi vẽ trên nhân vật, impact50 ở ngực trên cùng. Kỳ Lân có FX xen với chân trong nguồn, nên bản gần dùng nguyên assembly; không đảo layer để tiện tách. Tất cả lật cả cảnh để giữ hướng giữa thân/VFX/đạn/nhân vật. Khung mới chừa đủ phần vung đao218, không crop vì lấy kích thước Nấm áp cho mọi con.

**Anchor/timing riêng:** [manifest](manifest.json) sở hữu `combat_probes.bindings`: muzzle, cỡ đạn, hover, near distance, attack samples, effect regions và virtual effect root. Mỗi animation giữ một gốc FX qua các frame, không center lại từng mảnh gây giật. Nấm/Sói/Trúc/Ong phát tại12, đạn xa contact20; gần và các atlas contact12. Target có Hit21 ngắn + impact50 rồi trở về Idle. Chúng không tạo damage, stun, knockback hoặc thay action clock của game. Hold body5 của204 là bản sửa presentation rõ ràng vì pose6 nguồn chỉ có FX; không sửa PNG hoặc sheet nguồn để che finding.

### Code nguồn nói gì?

- Server `Mob.attack()` chọn threat/aggro, lọc normal≤300/boss≤600 đơn vị NSO; authority tính damage trước packet. `Service`/`MapService` gửi effect short−1, bytes0/0; `nameBE`−3/−2 gọi `nameDK` state3. Không port range/clock NSO làm balance Huyền Lộ.
- Normal generic phát `nameBM`. Mỗi update tạo `nameCH` tại **d/e trước dịch**; trail lưu b/c cũ và tăng frame mỗi hai update, bỏ sau frame3. Đây xác nhận các chấm phía sau là dư ảnh, không nhiều quả cầu cùng bắn. Client còn tiếp cận trong hạn home; đứng im phát đạn bỏ qua gesture là thiếu presentation.
- `nameBS.g` nạp g132, `nameBS.j` nạp g99. Nhánh cấp51–100 vẽ crop14×14 g132 đồng thời trail g99; nhánh>100 vẽ đủ31×23 g132 và trail g9. Bản đã chọn bỏ đầu trắng, giữ cả đầu vàng và dư ảnh từ g99; không nhận cách phối mới là nguyên bản NSO hoặc suy level Huyền Lộ từ nhánh visual.
- Bytecode `nameBM.a()` xác nhận hai lượt dịch/tăng bộ đếm trong một update: lượt đầu ngắm `R>>1`, lượt sau chân−10; góc lượt sau đổi nhưng velocity chưa tính lại. Đây là bất nhất local đã báo, chưa kết luận mọi client NSO như vậy; preview dùng một ngực target.
- Boss chọn B khi **abs(dx)≥48 VÀ abs(dy)≥10**, còn lại A; xa cùng sàn có thể dùng A. Bộ combat dùng A hoàn chỉnh/đã review; không đưa pose phản ứng9 vào Attack B203 hoặc bịa pose9 thiếu của204.
- Nhánh nguồn203 xa dùng149/156,141 dùng110/104,204 dùng153/173 tại target; `nameBX` đọc **nj_effect→Small fragments**, khác effect_data trùng ID. JAR local không có case vẽ đạn Boss222/218;204 resource target còn ra hình xanh trái thân lửa. Các finding này giữ nguyên; bộ mới lấy mảnh attack atlas đã kiểm, không chèn VFX nguồn không khớp chỉ để gọi là parity.

`source_ranged_mapping` giữ nguồn trace, `combat_probes` giữ cách phối lại hiện hành. Kho **214 PNG chọn lọc**,31 media study (21 sheet/action/overview gốc +9 combat GIF +1 combat overview), dựng không cần research/SQL/JAR/network. Unity camera, import, gameplay/balance và P05R runtime chưa nghiệm thu.

Nhân vật nhận đòn trong chín GIF gần/xa giữ bộ trắng gốc và xen kẽ thêm A1/A7 đã chọn, cùng Head23; outfit không đổi giữa hai hướng hoặc giữa Idle/Hit. [Pack nhân vật](../../README.md) sở hữu mapping và giới hạn nguồn.

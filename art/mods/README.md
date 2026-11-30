# Mob Huyền Lộ

Mở **[ảnh tổng](preview.png)** để xem tất cả pose ở native1×.
Bù Nhìn giữ nguyên; bốn mob còn lại giữ pose nền/màu gốc, thay **Hit/Die chung PNG cuối**
bằng [master biểu cảm đã chọn, hạ pixel3](../../art-source/mobs/hit-reactions/source.md).

![Các mob đang dùng](preview.png)

| ID | Mob | Pose | Sheet | Actions | Combat |
| --- | --- | ---: | --- | --- | --- |
| 0 | [Bù Nhìn](0/README.md) | 3 | [PNG](0/study/0-hl-frames.png) | [GIF](0/study/0-hl-actions.gif) | [GIF](0/study/0-hl-combat.gif) |
| 53 | [Nấm Yêu](53/README.md) | 3 | [PNG](53/study/53-hl-frames.png) | [GIF](53/study/53-hl-actions.gif) | [GIF](53/study/53-hl-combat.gif) |
| 131 | [Trúc Giáp Thú](131/README.md) | 3 | [PNG](131/study/131-hl-frames.png) | [GIF](131/study/131-hl-actions.gif) | [GIF](131/study/131-hl-combat.gif) |
| 134 | [Huyền Nhãn Phong](134/README.md) | 4 | [PNG](134/study/134-hl-frames.png) | [GIF](134/study/134-hl-actions.gif) | [GIF](134/study/134-hl-combat.gif) |
| 178 | [Sương Lang](178/README.md) | 5 | [PNG](178/study/178-hl-frames.png) | [GIF](178/study/178-hl-actions.gif) | [GIF](178/study/178-hl-combat.gif) |

Mỗi thư mục ID có cùng cấu trúc:

```text
<ID>/
  sprites/       Pose PNG đang dùng
  study/         3 file: frames.png, actions.gif, combat.gif (có prefix ID)
  source/        Sheet nguồn để kiểm extraction
  tools/         Builder và regression
  manifest.json  Hash, palette/anchor và action mapping
  README.md      Link xem nhanh của mob
```

Đã xóa các ảnh so sánh, bản vẽ bị bỏ và báo cáo lịch sử không cần thiết.
Chỉ giữ nguồn, pose, preview và script dựng lại bộ hiện hành. Master Hit chung ở
`art-source/mobs/hit-reactions/`; không lưu các lượt thử hoặc bản trùng.
Không đổi ID hoặc tên PNG để tránh làm hỏng caller. Không còn Die riêng cho53/131/134;
Sói dùng lại Hit4 cho Die, Bù Nhìn giữ bộ ba riêng hiện hành.

Dựng lại bốn bộ và ảnh tổng bằng CLI đang có (giữ tên script cũ):

```sh
python art/mods/53/tools/death_compare.py --build-all
python art/mods/53/tools/death_compare.py --verify
sha256sum -c art/mods/SHA256SUMS
```

`SHA256SUMS` kiểm bốn bộ53/131/134/178 và ảnh tổng; bộ0 có manifest riêng.
NSO media và characters giữ nguyên. Đây là artwork/review, chưa import Unity hoặc chứng minh
hoàn thiện gameplay. Quyền tham khảo NSO và nhân vật mục tiêu trong GIF không thay đổi.

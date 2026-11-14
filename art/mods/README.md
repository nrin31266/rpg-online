# Artwork mob Huyền Lộ remake

Khu vực lưu trữ chính thức artwork mob remake của Huyền Lộ. Sprite nguồn giữ nguyên theo bản đã duyệt; review có thể được dựng lại khi bổ sung pose.
Mỗi ID có:

- `sprites/`: các pose PNG đã chuẩn hóa, giữ tên file, kích thước, màu, alpha và anchor.
- `study/`: review `*-hl-frames.png`, `*-hl-actions.gif`, `*-hl-combat.gif`; đây là preview, chưa chắc là asset runtime Unity.
- `source/source.png`: sheet remake độ phân giải cao do người dùng cung cấp, dùng làm nguồn hậu kỳ; không phải sprite runtime hoặc ảnh NSO gốc.

| ID | Mob | Pose PNG | Review PNG/GIF | PNG nguồn |
| --- | --- | ---: | ---: | ---: |
| 0 | [Bù Nhìn Luyện Võ](0/README.md) | 3 | 3 | 1 |
| 53 | Nấm Yêu | 4 | 3 | 2 |
| 131 | [Trúc Giáp Thú](131/README.md) | 4 | 3 | 2 |
| 134 | [Huyền Nhãn Phong](134/README.md) | 5 | 3 | 2 |
| 178 | Sương Lang | 5 | 3 | 1 |

Asset NSO gốc vẫn ở `art-source/references/nso/` và được giữ nguyên. Các bản ảnh remake trùng
trong NSO và sheet nguồn cũ đã được xóa sau khi xác nhận SHA-256 trùng với bản chính ở đây.
Không đưa các PNG NSO gốc như `53_0.png` vào khu vực này.

Artwork là **AI remake tham khảo NSO do người dùng cung cấp**, hậu kỳ bằng Pillow; không phải
NSO nguyên bản hoặc tranh hoàn toàn vẽ tay. Model/job chưa xác minh. Provenance, mapping và
thông số neo gốc vẫn ở `art-source/work/mobs/{id}_hl/source.md` và `manifest.json` tương ứng.
Riêng bộ 53 đã bổ sung **pose 3 chết được duyệt ngày 2026-11-12**: [metadata và lệnh dựng review hiện hành](53/README.md)
ở ngay trong art/mods/53. `source/death.png` và `sprites/53_hl_3.png` giữ nguyên byte ảnh gửi;
view transform cho review được khai báo riêng. Ba pose cũ không đổi. Metadata/builder cũ bên ngoài
art/mods chưa biết pose này, không dùng chúng để ghi đè review bốn pose.
Phần nhân vật mục tiêu, đạn và impact trong review còn dùng artwork tham khảo NSO;
quyền bên thứ ba chưa xác minh. Không đổi quyền sử dụng khi tạo bản sao.

Việc có file ở đây **không đồng nghĩa đã được duyệt để đưa vào gameplay**. Chưa tích hợp Unity,
chưa đổi scene, prefab hoặc gameplay. Script remake đã chuyển sang đọc/ghi tại đây;
script build/verify và manifest NSO gốc được giữ nguyên trong đợt dọn dẹp. Bộ Bù Nhìn hiện đã có
nguồn, ba pose và review riêng tại `0/`.

Entry point cũ `mob_53_hl.py`, `mob_131_hl.py` và `mob_134_hl.py` hiện chuyển build/verify mặc định sang
`53/tools/review.py`, `131/tools/review.py` và `134/tools/review.py`. Metadata trước khi bổ sung Death trong `art-source/work/`
vẫn giữ nguyên để truy vết/kiểm extraction; không dùng hash review cũ để kiểm bộ Death mới.
Kiểm thử storage đối chiếu ledger cùng các manifest cục bộ, không cố định 31 file và không
đưa remake vào inventory NSO. Lượt đồng bộ main không dựng lại PNG/GIF.
GIF review được lưu bằng Git LFS như các media art khác; byte file và timing giữ nguyên.

`SHA256SUMS` là danh sách checksum đơn giản của các PNG/GIF được khai báo cho bốn bộ 53/131/134/178,
đã cập nhật nguồn/pose death và review mới của bộ 53/131/134; bộ 0 quản lý hash trong manifest riêng.
Đây không phải manifest pipeline hoặc danh mục
tự quét toàn bộ art/mods. Kiểm từ root repository:

```sh
sha256sum -c art/mods/SHA256SUMS
```

Chi tiết đối chiếu hash, danh sách bản trùng đã xóa và phần metadata giữ lại: [báo cáo dọn dẹp](CLEANUP.md).

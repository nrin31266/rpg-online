# Bạch Vân Nhai — Height V1

**REVIEW_PENDING — chưa áp dụng production, chưa promote approved-v2.**

Preview giữ canvas 17280×4032px, PPU96, 88 surface, ba vùng overlap, background
Mountain và toàn bộ recipe thác approved-v1. Sáu surface OV_C phía Đông được đổi
cao độ bằng module 72px; không scale artwork hoặc đổi motor/camera.

Xem [báo cáo và cách tái dựng](../../MAP05_REVIEW.md), [bảng cao độ](height-table.json),
[audit proposal nguồn](exports/height-audit.csv), [audit tuyến thực đi](compiled-route-audit.csv),
[25 mob dự kiến](mob-placement.csv) và [spatial proposal](spatial-proposal.json).

![Panorama môi trường, không actor](review/environment.png)

![Before / After: approved-v1 trên, Height V1 dưới](review/before-after.png)

![Collider: solid cam, one-way xanh](review/collider-overlay.png)

![Bốn pha thác: approved và preview, 180ms mỗi pha](review/waterfall-phases.png)

![Game View tại hai checkpoint tầng thấp](review/game-view-checkpoints.png)

Ảnh Game View dùng camera gameplay hiện hành, ortho5.625, tại checkpoint đặt chân
để kiểm support và visibility. Bằng chứng đi liên tục nằm ở PlayMode tests;
ảnh checkpoint không thay thế kiểm thử tuyến. `panorama.png` là ảnh tham chiếu
có sáu ong artwork; `environment.png` và scene review không có mob/marker QA.

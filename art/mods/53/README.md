# Nấm Yêu — 53

Đã khôi phục **nguyên byte 3 PNG cũ**, giữ màu và pose Hit cũ.
Pose **2** dùng chung Hit/Die; đã bỏ raster Die riêng.

[Sheet](study/53-hl-frames.png) · [Actions GIF](study/53-hl-actions.gif) · [Combat GIF](study/53-hl-combat.gif)

- `sprites/`: chỉ3 pose đang dùng, stable ID `53_hl_*`.
- `study/`: chỉ3 preview phía trên.
- `source/source.png`: sheet cũ, dùng kiểm extraction, không phải asset Unity.
- [Manifest](manifest.json): hash, palette/anchor gốc và action mapping hiện hành.
- `tools/`: builder/regression cần để dựng lại, không chứa artwork thử.

Hit ngắn rồi hồi; Die dùng cùng PNG với sampler/quỹ đạo NSO đúng ID,
gồm Idle lead-in và nhánh bay của Ong. Giữ clock/nội dung combat hiện hành.
Các bản thử, ảnh đối chiếu và Die riêng không dùng đã xóa; chỉ giữ bộ hiện hành.

```sh
python art/mods/53/tools/review.py
python art/mods/53/tools/review.py --verify
```

Chưa import Unity, chưa kiểm client NSO thật. [Trở về danh sách mob](../README.md).

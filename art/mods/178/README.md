# Sương Lang — 178

Giữ nguyên byte **4 pose nền** và source/màu gốc; thay Hit bằng [master đã chọn, hạ pixel3](../../../art-source/mobs/hit-reactions/source.md).
Pose **4** dùng chung Hit/Die; đã bỏ raster Die riêng.

[Sheet](study/178-hl-frames.png) · [Actions GIF](study/178-hl-actions.gif) · [Combat GIF](study/178-hl-combat.gif)

- `sprites/`: chỉ5 pose đang dùng, stable ID `178_hl_*`.
- `study/`: chỉ3 preview phía trên.
- `source/source.png`: sheet cũ, dùng kiểm extraction, không phải asset Unity.
- [Manifest](manifest.json): hash/anchor gốc; `hit_override` giữ hash nguồn, palette, root và chuẩn hóa Hit mới.
  Canvas Hit có thể thêm padding cho hạt; không thu nhỏ thân để ép vừa canvas cũ.
- `tools/`: builder/regression cần để dựng lại, không chứa artwork thử.

Hit ngắn rồi hồi; Die dùng cùng PNG với sampler/quỹ đạo NSO đúng ID,
gồm Idle lead-in và nhánh bay của Ong. Giữ clock/nội dung combat hiện hành.
Các bản thử, ảnh đối chiếu và Die riêng không dùng đã xóa; chỉ giữ bộ hiện hành.

```sh
python art/mods/178/tools/review.py
python art/mods/178/tools/review.py --verify
```

Chưa import Unity, chưa kiểm client NSO thật. [Trở về danh sách mob](../README.md).

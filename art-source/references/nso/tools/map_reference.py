"""Rebuild or verify the available NSO map archive without the ignored research dump."""

import argparse
from functools import cache
import hashlib
import json
from pathlib import Path
import textwrap

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parents[1] / "maps"
CELL = 72
# Only the visual flags used by nameDQ's two terrain paint passes are needed here.
SUPPORT = {
    1: {2, 3, 4, 5, 6, 20, 21, 22, 23, 36, 37, 38, 39, 61},
    2: {1, 3, 4, 5, 6, 20, 21, 22, 23, 36, 37, 38, 39, 55, 109, 111,
        112, 113, 114, 115, 116, 127, 129, 130},
    3: {124, 116, 123, 44, 12, 15, 16, 45, 10, 9},
    4: set(),
}
SURFACE = {1: {19}, 2: {19, 134}, 3: {25}, 4: {76, 77}}
BODY = {1: {35}, 2: {35}, 3: {34}, 4: set()}
FOREGROUND = {1: {32, 33, 34}, 2: {32, 33, 34}, 3: {33, 103, 104, 105, 26}, 4: set()}


def decode(data):
    signed = [b if b < 128 else b - 256 for b in data[:2]]
    offset, key = (2, signed[0]) if sum(signed) == 0 else (0, 0)
    width, height = data[offset] - key, data[offset + 1] - key
    cells = [b - key for b in data[offset + 2:]]
    assert width > 0 and height > 0 and len(cells) == width * height
    return width, height, cells


@cache
def asset(path):
    return Image.open(HERE / path).convert("RGBA")


@cache
def tile(atlas, number):
    source = asset(f"assets/tiles/{atlas}.png")
    assert 0 < number <= source.height // CELL
    return source.crop((0, (number - 1) * CELL, CELL, number * CELL))


def support_flags(atlas, cells, width):
    flags = []
    inherited_water = {1: 19, 2: 19, 3: 25}.get(atlas)
    for index, number in enumerate(cells):
        flags.append(number in SUPPORT[atlas] or
                     (number == inherited_water and index >= width and flags[index - width]))
    return flags


def base_tile(atlas, cells, width, index, supports):
    """Return the underlying atlas ID, using nameDQ.a's original 1-based/0-based conversions."""
    number = cells[index]
    above = cells[index - width] if index >= width else 0
    if number in FOREGROUND[atlas]:
        return 0
    if atlas == 4 and number in SURFACE[atlas]:
        if above in {16, 19, 23}:
            return 18
        if above == 6:
            return 8
        if above in {45, 53, 52}:
            return 57
        return 0 if above in {25, 24, 21, 22, 20, 13, 14} else above
    if atlas == 2 and number == 134:
        return 133
    if number in SURFACE[atlas] | BODY[atlas] and index >= width and supports[index - width]:
        if atlas == 1:
            return 22
        if atlas == 2:
            if above == 55:
                return 55
            if above not in {19, 35}:
                return 22 if above < 40 else 111
            above = cells[index - 2 * width] if index >= 2 * width else 1000
            return 55 if above == 55 else (22 if above < 40 else above + 1)
        if atlas == 3:
            if above == 25:
                above = cells[index - 2 * width] if index >= 2 * width else 1000
            return 44 if above == 45 else above
    return number


@cache
def water(name):
    # Static phase zero of the original density-3 animation, without resampling.
    return asset(f"assets/tiles/{name}.png").crop((0, 0, CELL, CELL))


def probe_base_tiles(atlas, cells, width):
    """Probe-only structural repair; raw reference rendering stays byte-for-byte unchanged."""
    supports = support_flags(atlas, cells, width)
    result = [base_tile(atlas, cells, width, i, supports) for i in range(len(cells))]
    for i, number in enumerate(cells):
        # Atlas2's 134 special paint drops the pier below 101; extend its plain shaft behind water.
        if atlas == 2 and i >= width and number in SURFACE[atlas] | BODY[atlas] and result[i - width] in {55, 101}:
            result[i] = 55
    return result


def render(entry, background):
    width, height, cells = decode((HERE / entry["layout"]).read_bytes())
    assert (width, height) == (entry["width"], entry["height"])
    canvas = Image.new("RGBA", (width * CELL, height * CELL), background)

    def props(layer):
        for obj in entry[layer]:
            piece = asset(f"assets/objects/{obj['id']}.png")
            # Source nameCB uses bottom-center, including its +3 logical-pixel Y offset.
            point = ((obj["x"] * 24 + 12) * 3 - piece.width // 2,
                     (obj["y"] * 24 + 27) * 3 - piece.height)
            canvas.alpha_composite(piece, point)

    props("behind")
    atlas = entry["tile_id"]
    supports = support_flags(atlas, cells, width)
    for index, number in enumerate(cells):
        point = (index % width * CELL, index // width * CELL)
        above = cells[index - width] if index >= width else 0
        waterfall = {1: 17, 2: 17, 3: 23}.get(atlas)
        if waterfall and (number == waterfall or
                          (number in SURFACE[atlas] | BODY[atlas] and above == waterfall)):
            canvas.alpha_composite(water("wtf"), point)
        elif (atlas, number) in {(2, 18), (3, 24)}:
            canvas.alpha_composite(water("twtf"), point)
        else:
            underlay = base_tile(atlas, cells, width, index, supports)
            if underlay:
                canvas.alpha_composite(tile(atlas, underlay), point)
    props("betwen")
    for index, number in enumerate(cells):
        point = (index % width * CELL, index // width * CELL)
        if number in SURFACE[atlas]:
            canvas.alpha_composite(water("wts1" if atlas == 4 else "wts"), point)
        if number in FOREGROUND[atlas]:
            canvas.alpha_composite(tile(atlas, number), point)
        if number in BODY[atlas]:
            # Source nameDQ.c passes tile indices as logical pixels; retain and flag this source anomaly.
            canvas.alpha_composite(asset("assets/tiles/uwt.png"),
                                   (index % width * 3, index // width * 3))
    props("front")
    return canvas.convert("RGB")


def overview(group, entries, rendered):
    font_path = Path("/usr/share/fonts/dejavu-sans-fonts/DejaVuSans.ttf")
    font_name = str(font_path) if font_path.exists() else "DejaVuSans.ttf"
    font = lambda size: ImageFont.truetype(font_name, size)
    board = Image.new("RGB", (1800, 115 + ((len(entries) + 1) // 2) * 380), "#202d35")
    draw = ImageDraw.Draw(board)
    draw.text((20, 14), group["title"], font=font(30), fill="#f0dfb8")
    draw.text((20, 59), "NSO gốc · toàn cảnh thu nhỏ · đất/cột dưới nước đã ghép theo client · nền xa chưa dựng",
              font=font(21), fill="#c6d3cf")
    for i, entry in enumerate(entries):
        x, y = 20 + i % 2 * 890, 110 + i // 2 * 380
        note = " · atlas đối chiếu" if entry.get("atlas_matches") else ""
        note += " · uwt*" if entry.get("render_notes") else ""
        draw.text((x, y), f"{entry['id']} · {entry['name']} / atlas {entry['tile_id']}{note}",
                  font=font(23), fill="white")
        image = rendered[entry["id"]].copy()
        image.thumbnail((864, 330), Image.Resampling.NEAREST)
        board.paste(image, (x + (864 - image.width) // 2, y + 35 + (330 - image.height) // 2))
    return board


def group_pages(manifest):
    entries = {m["id"]: m for m in manifest["maps"]}
    pages = []
    for number, group in enumerate(manifest["groups"], 1):
        ids = group["map_ids"]
        count = (len(ids) + 7) // 8
        size = (len(ids) + count - 1) // count
        for index, start in enumerate(range(0, len(ids), size), 1):
            pages.append({"group": group, "number": index,
                          "title": f"{group['title']} · {index}/{count}",
                          "path": f"overview/groups/{number:02d}-{group['id']}-{index:02d}.png",
                          "entries": [entries[mid] for mid in ids[start:start + size]]})
    return pages


def recommended(manifest, context):
    font_path = Path("/usr/share/fonts/dejavu-sans-fonts/DejaVuSans.ttf")
    font = lambda size: ImageFont.truetype(str(font_path) if font_path.exists() else "DejaVuSans.ttf", size)
    count = len(context["choices"])
    board = Image.new("RGB", (1800, 120 + ((count + 1) // 2) * 540), "#202d35")
    draw = ImageDraw.Draw(board)
    draw.text((20, 14), context["title"].upper() + " — THAM KHẢO PHỐI CẢNH", font=font(30), fill="#f0dfb8")
    draw.text((20, 62), "Cảnh NSO gốc · crop để học cấu kiện · chưa ráp thành map Huyền Lộ",
              font=font(21), fill="#c6d3cf")
    for i, choice in enumerate(context["choices"]):
        entry = next(m for m in manifest["maps"] if m["id"] == choice["id"])
        x, y = 20 + i % 2 * 890, 115 + i // 2 * 540
        draw.text((x, y), f"{entry['id']} · {entry['name']}", font=font(24), fill="white")
        rect = choice["crop_tiles"]
        with Image.open(HERE / entry["image"]) as image:
            image = image.crop(tuple(n * CELL for n in rect))
        image.thumbnail((864, 425), Image.Resampling.NEAREST)
        board.paste(image, (x + (864 - image.width) // 2, y + 34 + (425 - image.height) // 2))
        draw.multiline_text((x, y + 464), "\n".join(textwrap.wrap(choice["reason"], 76)),
                            font=font(20), fill="#e0dfd2", spacing=3)
        draw.text((x, y + 520), f"Crop ô {rect[:2]} → {rect[2:]}",
                  font=font(18), fill="#b8c9c3")
    draw.text((920, 680), "Ý ĐỒ CHO " + context["title"].upper(), font=font(25), fill="#f0dfb8")
    draw.multiline_text((920, 735), "\n".join(textwrap.wrap(context["intent"], 57)),
                        font=font(24), fill="white", spacing=10)
    draw.multiline_text((920, 870), "\n".join(textwrap.wrap(context["boundary"], 65)),
                        font=font(22), fill="#c6d3cf", spacing=10)
    return board


def overview_index(manifest, pages):
    lines = ["# Tổng quan map NSO", "",
             "[Thư viện và giới hạn](../README.md) · [Tra đủ 177 ID](../CATALOG.md)", "",
             "## Recommend theo tám vùng Huyền Lộ", "",
             "24 map nguồn chia thành tám bảng, mỗi bảng có ba crop và ý đồ phối cho một vùng game. "
             "Chọn theo bối cảnh, vật liệu và vai trò trong hành trình; mỗi map game có nhiều nguồn để phối. "
             "Đây là tham khảo, chưa ráp hoặc duyệt bố cục Huyền Lộ.", "",
             "| Vùng game / bảng ảnh | Nguồn NSO | Ý đồ |", "| --- | --- | --- |"]
    by_id = {m["id"]: m for m in manifest["maps"]}
    for context in manifest["recommended"]:
        if context.get("exploration"):
            continue
        links = " · ".join(f"[{c['id']:03d} — {by_id[c['id']]['name'].strip()}]"
                           f"(../{by_id[c['id']]['image']})" for c in context["choices"])
        lines.append(f"| [{context['title']}](recommended/{context['id']}.png) | {links} | {context['intent']} |")
    lines += ["", "**Cách phối:** lấy cảnh đầu mỗi bảng làm điểm xuất phát, hai cảnh sau bổ trợ cấu kiện; "
              "đọc ghi chú ngay trong ảnh để biết phần nên lấy. Cấu trúc đi lại, quest và không gian chiến đấu "
              "theo [World](../../../../../docs/01-design/world-and-content.md#world-names); "
              "không bê nguyên layout NSO.", "",
              "**Xích Nham Cốc:** nguồn NSO chưa khớp trọn bối cảnh. Map 139 dùng đất nâu/cây khô; "
              "41 chỉ học hình khối đá đỏ, bỏ tuyết; 140 bổ trợ vòm và khe sâu. "
              "Không biến map thành hang băng hoặc núi lửa. Cổ Ấn dùng bệ cổ và phế tích để thể hiện tiên hiệp; "
              "sân Boss vẫn đủ thoáng theo thiết kế."]
    lines += ["", "## Nham cảnh, cấm vực u ám và kiến trúc độc đáo", "",
              "Chín mẫu bổ sung để so hướng theo yêu cầu; chưa đổi bối cảnh tám vùng hiện hành. "
              "Đã loại các mẫu mê cung khỏi recommend. Bản gốc vẫn nằm trong thư viện đủ ID bên dưới.", "",
              "| Bảng ảnh | Nguồn NSO | Hướng nghiên cứu |", "| --- | --- | --- |"]
    for context in manifest["recommended"]:
        if not context.get("exploration"):
            continue
        links = " · ".join(f"[{c['id']:03d} — {by_id[c['id']]['name'].strip()}]"
                           f"(../{by_id[c['id']]['image']})" for c in context["choices"])
        lines.append(f"| [{context['title']}](recommended/{context['id']}.png) | {links} | {context['intent']} |")
    lines += ["", "## Đủ 160 ảnh theo kiểu cảnh", "",
              "Mỗi ID xuất hiện đúng một lần trong các trang dưới, kể cả biến thể cùng kiểu. "
              "Mỗi trang tối đa tám map; ảnh toàn cảnh được thu nhỏ, bấm tên trong mục lục để xem bản đầy đủ. "
              "Cách nhóm theo hình và kết cấu chính, không chỉ theo tên map.", "",
              "| Nhóm | Số map | Xem các trang | Chỗ cần quan sát |", "| --- | ---: | --- | --- |"]
    for group in manifest["groups"]:
        links = " · ".join(f"[{p['number']:02d}]({p['path'].removeprefix('overview/')})"
                           for p in pages if p["group"] == group)
        lines.append(f"| {group['title']} | {len(group['map_ids'])} | {links} | {group['description']} |")
    lines += ["", "Nhãn **atlas đối chiếu**: ID 118/119/129/149 khôi phục atlas từ ma trận trùng hoàn toàn. "
              "Nhãn **uwt\\***: map 26/38 giữ nhánh nước sai tọa độ đáng nghi của client nguồn. "
              "Cả hai trường hợp có giải thích trong [thư viện](../README.md).", "",
              "Ảnh dùng nền phẳng; chưa tái hiện nền xa/parallax, animation hoặc gameplay. "
              "17 map thiếu atlas vẫn có dữ liệu và trạng thái tại [mục lục](../CATALOG.md)."]
    return "\n".join(lines) + "\n"


def catalog(manifest, pages):
    lines = ["# NSO — toàn bộ map trong nguồn local", "",
             f"{len(manifest['maps'])} ảnh toàn ma trận (156 có atlas nguồn, 4 khôi phục atlas nhờ ma trận trùng); "
             f"{len(manifest['unrendered_maps'])} map giữ dữ liệu nhưng thiếu atlas hợp lệ. "
             "Các biến thể cùng kiểu vẫn giữ theo từng ID.", "",
             "[Mẫu tuyển chọn và cách đọc cảnh](README.md) · [Manifest](manifest.json)", "",
             "[Tổng quan theo 11 kiểu cảnh và đề xuất cho tám vùng game](overview/README.md)", ""]
    page_by_id = {m["id"]: p["path"] for p in pages for m in p["entries"]}
    groups = {g["id"]: g["title"] for g in manifest["groups"]}
    lines += ["", "## Tra từng ID", "",
              "Ảnh dùng nền phẳng, chưa có nền xa/parallax hoặc nhân vật. "
              "Map 26/38 giữ nhánh `uwt` sai tọa độ đáng nghi của client local; "
              "đọc ghi chú nguồn trước khi dùng chúng làm mẫu nước.", "",
              "| ID | Tên NSO | Atlas | Kích thước ô | Nhóm cảnh | Ảnh / trạng thái |",
              "| --- | --- | --- | --- | --- | --- |"]
    for entry in sorted(manifest["maps"] + manifest["unrendered_maps"], key=lambda e: e["id"]):
        link = (f"[Xem ảnh]({entry['image']})" if entry["tile_id"] else
                f"[Ma trận]({entry['layout']}) — thiếu atlas; server không khởi tạo khu")
        if entry.get("render_notes"):
            link += " · có nghi vấn tọa độ uwt"
        if entry.get("atlas_matches"):
            link += " · atlas khôi phục theo ma trận trùng ID " + "/".join(map(str, entry["atlas_matches"]))
        group = (f"[{groups[entry['group']]}]({page_by_id[entry['id']]})" if entry["tile_id"] else "—")
        lines.append(f"| {entry['id']:03d} | {entry['name'].strip()} | {entry['tile_id']} | "
                     f"{entry['width']}×{entry['height']} | {group} | {link} |")
    return "\n".join(lines) + "\n"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--verify", action="store_true", help="Compare pixels without writing files")
    args = parser.parse_args()
    manifest = json.loads((HERE / "manifest.json").read_text())
    # Negative keys cannot encode empty tiles: payload bytes are unsigned in the source reader.
    plain = bytes([3, 2, 0, 1, 2, 3, 4, 5])
    assert decode(plain) == (3, 2, [0, 1, 2, 3, 4, 5])
    for key, original in ((7, plain), (-1, bytes([3, 2, 1, 2, 3, 4, 5, 6]))):
        encoded = bytes([key % 256, -key % 256] + [b + key for b in original])
        assert decode(encoded) == decode(original)
    all_maps = manifest["maps"] + manifest["unrendered_maps"]
    assert len({m["id"] for m in all_maps}) == len(all_maps) == manifest["survey"]["metadata_maps"]
    selected = [i for g in manifest["groups"] for i in g["map_ids"]]
    assert len(set(selected)) == len(selected)
    assert set(selected) == {m["id"] for m in manifest["maps"]}
    assert all(m["group"] == g["id"] for g in manifest["groups"] for m in manifest["maps"]
               if m["id"] in g["map_ids"])
    assert len({c["id"] for c in manifest["recommended"]}) == len(manifest["recommended"])
    choices = [choice for context in manifest["recommended"] for choice in context["choices"]]
    assert all(len(context["choices"]) == 3 for context in manifest["recommended"])
    assert len({c["id"] for c in choices}) == len(choices)
    for choice in choices:
        entry = next(m for m in manifest["maps"] if m["id"] == choice["id"])
        left, top, right, bottom = choice["crop_tiles"]
        assert 0 <= left < right <= entry["width"] and 0 <= top < bottom <= entry["height"]
    assert len(manifest["maps"]) == manifest["survey"]["archive_images"]
    assert len([m for m in manifest["maps"] if not m.get("atlas_matches")]) == manifest["survey"]["rendered_inspected"]
    assert {m["id"] for m in manifest["unrendered_maps"]} == set(manifest["survey"]["unrendered_tile_id_zero"])
    for path, source in manifest["assets"].items():
        assert hashlib.sha256((HERE / path).read_bytes()).hexdigest() == source["sha256"], path
    for entry in all_maps:
        assert hashlib.sha256((HERE / entry["layout"]).read_bytes()).hexdigest() == entry["layout_sha256"]
        width, height, _ = decode((HERE / entry["layout"]).read_bytes())
        assert (width, height) == (entry["width"], entry["height"])
        for mid in entry.get("atlas_matches", []):
            reference = next(m for m in manifest["maps"] if m["id"] == mid)
            assert not reference.get("atlas_matches") and reference["tile_id"] == entry["tile_id"]
            assert entry["source_tile_id"] == 0
            assert decode((HERE / entry["layout"]).read_bytes()) == decode((HERE / reference["layout"]).read_bytes())
    assert set(manifest["assets"]) == {str(p.relative_to(HERE)) for p in (HERE / "assets").rglob("*.png")}

    def output(path, image):
        if args.verify:
            with Image.open(HERE / path) as actual:
                assert actual.mode == image.mode and actual.size == image.size, path
                assert actual.tobytes() == image.tobytes(), path
        else:
            image.save(HERE / path)

    rendered = {}
    for entry in manifest["maps"]:
        image = render(entry, manifest["background"])
        output(entry["image"], image)
        image.thumbnail((864, 330), Image.Resampling.NEAREST)
        rendered[entry["id"]] = image
    pages = group_pages(manifest)
    if not args.verify:
        (HERE / "overview/groups").mkdir(parents=True, exist_ok=True)
        (HERE / "overview/recommended").mkdir(parents=True, exist_ok=True)
    for page in pages:
        output(page["path"], overview(page, page["entries"], rendered))
    for context in manifest["recommended"]:
        output(f"overview/recommended/{context['id']}.png", recommended(manifest, context))
    for path, text in (("CATALOG.md", catalog(manifest, pages)),
                       ("overview/README.md", overview_index(manifest, pages))):
        if args.verify:
            assert (HERE / path).read_text(encoding="utf-8") == text, path
        else:
            (HERE / path).write_text(text, encoding="utf-8")
    assert {str(p.relative_to(HERE)) for p in (HERE / "overview").rglob("*.png")} == {
        *(f"overview/recommended/{c['id']}.png" for c in manifest["recommended"]),
        *(p["path"] for p in pages)}
    assert {p.name for p in (HERE / "originals").glob("*.png")} == {
        Path(m["image"]).name for m in manifest["maps"]}
    print(f"{'PASS' if args.verify else 'BUILT'} {len(rendered)} map references, "
          f"{len(manifest['groups'])} groups / {len(pages)} pages, {len(choices)} crops / {len(manifest['recommended'])} contexts, "
          f"{len(manifest['unrendered_maps'])} unrendered layouts; hashes and decoder checked")


if __name__ == "__main__":
    main()

"""Stack labelled frames (or crops of them) into one sheet for the owner or the decision page.

  python frame_sheet.py out.png "ARMING: dark edge=shots/mark-arming.png" "LIVE, BLOCKED: red edge=shots/mark-live-blocked.png"
  python frame_sheet.py out.png --crop 150,140,750,430 --scale 2 "a  AS BUILT=a.png" "b  RED ARROW (recolour)=b.png"

Each item is "label=path". --crop x0,y0,x1,y1 cuts the same region out of every frame (use it for a like-for-like
comparison of one detail); --scale enlarges the crop. Needs Pillow only. Labels are drawn top-left on a dark plate.
A sheet of recoloured or mocked frames must SAY so in its labels: the owner decides on what the label claims.
"""
import argparse
from PIL import Image, ImageDraw, ImageFont


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("out")
    ap.add_argument("items", nargs="+", help='"label=path"')
    ap.add_argument("--crop", default="")
    ap.add_argument("--scale", type=float, default=1.0)
    ap.add_argument("--gap", type=int, default=8)
    a = ap.parse_args()

    try:
        font = ImageFont.truetype("arialbd.ttf", 26)
    except OSError:
        font = ImageFont.load_default()
    box = tuple(int(v) for v in a.crop.split(",")) if a.crop else None
    tiles = []
    for item in a.items:
        label, _, path = item.partition("=")
        if not path:
            raise SystemExit(f'item "{item}" is not "label=path"')
        im = Image.open(path).convert("RGB")
        if box:
            im = im.crop(box)
        if a.scale != 1.0:
            im = im.resize((round(im.width * a.scale), round(im.height * a.scale)), Image.LANCZOS)
        d = ImageDraw.Draw(im)
        w = d.textlength(label, font=font)
        d.rectangle([10, 10, 30 + w, 52], fill=(20, 14, 26))
        d.text((20, 16), label, font=font, fill=(255, 244, 214))
        tiles.append(im)
    width = max(t.width for t in tiles)
    sheet = Image.new("RGB", (width, sum(t.height for t in tiles) + a.gap * (len(tiles) - 1)), (20, 14, 26))
    y = 0
    for t in tiles:
        sheet.paste(t, (0, y))
        y += t.height + a.gap
    sheet.save(a.out)
    print(f"wrote {a.out} {sheet.size[0]}x{sheet.size[1]} ({len(tiles)} frames)")


if __name__ == "__main__":
    main()

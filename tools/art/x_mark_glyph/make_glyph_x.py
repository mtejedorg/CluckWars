"""Draws Assets/_Game/Art/UI/Icons/Glyph_Skull.png: the Hunt (Death Mark) marker, a bold red X.

Same canvas and look as the other Glyph_* PNGs: 256x256 RGBA, transparent corners, a dark ink ring
(42,26,12) around the shape. The fill is the feedback red (FeedbackPalette MarkLiveColor 0.9,0.04,0.04).
Two slightly bowed strokes with round ends and a little width wobble give the hand-drawn feel.
Usage: python make_glyph_x.py <output.png>
"""
import math
import sys
from PIL import Image, ImageDraw, ImageFilter

SIZE = 256
SS = 4                      # supersampling
INK = (42, 26, 12)
RED = (230, 10, 10)         # 0.9, 0.04, 0.04
RING = 15                   # ink ring thickness in px at 256
HALF_W = 25                 # half stroke width of the red fill in px at 256


def stroke(draw, p0, p1, bow, w0, w1, fill):
    """A bowed stroke from p0 to p1; bow shifts the middle sideways, widths vary from w0 to w1 (half widths)."""
    (x0, y0), (x1, y1) = p0, p1
    mx, my = (x0 + x1) / 2, (y0 + y1) / 2
    dx, dy = x1 - x0, y1 - y0
    ln = math.hypot(dx, dy)
    nx, ny = -dy / ln, dx / ln
    cx, cy = mx + nx * bow, my + ny * bow
    n = 60
    for i in range(n + 1):
        t = i / n
        x = (1 - t) ** 2 * x0 + 2 * (1 - t) * t * cx + t * t * x1
        y = (1 - t) ** 2 * y0 + 2 * (1 - t) * t * cy + t * t * y1
        r = (w0 + (w1 - w0) * t + 2.2 * math.sin(t * 9.0)) * SS
        draw.ellipse([x * SS - r, y * SS - r, x * SS + r, y * SS + r], fill=fill)


def main(out):
    big = SIZE * SS
    mask = Image.new("L", (big, big), 0)
    d = ImageDraw.Draw(mask)
    m = 52   # margin to the stroke centre line ends: content spans about 8 .. 248 px with the ring
    stroke(d, (m, m + 4), (SIZE - m, SIZE - m), 7, HALF_W, HALF_W - 2, 255)
    stroke(d, (SIZE - m, m - 2), (m + 2, SIZE - m + 2), -6, HALF_W - 2, HALF_W, 255)
    red = mask
    k = RING * SS * 2 + 1
    ink = red.filter(ImageFilter.MaxFilter(k if k % 2 else k + 1))
    ink = ink.filter(ImageFilter.GaussianBlur(SS * 1.2)).point(lambda v: 255 if v > 127 else 0)
    img = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    img.paste(Image.new("RGBA", (big, big), INK + (255,)), mask=ink)
    img.paste(Image.new("RGBA", (big, big), RED + (255,)), mask=red)
    img = img.resize((SIZE, SIZE), Image.LANCZOS)
    img.save(out)


if __name__ == "__main__":
    main(sys.argv[1])

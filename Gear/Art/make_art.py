"""Paints gear_atlas.png, the one texture of the clipboard and the glasses frame (the models and the icons come from
build_clipboard.py and build_glasses.py).

    python3 Gear/Art/make_art.py        (writes next to this script; the handwriting is kept in handwriting.png)

Layout in a 512-unit square, y down (drawn at twice that):
    paper   (0,0)-(300,420)     lined page with handwritten notes
    board   (320,0)-(512,200)   varnished wood
    clip    (320,220)-(512,300) brushed steel
    black   (320,320)-(416,416) black acetate (glasses frame)
    lens    (416,320)-(512,416) lens, when the game has no glass material
    swatches (0,436)-(256,500)  32 wide each: page edge, pencil, cut wood, graphite, eraser, brass
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
S = 2
rng = np.random.default_rng(7)
INK = (34, 42, 74, 255)


def cloud(w, h, cells, seed):
    """Smooth noise around 0, about -1..1."""
    a = np.random.default_rng(seed).random((cells[1], cells[0])) * 255
    im = Image.fromarray(a.astype(np.uint8)).resize((w, h), Image.BICUBIC)
    return np.asarray(im, np.float32) / 127.5 - 1


def put(img, box, rgb):
    img.paste(Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8)).convert("RGBA"), (box[0] * S, box[1] * S))


def flat(w, h, colour):
    return np.ones((h * S, w * S, 3), np.float32) * np.array(colour, np.float32)


def paper(img):
    w, h = 300, 420
    a = flat(w, h, (240, 231, 205))
    a += cloud(w * S, h * S, (5, 7), 1)[..., None] * np.array((5, 7, 11)) + rng.normal(0, 2.2, (h * S, w * S, 1))
    yy, xx = np.mgrid[0:h * S, 0:w * S] / S
    edge = np.minimum(np.minimum(xx, w - xx), np.minimum(yy, h - yy))
    a *= (1 - 0.16 * np.exp(-edge / 9))[..., None] ** np.array((.7, 1, 1.6))
    ring = np.hypot(xx - 238, yy - 362)                                   # somebody put their mead down on it
    k = (np.exp(-((ring - 40) / 1.8) ** 2) * .34 + np.exp(-((ring - 36) / 5) ** 2) * .10) * (0.7 + 0.5 * cloud(w * S, h * S, (9, 11), 4))
    a = a * (1 - k[..., None]) + np.array((150, 92, 36)) * k[..., None]
    put(img, (0, 0), a)
    page = Image.new("RGBA", (w * S, h * S)); d = ImageDraw.Draw(page)
    for y in range(44, 420, 26):
        d.line((0, y * S, w * S, y * S), fill=(120, 150, 190, 120), width=2)
    d.line((34 * S, 0, 34 * S, h * S), fill=(200, 90, 90, 150), width=3)
    notes = Image.open(os.path.join(HERE, "handwriting.png"))
    # rows of the old page that are kept, in their new order (row 0 = the heading)
    for new, old in enumerate((0, 1, 3, 4, 6, 9, 10)):
        strip = notes.crop((38, 23 + old * 26, 300, 51 + old * 26)).resize((262 * S, 28 * S), Image.LANCZOS)
        strip.putalpha(strip.getchannel("A").point(lambda v: min(255, int(v * 1.9))))
        page.alpha_composite(strip, (38 * S, (49 + new * 26) * S))
    # ticks in the margin
    for row in (1, 2, 3):
        x, y = 15 * S, (66 + row * 26) * S
        d.line((x - 8, y - 4, x - 1, y + 5, x + 14, y - 16), fill=(40, 120, 66, 255), width=5, joint="curve")
    # a bubbling flask, drawn by hand (each stroke wobbles a little)
    def stroke(points, width=4, fill=INK):
        out = []
        for (x0, y0), (x1, y1) in zip(points, points[1:]):
            for t in np.linspace(0, 1, 9):
                out.append(((x0 + (x1 - x0) * t + .5 * math.sin(y0 + t * 7)) * S, (y0 + (y1 - y0) * t + .5 * math.cos(x0 + t * 6)) * S))
        d.line(out, fill=fill, width=width, joint="curve")
    fx, fy = 104, 262
    d.polygon([(int(x * S), int(y * S)) for x, y in ((fx - 25, fy + 92), (fx + 25, fy + 92), (fx + 41, fy + 124), (fx + 36, fy + 133), (fx - 36, fy + 133), (fx - 41, fy + 124))], fill=(76, 170, 96, 130))
    stroke([(fx - 11, fy + 24), (fx - 11, fy + 62), (fx - 42, fy + 124), (fx - 36, fy + 134), (fx + 36, fy + 134), (fx + 42, fy + 124), (fx + 11, fy + 62), (fx + 11, fy + 24)], 5)
    stroke([(fx - 15, fy + 24), (fx + 15, fy + 23)], 6); stroke([(fx - 25, fy + 92), (fx - 8, fy + 95), (fx + 9, fy + 90), (fx + 25, fy + 93)], 4)
    for x, y, r in ((-12, 112, 5), (8, 105, 4), (16, 120, 6), (-2, 78, 4), (3, 50, 3), (-3, 12, 4), (6, -1, 5)):
        d.ellipse(((fx + x - r) * S, (fy + y - r) * S, (fx + x + r) * S, (fy + y + r) * S), outline=INK, width=3)
    stroke([(170, 312), (186, 298), (198, 306), (214, 282), (232, 290), (254, 264)], 5, (170, 50, 44, 255))           # and a chart that goes up
    stroke([(166, 270), (166, 320), (260, 320)], 4); stroke([(245, 263), (255, 263), (254, 273)], 5, (170, 50, 44, 255))
    img.alpha_composite(page, (0, 0))


def board(img):
    w, h = 192, 200
    yy, xx = np.mgrid[0:h * S, 0:w * S] / S
    warp = xx + 7 * cloud(w * S, h * S, (4, 3), 11) + 2.5 * cloud(w * S, h * S, (14, 5), 12)
    grain = .5 + .5 * np.sin(warp * .62 + 3 * np.sin(warp * .11))
    fine = np.asarray(Image.fromarray((rng.random((8, w * S)) * 255).astype(np.uint8)).resize((w * S, h * S), Image.BICUBIC), np.float32) / 255
    a = flat(w, h, (134, 84, 44)) * (0.80 + 0.22 * grain + 0.16 * (fine - .5))[..., None]
    a += cloud(w * S, h * S, (3, 4), 13)[..., None] * 8
    put(img, (320, 0), a)


def steel(img, box, base, seed):
    x0, y0, x1, y1 = box; w, h = x1 - x0, y1 - y0
    streak = np.asarray(Image.fromarray((np.random.default_rng(seed).random((h * S, 6)) * 255).astype(np.uint8)).resize((w * S, h * S), Image.BICUBIC), np.float32) / 255 - .5
    shade = 1 + .20 * np.sin(np.linspace(0, math.pi, h * S))[:, None] - .1 + .16 * streak
    put(img, (x0, y0), flat(w, h, base) * shade[..., None])


def main():
    img = Image.new("RGBA", (512 * S, 512 * S), (40, 40, 40, 255))
    paper(img); board(img); steel(img, (320, 220, 512, 300), (150, 156, 164), 3)
    put(img, (320, 320), flat(96, 96, (24, 24, 27)) + rng.normal(0, 2, (96 * S, 96 * S, 1)))
    put(img, (416, 320), flat(96, 96, (70, 130, 134)) + cloud(96 * S, 96 * S, (3, 3), 9)[..., None] * 18)
    for i, c in enumerate(((226, 215, 186), (214, 150, 38), (214, 172, 118), (40, 40, 44), (196, 104, 96), (178, 138, 62))):
        put(img, (i * 32, 436), flat(32, 64, c) + rng.normal(0, 4, (64 * S, 32 * S, 1)))
    img.convert("RGB").save(os.path.join(HERE, "gear_atlas.png"), optimize=True)
    print("wrote gear_atlas.png")


if __name__ == "__main__":
    main()

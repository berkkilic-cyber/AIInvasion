#!/usr/bin/env python3
"""
Store screenshots for Robovore, 1290 x 2796, opaque PNG, one set per language.

    python3 Tools/store/compose_screenshots.py            # every language
    python3 Tools/store/compose_screenshots.py en tr      # just these

Shots 1 to 3 are one continuous panorama of the five forms (the three a search result
shows side by side), rendered in the engine without the HUD. The rest are real gameplay
captures on a tilted card, with a cut-out of the robot breaking the frame.

Raw art:   StoreScreenshots/raw/       (panorama-forms.png and cutout-form*.png have alpha)
Captions:  Tools/store/captions.json
Output:    StoreScreenshots/final/<language>/  plus contact-sheet.jpg
"""
import json
import math
import os
import sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RAW = os.path.join(ROOT, "StoreScreenshots", "raw")
OUT = os.path.join(ROOT, "StoreScreenshots", "final")
FONT = os.path.join(ROOT, "Assets", "RogueAI", "Resources", "Fonts", "LilitaOne-Regular.ttf")
CAPTIONS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "captions.json")

W, H = 1290, 2796
ASC_SIZE = (1206, 2622)
INK = (13, 15, 46)            # outlines and shadows
SKY_TOP = (33, 24, 112)
SKY_LOW = (50, 104, 232)
YELLOW = (255, 208, 48)       # scrap
CYAN = (69, 219, 255)         # the dock
WHITE = (255, 255, 255)

# In-game names of the five forms, with where each stands in the panorama (x, y of the label, in panorama pixels).
FORMS = [
    ("VACUUM UNIT", 400, 2040),
    ("HACKED VACUUM", 1010, 1930),
    ("QUADRUPED", 1640, 1560),
    ("HUMANOID", 2290, 1380),
    ("WAR MACHINE", 3330, 2360),
]

# (key in captions.json, output name, raw capture, cut-out form or None, card tilt in degrees, cut-out side)
CARDS = [
    ("fight", "04-idle-robot-rpg", "fight.png", 2, -2.5, "right"),
    ("upgrades", "05-upgrades", "upgrades.png", None, 2.5, None),
    ("war", "06-war-machine", "war-machine.png", 4, -2.5, "left"),
    ("supply", "07-supply-drops", "supply-drop.png", 3, 2.5, "left"),
]


# ---------- Text ----------

_fonts = {}


def font(size):
    if size not in _fonts:
        _fonts[size] = ImageFont.truetype(FONT, size)
    return _fonts[size]


# Lilita One has no Turkish s-cedilla, g-breve or dotted capital I, so they are built from its own parts.
BUILT = {"ş": ("s", "cedilla"), "Ş": ("S", "cedilla"), "ğ": ("g", "breve"), "Ğ": ("G", "breve"), "İ": ("I", "dot")}


def advance(ch, size):
    return font(size).getlength(BUILT[ch][0] if ch in BUILT else ch)


def text_width(text, size):
    return sum(advance(ch, size) for ch in text)


def draw_glyph(mask, x, y, ch, size):
    f = font(size)
    d = ImageDraw.Draw(mask)
    if ch not in BUILT:
        d.text((x, y), ch, font=f, fill=255)
        return
    base, mark = BUILT[ch]
    d.text((x, y), base, font=f, fill=255)
    left, top, right, _ = f.getbbox(base)
    cx = x + (left + right) / 2
    if mark == "cedilla":
        cl, _, cr, _ = f.getbbox("¸")
        d.text((cx - (cl + cr) / 2, y), "¸", font=f, fill=255)
    elif mark == "dot":
        r = size * 0.085
        cy = y + top - size * 0.03 - r
        d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=255)
    else:  # breve: a short smile above the letter
        half, tall, thick = size * 0.15, size * 0.13, max(3, round(size * 0.065))
        bottom = y + top - size * 0.035
        box = (cx - half, bottom - tall * 2, cx + half, bottom)
        d.arc(box, 12, 168, fill=255, width=thick)


def grow(mask, radius):
    """Round dilation: a blurred, thresholded copy of the mask."""
    if radius <= 0:
        return mask
    blurred = mask.filter(ImageFilter.GaussianBlur(radius * 0.62))
    return blurred.point(lambda v: 255 if v > 22 else 0).filter(ImageFilter.GaussianBlur(1.1))


def lettering(text, size, base=WHITE, accent=YELLOW, outline=None, drop=None, angle=0.0):
    """Chunky outlined lettering on a transparent layer. *asterisks* mark the accent colour."""
    outline = round(size * 0.085) if outline is None else outline
    drop = round(size * 0.075) if drop is None else drop
    plain = text.replace("*", "")
    pad = outline + drop + round(size * 0.35)
    w = int(text_width(plain, size)) + pad * 2
    h = int(size * 1.45) + pad * 2
    fill = Image.new("L", (w, h), 0)
    accent_mask = Image.new("L", (w, h), 0)
    x, on = pad, False
    for part in text.split("*"):
        for ch in part:
            draw_glyph(fill, x, pad, ch, size)
            if on:
                draw_glyph(accent_mask, x, pad, ch, size)
            x += advance(ch, size)
        on = not on

    layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    edge = grow(fill, outline)
    if drop:
        layer.paste(INK + (255,), (0, drop), edge)
    layer.paste(INK + (255,), (0, 0), edge)
    layer.paste(base + (255,), (0, 0), fill)
    layer.paste(accent + (255,), (0, 0), accent_mask)
    layer = layer.crop(layer.getbbox())
    if angle:
        layer = layer.rotate(angle, resample=Image.BICUBIC, expand=True)
    return layer


def fit_size(text, size, max_width):
    plain = text.replace("*", "")
    while size > 24 and text_width(plain, size) > max_width:
        size -= 2
    return size


def ribbon(text, size, fill=CYAN, ink=INK, angle=0.0, max_width=W * 0.9):
    """A flat tilted strip with a hard shadow, for the line under a headline."""
    size = fit_size(text, size, max_width - size * 1.2)
    tw = int(text_width(text, size))
    pad_x, pad_y, drop = round(size * 0.6), round(size * 0.3), round(size * 0.14)
    w, h = tw + pad_x * 2, round(size * 1.18) + pad_y * 2
    layer = Image.new("RGBA", (w + drop, h + drop), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    radius = round(h * 0.28)
    d.rounded_rectangle((drop, drop, w + drop - 1, h + drop - 1), radius, fill=INK + (255,))
    d.rounded_rectangle((0, 0, w - 1, h - 1), radius, fill=fill + (255,), outline=INK + (255,), width=max(4, size // 11))
    mask = Image.new("L", (w, h), 0)
    x = pad_x
    for ch in text:
        draw_glyph(mask, x, pad_y - round(size * 0.07), ch, size)
        x += advance(ch, size)
    layer.paste(ink + (255,), (0, 0), mask)
    if angle:
        layer = layer.rotate(angle, resample=Image.BICUBIC, expand=True)
    return layer


def place(img, layer, cx, cy):
    img.alpha_composite(layer, (round(cx - layer.width / 2), round(cy - layer.height / 2)))


# ---------- Backdrop ----------

def backdrop(w, h, focus):
    """Flat sky with a sunburst from `focus`: bold and simple, like the game's own UI."""
    grad = Image.linear_gradient("L").resize((w, h))
    img = Image.composite(Image.new("RGB", (w, h), SKY_LOW), Image.new("RGB", (w, h), SKY_TOP), grad)

    scale = 2
    rays = Image.new("L", (w // scale, h // scale), 0)
    d = ImageDraw.Draw(rays)
    fx, fy = focus[0] / scale, focus[1] / scale
    reach = (w + h) * 2 / scale
    count = 26
    for i in range(count):
        a0 = (i + 0.0) * 2 * math.pi / count
        a1 = (i + 0.5) * 2 * math.pi / count
        d.polygon([(fx, fy), (fx + math.cos(a0) * reach, fy + math.sin(a0) * reach),
                   (fx + math.cos(a1) * reach, fy + math.sin(a1) * reach)], fill=255)
    rays = rays.resize((w, h), Image.BILINEAR).filter(ImageFilter.GaussianBlur(1.5))
    img.paste(Image.new("RGB", (w, h), (120, 170, 255)), (0, 0), rays.point(lambda v: v * 34 // 255))

    glow = Image.new("L", (w // 8, h // 8), 0)
    r = h * 0.42 / 8
    ImageDraw.Draw(glow).ellipse((focus[0] / 8 - r, focus[1] / 8 - r, focus[0] / 8 + r, focus[1] / 8 + r), fill=120)
    glow = glow.filter(ImageFilter.GaussianBlur(r * 0.45)).resize((w, h), Image.BILINEAR)
    img.paste(Image.new("RGB", (w, h), (140, 215, 255)), (0, 0), glow)
    return img.convert("RGBA")


# ---------- Panorama: shots 1 to 3 ----------

def chip(number, name):
    size = 46
    tw = int(text_width(name, size))
    disc = 78
    w, h, drop = disc + tw + 46, disc, 7
    layer = Image.new("RGBA", (w + drop, h + drop), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.rounded_rectangle((drop, drop, w + drop - 1, h + drop - 1), h // 2, fill=INK + (255,))
    d.rounded_rectangle((0, 0, w - 1, h - 1), h // 2, fill=WHITE + (255,), outline=INK + (255,), width=5)
    d.ellipse((5, 5, disc - 6, disc - 6), fill=YELLOW + (255,), outline=INK + (255,), width=5)
    f = font(50)
    nw = f.getlength(str(number))
    d.text(((disc - nw) / 2 - 0.5, 7), str(number), font=f, fill=INK + (255,))
    mask = Image.new("L", (w, h), 0)
    x = disc + 14
    for ch in name:
        draw_glyph(mask, x, 9, ch, size)
        x += advance(ch, size)
    layer.paste(INK + (255,), (0, 0), mask)
    return layer


def panorama(captions):
    scene = Image.open(os.path.join(RAW, "panorama-forms.png")).convert("RGBA")
    assert scene.size == (W * 3, H), scene.size
    sky = backdrop(W * 3, H, (round(W * 3 * 0.83), round(H * 0.6)))
    shots = []
    for i, key in enumerate(("eat", "upgrade", "evolve")):
        hero, sub = captions[key]
        box = (W * i, 0, W * (i + 1), H)
        img = sky.crop(box)
        # The lettering sits behind the scene, so a tall robot stands in front of it.
        size = fit_size(hero, 430, W * 0.86)
        place(img, lettering(hero, size, base=YELLOW, angle=4), W / 2, 395)
        img.alpha_composite(scene.crop(box))
        place(img, ribbon(sub, 62, angle=4), W / 2, 395 + size * 0.5 + 150)
        for n, (name, x, y) in enumerate(FORMS):
            if W * i <= x < W * (i + 1):
                place(img, chip(n + 1, name), x - W * i, y)
        shots.append(("%02d-%s" % (i + 1, key), img.convert("RGB")))
    return shots


# ---------- Gameplay cards: shots 4 on ----------

def sticker(path, height, flip=False):
    """A robot cut-out with a white sticker edge and a hard shadow."""
    cut = Image.open(path).convert("RGBA")
    cut = cut.crop(cut.getbbox())
    if flip:
        cut = cut.transpose(Image.FLIP_LEFT_RIGHT)
    cut = cut.resize((round(cut.width * height / cut.height), height), Image.LANCZOS)
    edge, drop = 16, 18
    pad = edge * 2 + drop
    layer = Image.new("RGBA", (cut.width + pad * 2, cut.height + pad * 2), (0, 0, 0, 0))
    alpha = Image.new("L", layer.size, 0)
    alpha.paste(cut.getchannel("A"), (pad, pad))
    white = grow(alpha, edge)
    ink = grow(alpha, edge + 6)
    layer.paste(INK + (255,), (drop // 2, drop), ink)
    layer.paste(INK + (255,), (0, 0), ink)
    layer.paste(WHITE + (255,), (0, 0), white)
    layer.alpha_composite(cut, (pad, pad))
    return layer


def card(raw, width, tilt):
    shot = Image.open(raw).convert("RGB")
    shot = shot.resize((width, round(shot.height * width / shot.width)), Image.LANCZOS)
    radius, border, drop = 70, 14, 30
    w, h = shot.width + border * 2, shot.height + border * 2
    layer = Image.new("RGBA", (w + drop, h + drop), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.rounded_rectangle((drop, drop, w + drop - 1, h + drop - 1), radius + border, fill=INK + (255,))
    d.rounded_rectangle((0, 0, w - 1, h - 1), radius + border, fill=WHITE + (255,), outline=INK + (255,), width=5)
    mask = Image.new("L", shot.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, shot.width - 1, shot.height - 1), radius, fill=255)
    layer.paste(shot, (border, border), mask)
    return layer.rotate(tilt, resample=Image.BICUBIC, expand=True)


def gameplay(captions, key, raw, form, tilt, side):
    headline, sub = captions[key]
    img = backdrop(W, H, (W // 2, round(H * 0.5)))
    c = card(os.path.join(RAW, raw), 1040, tilt)
    place(img, c, W / 2 + (14 if tilt > 0 else -14), 610 + c.height / 2)
    if form is not None:
        height = {0: 420, 1: 500, 2: 680, 3: 800, 4: 860}[form]
        s = sticker(os.path.join(RAW, "cutout-form%d.png" % form), height, flip=(side == "left"))
        x = W - s.width * 0.40 if side == "right" else s.width * 0.40
        # Its head starts below the load bar, so no part of the HUD is hidden.
        place(img, s, x, 2262 + s.height / 2)
    size = fit_size(headline, 150, W * 0.9)
    place(img, lettering(headline, size, angle=3), W / 2, 215)
    place(img, ribbon(sub, 58, fill=YELLOW, angle=3), W / 2, 215 + size * 0.5 + 105)
    return img.convert("RGB")


# ---------- Product page header and search results asset ----------

HEADER_SIZE = (3840, 1646)
SEARCH_SIZE = (3840, 2560)


def lineup(size, phrase=None):
    """The five forms as stickers, small to large, kept in the middle of the frame (the edges get cropped)."""
    w, h = size
    top = h * 0.30 if phrase else h * 0.05          # room for the phrase
    ground = h * 0.90
    img = backdrop(w, h, (round(w * 0.5), round(ground - (ground - top) * 0.45)))

    floor = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(floor)
    horizon = round(ground - (ground - top) * 0.16)
    d.rectangle((0, horizon, w, h), fill=(158, 206, 222, 255))
    d.rectangle((0, horizon - 14, w, horizon), fill=INK + (255,))
    step = w // 16
    for i in range(-16, 33):   # floor seams running to the horizon's middle
        d.line((w / 2 + (i - 8) * step * 0.35, horizon, w / 2 + (i - 8) * step * 2.2, h), fill=(126, 180, 200, 255), width=6)
    img.alpha_composite(floor)

    tallest = ground - top
    share = [0.20, 0.27, 0.52, 0.66, 1.0]
    centre = [0.215, 0.335, 0.465, 0.60, 0.765]
    for form in range(5):
        s = sticker(os.path.join(RAW, "cutout-form%d.png" % form), round(tallest * share[form]))
        feet = ground + (0.03 * h if form < 2 else 0)
        img.alpha_composite(s, (round(w * centre[form] - s.width / 2), round(feet - s.height + 34)))

    if phrase:
        size_px = fit_size(phrase, round(h * 0.15), w * 0.62)
        place(img, lettering(phrase, size_px, base=YELLOW, angle=2), w / 2, h * 0.16)
    return img.convert("RGB")


def store_assets(dest, captions):
    lineup(HEADER_SIZE).save(os.path.join(dest, "header-3840x1646.png"))
    phrase = " ".join(captions[k][0].capitalize() + "." for k in ("eat", "upgrade", "evolve"))
    if "search" in captions:
        phrase = captions["search"]
    lineup(SEARCH_SIZE, phrase).save(os.path.join(dest, "search-3840x2560.png"))


# ---------- Main ----------

def build(lang, captions):
    dest = os.path.join(OUT, lang)
    os.makedirs(dest, exist_ok=True)
    shots = panorama(captions)
    for key, name, raw, form, tilt, side in CARDS:
        shots.append((name, gameplay(captions, key, raw, form, tilt, side)))
    for name, img in shots:
        assert img.size == (W, H) and img.mode == "RGB"
        img.save(os.path.join(dest, name + ".png"))
        # App Store Connect's main iPhone slot (6.1" / 6.3") takes 1206 x 2622, a 0.3% squeeze from 1290 x 2796.
        os.makedirs(os.path.join(dest, "1206x2622"), exist_ok=True)
        img.resize(ASC_SIZE, Image.LANCZOS).save(os.path.join(dest, "1206x2622", name + ".png"))

    store_assets(dest, captions)

    tile_w, gap = 400, 14
    tile_h = round(tile_w * H / W)
    sheet = Image.new("RGB", (tile_w * len(shots) + gap * (len(shots) + 1), tile_h + gap * 2), (10, 12, 30))
    for i, (_, img) in enumerate(shots):
        # The first three sit flush, as they do in a search result.
        x = gap + i * (tile_w + gap) - (gap * min(i, 2) if i < 3 else gap * 2)
        sheet.paste(img.resize((tile_w, tile_h), Image.LANCZOS), (x, gap))
    sheet.save(os.path.join(dest, "contact-sheet.jpg"), quality=88)
    print(lang, len(shots), "shots ->", dest)


def main():
    with open(CAPTIONS, encoding="utf-8") as f:
        table = json.load(f)
    langs = sys.argv[1:] or [k for k in table if not k.startswith("_")]
    for lang in langs:
        build(lang, table[lang])


if __name__ == "__main__":
    main()

"""Draws the MD LightView icon: a gradient tile, a white page with a folded corner,
the Markdown "M + down arrow" mark, and a small light sparkle."""
import sys
from PIL import Image, ImageDraw, ImageFilter

S = 1024  # master canvas


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def gradient(size, c1, c2):
    g = Image.new("RGBA", (size, size))
    px = g.load()
    for y in range(size):
        for x in range(size):
            t = (x + y) / (2 * (size - 1))
            px[x, y] = lerp(c1, c2, t) + (255,)
    return g


def star(cx, cy, r, inner):
    pts = []
    import math
    for i in range(8):
        a = math.pi / 4 * i - math.pi / 2
        rr = r if i % 2 == 0 else inner
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    return pts


def draw(simple=False):
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

    # Tile
    tile_mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(tile_mask).rounded_rectangle((40, 40, S - 40, S - 40), radius=210, fill=255)
    tile = gradient(S // 4, (56, 189, 248), (79, 70, 229)).resize((S, S), Image.BICUBIC)
    img.paste(tile, (0, 0), tile_mask)

    # Soft top highlight on the tile
    hl = Image.new("L", (S, S), 0)
    ImageDraw.Draw(hl).ellipse((-200, -620, S + 200, 430), fill=46)
    hl = Image.composite(hl, Image.new("L", (S, S), 0), tile_mask)
    img.paste(Image.new("RGBA", (S, S), (255, 255, 255, 255)), (0, 0), hl)

    # Page geometry
    l, t, r, b = 238, 168, 786, 876
    fold = 170 if not simple else 150
    page_mask = Image.new("L", (S, S), 0)
    pd = ImageDraw.Draw(page_mask)
    pd.rounded_rectangle((l, t, r, b), radius=56, fill=255)
    pd.polygon([(r - fold, t - 2), (r + 2, t - 2), (r + 2, t + fold)], fill=0)

    # Shadow
    shadow = page_mask.filter(ImageFilter.GaussianBlur(26))
    shadow_layer = Image.new("RGBA", (S, S), (15, 23, 72, 0))
    shadow_layer.putalpha(shadow.point(lambda v: int(v * 0.45)))
    img.alpha_composite(shadow_layer, (0, 22))

    img.paste(Image.new("RGBA", (S, S), (255, 255, 255, 255)), (0, 0), page_mask)

    # Folded corner
    d = ImageDraw.Draw(img)
    d.polygon([(r - fold, t), (r - fold, t + fold - 18), (r - fold + 18, t + fold), (r, t + fold)],
              fill=(191, 219, 254, 255))

    # Markdown mark: M and down arrow
    ink = (49, 46, 129, 255)
    w = 70 if not simple else 92
    y0, y1 = 470, 724
    d.line([(318, y1), (318, y0), (420, 600), (522, y0), (522, y1)], fill=ink, width=w, joint="curve")
    for p in [(318, y1), (318, y0), (522, y0), (522, y1), (420, 600)]:
        d.ellipse((p[0] - w / 2, p[1] - w / 2, p[0] + w / 2, p[1] + w / 2), fill=ink)
    ax = 668
    d.line([(ax, y0), (ax, 640)], fill=ink, width=w)
    d.ellipse((ax - w / 2, y0 - w / 2, ax + w / 2, y0 + w / 2), fill=ink)
    d.polygon([(ax - 78, 612), (ax + 78, 612), (ax, y1 + 14)], fill=ink)

    # Light sparkle over the folded corner
    if not simple:
        glow = Image.new("L", (S, S), 0)
        ImageDraw.Draw(glow).ellipse((700, 80, 940, 320), fill=150)
        glow = glow.filter(ImageFilter.GaussianBlur(40))
        glow = Image.composite(glow, Image.new("L", (S, S), 0), tile_mask)
        glow_layer = Image.new("RGBA", (S, S), (254, 240, 138, 0))
        glow_layer.putalpha(glow)
        img.alpha_composite(glow_layer)
        d = ImageDraw.Draw(img)
        d.polygon(star(820, 200, 128, 30), fill=(253, 224, 71, 255))
        d.polygon(star(820, 200, 60, 14), fill=(255, 251, 235, 255))
    return img


def main(out_dir):
    full = draw(False)
    simple = draw(True)
    sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]
    frames = []
    for s in sizes:
        src = simple if s <= 32 else full
        frames.append(src.resize((s, s), Image.LANCZOS))
    frames[-1].save(f"{out_dir}/app.ico", format="ICO", sizes=[(s, s) for s in sizes],
                    append_images=frames[:-1])
    full.resize((512, 512), Image.LANCZOS).save(f"{out_dir}/app-512.png")
    # Preview sheet for checking small sizes
    sheet = Image.new("RGBA", (sum(sizes) + 20 * len(sizes) + 532, 532), (243, 244, 246, 255))
    x = 10
    sheet.alpha_composite(full.resize((512, 512), Image.LANCZOS), (x, 10))
    x += 532
    for f in frames:
        sheet.alpha_composite(f, (x, 266 - f.size[1] // 2))
        x += f.size[0] + 20
    sheet.save(f"{out_dir}/../icon-preview.png")


if __name__ == "__main__":
    main(sys.argv[1])

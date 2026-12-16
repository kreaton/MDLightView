"""Draws the MD LightView icon. 64 px and up: a gradient tile, a white page with a folded corner,
the Markdown "M + down arrow" mark and a small light sparkle. 48 px and down: a plain light blue
tile with a large M and arrow, drawn on the pixel grid so it stays sharp."""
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


TILE = (56, 189, 248)      # the light blue of the large icon's top corner
TILE_DARK = (37, 150, 230)  # a touch deeper at the bottom, only for 32 px and up
INK = (30, 27, 95)


def draw_small(s):
    """The small sizes, drawn for their own pixel grid so the strokes stay sharp: a plain
    light blue tile filled by a large M and down arrow. Every edge sits on a whole pixel;
    the image is drawn 8x larger and box-filtered down, so only the diagonals are smoothed."""
    k = 8
    big = s * k
    img = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    mask = Image.new("L", (big, big), 0)
    radius = max(2, round(s * 0.19)) * k
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, big - 1, big - 1), radius=radius, fill=255)
    if s >= 32:
        tile = Image.new("RGBA", (1, 2))
        tile.putpixel((0, 0), TILE + (255,))
        tile.putpixel((0, 1), TILE_DARK + (255,))
        tile = tile.resize((big, big), Image.BILINEAR)
    else:
        tile = Image.new("RGBA", (big, big), TILE + (255,))
    img.paste(tile, (0, 0), mask)

    d = ImageDraw.Draw(img)
    ink = INK + (255,)
    u = lambda v: v * k  # whole pixels to the drawing grid

    # Layout in whole pixels
    w = max(2, round(s * 0.14))           # stroke
    top = round(s * 0.25)
    bottom = s - top                      # glyph spans the middle half
    mx0 = round(s * 0.07)                 # M left edge
    mx1 = round(s * 0.62)                 # M right edge
    mid = (mx0 + mx1) / 2

    # M: two bars, and a V between them that stops halfway down so the M stays open
    d.rectangle((u(mx0), u(top), u(mx0 + w) - 1, u(bottom) - 1), fill=ink)
    d.rectangle((u(mx1 - w), u(top), u(mx1) - 1, u(bottom) - 1), fill=ink)
    vw = w * 0.85                          # the diagonals are a little thinner than the bars
    vy = top + (bottom - top) * 0.58       # centre line of the V's point
    left, right = mx0 + w / 2, mx1 - w / 2
    v = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    ImageDraw.Draw(v).line([(u(left), u(top)), (u(mid), u(vy)), (u(right), u(top))],
                           fill=ink, width=round(u(vw)), joint="curve")
    v_mask = Image.new("L", (big, big), 0)  # square off the V's tops level with the bars
    ImageDraw.Draw(v_mask).rectangle((0, u(top), big, big), fill=255)
    img.paste(v, (0, 0), Image.composite(v.getchannel("A"), Image.new("L", (big, big), 0), v_mask))
    d = ImageDraw.Draw(img)

    # Down arrow: shaft and head, centred in the space right of the M
    gap = max(1, round(s * 0.06))
    ax0 = mx1 + gap
    ax1 = s - round(s * 0.06)
    head_w = ax1 - ax0
    if head_w % 2 != w % 2:  # keep the shaft exactly centred under the head
        ax0 -= 1
        head_w += 1
    sx0 = ax0 + (head_w - w) // 2
    head_top = bottom - max(3, round(head_w * 0.6))
    d.rectangle((u(sx0), u(top), u(sx0 + w) - 1, u(head_top) - 1), fill=ink)
    d.polygon([(u(ax0), u(head_top)), (u(ax1), u(head_top)), (u((ax0 + ax1) / 2), u(bottom))], fill=ink)

    img = Image.composite(img, Image.new("RGBA", (big, big), (0, 0, 0, 0)), mask)
    return img.resize((s, s), Image.BOX)


def main(out_dir):
    full = draw(False)
    sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]
    frames = []
    for s in sizes:
        frames.append(draw_small(s) if s <= 48 else full.resize((s, s), Image.LANCZOS))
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

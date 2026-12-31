"""Makes the MD LightView icon: a grey page with a black Markdown "M + down arrow" across it.
The artwork is logo.png; up to 40 px a plainer version is drawn for each size's own pixel grid,
so it stays sharp at 16 px."""
import os
import sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter

GREY = 153                  # what shows through logo.png's half-transparent page
PAGE = (200, 197, 204)
FOLD = (163, 159, 172)
INK = (0, 0, 0)
LIGHT = (243, 239, 249)     # edge around the ink outside the page, for dark backgrounds


def artwork():
    """logo.png with a solid page. The page is half transparent there, so it would turn white on white
    and nearly black on a dark taskbar."""
    logo = Image.open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "logo.png")).convert("RGBA")
    alpha = logo.getchannel("A")
    solid = Image.new("RGBA", logo.size, (GREY, GREY, GREY, 255))
    solid.alpha_composite(logo)
    solid.putalpha(alpha.point(lambda a: min(255, a * 2 + 1) if a else 0))
    dark = logo.convert("L").point(lambda v: 255 if v < 60 else 0)
    ink = ImageChops.multiply(dark, alpha.point(lambda a: 255 if a > 200 else 0))
    edge = ink.filter(ImageFilter.MaxFilter(13)).filter(ImageFilter.GaussianBlur(1))
    result = Image.new("RGBA", logo.size, LIGHT + (0,))
    result.putalpha(edge)
    result.alpha_composite(solid)
    return result


def draw_small(s):
    """One small icon size, drawn for its own pixel grid so the strokes stay sharp: a grey page with a
    folded corner, filled by a large black M and down arrow. Every edge sits on a whole pixel;
    the image is drawn 8x larger and box-filtered down, so only the diagonals are smoothed."""
    k = 8
    big = s * k
    img = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    mask = Image.new("L", (big, big), 0)
    fold = round(s * 0.24) * k
    d = ImageDraw.Draw(mask)
    d.rounded_rectangle((0, 0, big - 1, big - 1), radius=max(1, round(s * 0.1)) * k, fill=255)
    d.polygon([(big - fold, 0), (big, 0), (big, fold)], fill=0)
    img.paste(Image.new("RGBA", (big, big), PAGE + (255,)), (0, 0), mask)
    ImageDraw.Draw(img).polygon([(big - fold, 0), (big - fold, fold), (big, fold)], fill=FOLD + (255,))

    d = ImageDraw.Draw(img)
    ink = INK + (255,)
    u = lambda v: v * k  # whole pixels to the drawing grid

    # Layout in whole pixels
    w = max(2, round(s * 0.14))           # stroke
    top = round(s * 0.28)
    bottom = s - round(s * 0.2)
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
    sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]
    full = artwork()
    frames = [draw_small(s) if s <= 40 else full.resize((s, s), Image.LANCZOS) for s in sizes]
    frames[-1].save(f"{out_dir}/app.ico", format="ICO", sizes=[(s, s) for s in sizes],
                    append_images=frames[:-1])
    full.save(f"{out_dir}/app-512.png")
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

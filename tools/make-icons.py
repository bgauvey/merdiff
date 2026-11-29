"""Draws the MerDiff app icon as PNG and ICO files.

The geometry matches src/MerDiff.Web/wwwroot/favicon.svg (a 32-unit grid): keep the two in step.
Needs Pillow. Usage:

    python3 tools/make-icons.py src/MerDiff.Web/wwwroot --package src/MerDiff.Web/Package [--preview preview.png]

Writes apple-touch-icon.png (180 px) and favicon.ico (16-256 px) to the web folder, the NuGet
package icon (icon.png, 128 px) to the package folder, and optionally a preview strip of the small
sizes on light and dark backgrounds.
"""
import argparse
import sys
from PIL import Image, ImageDraw

parser = argparse.ArgumentParser(description="Draws the MerDiff app icon.")
parser.add_argument("web", help="the web root to write favicon.ico and apple-touch-icon.png to")
parser.add_argument("--package", help="a folder to write the 128 px NuGet package icon (icon.png) to")
parser.add_argument("--preview", help="a PNG file to write a legibility preview to")
options = parser.parse_args()
OUT = options.web
SUPER = 4  # draw at 4x and downscale for smooth edges


def draw(size: int) -> Image.Image:
    px = size * SUPER
    u = px / 32.0  # one grid unit in pixels

    def r(x, y, w, h):
        return [x * u, y * u, (x + w) * u, (y + h) * u]

    img = Image.new("RGBA", (px, px), (0, 0, 0, 0))

    # Tile: vertical gradient #3b82f6 -> #1e40af, masked by a rounded square, with a dark outline.
    gradient = Image.new("RGBA", (px, px))
    top, bottom = (0x3B, 0x82, 0xF6), (0x1E, 0x40, 0xAF)
    gd = ImageDraw.Draw(gradient)
    for y in range(px):
        t = y / max(px - 1, 1)
        gd.line([(0, y), (px, y)], fill=tuple(round(a + (b - a) * t) for a, b in zip(top, bottom)) + (255,))
    mask = Image.new("L", (px, px), 0)
    ImageDraw.Draw(mask).rounded_rectangle(r(1, 1, 30, 30), radius=6 * u, fill=255)
    img.paste(gradient, (0, 0), mask)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle(r(1, 1, 30, 30), radius=6 * u, outline=(0x1E, 0x3A, 0x8A, 255), width=max(1, round(u)))

    white = (255, 255, 255, 255)
    # Small sizes get slightly heavier strokes so they survive downscaling.
    stroke = 2.0 if size >= 32 else 2.6

    # Connectors.
    for a, b in [((16, 12), (16, 15.5)), ((8.5, 15.5), (23.5, 15.5)), ((8.5, 15.5), (8.5, 18.5)), ((23.5, 15.5), (23.5, 18.5))]:
        d.line([(a[0] * u, a[1] * u), (b[0] * u, b[1] * u)], fill=white, width=round(stroke * u))
    for x, y in [(16, 15.5), (8.5, 15.5), (23.5, 15.5)]:
        rad = stroke * u / 2
        d.ellipse([x * u - rad, y * u - rad, x * u + rad, y * u + rad], fill=white)

    # Parent node, then the added (green) and removed (red) children with white borders.
    d.rounded_rectangle(r(10, 5, 12, 7), radius=1.5 * u, fill=white)
    border = round(1.5 * u)
    d.rounded_rectangle(r(3, 18, 11, 9), radius=1.5 * u, fill=(0x22, 0xC5, 0x5E, 255), outline=white, width=border)
    d.rounded_rectangle(r(18, 18, 11, 9), radius=1.5 * u, fill=(0xEF, 0x44, 0x44, 255), outline=white, width=border)

    # + and − marks.
    w = round(stroke * u)
    d.line([(8.5 * u, 20 * u), (8.5 * u, 25 * u)], fill=white, width=w)
    d.line([(6 * u, 22.5 * u), (11 * u, 22.5 * u)], fill=white, width=w)
    d.line([(20.5 * u, 22.5 * u), (25.5 * u, 22.5 * u)], fill=white, width=w)

    return img.resize((size, size), Image.LANCZOS)


images = {s: draw(s) for s in (16, 24, 32, 48, 64, 128, 180, 256)}

images[180].save(f"{OUT}/apple-touch-icon.png")
if options.package:
    images[128].save(f"{options.package}/icon.png")
images[256].save(f"{OUT}/favicon.ico", sizes=[(s, s) for s in (16, 24, 32, 48, 64, 128, 256)],
                 append_images=[images[s] for s in (16, 24, 32, 48, 64, 128)])

if not options.preview:
    print("ok")
    sys.exit(0)

# A preview strip at actual sizes, on light and dark backgrounds, for checking legibility.
strip = Image.new("RGBA", (16 + 32 + 48 + 128 + 60, 2 * 140), (255, 255, 255, 255))
dark = Image.new("RGBA", (strip.width, 140), (32, 33, 36, 255))
strip.paste(dark, (0, 140))
for row, y0 in [(0, 6), (1, 146)]:
    x = 6
    for s in (16, 32, 48, 128):
        strip.alpha_composite(images[s], (x, y0))
        x += s + 12
strip.save(options.preview)
print("ok")

"""Generate the KeySpammer app icon (multi-resolution .ico)."""

from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "assets"
ASSETS.mkdir(parents=True, exist_ok=True)

S = 1024


def gradient(size, top, bottom):
    width, height = size
    image = Image.new("RGBA", size)
    pixels = image.load()
    for y in range(height):
        t = y / max(1, height - 1)
        color = tuple(round(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,)
        for x in range(width):
            pixels[x, y] = color
    return image


def rounded_mask(size, box, radius):
    mask = Image.new("L", size, 0)
    draw = ImageDraw.Draw(mask)
    draw.rounded_rectangle(box, radius=radius, fill=255)
    return mask


def paste_gradient(canvas, box, radius, top, bottom):
    x0, y0, x1, y1 = box
    grad = gradient((x1 - x0, y1 - y0), top, bottom)
    mask = rounded_mask((x1 - x0, y1 - y0), (0, 0, x1 - x0 - 1, y1 - y0 - 1), radius)
    canvas.paste(grad, (x0, y0), mask)


def main():
    canvas = Image.new("RGBA", (S, S), (0, 0, 0, 0))

    # Soft drop shadow behind the whole tile.
    shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shadow)
    sd.rounded_rectangle((64, 82, 960, 978), radius=224, fill=(0, 0, 0, 110))
    shadow = shadow.filter(ImageFilter.GaussianBlur(26))
    canvas.alpha_composite(shadow)

    # Dark rounded tile.
    paste_gradient(canvas, (54, 44, 970, 960), 230, (24, 39, 55), (9, 16, 25))
    d = ImageDraw.Draw(canvas)
    d.rounded_rectangle((54, 44, 970, 960), radius=230, outline=(51, 79, 106, 255), width=14)

    # Mint keycap with a soft shadow / lower lip.
    key_shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ksd = ImageDraw.Draw(key_shadow)
    ksd.rounded_rectangle((176, 224, 868, 894), radius=174, fill=(0, 0, 0, 145))
    key_shadow = key_shadow.filter(ImageFilter.GaussianBlur(22))
    canvas.alpha_composite(key_shadow)

    paste_gradient(canvas, (164, 158, 860, 854), 178, (151, 249, 220), (60, 203, 168))
    d = ImageDraw.Draw(canvas)
    d.rounded_rectangle((164, 158, 860, 854), radius=178, outline=(188, 255, 235, 210), width=9)
    d.rounded_rectangle((190, 188, 834, 826), radius=154, outline=(22, 104, 87, 75), width=7)
    # Top sheen.
    sheen = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(sheen).rounded_rectangle((204, 192, 820, 300), radius=52, fill=(255, 255, 255, 42))
    sheen = sheen.filter(ImageFilter.GaussianBlur(10))
    canvas.alpha_composite(sheen)

    # Letter K.
    font_path = None
    for candidate in (r"C:\Windows\Fonts\seguibl.ttf", r"C:\Windows\Fonts\segoeuib.ttf", r"C:\Windows\Fonts\arialbd.ttf"):
        if Path(candidate).exists():
            font_path = candidate
            break
    if font_path is None:
        raise SystemExit("No suitable bold font found for the icon.")
    font = ImageFont.truetype(font_path, 650)
    d = ImageDraw.Draw(canvas)
    text_xy = (S / 2 + 4, 510)

    letter_shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(letter_shadow).text(
        (text_xy[0] + 14, text_xy[1] + 22), "K", font=font, fill=(3, 67, 55, 100), anchor="mm"
    )
    letter_shadow = letter_shadow.filter(ImageFilter.GaussianBlur(10))
    canvas.alpha_composite(letter_shadow)
    d = ImageDraw.Draw(canvas)
    d.text(text_xy, "K", font=font, fill=(6, 35, 32, 255), anchor="mm")

    png_path = ASSETS / "keyspammer-icon-256.png"
    canvas.resize((256, 256), Image.Resampling.LANCZOS).save(png_path)

    ico_path = ASSETS / "keyspammer.ico"
    canvas.save(
        ico_path,
        format="ICO",
        sizes=[(16, 16), (20, 20), (24, 24), (32, 32), (40, 40), (48, 48), (64, 64), (128, 128), (256, 256)],
    )
    print(f"Wrote {ico_path} ({ico_path.stat().st_size} bytes)")
    print(f"Wrote {png_path}")


if __name__ == "__main__":
    main()

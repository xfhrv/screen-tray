from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "assets"
W, H = 1200, 760


def font(name, size):
    candidates = [
        Path(r"C:\Windows\Fonts") / name,
        Path(r"C:\Windows\Fonts\msyh.ttc"),
    ]
    for p in candidates:
        if p.exists():
            try:
                return ImageFont.truetype(str(p), size)
            except Exception:
                pass
    return ImageFont.load_default()


def rounded_mask(size, radius):
    mask = Image.new("L", size, 0)
    d = ImageDraw.Draw(mask)
    d.rounded_rectangle((0, 0, size[0] - 1, size[1] - 1), radius=radius, fill=255)
    return mask


def rounded_shadow(canvas, box, radius, shadow=38, offset=(0, 20), opacity=115):
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    x0, y0, x1, y1 = box
    d.rounded_rectangle(
        (x0 + offset[0], y0 + offset[1], x1 + offset[0], y1 + offset[1]),
        radius=radius,
        fill=(0, 0, 0, opacity),
    )
    layer = layer.filter(ImageFilter.GaussianBlur(shadow))
    canvas.alpha_composite(layer)


base = Image.new("RGBA", (W, H), "#F4F0E4")

# Soft paper grain / glow.
glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
gd = ImageDraw.Draw(glow)
gd.ellipse((-220, -280, 660, 540), fill=(35, 120, 96, 30))
gd.ellipse((820, 400, 1460, 1040), fill=(210, 160, 40, 22))
base.alpha_composite(glow.filter(ImageFilter.GaussianBlur(100)))

panel = (58, 56, 1142, 704)
rounded_shadow(base, panel, 34, shadow=30, offset=(0, 18), opacity=90)
panel_layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
pd = ImageDraw.Draw(panel_layer)
pd.rounded_rectangle(panel, radius=34, fill=(10, 52, 42, 255))
# Vertical sheen inside the panel.
sheen = Image.new("RGBA", (W, H), (0, 0, 0, 0))
sd = ImageDraw.Draw(sheen)
for y in range(56, 705):
    t = (y - 56) / (704 - 56)
    r = int(13 + (7 - 13) * t)
    g = int(70 + (38 - 70) * t)
    b = int(55 + (30 - 55) * t)
    sd.line((58, y, 1142, y), fill=(r, g, b, 255))
panel_mask = Image.new("L", (W, H), 0)
ImageDraw.Draw(panel_mask).rounded_rectangle(panel, radius=34, fill=255)
sheen.putalpha(panel_mask)
panel_layer.alpha_composite(sheen)
base.alpha_composite(panel_layer)

# Faint dot grid on the panel.
dots = Image.new("RGBA", (W, H), (0, 0, 0, 0))
dd = ImageDraw.Draw(dots)
for x in range(100, 1100, 34):
    for y in range(100, 670, 34):
        dd.ellipse((x, y, x + 2, y + 2), fill=(255, 255, 255, 20))
base.alpha_composite(dots)

# App icon.
icon = Image.open(ASSETS / "icon-256.png").convert("RGBA").resize((220, 220), Image.LANCZOS)
icon_shadow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
isd = ImageDraw.Draw(icon_shadow)
isd.rounded_rectangle((130, 160, 350, 380), radius=46, fill=(0, 0, 0, 120))
icon_shadow = icon_shadow.filter(ImageFilter.GaussianBlur(26))
base.alpha_composite(icon_shadow)
base.alpha_composite(icon, (130, 150))

# Left copy.
draw = ImageDraw.Draw(base)
draw.text((130, 420), "屏幕小管家", font=font("msyhbd.ttc", 46), fill=(248, 244, 232, 255))
draw.text((132, 484), "旋转屏幕 · 开关 HDR", font=font("msyh.ttc", 24), fill=(169, 204, 184, 255))
draw.rounded_rectangle((130, 542, 366, 586), radius=22, outline=(124, 172, 148, 180), width=1)
draw.text((150, 552), "WINDOWS 托盘工具", font=font("msyh.ttc", 16), fill=(172, 207, 188, 255))
draw.text((130, 628), "右键托盘图标，两步搞定。", font=font("msyh.ttc", 17), fill=(142, 181, 160, 255))

# Right menu card.
menu = Image.open(ASSETS / "menu-preview.png").convert("RGBA")
menu_box = (704, 148, 704 + menu.width, 148 + menu.height)
rounded_shadow(base, menu_box, 10, shadow=30, offset=(0, 18), opacity=120)
base.alpha_composite(menu, (704, 148))

# Small caption + pointer line.
draw = ImageDraw.Draw(base)
draw.text((704, 104), "右键菜单", font=font("msyh.ttc", 15), fill=(147, 187, 166, 255))
draw.line((704, 128, 835, 128), fill=(111, 158, 135, 120), width=1)

# Tiny tray icon near the bottom of the card, with a caption.
tray_icon = Image.open(ASSETS / "icon-256.png").convert("RGBA").resize((42, 42), Image.LANCZOS)
base.alpha_composite(tray_icon, (704, 592))
draw = ImageDraw.Draw(base)
draw.rounded_rectangle((760, 598, 938, 634), radius=18, fill=(255, 255, 255, 22))
draw.text((774, 606), "任务栏托盘图标", font=font("msyh.ttc", 14), fill=(177, 209, 191, 255))

flat = Image.new("RGBA", (W, H), "#F4F0E4")
flat.alpha_composite(base)
flat.convert("RGB").save(ASSETS / "screentray-hero.png", "PNG", optimize=True)
print(ASSETS / "screentray-hero.png")

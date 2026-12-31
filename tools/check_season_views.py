"""Validate the 0.11.0 preview set and winter materials after a fresh scene load."""
from pathlib import Path
from PIL import Image

folder = Path(__file__).resolve().parents[1] / "Audit" / "SeasonViews"
images = [f"{label}{i}" for i in range(4) for label in ("Lake", "Bank", "Gate", "Outfit")]
images += ["MealPudding", "MealNoodles", "MealSandwich", "NightWish"]
for name in images:
    with Image.open(folder / (name + ".png")) as picture:
        if min(picture.size) < 200 or picture.format != "PNG":
            raise ValueError(f"Invalid capture {name}")
        picture.verify()

# Offscreen 540x960 winter front view. An obsolete index buffer can make the
# pullover sample shoe or skin textures while still passing the magenta test.
with Image.open(folder / "Outfit3.png") as winter:
    if winter.size != (540, 960):
        raise ValueError("Update the sample regions for the new preview resolution")
    pixels = winter.load()
    for part, x0, y0, x1, y1 in [
        ("collar", 199, 268, 260, 287), ("torso", 194, 307, 267, 410),
        ("left sleeve", 130, 285, 195, 348), ("right sleeve", 283, 320, 316, 408)
    ]:
        count = 0
        for y in range(y0, y1):
            for x in range(x0, x1):
                r, g, b = pixels[x, y][:3]
                count += r - g > 29 and b - g > 9
        ratio = count / ((x1 - x0) * (y1 - y0))
        if ratio < 0.28:
            raise ValueError(f"Check winter {part} texture on fresh load, pink coverage {ratio:.1%}")
        print(f"PASS Winter {part} pink coverage {ratio:.1%}")
print(f"PASS {len(images)} PNG captures")

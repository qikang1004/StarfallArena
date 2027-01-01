"""Bake the read-only Gemini V2 originals. Run from anywhere with Python, Pillow and NumPy."""
from pathlib import Path
import uuid

import numpy as np
from PIL import Image, ImageDraw

ASSETS = Path(__file__).resolve().parents[1] / "Assets"
SOURCE = ASSETS / "Art/GeminiAssets_V2"
OUTPUT = ASSETS / "Resources"
HEROES = ("starbud", "flamehorn", "ember", "gale", "tide", "moss", "dusk")
BRUSH_GUID = "14dde71a2cf448229293158231d39e70"
# The body's axis is more stable than the bounding box of the alternating feet,
# weapon tips and capes. Coordinates in the original cell, from the left.
PIVOTS = {
    "hero_gale_run": 416, "hero_gale_side_run": 416, "hero_gale_back_run": 410,
    "hero_starbud_run": 414, "hero_starbud_side_run": 429, "hero_starbud_back_run": 416,
    "minion_blue_ranged": 505, "minion_blue_ranged_side": 478, "minion_blue_ranged_back": 406,
    "minion_red_ranged": 505, "minion_red_ranged_side": 478, "minion_red_ranged_back": 500,
    "boss_startide": 523, "boss_startide_side": 510, "boss_startide_back": 510,
}


def meta(path, android_size=512):
    # Never replace existing GUIDs or local importer overrides.
    target = Path(str(path) + ".meta")
    if target.exists():
        return
    template = OUTPUT / ("UnitSprites.meta" if path.is_dir() else "UnitSprites/hero_starbud.png.meta")
    lines = template.read_text(encoding="utf8").splitlines()
    key = "starfall/gemini-v2/" + path.relative_to(OUTPUT).as_posix()
    lines[1] = "guid: " + (BRUSH_GUID if path.stem == "BrushAtlas" else uuid.uuid5(uuid.NAMESPACE_URL, key).hex)
    settings = "\n".join(line.rstrip() for line in lines) + "\n"
    if path.parent.name == "Loading" or path.stem == "BrushAtlas":
        settings = settings.replace("maxTextureSize: 512", "maxTextureSize: 2048")
    if path.parent.name in ("Loading", "VFX", "Portraits", "ShopIcons"):
        settings = settings.replace("enableMipMap: 1", "enableMipMap: 0")
    if android_size != 512:
        original = "buildTarget: Android\n    maxTextureSize: 512"
        if original not in settings:
            raise ValueError(f"Missing Android texture settings in {template}")
        settings = settings.replace(original, f"buildTarget: Android\n    maxTextureSize: {android_size}")
    target.write_text(settings, encoding="utf8")


def save(group, name, image, android_size=512):
    folder = OUTPUT / group
    folder.mkdir(exist_ok=True)
    meta(folder)
    path = folder / (name + ".png")
    image.save(path)
    meta(path, android_size)


def clear_corner(alpha):
    # Preserve opaque artwork crossing into the corner (Moss/Tide shoulders).
    # Only remove components confined to the outer 80px square.
    patch = alpha.crop((alpha.width-81, alpha.height-81, alpha.width, alpha.height))
    mask = patch.point(lambda v: 255 if v else 0)
    for i in range(81):
        for xy in ((0, i), (i, 0)):
            if mask.getpixel(xy) == 255:
                ImageDraw.floodfill(mask, xy, 128)
    patch.paste(0, mask=mask.point(lambda v: 255 if v == 255 else 0))
    alpha.paste(patch, (alpha.width-81, alpha.height-81))


def clean(source):
    # Discard near-invisible matte noise before it can affect bounds or write depth.
    alpha = source.getchannel("A").point(lambda v: max(0, round((v-22)*255/233)))
    clear_corner(alpha)
    source.putalpha(alpha)
    return source


def shrink(cell, size):
    # Lanczos on premultiplied colour. Unity's alphaIsTransparency then extends
    # edge RGB into transparent texels before compression and mip generation.
    return cell.convert("RGBa").resize(size, Image.Resampling.LANCZOS).convert("RGBA")


def align(cell, name, shop=False, *, pivot=None, scale=None):
    alpha = cell.getchannel("A")
    left, top, right, bottom = alpha.point(lambda v: 255 if v >= 50 else 0).getbbox()
    if pivot is None:
        pivot = PIVOTS.get(name, (left+right)/2)
    size = 256 if shop else 512
    if scale is None:
        scale = min((size*.47)/max(pivot-left, right-pivot), (size*.88)/(bottom-top))
    # Include the soft edge outside the measurement box, without adding a hard cut.
    cut = cell.crop((left-8, top-8, right+8, bottom+8))
    ink = shrink(cut, (round(cut.width*scale), round(cut.height*scale)))
    canvas = Image.new("RGBA", (size, size))
    x = round(size/2-(pivot-left+8)*ink.width/cut.width)
    y = (size-ink.height)//2 if shop else 481-ink.height+round(8*scale)
    canvas.paste(ink, (x, y))
    return canvas


def brush(cell):
    # Solve RGB = foreground * opacity for the original black backing. Keep
    # highlights saturated and reserve 6px of padding even at the atlas seams.
    rgb = np.asarray(cell.resize((244, 244), Image.Resampling.LANCZOS), dtype=np.float32)
    rgb = np.maximum(rgb-10, 0)*(255/245)
    alpha = rgb.max(axis=2)
    color = rgb*(255/np.maximum(1, alpha))[:, :, None]
    ink = Image.fromarray(np.dstack((color, alpha)).round().clip(0, 255).astype("uint8"))
    result = Image.new("RGBA", (256, 256))
    result.paste(ink, (6, 6))
    return result


def bake():
    atlas = Image.new("RGBA", (2048, 1024))
    counts = {}
    for path in sorted(SOURCE.rglob("*.png")):
        name = path.stem
        if path.parent == SOURCE:
            if name == "Starlit Valley MOBA Battle":
                with Image.open(path) as cover:
                    # ETC2 requires complete 4x4 blocks. Only the last row is discarded.
                    save("Loading", "StarlitValley", cover.crop((0, 0, cover.width//4*4, cover.height//4*4)).convert("RGB"))
            continue
        category = int(path.parent.name[:2])
        group = {1:"EnvSprites", 2:"EnvSprites", 3:"UnitSprites", 4:"StructureParts",
                 5:"RunCycles", 6:"VFX", 7:"ShopIcons" if name == "Shop_Items" else "Portraits"}[category]
        cols, rows, width = ((1, 1, 1024) if group in ("Portraits", "UnitSprites") else
                             (3, 2, 832) if group in ("RunCycles", "ShopIcons") else (2, 2, 1024))
        with Image.open(path) as source:
            if source.size != (cols*width, rows*width) or source.mode != ("RGB" if category == 6 else "RGBA"):
                raise ValueError(f"Unexpected source format: {path}")
            if category == 6:
                # On black sheets use brightness as the isolation mask before resizing.
                value = source.convert("HSV").getchannel("V")
                alpha = value.point(lambda v: v if v > 10 else 0)
                clear_corner(alpha)
                source.paste((0, 0, 0), mask=alpha.point(lambda v: 0 if v else 255))
            else:
                clean(source)
            for i in range(5 if group == "ShopIcons" else cols*rows):
                x, y = i%cols*width, i//cols*width
                cell = source.crop((x, y, x+width, y+width))
                if category == 6:
                    image = brush(cell)
                    slot = 4*HEROES.index(name.removeprefix("VFX_")) + i
                    atlas.paste(image, (slot%8*256, slot//8*256))
                elif group == "Portraits":
                    image = shrink(cell, (256, 256))
                else:
                    image = align(cell, name, group == "ShopIcons")
                save(group, name if cols == 1 else f"{name}_{i}", image)
                counts[group] = counts.get(group, 0)+1
    expected = dict(EnvSprites=24, UnitSprites=9, StructureParts=20, RunCycles=36,
                    VFX=28, Portraits=7, ShopIcons=5)
    if counts != expected or not (SOURCE / "Starlit Valley MOBA Battle.png").is_file():
        raise ValueError(f"Incomplete set: {counts}")
    save("VFX", "BrushAtlas", atlas)
    print(counts, "+ loading cover and brush atlas")


if __name__ == "__main__":
    bake()

"""Run after STARFALL_RECORD=1 and the HeroPortraitsReuseBattleMeshes PlayMode test."""

import argparse
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw


MOBILE = Path(__file__).resolve().parents[1]
ATLAS = MOBILE / "Assets/Resources/HeroAtlas.png"
POSES = MOBILE.parent / "output/heroes"
# HeroId order. Starbud's HUD portrait lives in HudAtlas instead.
HEROES = {
    "Starbud": None,
    "Ember": ("#ff721d", "#560d39"),
    "Tide": ("#0fdcff", "#132366"),
    "Gale": ("#18e9ae", "#073454"),
    "Moss": ("#c3e338", "#153c39"),
    "Dusk": ("#b867ff", "#29115d"),
}


def isolate(name):
    image = Image.open(POSES / (name + ".png")).convert("RGB")
    if image.size != (768, 768):
        raise ValueError(f"{name}: expected a 768px square Unity portrait")
    # The render target is single-sampled. Key only the exact clear colour so
    # Dusk's purple highlights stay opaque. Downsampling smooths the silhouette.
    backdrop = Image.new("RGB", image.size, "#ff00ff")
    mask = ImageChops.difference(image, backdrop).convert("L").point(lambda v: 255 if v else 0)
    bounds = mask.getbbox()
    if not bounds or min(bounds[:2]) == 0 or max(bounds[2:]) == 768:
        raise ValueError(f"{name}: empty silhouette or clipped by the camera")
    model = Image.new("RGBA", image.size)
    model.paste(image, mask=mask)
    return model


def preview(model):
    x, y, right, bottom = model.getbbox()
    radius = max(right - x, bottom - y) // 2 + 14
    cx, cy = (x + right) // 2, (y + bottom) // 2
    return model.crop((cx - radius, cy - radius, cx + radius, cy + radius))


def portrait(model, name, light, dark):
    # Frame the head joint independently of the weapon's effect on the bounds.
    cy, radius = (302, 256) if name == "Gale" else (318, 234)
    crop = model.crop((384 - radius, cy - radius, 384 + radius, cy + radius))
    size = (512, 512)
    face = Image.new("RGB", size, light)
    face.paste(dark, (0, 0, *size), Image.radial_gradient("L").resize(size))
    rays = ImageDraw.Draw(face, "RGBA")
    for angle in range(0, 360, 15):
        rays.pieslice((0, 0, 512, 512), angle, angle + 5, (255, 255, 255, 22))
    rays.ellipse((22, 22, 490, 490), outline=(255, 255, 255, 55), width=6)
    crop = crop.resize(size, Image.Resampling.LANCZOS)
    face.paste(crop, (0, 0), crop)
    circle = Image.new("L", size)
    ImageDraw.Draw(circle).ellipse((8, 8, 503, 503), fill=255)
    face.putalpha(circle)
    return face


def bake():
    atlas = Image.open(ATLAS).convert("RGBA")
    if atlas.size != (1024, 1024):
        raise ValueError("Unexpected HeroAtlas layout")

    def put(index, tile):
        atlas.paste(tile.resize((256, 256), Image.Resampling.LANCZOS),
                    (index % 4 * 256, index // 4 * 256))

    # Match HeroSelection.LoadHeroArt. Leave the five unused cells intact.
    for index, (name, colors) in enumerate(HEROES.items()):
        model = isolate(name)
        put(index, preview(model))
        if colors:
            put(5 + index, portrait(model, name, *colors))
    return atlas


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=ATLAS)
    args = parser.parse_args()
    bake().save(args.output, optimize=True)

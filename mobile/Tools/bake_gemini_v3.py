"""Cut the 15 approved run sheets. Keep the V2 originals and V3 candidates separate."""
from PIL import Image

from bake_gemini_v2 import ASSETS, align, clean, save

SOURCE = ASSETS / "Art/GeminiAssets_V3/01_HeroRunCycles"
# Front, side, back: (body axis in the 832px cell, scale relative to the idle card).
# Measured against the upper body, excluding the feet, weapon tips and trailing cloth.
# Use one scale per sheet so stride width never resizes the character.
RUNS = {
    "ember":     ((418, .555), (434, .572), (389, .560)),
    "tide":      ((420, .609), (425, .600), (406, .612)),
    "moss":      ((420, .620), (417, .620), (473, .640)),
    "dusk":      ((388, .619), (332, .617), (502, .610)),
    "flamehorn": ((472, .619), (345, .620), (370, .624)),
}
# Matches ArenaArt.RunningFrames. Dusk's off-centre blade needs 291px on one side.
CARD_SCALE = 1.2


def frames(path, pivot, scale):
    with Image.open(path) as sheet:
        if sheet.mode != "RGBA" or sheet.size != (2496, 1664):
            raise ValueError(f"Expected a 3x2 RGBA run sheet: {path}")
        clean(sheet)
        for index in range(6):
            x, y = index % 3 * 832, index // 3 * 832
            cell = sheet.crop((x, y, x + 832, y + 832))
            box = cell.getbbox()
            if not box or min(box[0], box[1], 832-box[2], 832-box[3]) < 1:
                raise ValueError(f"Blank or clipped source cell: {path} #{index}")
            frame = align(cell, path.stem, pivot=pivot, scale=scale/CARD_SCALE)
            left, top, right, bottom = frame.getchannel("A").point(lambda v: 255 if v >= 50 else 0).getbbox()
            if min(left, top, 512-right) < 8 or abs(bottom-481) > 1:
                raise ValueError(f"Check run padding and foot contact: {path} #{index}")
            yield frame


def bake():
    sheets = {f"hero_{hero}{view}_run": pair for hero, views in RUNS.items()
              for view, pair in zip(("", "_side", "_back"), views)}
    if {p.stem for p in SOURCE.glob("*.png")} != set(sheets):
        raise ValueError(f"Expected all 15 hero run sheets in {SOURCE}")
    for name, (pivot, scale) in sheets.items():
        cycle = list(frames(SOURCE / (name + ".png"), pivot, scale))
        if len({frame.tobytes() for frame in cycle}) != 6:
            raise ValueError(f"Repeated pose in {name}")
        for index, frame in enumerate(cycle):
            save("RunCycles", f"{name}_{index}", frame, android_size=256)
    print(f"Baked {len(sheets)*6} run frames from {len(sheets)} sheets")


if __name__ == "__main__":
    bake()

"""Bake the supplied garden paintings into the mobile battlefield. World +Z points up. Alpha stores the moving water mask.
Uses the same local Pillow and NumPy tools as the portrait and screenshot workflow.
"""
from math import cos, pi, sin
from pathlib import Path
from random import Random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageOps

ART = Path(__file__).resolve().parents[1] / "Assets" / "Art"
REF = ART / "RefSupplement"
W, H, SCALE = 2048, 1536, 32
WATER_ALPHA = 63
rng = Random(587)
noise = np.random.default_rng(587)
x = (np.arange(W, dtype=np.float32)[None, :] + .5 - W / 2) / SCALE
z = (H / 2 - .5 - np.arange(H, dtype=np.float32)[:, None]) / SCALE


def wash(cols, rows):
    field = noise.standard_normal((rows, cols), dtype=np.float32)
    return np.asarray(Image.fromarray(field).resize((W, H), Image.Resampling.BICUBIC))


def mix(base, tint, weight):
    w = np.clip(weight, 0, 1)[..., None]
    return base * (1 - w) + np.asarray(tint, dtype=np.float32) * w


def route_distance(ax, az, bx, bz):
    dx, dz = bx-ax, bz-az
    u, v = abs(x)-ax, abs(z)-az
    t = np.clip((u * dx + v * dz) / (dx*dx + dz*dz), 0, 1)
    return np.hypot(u - t*dx, v - t*dz)


def reflected(length, position):
    # Mirror at the end of each sample instead of joining unrelated cut edges.
    return abs(position.astype(np.int32) % (2*length-2) - (length-1))


def terrain():
    paint = Image.open(REF / "01_ground_2048x1536_v2.png")
    # Use only uninterrupted grass and water. The reference bridges, paths and
    # camps don't line up with the simulation, so they must not be tiled here.
    grass = paint.crop((1200, 12, 1620, 138))
    detail = np.asarray(grass, dtype=np.float32) - np.asarray(grass.filter(ImageFilter.GaussianBlur(16)))
    river = np.asarray(paint.crop((969, 372, 1087, 665)))
    # Large pools of cool shadow between sunny lane verges. No isolated bright grass dots.
    broad = wash(13, 12) + wash(37, 29) * .32
    brush = wash(124, 152) * .58 + wash(270, 320) * .31 + wash(480, 650) * .11
    path = np.minimum.reduce([route_distance(3, 0, 25, 0), route_distance(3, 14, 16, 14),
                              route_distance(16, 14, 25, 0)])
    edge = path + .10*brush + .12*broad
    field = mix((45, 129, 104), (133, 192, 92), .46 + broad*.16 + brush*.09 + (3.8-path)*.065)
    field += detail[reflected(grass.height, z*31+x*6), reflected(grass.width, x*31-z*6)] * .84
    field = mix(field, (32, 86, 87), np.maximum(abs(x)-27, abs(z)-19)*.19)
    field = mix(field, (154, 190, 94), .64 - abs(edge-2.33)*.85)
    field = mix(field, (132, 141, 93), (2.19-edge)*3)
    path_stone = mix((168, 150, 125), (218, 199, 158), .95 - path*.24 + .09*broad + .08*brush)
    field = mix(field, path_stone, (2.07-edge)*4)

    # Shore gradients use the same meandering centreline as the plants and shore rocks.
    u = x - .43*np.sin(z*.45) - .19*np.sin(z*1.35)
    shore = abs(u) + .08*brush + .09*broad
    water = mix((33, 119, 153), (68, 194, 188), (abs(u)/2.15)**1.45 + .12*broad)
    sample = river[reflected(len(river), z*SCALE), np.clip(59 + u*25, 0, 117).astype(np.int32)]
    water = mix(water, sample, .72 - abs(u)*.21)
    water = mix(water, (141, 222, 194), (shore-1.73)*1.7)
    water = mix(water, (206, 244, 219), .77-abs(shore-2.19)*9)
    field = mix(field, (37, 109, 91), (2.72-shore)*2.6)
    field = mix(field, (114, 153, 117), (2.46-shore)*8)
    mask = np.clip((2.31-shore)*10, 0, 1)
    field = mix(field, water, mask)
    # Soft cast shadows sit underneath the boardwalks and the islands.
    dz = np.minimum(abs(z-.16), abs(abs(z-.16)-14))
    field = mix(field, (23, 54, 76), np.clip(2.86-dz, 0, .52)*np.clip(3.5-abs(x-.08), 0, 1))
    camp = np.hypot(abs(x)-9, (abs(z)-7)*1.18)
    field = mix(field, (56, 115, 85), (2.65-camp-brush*.08)*2.2)
    field = mix(field, (157, 181, 99), (2.35-camp-brush*.06)*3.5)
    field = mix(field, (200, 166, 120), (2.02-camp-brush*.12)*1.8)
    field += (brush*3)[..., None]
    rgba = np.dstack((field, 255-mask*(255-WATER_ALPHA))).clip(0, 255).astype('uint8')
    return Image.fromarray(rgba), path


def xy(a, b):
    return round(W/2 + a*SCALE), round(H/2 - b*SCALE)


def ellipse(a, b, rx, rz, color):
    draw.ellipse((xy(a-rx, b+rz), xy(a+rx, b-rz)), color)


def polygon(points, color):
    draw.polygon([xy(*p) for p in points], color)


def slab(a, b, u, v, shade, face, rim):
    # A broken bevel with a narrow sun-facing lip and a darker south edge.
    corners = [(-1, -.62), (-.74, -1), (.72, -1), (1, -.61), (1, .71), (.8, 1), (-.61, 1), (-1, .52)]
    outline = [(a+u[0]*i+v[0]*j, b+u[1]*i+v[1]*j) for i, j in corners]
    polygon([(i, j-.065) for i, j in outline], shade)
    polygon(outline, rim)
    polygon([(a+.957*(i-a)+.013, b+.925*(j-b)-.016) for i, j in outline], face)


def paving(source, a, b, c, d, box):
    # Both ends run beneath a bridge or terrace. Feather the verges into the
    # existing distance field, leaving the painted stone joints intact.
    width = round(np.hypot(c-a, d-b)*SCALE)
    height = 4*SCALE
    road = source.crop(box).resize((width, height), Image.Resampling.LANCZOS)
    edge = np.minimum(np.arange(height), np.arange(height)[::-1])
    mask = np.clip((edge-1)*14, 0, 225).astype('uint8')
    # Keep the lane quieter than the ivory hero silhouettes.
    road = road.point(lambda v: v*.93 + 8)
    road.putalpha(Image.fromarray(mask[:, None]).resize(road.size))
    road = road.rotate(np.degrees(np.arctan2(d-b, c-a)), Image.Resampling.BICUBIC, expand=True)
    i, j = xy((a+c)/2, (b+d)/2)
    floor.paste(road.convert("RGB"), (i-road.width//2, j-road.height//2), road.getchannel("A"))


def platform(source, a, b, radius, cx, cy, half):
    # Relocate the complete painted inlay, never its surrounding lane or grass.
    r = round(radius*SCALE)
    disc = source.crop((cx-half, cy-half, cx+half, cy+half)).resize((2*r, 2*r), Image.Resampling.LANCZOS)
    i, j = xy(a, b)
    ellipse(a+.07, b-.13, radius*1.03, radius*1.03, '#415F54')
    ellipse(a, b, radius*1.01, radius*1.01, '#596064')
    mask = Image.new("L", disc.size)
    ImageDraw.Draw(mask).ellipse((0, 0, 2*r-1, 2*r-1), fill=255)
    floor.paste(disc, (i-r, j-r), mask.filter(ImageFilter.GaussianBlur(.65)))


def medallion(a, b, radius, metal, stone):
    def point(theta, r):
        return a+cos(theta)*r*radius, b+sin(theta)*r*radius
    for r, col in [(1, '#4C6170'), (.96, metal), (.89, '#475A6D'), (.83, stone)]:
        ellipse(a, b, radius*r, radius*r, col)
    for i in range(8):
        angle = i*pi/4
        tip = point(angle, .81 if i%2==0 else .54)
        polygon([(a, b), point(angle-.55, .23), tip], '#E6B761')
        polygon([(a, b), tip, point(angle+.55, .23)], '#F8DA87')
    ellipse(a, b, .19*radius, .19*radius, metal)
    ellipse(a, b, .12*radius, .12*radius, '#FFF0BC')


def bridge(b):
    # Layered timber, brass inlays and a small blue enamel lozenge at each crossing.
    for w, h, ink in [(3.31, 2.16, '#524558'), (3.26, 2.09, '#865447')]:
        draw.rounded_rectangle((xy(-w, b+h),xy(w, b-h)), radius=8, fill=ink)
    for i in range(-6, 7):
        a = i*.49
        color = rng.choice(['#C58558', '#CD905C', '#D39761', '#C98B58'])
        draw.rounded_rectangle((xy(a-.23,b+2.02),xy(a+.23,b-2.02)), radius=3, fill=color)
        draw.line([xy(a-.18,b-1.92), xy(a-.18,b+1.96), xy(a+.17,b+1.96)], '#E6AB70', 2)
        for _ in range(6):
            u, v = a+rng.uniform(-.14,.16), b+rng.uniform(-1.82,1.08)
            polygon([(u,v),(u+.035,v+.14),(u-.024,v+rng.uniform(.29,.77))], '#B87951')
    for s in (-1, 1):
        for offset, width, ink in [(1.90, 10, '#594453'), (1.91, 5, '#AB6A47'), (1.79, 2, '#F4BE6F')]:
            draw.line([xy(-3.19,b+s*offset),xy(3.19,b+s*offset)], ink, width)
        for i in range(-5, 6):
            ellipse(i*.49, b+s*1.91, .048, .048, '#EBA85B')
        slab(s*3.13,b,(.24,0),(0,2.1),'#465A63','#B6AC90','#E1CA9E')
        for j in range(3):
            u = s*(1.55+j*.42)
            polygon([(u-.19,b), (u,b+.12), (u+.19,b), (u,b-.12)], '#F2C279')
    def lozenge(w, h, color):
        polygon([(-w,b), (0,b+h), (w,b), (0,b-h)], color)
    for width, height, color in [(1.23,.85,'#925435'), (1.16,.79,'#FFD989'),
                                  (1.01,.69,'#AF653C'), (.87,.58,'#D98F48'),
                                  (.66,.47,'#8A4829'), (.58,.41,'#FFDF8E'),
                                  (.43,.3,'#255084'), (.35,.24,'#2670C1')]:
        lozenge(width, height, color)
    polygon([(-.34,b), (0,b+.24), (.34,b), (0,b-.05)], '#5FCBEB')
    polygon([(-.34,b), (0,b+.24), (-.09,b+.04)], '#C7FFFF')
    for side in (-1,1):
        for u, v in ((0,1.12), (0,1.51), (2.84,0)):
            a, z = u*side, b+v*side
            polygon([(a-.115,z),(a,z+.164),(a+.115,z),(a,z-.164)], '#FFDA86')


def stamp(tile, a, b, width, opacity=1, *, flip=False, shadow=False, bank_mask=None):
    # Transparency is coverage only. The destination alpha is reserved for water.
    tile = tile.resize((round(width*SCALE), round(width*SCALE*tile.height/tile.width)),
                       Image.Resampling.LANCZOS)
    if flip:
        tile = ImageOps.mirror(tile)
    i, j = xy(a, b)
    i -= tile.width//2
    j -= tile.height//2
    alpha = tile.getchannel("A").point(lambda v: v*opacity)
    if shadow:
        pad = ImageOps.expand(alpha, 16).filter(ImageFilter.GaussianBlur(5))
        floor.paste(Image.new("RGB", pad.size, (26, 57, 69)), (i-11, j-9),
                    pad.point(lambda v: v*.52))
    floor.paste(tile.convert("RGB"), (i, j), alpha)
    if bank_mask is not None:
        # Only solid shore pixels interrupt the current, never a cast shadow.
        bank_mask.paste(255, (i, j, i+tile.width, j+tile.height), alpha)


def atlas(name):
    image = Image.open(REF / name)
    # The cutouts have near-transparent background specks, including at cell seams.
    image.putalpha(image.getchannel("A").point(lambda v: 0 if v <= 12 else v))
    return image


def scatter(paths):
    sheet = atlas("04_ground_decal_atlas_2048x2048.png")
    tiles = []
    for j in range(0, 2048, 512):
        for i in range(0, 2048, 512):
            tile = sheet.crop((i, j, i+512, j+512))
            tiles.append(tile.crop(tile.getbbox()))
    # Leave an open ribbon of water between the ripples.
    for sign in (-1, 1):
        for index, a, b, width in [(12, -.12, 3.9, 2.35), (13, .26, 5.85, 1.65),
                                    (10, -.28, 17.75, 1.78), (12, .15, 20.7, 2.7)]:
            stamp(tiles[index], sign*a, sign*b, width, .54, flip=sign<0)
    patches = Random(593)
    for _ in range(1050):
        a, b = patches.uniform(-29,29), patches.uniform(-21,21)
        i, j = xy(a,b)
        if abs(a)<3.9 or paths[j,i]<2.47 or np.hypot(abs(a)-25,b)<4.3:
            continue
        if np.hypot(abs(a)-9,abs(b)-7)<2.15:
            continue
        index = patches.choice([0,0,2,2,3,4,7,8] if paths[j,i]<3.2 else [0,2,2,3,3,8,9])
        stamp(tiles[index], a, b, patches.uniform(.78,1.95), patches.uniform(.42,.85),
              flip=patches.random()<.5)
    for side in (-1,1):
        for sign in (-1,1):
            stamp(tiles[1], side*9, sign*7, 3.95, .74)
            stamp(tiles[6], side*9, sign*7, 2.21, .56, flip=side<0)


def gardens(flow):
    canopy = atlas("02_foliage_canopy_2048x2048_v2.png")
    # Bounding boxes overlap. Cut along the transparent gaps between crowns.
    row, col = np.ogrid[:canopy.height, :canopy.width]
    low = row + .4*col > 1637
    left = col - .16*row < 1015
    coverage = np.asarray(canopy.getchannel("A"))
    crowns = []
    for region in (left & ~low, ~left & ~low, low):
        tile = canopy.copy()
        tile.putalpha(Image.fromarray(np.where(region, coverage, 0)))
        crowns.append(tile.crop(tile.getbbox()))

    banks = atlas("03_riverbank_modules_2048x2048_v2.png")
    bend = banks.crop((102,223,931,866))
    ledge = banks.crop((1083,323,1961,816))
    cove = banks.crop((99,1208,948,1750))
    for side in (-1,1):
        for sign in (-1,1):
            # Keep the north-facing light. Only reflect across the river.
            near = bend if side*sign > 0 else ledge
            for piece, a, b, width in [(near,3.69,5.99,3.62), (bend,3.48,10.12,3.19),
                                       (cove,4.38,18.5,4.79)]:
                t = b*sign
                center = .43*sin(.45*t) + .19*sin(1.35*t)
                stamp(piece, center+side*a, t, width, flip=side>0, shadow=True, bank_mask=flow)
            # Frame existing rock gardens and leave the space around each camp clear.
            bank_tree = 1 if side*sign > 0 else 2
            for tree, a, b, width in [(bank_tree,5.78,9.92,3.97), (2,13.4,5.46,3.65),
                                      (2,6.05,5.93,2.56), (2,10.02,10.87,2.94),
                                      (1,14.86,8.88,4.32), (2,16.63,7.24,2.83),
                                      (0,22.34,11.34,5.1), (1,24.74,9.63,4.21),
                                      (2,20.9,14.53,3.86), (2,26.19,5.11,3.29)]:
                stamp(crowns[tree], side*a, sign*b, width, flip=side*sign<0, shadow=True)

    # A varied, overlapping treeline connects the two outside lanes to the 3D forest.
    trees = Random(653)
    for sign in (-1,1):
        for side in (-1,1):
            for a in (27.8,24.6,21.4,18.4,15.1,12.2,9.25,6.05):
                stamp(trees.choice(crowns), side*a, sign*trees.uniform(18.97,20.6),
                      trees.uniform(4.13,5.61), flip=trees.random()<.5, shadow=True)
            for b in (15.6,12.02,8.6,5.1):
                stamp(trees.choice(crowns), side*28.7, sign*b, 4.57, flip=side<0, shadow=True)


if __name__ == "__main__":
    field, paths = terrain()
    floor, flow = field.convert("RGB"), field.getchannel("A")
    scatter(paths)
    gardens(flow)
    floor.putalpha(flow)
    draw = ImageDraw.Draw(floor)

    stone = Image.open(REF / "01_ground_2048x1536.png")
    # Sample unmarked strips between the two outer tower pads and bridgeheads.
    north = (586, 174, 866, 310)
    south = (1182, 1227, 1461, 1351)
    for side in (-1,1):
        for lane in (-14,0,14):
            paving(stone, 3*side, lane, 16*side, lane, north if lane*side>=0 else south)
            paving(stone, 16*side, lane, 25*side, 0, south if lane*side>=0 else north)
            platform(stone, 16*side, lane, 2.39, 644 if side<0 else 1404, 769, 69)
        platform(stone, 25*side, 0, 3.77, 221 if side<0 else 1826, 769, 183)
        platform(stone, 0, side*9, 2.21, 1024, 505, 65)
        medallion(0, side*9, 1.05, '#B591E7', '#736992')
    for lane in (-14,0,14):
        bridge(lane)
    # The Android importer left the non-power-of-two field in RGBA32. Extend the
    # clamped edges to a square without resampling any lane, bridge or water texel.
    pad = (W-H)//2
    square = np.pad(np.asarray(floor), ((pad,pad), (0,0), (0,0)), mode='edge')
    Image.fromarray(square).save(ART / 'GardenFloor.png')

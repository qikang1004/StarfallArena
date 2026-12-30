"""Bake the original garden floor. World +Z points up. Alpha stores the moving water mask.
Uses the same local Pillow and NumPy tools as the portrait and screenshot workflow.
"""
from math import cos, pi, sin
from pathlib import Path
from random import Random

import numpy as np
from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[1] / "Assets" / "Art"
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


def terrain():
    # Large pools of cool shadow between sunny lane verges. No isolated bright grass dots.
    broad = wash(13, 12) + wash(37, 29) * .32
    brush = wash(124, 152) * .58 + wash(270, 320) * .31 + wash(480, 650) * .11
    path = np.minimum.reduce([route_distance(3, 0, 25, 0), route_distance(3, 14, 16, 14),
                              route_distance(16, 14, 25, 0)])
    edge = path + .10*brush + .12*broad
    field = mix((45, 129, 104), (133, 192, 92), .46 + broad*.16 + brush*.09 + (3.8-path)*.065)
    field = mix(field, (32, 86, 87), np.maximum(abs(x)-27, abs(z)-19)*.19)
    field = mix(field, (154, 190, 94), .64 - abs(edge-2.33)*.85)
    field = mix(field, (132, 141, 93), (2.19-edge)*3)
    path_stone = mix((168, 150, 125), (218, 199, 158), .95 - path*.24 + .09*broad + .08*brush)
    field = mix(field, path_stone, (2.07-edge)*4)

    # Shore gradients use the same meandering centreline as the plants and shore rocks.
    u = x - .43*np.sin(z*.45) - .19*np.sin(z*1.35)
    shore = abs(u) + .08*brush + .09*broad
    water = mix((33, 119, 153), (68, 194, 188), (abs(u)/2.15)**1.45 + .12*broad)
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
    field += (brush*4 + wash(740, 980)*1.6)[..., None]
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


def paving(a, b, c, d):
    length = np.hypot(c-a, d-b)
    ux, uz = (c-a)/length, (d-b)/length
    for row in range(-2, 3):
        t = rng.uniform(.05, .72)
        while t < length:
            w = min(rng.uniform(.74, 1.68), length-t)
            middle = t+w/2
            t += w
            if w < .43 or rng.random() < (.39 if abs(row)==2 else .17):
                continue
            offset = row*.746 + rng.uniform(-.028, .028)
            cx, cz = a+ux*middle-uz*offset, b+uz*middle+ux*offset
            color = rng.choice(['#CEBC99', '#CBB897', '#D6C5A5', '#D7C29E', '#D2BF9C'])
            if abs(row)==2:
                color = rng.choice(['#BFB18C', '#BAAB89', '#C4AF87'])
            slab(cx, cz, (ux*w*.47, uz*w*.47), (-uz*.332, ux*.332), '#A59378', color, '#E6CEA2')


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


def terrace(a, b, r, team):
    ellipse(a+.08, b-.11, r*1.04, r*1.035, '#48655F')
    ellipse(a, b, r, r, '#7D807E')
    for i in range(16):
        theta = pi*i/8
        def at(turn, radius):
            return a+cos(theta+turn)*radius*r, b+sin(theta+turn)*radius*r
        polygon([at(-.182,.77), at(-.182,.974), at(0,1), at(.182,.974), at(.182,.77)],
                '#D6C5A1' if i%2 else '#EAD7B3')
        if i%2==0:
            polygon([at(-.085,.89), at(0,.94), at(.085,.89), at(0,.84)], team)
    medallion(a, b, r*.79, team, '#8593A1' if a else '#8077A4')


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


def scatter(paths):
    for _ in range(8700):
        a, b = rng.uniform(-30,30), rng.uniform(-22,22)
        i, j = xy(a,b)
        if abs(a) < 3 or paths[j,i] < 1.94:
            continue
        # Small clusters of pointed strokes, sitting between larger tufts and fern islands.
        tone = rng.choice(['#629E68','#93B961','#478D6C','#83B964','#71AA57'])
        for k in range(rng.randint(2, 5)):
            u,v = a+rng.uniform(-.32,.32), b+rng.uniform(-.2,.2)
            size = rng.uniform(.08,.25)
            polygon([(u-size,v), (u,v+.074), (u+size*.6,v+.069), (u,v-.033)],tone)
    # Keep the entire highlight on open water without changing the flow mask.
    ripples = Random(589)
    for _ in range(400):
        a,b = ripples.uniform(-2.4,2.4), ripples.uniform(-23,23)
        w = ripples.uniform(.07,.39)
        left,top = xy(a-w,b+.07)
        right,bottom = xy(a+w,b-.012)
        if floor.crop((left,top,right+1,bottom+1)).getextrema()[3][1] != WATER_ALPHA:
            continue
        tone = ripples.choice([(94,192,195),(56,156,174),(144,219,205)])
        polygon([(a-w,b),(a,b+.04),(a+w,b+.07),(a+w*.28,b-.012)],(*tone,WATER_ALPHA))


if __name__ == "__main__":
    floor, paths = terrain()
    # Opaque paint in the RGB image is dry land. Water uses lower alpha to carry the flow mask.
    draw = ImageDraw.Draw(floor)
    scatter(paths)
    for lane in (-14,0,14):
        for side in (-1,1):
            paving(3*side,lane,16*side,lane)
            paving(16*side,lane,25*side,0)
            team = '#458EDF' if side<0 else '#E76563'
            terrace(16*side,lane,2.39,team)
        bridge(lane)
    for s in (-1,1):
        terrace(s*25,0,3.77,'#458EDF' if s<0 else '#E76563')
        terrace(0,s*9,2.21,'#B591E7')
    # The Android importer left the non-power-of-two field in RGBA32. Extend the
    # clamped edges to a square without resampling any lane, bridge or water texel.
    pad = (W-H)//2
    square = np.pad(np.asarray(floor), ((pad,pad), (0,0), (0,0)), mode='edge')
    Image.fromarray(square).save(ART / 'GardenFloor.png')

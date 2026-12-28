"""Bake the original Gale masks into a linear RGB atlas using only Python's standard library."""
from math import exp, hypot, pi, sin
from pathlib import Path
from struct import pack
from zlib import compress, crc32

SIZE = 512


def saturate(v):
    return min(1.0, max(0.0, v))


def masks(tile, u, y):
    # Local x runs from root to tip. R = coverage, G = ivory, B = local glow.
    x = u * 2 - 1
    fade = saturate((1 - max(abs(x), abs(y))) * 14)
    if tile == 0:
        # Unequal vanes bending around a luminous shaft; gaps stop at the rachis.
        spine = .27 * sin(pi * u) - .11 * x
        v = (y - spine) / (.027 + .67 * sin(pi * u) ** .73 * (1.26 - .56 * u))
        width = abs(v) * (1 if v > 0 else 1.52)
        cut = u - width * (.115 + .07 * u)
        notch = sum(saturate(1 - abs(cut-t)/w) for t, w in
                    ((.106,.028), (.222,.041), (.394,.017), (.505,.047), (.677,.018)))
        vane = saturate((1 - width * (1 + 1.8 * notch)) * 13)
        light = exp(-((y - spine) / .054) ** 2)
        edge = saturate((width - .67) * 4) if v > 0 else .03
        ribs = sin(99 * cut + 2 * sin(23 * cut))
        return fade * max(light, vane * (.85 + .11*ribs)), .92*light + .48*edge, .2 + .44*u + .13*ribs
    if tile == 1:
        # Streak, tapering brush filaments, uneven negative space on the trailing end.
        s = sin(pi*u)
        v = y / (.052 + .76 * s ** .62 * (.48 + .83*u))
        waves = v + .105*sin(10*u + 4*v) + .035*sin(31*u - 3*v)
        fibers = (.5 + .5*sin(32*waves + 3*sin(7*u + v)))**3
        glow = exp(-3.8*v*v)
        core = exp(-91*v*v)
        wisps = fibers * exp(-1.7*waves*waves)
        return fade * saturate(u*3) * (.82*glow + .63*core + .68*wisps), core*.96, .32 + .6*glow
    if tile == 2:
        # Diffuse aura. The outside of the quad fades to zero before its border.
        r = hypot(x,y)
        return fade * (.55*exp(-4.8*r*r) + .48*exp(-22*r*r)), .55*exp(-17*r*r), .96
    # A faceted four-point sun with two finer diagonal rays.
    r = hypot(x,y)
    lens = exp(-abs(x*y)*92 - 2.5*r*r)
    rays = exp(-abs(x*x-y*y)*65 - 7*r*r)
    core = exp(-31*r*r)
    return fade * (1.34*lens + .52*rays + core), .3 + .7*core, .8


def chunk(tag, data):
    return pack('>I',len(data)) + tag + data + pack('>I',crc32(tag+data))


def bake():
    pixels = bytearray()
    n = SIZE//2
    for j in reversed(range(SIZE)):
        pixels.append(0)
        for i in range(SIZE):
            rgb = masks(i//n + 2*(j//n), (i%n+.5)/n, (j%n+.5)*2/n-1)
            pixels.extend(round(saturate(ch)*255) for ch in rgb)
    header = pack('>IIBBBBB', SIZE,SIZE,8,2,0,0,0)
    return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR',header)
            + chunk(b'IDAT',compress(pixels,9)) + chunk(b'IEND',b''))


if __name__ == '__main__':
    (Path(__file__).resolve().parents[1]/'Assets/Art/GaleWind.png').write_bytes(bake())

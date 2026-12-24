export type Point = { x: number; z: number }
export type Team = 'blue' | 'red' | 'wild'
export type Side = Exclude<Team, 'wild'>
export const point = (x: number, z: number) => ({ x, z })
export const dist = (a: Point, b: Point) => Math.hypot(a.x - b.x, a.z - b.z)
export const clamp = (n: number, a: number, b: number) => Math.max(a, Math.min(b, n))
export const opposite = (side: Side): Side => (side === 'blue' ? 'red' : 'blue')
export const LIMIT = 33
export const BASE = { blue: point(-28, 28), red: point(28, -28) }
export const lanes = [
  [BASE.blue, point(-28, -22), point(-22, -28), BASE.red],
  [BASE.blue, BASE.red],
  [BASE.blue, point(22, 28), point(28, 22), BASE.red],
]
export const towers = [point(-28, -9), point(-9.75, 5.23), point(9, 28)]
export const brush = [
  point(-6, -2.6),
  point(5, 3),
  point(-15, 5),
  point(15, -5),
  point(-21, -26),
  point(21, 26),
  point(-25, 13),
  point(25, -13),
]
export const rocks = [
  [-11, -1, 1.65],
  [-9, -1.8, 1.13],
  [-8, -6, 1.1],
  [-5, -8, 1.22],
  [-2, -9, 1.55],
  [-15, 9, 1.3],
  [-14, 10, 1.1],
  [-19, 1, 2],
  [-18, -12, 1.8],
  [-20, -13, 1.4],
  [-4, -19, 1.9],
  [-6, -18, 1.3],
  [-17, -21, 1.65],
  [-22, -19, 1.6],
  [-22, 9, 1.5],
  [-21, 17, 1.8],
  [-13, 20, 1.4],
  [-12, 21, 1.4],
].flatMap(([x, z, r]) => [
  { x, z, r },
  { x: -x, z: -z, r },
])
export function inBrush(p: Point) {
  return brush.findIndex((b) => ((p.x - b.x) / 2.35) ** 2 + ((p.z - b.z) / 1.25) ** 2 < 1)
}
export const river = (x: number) => x + 1.8 * Math.sin(x * 0.22)
export const STEP = 1 / 30

import { LIMIT, rocks, clamp, dist, point, type Point } from './map.ts'

const N = 2 * LIMIT + 1
const index = (p: Point) => Math.round(p.z + LIMIT) * N + Math.round(p.x + LIMIT)
const cell = (i: number) => point((i % N) - LIMIT, Math.floor(i / N) - LIMIT)
const free = (x: number, z: number) =>
  Math.abs(x) <= LIMIT &&
  Math.abs(z) <= LIMIT &&
  !rocks.some((b) => (x - b.x) ** 2 + (z - b.z) ** 2 < (b.r + 0.43) ** 2)
const grid = Array.from({ length: N * N }, (_, i) => cell(i)).map((p) => free(p.x, p.z))
export function slide(p: Point, dx: number, dz: number) {
  const x = clamp(p.x + dx, -LIMIT, LIMIT),
    z = clamp(p.z + dz, -LIMIT, LIMIT)
  if (free(x, z)) {
    p.x = x
    p.z = z
  } else if (free(x, p.z)) p.x = x
  else if (free(p.x, z)) p.z = z
}
function clear(a: Point, b: Point) {
  const dx = b.x - a.x,
    dz = b.z - a.z
  return !rocks.some((r) => {
    const t = clamp(((r.x - a.x) * dx + (r.z - a.z) * dz) / (dx * dx + dz * dz || 1), 0, 1)
    return (a.x + t * dx - r.x) ** 2 + (a.z + t * dz - r.z) ** 2 < (r.r + 0.44) ** 2
  })
}
// A* only on new orders, with a direct-line shortcut for open lanes.
export function route(a: Point, to: Point): Point[] {
  let b = point(clamp(to.x, -LIMIT, LIMIT), clamp(to.z, -LIMIT, LIMIT))
  if (clear(a, b)) return [b]
  function closest(p: Point) {
    if (grid[index(p)]) return index(p)
    let best = Infinity,
      result = 0
    grid.forEach((ok, i) => {
      if (ok) {
        const d = dist(p, cell(i))
        if (d < best) {
          best = d
          result = i
        }
      }
    })
    return result
  }
  const start = closest(a),
    end = closest(b)
  if (!free(b.x, b.z)) b = cell(end)
  const open = new Set([start]),
    parent = new Map<number, number>(),
    cost = new Map([[start, 0]]),
    score = new Map([[start, 0]])
  while (open.size) {
    let i = start,
      min = Infinity
    for (const n of open)
      if (score.get(n)! < min) {
        i = n
        min = score.get(n)!
      }
    if (i === end) {
      const path = [b]
      for (; i !== start; i = parent.get(i)!) path.unshift(cell(i))
      while (path.length > 1 && clear(a, path[1])) path.shift()
      return path
    }
    open.delete(i)
    const p = cell(i)
    for (const j of [i - 1, i + 1, i - N, i + N, i - N - 1, i - N + 1, i + N - 1, i + N + 1]) {
      if (!grid[j]) continue
      const q = cell(j),
        step = dist(p, q),
        g = cost.get(i)! + step
      if (step > 1.5 || g >= (cost.get(j) ?? Infinity) || !clear(p, q)) continue
      parent.set(j, i)
      cost.set(j, g)
      score.set(j, g + dist(q, b))
      open.add(j)
    }
  }
  return []
}

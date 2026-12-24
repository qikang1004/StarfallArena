import type { Match } from './match.ts'
import type { Entity } from './entities.ts'
import { WAVE_PERIOD } from './config.ts'
import { BASE, lanes, point, dist, type Side } from './map.ts'

export function wave(game: Match, first = false) {
  for (const side of ['blue', 'red'] as const) {
    for (let lane = 0; lane < 3; lane++) {
      const dir = side === 'blue' ? 1 : -1
      // Red travels the same world lane in reverse, starting on the opposite edge.
      const startLane = side === 'blue' ? lane : 2 - lane
      for (let i = 0; i < 3; i++) {
        const p = { ...BASE[side] },
          ranged = i === 2
        if (first) {
          if (lane === 1) {
            p.x = side === 'blue' ? [-0.45, -1.54, -2.55][i] : [1.23, 2.56, 4.5][i]
            p.z = side === 'blue' ? [2.78, 0.95, -0.71][i] : [-2.64, 0.09, -0.98][i]
          } else {
            p.x = dir * (startLane === 0 ? -28 : -6 - i * 1.33)
            p.z = dir * (startLane === 0 ? 6 + i * 1.33 : 28)
          }
        } else {
          p.x += dir * ((startLane === 0 ? 0 : 2.8 - i) + (i === 1 ? -0.52 : 0.52))
          p.z -= dir * ((startLane === 2 ? 0 : 2.8 - i) + (i === 1 ? 0.52 : -0.52))
        }
        const hp = (ranged ? 205 : 305) + Math.floor(game.time / WAVE_PERIOD) * 9
        Object.assign(game.units.add('minion', side, p), {
          lane,
          way: side === 'blue' ? 1 : lanes[lane].length - 2,
          offset: i === 0 ? -0.62 : i === 1 ? 0.62 : 0,
          maxHp: hp,
          hp,
          ad: ranged ? 38 : 27,
          range: ranged ? 4.15 : 1,
          speed: 3.1,
          facing: side === 'blue' ? 1.61 : -0.69,
          attackRate: 0.94,
        })
      }
    }
  }
}
export function minionTurn(game: Match, e: Entity) {
  const old = game.units.get(e.target)
  if ((old && (!game.canSee(e, old) || dist(e, old) > 6.9)) || game.time >= e.think) {
    e.think = game.time + 0.43
    const t = game.nearest(e, 5.75)
    if (e.target !== (t?.id ?? 0)) {
      e.target = t?.id ?? 0
      e.path = []
      e.nextPath = 0
    }
  }
  if (e.target) {
    game.follow(e)
    return
  }
  if (e.path.length === 0) {
    const lane = lanes[e.lane],
      dir = e.team === 'blue' ? 1 : -1
    let p = lane[e.way]
    if (dist(e, p) < 1.8 && lane[e.way + dir]) p = lane[(e.way += dir)]
    if (!p) p = BASE[e.team === 'red' ? 'blue' : 'red']
    e.path.push(point(p.x + e.offset, p.z + e.offset))
  }
  game.walk(e)
}
export function heroFor(game: Match, side: Side) {
  return side === 'blue' ? game.player : game.bot
}

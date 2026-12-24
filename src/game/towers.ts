import type { Match } from './match.ts'
import type { Entity, Registry } from './entities.ts'
import { BASE, towers, point, dist, type Side } from './map.ts'
import { TOTEM_RANGE } from './config.ts'

function fortify(units: Registry, side: Side) {
  const dir = side === 'blue' ? 1 : -1
  for (const p of towers) {
    Object.assign(units.add('tower', side, point(dir * p.x, dir * p.z)), {
      hp: 1660,
      maxHp: 1660,
      range: TOTEM_RANGE,
      ad: 156,
      attackRate: 0.91,
      armor: 25,
      resist: 25,
      name: '守卫塔',
    })
  }
  return Object.assign(units.add('base', side, BASE[side]), {
    hp: 2800,
    maxHp: 2800,
    range: 6.2,
    ad: 108,
    attackRate: 0.87,
    name: '基地水晶',
  })
}
export function fortresses(units: Registry) {
  return { blue: fortify(units, 'blue'), red: fortify(units, 'red') }
}
export function turretTurn(game: Match, e: Entity) {
  if (e.attackCd > 0) return
  const old = game.units.get(e.target)
  const t =
    old?.alive && game.canSee(e, old) && dist(old, e) <= e.range ? old : game.nearest(e, e.range, true)
  e.target = t?.id ?? 0
  if (t) game.fire(e, t)
}

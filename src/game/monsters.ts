import { dist, point } from './map.ts'
import type { Entity, Registry } from './entities.ts'
import type { Match } from './match.ts'
import { route } from './navigation.ts'
export function camps(units: Registry) {
  for (const dir of [-1, 1]) {
    for (const [x, z, boss] of [
      [-13, 4, 0],
      [-6, 14, 0],
      [12, 12, 1],
      [14, 20, 0],
    ]) {
      const hp = boss ? 1850 : 510
      Object.assign(units.add(boss ? 'boss' : 'monster', 'wild', point(x * dir, z * dir)), {
        hp,
        maxHp: hp,
        name: boss ? '远古菇王' : '小菇灵',
        speed: boss ? 2.45 : 3.2,
        ad: boss ? 112 : 51,
        range: boss ? 3.9 : 1.6,
      })
    }
  }
}
export function monsterTurn(game: Match, e: Entity) {
  const t = game.units.get(e.target)
  if (!t?.alive || dist(t, e.home) > 8.5) {
    const near = game.nearest(e, 3.5, false, true)
    e.target = near?.id ?? 0
    if (!near) {
      if (dist(e, e.home) > 0.18) {
        if (!e.path.length || t) e.path = route(e, e.home)
        game.walk(e)
      } else e.hp = Math.min(e.maxHp, e.hp + 4)
      return
    }
  }
  game.follow(e)
}

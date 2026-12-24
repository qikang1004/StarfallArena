import type { Registry } from './entities.ts'
import type { Side, Point } from './map.ts'
export function hero(units: Registry, team: Side, p: Point) {
  const friendly = team === 'blue'
  return Object.assign(units.add('hero', team, p), {
    name: friendly ? '星宝' : '焰角',
    hp: 1200,
    maxHp: 1200,
    mp: 600,
    maxMp: 600,
    armor: 22,
    resist: 18,
    ad: 84,
    power: 40,
    range: 5.7,
    speed: 5.6,
    attackRate: 1.28,
    gold: 500,
    earned: 500,
    facing: friendly ? 0.15 : -0.6,
  })
}

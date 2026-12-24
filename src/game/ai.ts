import type { Match } from './match.ts'
import { BASE, dist, point } from './map.ts'
import { cast, upgrade } from './skills.ts'
import { keys } from './config.ts'
import { route } from './navigation.ts'

export function botTurn(game: Match) {
  const h = game.bot,
    p = game.player
  if (h.think > game.time) {
    game.follow(h)
    return
  }
  h.think = game.time + 0.32
  if (h.points) upgrade(h, keys[(h.level - 2) % 4])
  const distance = dist(h, p),
    threat = game.canSee(h, p) && distance < 8.4
  if (h.hp < h.maxHp * 0.24 || h.mp < 40 || (dist(h, BASE.red) < 4 && h.hp < h.maxHp * 0.88)) {
    h.target = 0
    h.path.length = 0
    if (dist(h, BASE.red) < 4) return
    if (!threat || distance > 7) {
      game.recall(h)
      return
    }
    cast(game, h, 'w', h)
    const back = point(h.x + 5, h.z - 5)
    if (!cast(game, h, 'e', back)) h.path = route(h, BASE.red)
    return
  }
  const enemy = game.nearest(h, 7.1)
  const t = threat && distance < 6.9 ? p : enemy
  if (t) {
    if (h.hp < h.maxHp * 0.69) cast(game, h, 'w', h)
    if (t === p && game.time > 5 && distance < 7.4) cast(game, h, 'r', t)
    if (game.time > 1.5) cast(game, h, 'q', t)
    if (t === p && p.hp < p.maxHp * 0.3 && distance > 4.4) cast(game, h, 'e', p)
    if (h.target !== t.id) {
      h.target = t.id
      h.nextPath = 0
    }
  } else {
    h.target = 0
    if (!h.path.length) h.path = route(h, BASE.blue)
  }
  game.follow(h)
}

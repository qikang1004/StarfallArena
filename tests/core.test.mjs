import test from 'node:test'
import assert from 'node:assert/strict'
import { Match } from '../src/game/match.ts'
import { dist, rocks, point, LIMIT } from '../src/game/map.ts'
import { route } from '../src/game/navigation.ts'

test('simulation stays put before orders and while paused', () => {
  const game = new Match()
  game.advance(5)
  assert.equal(game.time, 0)
  game.order(point(0, 0))
  game.advance(0.2)
  const x = game.player.x
  game.paused = true
  game.advance(1)
  assert.equal(game.player.x, x)
})
test('pathing detours around cliffs and clamps to the map', () => {
  const game = new Match(),
    p = game.player
  p.x = -15
  p.z = -1
  assert.ok(route(p, point(-6, -1)).length > 1)
  game.order(point(-6, -1))
  for (let i = 0; i < 100; i++) {
    game.advance(0.04)
    assert.ok(rocks.every((b) => dist(b, p) >= b.r + 0.429))
  }
  assert.ok(dist(p, point(-6, -1)) < 0.1)
  assert.equal(route(p, point(90, 90)).at(-1).x, LIMIT)
})
test('ranged attack closes distance then deals mitigated damage', () => {
  const game = new Match()
  game.order(game.bot, game.bot)
  game.advance(0.2)
  assert.equal(game.bot.hp, 1200)
  game.advance(0.95)
  assert.ok(game.bot.hp < 1200)
  const hp = game.player.hp
  game.damage(game.player, game.player, 100, 'magic')
  assert.equal(game.player.hp, hp)
})

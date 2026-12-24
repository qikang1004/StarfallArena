import test from 'node:test'
import assert from 'node:assert/strict'
import { Match } from '../src/game/match.ts'
import { buy } from '../src/game/shop.ts'
import { cast, upgrade, strength } from '../src/game/skills.ts'
import { dist } from '../src/game/map.ts'

test('all five purchases change combat stats, respect budget, uniqueness and capacity', () => {
  const h = new Match().player
  const initial = strength(h, 'q')
  assert.ok(buy(h, 'book'))
  assert.equal(h.gold, 80)
  assert.ok(strength(h, 'q') > initial)
  assert.equal(buy(h, 'sword'), false)
  assert.equal(h.ad, 84)
  h.gold = 3000
  for (const id of ['sword', 'gem', 'boots', 'charm']) assert.ok(buy(h, id))
  assert.equal(h.hp, 1560)
  assert.equal(h.maxMp, 860)
  assert.equal(h.ad, 120)
  assert.ok(Math.abs(h.speed - 6.7) < 1e-6)
  assert.equal(buy(h, 'boots'), false)
  assert.ok(buy(h, 'sword'))
  assert.equal(buy(h, 'charm'), false)
  assert.equal(h.items.length, 6)
})
test('buying health while dead preserves respawn timer', () => {
  const g = new Match(),
    p = g.player
  g.started = true
  g.damage(g.bot, p, 5000, 'physical')
  assert.ok(buy(p, 'gem'))
  g.advance(1)
  assert.equal(p.hp, 0)
  assert.ok(p.respawn > 5)
  g.advance(6.3)
  assert.equal(p.hp, 1560)
  assert.equal(dist(p, p.home), 0)
})
test('repeat recall command cannot restart the channel', () => {
  const g = new Match(),
    p = g.player
  g.recall(p)
  g.advance(2)
  g.recall(p)
  g.advance(1.2)
  assert.equal(dist(p, p.home), 0)
})
test('player can win a full match using orders, shop and skills', () => {
  const game = new Match(),
    p = game.player
  const build = ['book', 'sword', 'book', 'sword', 'book', 'gem']
  for (let i = 0; i < 1500 && !game.winner; i++) {
    if (p.alive) {
      if (p.items.length < 6) buy(p, build[p.items.length])
      for (const k of ['q', 'r', 'w', 'e']) if (upgrade(p, k)) break
      const bot = game.bot,
        tower = [...game.units.values()].find(
          (t) => t.team === 'red' && t.kind === 'tower' && t.alive && t.x > 0 && t.z < 0 && t.x < 20,
        )
      const target =
        game.visible(bot) && dist(p, bot) < 8 ? bot : (game.nearest(p, 6.5) ?? tower ?? game.bases.red)
      if (p.target !== target.id) game.order(target, target)
      if (dist(target, p) < 9) {
        cast(game, p, 'q', target)
        cast(game, p, 'r', target)
        cast(game, p, 'w', p)
      }
    }
    game.advance(0.25)
  }
  assert.equal(game.winner, 'blue')
  assert.equal(game.bases.red.hp, 0)
  assert.ok(p.level > 1 && p.items.length > 1 && p.kills > 0)
})

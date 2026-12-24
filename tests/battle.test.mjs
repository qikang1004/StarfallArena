import test from 'node:test'
import assert from 'node:assert/strict'
import { Match } from '../src/game/match.ts'
import { cast, upgrade } from '../src/game/skills.ts'
import { reward } from '../src/game/growth.ts'
import { point, dist, lanes } from '../src/game/map.ts'
function duel() {
  const g = new Match()
  for (const u of g.units.values()) if (u.kind !== 'hero') g.units.delete(u.id)
  g.bot.think = 999
  g.bot.x = 0
  g.bot.z = 3.15
  return g
}
test('skills consume mana, respect cooldowns, charge passive and deal damage once along dash', () => {
  const g = duel(),
    h = g.player,
    b = g.bot
  assert.ok(cast(g, h, 'q', b))
  assert.ok(!cast(g, h, 'q', b))
  g.advance(0.3)
  assert.ok(b.hp < 1020)
  assert.equal(h.energy, 1)
  cast(g, h, 'w', b)
  g.damage(b, h, 95, 'physical')
  assert.equal(h.hp, h.maxHp)
  assert.ok(h.shield > 0)
  cast(g, h, 'e', point(3, 3.15))
  assert.equal(h.energy, 0)
  g.advance(0.31)
  assert.ok(h.x > 1.9)
  assert.ok(b.hp > 700 && b.hp < 790)
  assert.ok(h.mp < h.maxMp)
  g.advance(3)
  assert.equal(h.shield, 0)
})
test('delayed ultimate pulses 3 times and slows', () => {
  const g = duel()
  cast(g, g.player, 'r', g.bot)
  g.advance(0.41)
  assert.equal(g.bot.hp, 1200)
  g.advance(0.3)
  const hp = g.bot.hp
  assert.ok(hp < 1200 && g.bot.slow > 0)
  g.advance(1.2)
  assert.ok(g.bot.hp < hp - 250)
  assert.equal(g.storms.length, 0)
})
test('respawn, skill points, reward and recall interruption', () => {
  const g = duel(),
    h = g.player,
    b = g.bot
  reward(h, 50, 180)
  assert.equal(h.level, 2)
  assert.equal(h.gold, 550)
  assert.ok(upgrade(h, 'q'))
  assert.ok(!upgrade(h, 'q'))
  g.recall(h)
  g.damage(b, h, 1, 'magic')
  assert.equal(h.recall, 0)
  g.damage(b, h, 9999, 'physical')
  assert.equal(g.score.red, 1)
  g.advance(7.2)
  assert.equal(dist(h, h.home), 0)
  assert.equal(h.hp, h.maxHp)
})
test('waves use all lanes, turrets shoot enemies, camps respawn', () => {
  const g = new Match()
  g.started = true
  const wave = [...g.units.values()].filter((e) => e.kind === 'minion')
  assert.equal(wave.length, 18)
  const camp = [...g.units.values()].find((e) => e.kind === 'monster')
  const tower = [...g.units.values()].find((e) => e.kind === 'tower')
  const creep = wave.find((e) => e.team === 'red')
  creep.x = tower.x
  creep.z = tower.z + 3
  g.damage(g.player, camp, 10000, 'physical')
  g.advance(0.5)
  assert.ok(creep.hp < creep.maxHp)
  assert.equal(camp.hp, 0)
  assert.ok(wave.some((e) => e.moving))
  g.advance(24.5)
  assert.ok(camp.hp > 0)
  assert.ok(g.nextWave > 25)
})
test('brush conceals a hero until shared vision or attack', () => {
  const g = duel()
  g.bot.x = 5
  g.bot.z = 3
  assert.equal(g.visible(g.bot), false)
  g.fire(g.bot, g.player)
  assert.ok(g.visible(g.bot))
})
test('destroying either crystal freezes simulation and locks result', () => {
  for (const side of ['blue', 'red']) {
    const g = new Match()
    g.started = true
    g.damage(side === 'red' ? g.player : g.bot, g.bases[side], 9999, 'physical')
    assert.notEqual(g.winner, side)
    g.advance(3)
    assert.equal(g.time, 0)
    assert.ok(g.winner)
  }
})
test('AI can finish a real unattended match', () => {
  const g = new Match()
  g.started = true
  g.advance(420)
  assert.equal(g.winner, 'red')
  assert.ok(g.score.red > 0)
  assert.equal(g.bases.blue.hp, 0)
})

test('both teams start on their own three lanes and advance toward the next corner', () => {
  const g = new Match()
  const first = [...g.units.values()].filter((e) => e.kind === 'minion')
  for (const e of first) {
    const blue = e.team === 'blue'
    if (e.lane === 0) assert.equal(blue ? e.x : e.z, -28)
    if (e.lane === 2) assert.equal(blue ? e.z : e.x, 28)
  }
  g.started = true
  g.advance(1)
  for (const e of first) {
    if (e.lane === 1) assert.ok(e.attackTime > 0)
    else {
      const corner = lanes[e.lane][e.way]
      assert.ok(dist(e, corner) < dist(e.home, corner) - 2.9)
    }
  }
})

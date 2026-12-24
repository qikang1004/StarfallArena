import test from 'node:test'
import assert from 'node:assert/strict'
import { Match } from '../src/game/match.ts'
import { applyLocal } from '../src/game/commands.ts'
import { snapshot } from '../src/network/protocol.ts'
import { point, dist } from '../src/game/map.ts'

test('commands reject hidden targets, allies, inactive input and duplicate casts', () => {
  const g = new Match(),
    p = g.player
  assert.equal(applyLocal(g, { type: 'attack', targetId: g.bases.blue.id }), false)
  assert.equal(applyLocal(g, { type: 'attack', targetId: 99999 }), false)
  g.bot.x = 5
  g.bot.z = 3
  assert.equal(applyLocal(g, { type: 'attack', targetId: g.bot.id }), false)
  const shield = { type: 'cast', skill: 'w', aim: point(0, 0) }
  g.paused = true
  assert.equal(applyLocal(g, shield), false)
  assert.equal(g.started, false)
  assert.ok(applyLocal(g, { type: 'buy', item: 'book' }))
  assert.equal(p.power, 110)
  g.paused = false
  assert.ok(applyLocal(g, shield))
  assert.equal(applyLocal(g, shield), false)
  assert.ok(applyLocal(g, { type: 'move', destination: point(0, 0) }))
  g.advance(0.3)
  assert.ok(dist(p, point(0, 0)) < 4)
})
test('authoritative snapshot is detached, serializable and filtered by recipient', () => {
  const g = new Match(),
    p = g.player,
    b = g.bot
  b.x = 5
  b.z = 3
  b.think = 1
  g.started = true
  g.advance(1 / 30)
  const state = snapshot(g, p, 'test-room', 13)
  assert.equal(state.acknowledgedSequence, 13)
  assert.equal(state.tick, 1)
  assert.equal(
    state.units.some((e) => e.id === b.id),
    false,
  )
  assert.equal(
    snapshot(g, b, 'test-room', 0).units.some((e) => e.id === b.id),
    true,
  )
  g.fire(b, p)
  assert.ok(snapshot(g, p, 'test-room', 14).units.some((e) => e.id === b.id))
  const frozen = JSON.parse(JSON.stringify(state))
  g.advance(3)
  p.gold = 1000
  p.items.push('gem')
  assert.deepEqual(state, frozen)
})
test('equivalent fixed-step evolution with render frames at 30, 60 and 120 Hz', () => {
  function run(rate) {
    const g = new Match()
    applyLocal(g, { type: 'steer', axis: point(-1, 1) })
    for (let i = 0; i < 5 * rate; i++) g.advance(1 / rate)
    return snapshot(g, g.player, 'replay', 1)
  }
  assert.deepEqual(run(30), run(60))
  assert.deepEqual(run(30), run(120))
})

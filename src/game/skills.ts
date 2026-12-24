import type { Entity } from './entities.ts'
import type { Match } from './match.ts'
import { clamp, dist, point, STEP, type Point } from './map.ts'
import { slide } from './navigation.ts'
import { SKILLS, keys, BURST_RADIUS, type Skill } from './config.ts'

export type StarBolt = Point & {
  source: Entity
  dx: number
  dz: number
  remaining: number
  damage: number
}
export type Storm = Point & { source: Entity; next: number; waves: number; damage: number }
export function upgrade(h: Entity, k: Skill) {
  if (!h.points || h.ranks[k] >= 4) return false
  h.points--
  h.ranks[k]++
  return true
}
export function cooldown(h: Entity, k: Skill) {
  return SKILLS[k].cd * (1 - 0.07 * (h.ranks[k] - 1))
}
export function strength(h: Entity, k: Skill) {
  const lv = h.ranks[k]
  return Math.round(
    {
      q: 150 + lv * 40 + h.power * 1.05,
      w: 182 + lv * 36 + h.power * 0.96,
      e: 98 + lv * 35 + h.power * 0.78,
      r: 117 + lv * 32 + h.power * 0.61,
    }[k],
  )
}
export function cast(game: Match, h: Entity, k: Skill, p: Point) {
  const cfg = SKILLS[k]
  if (!h.alive || game.paused || game.winner || h.cooldowns[k] > 0 || h.dash || h.mp < cfg.mp)
    return false
  game.started = true
  h.recall = 0
  h.mp -= cfg.mp
  h.cooldowns[k] = cooldown(h, k)
  h.energy = (h.energy + 1) % 3
  const charged = h.energy === 0
  const value = strength(h, k)
  const d = dist(h, p),
    len = clamp(d, 0, cfg.range),
    angle = d < 0.01 ? h.facing : Math.atan2(p.x - h.x, p.z - h.z)
  const dx = Math.sin(angle),
    dz = Math.cos(angle)
  if (k !== 'w') {
    h.facing = angle
    h.attackTime = game.time
  }
  if (charged) {
    game.effect('nova', h.team, h, 0.55, '', 1)
    const target = game.nearest(h, 10, false, false, true)
    if (target) game.damage(h, target, 96 + h.power * 0.85, 'magic')
  }
  game.sound(k, h)
  switch (k) {
    case 'q':
      game.bolts.push({ x: h.x, z: h.z, source: h, dx, dz, remaining: cfg.range, damage: value })
      break
    case 'w':
      h.shield = value
      h.shieldTime = 3
      game.effect('shield', h.team, h, 0.45, '', 1)
      break
    case 'e':
      h.path = []
      h.target = 0
      h.dash = { dx, dz, remaining: len || cfg.range, hit: new Set(), damage: value }
      break
    case 'r':
      game.storms.push({
        ...point(h.x + dx * len, h.z + dz * len),
        source: h,
        next: game.time + 0.58,
        waves: 3,
        damage: value,
      })
      break
  }
  return true
}
export function dash(game: Match, h: Entity) {
  const d = h.dash!
  for (let i = 0; i < 3 && d.remaining > 0; i++) {
    const len = Math.min(STEP * 8, d.remaining)
    d.remaining -= len
    slide(h, d.dx * len, d.dz * len)
    for (const e of game.units.values()) {
      if (e.alive && e.team !== h.team && !e.structure && !d.hit.has(e.id) && dist(h, e) < 1.48) {
        game.damage(h, e, d.damage, 'magic')
        d.hit.add(e.id)
      }
    }
  }
  game.effect('trail', h.team, h, 0.36, '', 0.84)
  if (d.remaining <= 0) h.dash = null
}
export function tickSpells(game: Match) {
  for (const h of [game.player, game.bot]) {
    for (const key of keys) h.cooldowns[key] = Math.max(0, h.cooldowns[key] - STEP)
    if (h.shieldTime > 0 && (h.shieldTime -= STEP) <= 0) h.shield = 0
  }
  for (let i = game.bolts.length - 1; i >= 0; i--) {
    const b = game.bolts[i],
      len = STEP * 16
    b.x += b.dx * len
    b.z += b.dz * len
    b.remaining -= len
    let hit = false
    for (const e of game.units.values())
      if (e.alive && e.team !== b.source.team && dist(b, e) < 0.48 + e.radius) {
        game.damage(b.source, e, b.damage, 'magic')
        hit = true
        break
      }
    if (hit || b.remaining <= 0) game.bolts.splice(i, 1)
  }
  for (let i = game.storms.length - 1; i >= 0; i--) {
    const s = game.storms[i]
    if (s.next > game.time) continue
    game.effect('burst', s.source.team, s, 0.51)
    game.sound('hit', s)
    for (const e of game.units.values())
      if (e.alive && e.team !== s.source.team && dist(e, s) < BURST_RADIUS + e.radius * 0.4) {
        game.damage(s.source, e, s.damage, 'magic')
        e.slow = 1.3
      }
    s.next += 0.55
    if (--s.waves === 0) game.storms.splice(i, 1)
  }
}

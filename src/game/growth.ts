import type { Entity } from './entities.ts'
import { MAX_LEVEL, XP_PER_LEVEL } from './config.ts'
export function reward(h: Entity, gold: number, xp: number) {
  h.gold += gold
  h.earned += gold
  h.xp += xp
  while (h.level < MAX_LEVEL && h.xp >= XP_PER_LEVEL(h.level)) {
    h.xp -= XP_PER_LEVEL(h.level)
    h.level++
    h.points++
    h.maxHp += 98
    h.hp += 98
    h.maxMp += 36
    h.mp += 36
    h.ad += 7
    h.power += 14
    h.armor += 3
    h.resist += 2
    h.attackRate += 0.035
  }
  if (h.level === MAX_LEVEL) h.xp = 0
}
export const bounties = {
  hero: [300, 260],
  minion: [52, 66],
  tower: [240, 230],
  base: [500, 300],
  monster: [112, 124],
  boss: [420, 425],
}

import type { Entity } from './entities.ts'
import type { Point, Team } from './map.ts'
export type DamageType = 'magic' | 'physical'
export type FxKind =
  'hit' | 'death' | 'burst' | 'nova' | 'shield' | 'trail' | 'recall' | 'level' | 'move' | 'damage'
export type Effect = Point & {
  kind: FxKind
  team: Team
  age: number
  life: number
  text: string
  height: number
}
export type Shot = Point & {
  owner: Entity
  target: Entity
  speed: number
  amount: number
  height: number
}
export function mitigate(e: Entity, amount: number, type: DamageType) {
  const value = Math.round((amount * 100) / (100 + (type === 'magic' ? e.resist : e.armor)))
  const absorbed = Math.min(e.shield, value)
  e.shield -= absorbed
  e.hp = Math.max(0, e.hp - value + absorbed)
  return value - absorbed
}

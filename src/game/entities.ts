import type { Item } from './shop.ts'
import { point, type Point, type Team } from './map.ts'
export type Kind = 'hero' | 'minion' | 'tower' | 'base' | 'monster' | 'boss'
const heights: Record<Kind, number> = {
  hero: 2.65,
  tower: 3.85,
  base: 5,
  minion: 1.28,
  boss: 3,
  monster: 1.65,
}
export class Entity {
  id: number
  kind: Kind
  team: Team
  x: number
  z: number
  home: Point
  name = ''
  hp = 100
  maxHp = 100
  mp = 0
  maxMp = 0
  armor = 0
  resist = 0
  ad = 18
  power = 0
  speed = 0
  range = 0
  attackRate = 1
  attackCd = 0
  attackTime = -10
  shield = 0
  shieldTime = 0
  hitTime = -10
  deadTime = 0
  respawn = 0
  facing = 0
  moving = false
  path: Point[] = []
  target = 0
  nextPath = 0
  level = 1
  xp = 0
  gold = 0
  earned = 0
  kills = 0
  deaths = 0
  assists = 0
  lane = 1
  way = 0
  offset = 0
  think = 0
  slow = 0
  recall = 0
  lastHeroHit = -30
  items: Item[] = []
  energy = 0
  points = 0
  ranks = { q: 1, w: 1, e: 1, r: 1 }
  cooldowns = { q: 0, w: 0, e: 0, r: 0 }
  dash: null | { dx: number; dz: number; remaining: number; damage: number; hit: Set<number> } = null
  constructor(id: number, kind: Kind, team: Team, p: Point) {
    this.id = id
    this.kind = kind
    this.team = team
    this.home = point(p.x, p.z)
    this.x = p.x
    this.z = p.z
  }
  get alive() {
    return this.hp > 0
  }
  get structure() {
    return this.kind === 'base' || this.kind === 'tower'
  }
  get height() {
    return heights[this.kind]
  }
  get radius() {
    return this.structure ? 1.25 : this.kind === 'minion' ? 0.4 : 0.68
  }
}
export class Registry extends Map<number, Entity> {
  private nextId = 1
  add(kind: Kind, team: Team, p: Point) {
    const e = new Entity(this.nextId++, kind, team, p)
    this.set(e.id, e)
    return e
  }
}

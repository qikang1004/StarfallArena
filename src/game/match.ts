import { BASE, inBrush, opposite, type Side } from './map.ts'
import { wave, minionTurn, heroFor } from './minions.ts'
import { camps, monsterTurn } from './monsters.ts'
import { fortresses, turretTurn } from './towers.ts'
import { dash, tickSpells, type StarBolt, type Storm } from './skills.ts'
import { HERO_RESPAWN, WAVE_PERIOD, RECALL_SECONDS } from './config.ts'
import { bounties, reward } from './growth.ts'
import { botTurn } from './ai.ts'
import { dist, point, STEP, type Point } from './map.ts'
import { Registry, type Entity } from './entities.ts'
import { mitigate, type DamageType, type Effect, type Shot } from './combat.ts'
import { hero } from './hero.ts'
import { route, slide } from './navigation.ts'

export class Match {
  units = new Registry()
  player = hero(this.units, 'blue', point(-3.6, 3.15))
  bot = hero(this.units, 'red', point(2.85, -2.45))
  bases = fortresses(this.units)
  winner: Side | null = null
  score = { red: 0, blue: 0 }
  notice = ''
  noticeEnd = 0
  sound: (name: string, at: Point) => void = () => {}
  bolts: StarBolt[] = []
  storms: Storm[] = []
  nextWave = WAVE_PERIOD
  nextIncome = 1
  constructor() {
    this.player.home = point(-26, 26)
    this.bot.home = point(26, -26)
    camps(this.units)
    wave(this, true)
  }
  time = 0
  started = false
  paused = false
  shots: Shot[] = []
  fx: Effect[] = []
  manual = point(0, 0)
  private remainder = 0
  advance(seconds: number) {
    if (!this.started || this.paused || this.winner) return
    this.remainder += seconds
    while (!this.winner && this.remainder >= STEP) {
      this.remainder -= STEP
      this.tick()
    }
  }
  say(text: string, duration = 2) {
    this.notice = text
    this.noticeEnd = this.time + duration
  }
  canSee(source: Entity, e: Entity) {
    if (!e.alive) return false
    if (e.structure || e.team === 'wild' || e.team === source.team || this.time - e.attackTime < 1.15)
      return true
    const index = inBrush(e)
    return index < 0 || inBrush(source) === index || dist(source, e) < 1.75
  }
  visible(e: Entity) {
    return this.canSee(this.player, e)
  }
  nearest(e: Entity, range: number, preferMinions = false, heroesOnly = false, includeWild = false) {
    let result: Entity | undefined,
      best = Infinity
    for (const t of this.units.values()) {
      if (
        !t.alive ||
        t.team === e.team ||
        (!includeWild && t.team === 'wild') ||
        (heroesOnly && t.kind !== 'hero')
      )
        continue
      const d = dist(t, e)
      if (d > range || !this.canSee(e, t)) continue
      const cost = d - (preferMinions && t.kind === 'minion' ? 10 : 0)
      if (cost < best) {
        best = cost
        result = t
      }
    }
    return result
  }
  recall(e: Entity) {
    if (!e.alive || e.dash || e.recall > 0 || this.paused || this.winner) return
    this.started = true
    e.target = 0
    e.path.length = 0
    e.recall = RECALL_SECONDS
    this.sound('recall', e)
  }
  order(to: Point, target?: Entity) {
    const h = this.player
    if (this.paused || this.winner || !h.alive) return
    this.started = true
    h.recall = 0
    h.target = target && target.team !== h.team && this.visible(target) ? target.id : 0
    h.path = route(h, target ?? to)
    h.nextPath = this.time + 0.35
    if (!h.target) this.effect('move', h.team, h.path.at(-1) ?? to, 0.55)
  }
  effect(kind: Effect['kind'], team: Effect['team'], p: Point, life: number, text = '', height = 0) {
    this.fx.push({ kind, team, x: p.x, z: p.z, life, text, height, age: 0 })
  }
  damage(attacker: Entity, e: Entity, amount: number, type: DamageType) {
    if (!e.alive || attacker.team === e.team) return
    if (this.winner) return
    if (e.structure && type === 'magic') amount *= 0.52
    if (e.team === 'wild') {
      e.target = attacker.id
      e.nextPath = 0
    }
    if (attacker.kind === 'hero') e.lastHeroHit = this.time
    if (e.recall && e === this.player) this.say('回城被打断')
    e.recall = 0
    const value = mitigate(e, amount, type)
    if (e === this.player) this.sound('hurt', e)
    else if (attacker === this.player) this.sound('hit', e)
    e.hitTime = this.time
    this.effect('hit', attacker.team, e, 0.25, '', e.height * 0.5)
    if (attacker.kind === 'hero' || e.kind === 'hero' || e.structure)
      this.effect('damage', attacker.team, e, 0.8, String(value), e.height)
    if (!e.alive) {
      e.deadTime = this.time
      e.path = []
      e.target = 0
      e.shield = 0
      e.dash = null
      e.respawn =
        e.kind === 'hero' ? HERO_RESPAWN : e.kind === 'boss' ? 60 : e.kind === 'monster' ? 24 : 0
      const team = attacker.team === 'wild' ? (e.team === 'blue' ? 'red' : 'blue') : attacker.team
      const h = heroFor(this, team)
      const assist = this.time - e.lastHeroHit < 6
      if (e.kind === 'hero') {
        e.deaths++
        this.score[team]++
        if (h === attacker) h.kills++
        else if (assist) h.assists++
        this.say((team === 'blue' ? '蓝方' : '红方') + ' 击败了 ' + e.name, 3)
        this.sound(e === this.player ? 'death' : 'kill', e)
      }
      if (e.kind === 'tower') this.say((team === 'blue' ? '蓝方' : '红方') + ' 摧毁了防御塔')
      if (e.kind === 'base') this.winner = opposite(e.team as Side)
      if (h.alive && (h === attacker || e.structure || assist || dist(h, e) < 9)) {
        const [gold, xp] = bounties[e.kind],
          before = h.level
        const gain = Math.round(gold * (h === attacker || e.structure ? 1 : 0.55))
        reward(h, gain, xp)
        if (h === this.player) this.effect('damage', 'blue', e, 1.18, '+' + gain + ' G', e.height + 0.72)
        if (h.level > before) {
          this.effect('level', h.team, h, 0.9)
          this.sound('level', h)
        }
      }
      this.effect('death', e.team, e, 0.65, '', 1)
    }
  }
  fire(e: Entity, t: Entity) {
    e.facing = Math.atan2(t.x - e.x, t.z - e.z)
    if (e.attackCd > 0) return
    e.attackCd = 1 / e.attackRate
    e.attackTime = this.time
    this.sound(e.kind, e)
    this.shots.push({
      x: e.x,
      z: e.z,
      height: e.height * 0.62,
      owner: e,
      target: t,
      speed: 15,
      amount: e.ad,
    })
  }
  walk(e: Entity) {
    const p = e.path[0]
    if (!p) return
    const d = dist(e, p),
      f = Math.min(1, (e.speed * STEP * (e.slow > 0 ? 0.56 : 1)) / (d || 1))
    e.facing = Math.atan2(p.x - e.x, p.z - e.z)
    e.moving = true
    slide(e, (p.x - e.x) * f, (p.z - e.z) * f)
    if (dist(e, p) < 0.005) e.path.shift()
  }
  follow(e: Entity) {
    const t = this.units.get(e.target)
    if (e.target && (!t || !this.canSee(e, t))) {
      e.target = 0
      e.path = []
      return
    }
    if (t) {
      if (dist(e, t) <= e.range + t.radius) {
        this.fire(e, t)
        return
      }
      if (this.time >= e.nextPath) {
        e.nextPath = this.time + 0.4
        e.path = route(e, t)
      }
    }
    this.walk(e)
  }
  private tick() {
    this.time += STEP
    if (this.time >= this.nextWave) {
      this.nextWave += WAVE_PERIOD
      wave(this)
    }
    if (this.time >= this.nextIncome) {
      this.nextIncome++
      for (const h of [this.player, this.bot]) {
        h.gold += 3
        h.earned += 3
      }
    }
    tickSpells(this)
    for (let i = this.fx.length - 1; i >= 0; i--) {
      const f = this.fx[i]
      f.age += STEP
      if (f.age > f.life) this.fx.splice(i, 1)
    }
    for (const e of this.units.values()) {
      e.moving = false
      if (!e.alive) {
        if (e.kind === 'minion' && this.time - e.deadTime > 0.75) this.units.delete(e.id)
        if (e.respawn > 0 && (e.respawn -= STEP) <= 0) {
          e.respawn = 0
          e.hp = e.maxHp
          e.mp = e.maxMp
          e.x = e.home.x
          e.z = e.home.z
        }
        continue
      }
      e.attackCd -= STEP
      e.slow -= STEP
      if (e.kind === 'minion') {
        minionTurn(this, e)
        continue
      }
      if (e.structure) {
        turretTurn(this, e)
        continue
      }
      if (e.team === 'wild') {
        monsterTurn(this, e)
        continue
      }
      if (e.dash) {
        dash(this, e)
        continue
      }
      const atHome = dist(e, BASE[e.team]) < 5
      e.hp = Math.min(e.maxHp, e.hp + STEP * (atHome ? e.maxHp * 0.21 : 2.8))
      e.mp = Math.min(e.maxMp, e.mp + STEP * (atHome ? e.maxMp * 0.27 : 6))
      if (e.recall > 0) {
        if (e === this.player && (this.manual.x || this.manual.z)) e.recall = 0
        else {
          if ((e.recall -= STEP) <= 0) {
            e.recall = 0
            e.x = e.home.x
            e.z = e.home.z
            this.effect('recall', e.team, e, 0.63)
          }
          continue
        }
      }
      if (e === this.player) {
        const m = this.manual,
          d = Math.hypot(m.x, m.z) / (e.slow > 0 ? 0.56 : 1)
        if (d) {
          e.target = 0
          e.path.length = 0
          e.moving = true
          e.facing = Math.atan2(m.x, m.z)
          slide(e, (m.x * STEP * e.speed) / d, (m.z * STEP * e.speed) / d)
        } else this.follow(e)
      } else botTurn(this)
    }
    for (let i = this.shots.length - 1; i >= 0; i--) {
      const s = this.shots[i],
        t = s.target,
        d = dist(s, t)
      if (!t.alive || d <= s.speed * STEP) {
        this.shots.splice(i, 1)
        this.damage(s.owner, t, s.amount, 'physical')
        continue
      }
      const f = (s.speed * STEP) / d
      s.x += (t.x - s.x) * f
      s.z += (t.z - s.z) * f
      s.height += (t.height * 0.52 - s.height) * f
    }
  }
}

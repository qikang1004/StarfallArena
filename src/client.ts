import { Match } from './game/match.ts'
import { applyLocal } from './game/commands.ts'
import type { Entity } from './game/entities.ts'
import { SKILLS, keys, type Skill } from './game/config.ts'
import { type Item } from './game/shop.ts'
import { clamp, point, type Point } from './game/map.ts'
import { World } from './view/world.ts'
import { AudioBus } from './view/audio.ts'

export type Panel = 'shop' | 'pause' | 'settings' | 'help' | null
export class Client {
  game = new Match()
  world: World
  audio = new AudioBus()
  wasd = false
  keys = new Set<string>()
  panel: Panel = null
  pending: Skill | null = null
  pointer = point(innerWidth * 0.68, innerHeight * 0.26)
  publish = () => {}
  constructor(canvas: HTMLCanvasElement, overlay: HTMLCanvasElement) {
    this.world = new World(canvas, overlay, this.game)
    this.connectAudio()
    canvas.oncontextmenu = (e) => e.preventDefault()
    canvas.onpointermove = (e) => {
      this.pointer.x = e.clientX
      this.pointer.z = e.clientY
      canvas.style.cursor =
        this.pending || this.world.pick(this.game, e.clientX, e.clientY) ? 'crosshair' : 'default'
    }
    canvas.onpointerdown = (e) => {
      if (e.button === 1) return
      const target = this.world.pick(this.game, e.clientX, e.clientY)
      const p = this.world.aim(e.clientX, e.clientY)
      if (this.pending) {
        if (e.button === 0) this.spell(this.pending, target ?? p)
        this.pending = null
        return
      }
      this.order(p, target)
    }
    canvas.onwheel = (e) => {
      e.preventDefault()
      this.setZoom(this.world.zoom - e.deltaY * 0.0008)
    }
    window.onresize = () => this.world.resize()
    window.addEventListener('pointerdown', () => this.audio.unlock())
    document.addEventListener('visibilitychange', () => {
      if (document.hidden && this.game.started && !this.panel) this.open('pause')
    })
    window.onkeydown = (e) => {
      if (e.code === 'Space' && this.panel) return
      if (e.repeat || e.altKey || e.metaKey) return
      this.audio.unlock()
      if (e.code === 'Escape') {
        if (this.pending) this.pending = null
        else this.open(this.panel ? null : 'pause')
        return
      }
      if (e.code === 'KeyP') {
        this.open(this.panel === 'shop' ? null : 'shop')
        return
      }
      if (this.game.paused || this.game.winner) return
      const skill =
        keys[
          (this.wasd
            ? ['Digit1', 'Digit2', 'Digit3', 'Digit4']
            : ['KeyQ', 'KeyW', 'KeyE', 'KeyR']
          ).indexOf(e.code)
        ]
      if (skill) {
        if (e.shiftKey) this.upgrade(skill)
        else
          this.spell(
            skill,
            this.world.pick(this.game, this.pointer.x, this.pointer.z) ??
              this.world.aim(this.pointer.x, this.pointer.z),
          )
      }
      if (e.code === 'KeyB') this.recall()
      if (e.code === 'Space') {
        e.preventDefault()
        this.attack()
      }
      if (e.code === 'KeyM') this.switchKeys()
      if (this.wasd && ['KeyW', 'KeyS', 'KeyA', 'KeyD'].includes(e.code)) {
        this.keys.add(e.code)
      }
    }
    window.onkeyup = (e) => this.keys.delete(e.code)
    window.onblur = () => {
      this.keys.clear()
      if (this.game.started && !this.panel) this.open('pause')
    }
    let last = performance.now(),
      next = 0
    const loop = (now: number) => {
      const dt = Math.min(0.2, (now - last) * 0.001)
      last = now
      const x = Number(this.keys.has('KeyD')) - Number(this.keys.has('KeyA'))
      const z = Number(this.keys.has('KeyS')) - Number(this.keys.has('KeyW'))
      if (x !== this.game.manual.x || z !== this.game.manual.z)
        applyLocal(this.game, { type: 'steer', axis: { x, z } })
      this.game.advance(dt)
      if (!this.game.player.alive) this.pending = null
      this.world.aim(this.pointer.x, this.pointer.z)
      this.world.render(this.game, dt, this.pending)
      if (now > next) {
        this.publish()
        next = now + 66
      }
      requestAnimationFrame(loop)
    }
    requestAnimationFrame(loop)
  }
  private connectAudio() {
    this.game.sound = (name, at) => this.audio.play(name, at, this.game.player)
  }
  setZoom(zoom: number) {
    this.world.zoom = clamp(zoom, 0.72, 1.36)
    this.world.resize()
  }
  open(panel: Panel) {
    if (this.game.winner) return
    this.panel = panel
    this.keys.clear()
    this.pending = null
    this.game.paused = panel !== null
    this.publish()
  }
  restart() {
    this.game = new Match()
    this.connectAudio()
    this.open(null)
  }
  switchKeys() {
    this.wasd = !this.wasd
    this.keys.clear()
    this.pending = null
  }
  order(p: Point, target?: Entity) {
    if (target) applyLocal(this.game, { type: 'attack', targetId: target.id })
    else applyLocal(this.game, { type: 'move', destination: point(p.x, p.z) })
  }
  upgrade(skill: Skill) {
    applyLocal(this.game, { type: 'upgrade', skill })
  }
  spell(k: Skill, p?: Point) {
    this.pending = null
    const h = this.game.player
    if (!h.alive || this.game.paused || this.game.winner) return
    if (h.cooldowns[k] > 0) {
      this.game.say('技能冷却中', 0.85)
      return
    }
    if (h.mp < SKILLS[k].mp) {
      this.game.say('魔法值不足', 0.95)
      return
    }
    if (!p && k !== 'w') {
      this.pending = k
      return
    }
    const aim = p ?? h
    applyLocal(this.game, { type: 'cast', skill: k, aim: point(aim.x, aim.z) })
  }
  attack() {
    this.pending = null
    const p = this.game.player,
      target = this.game.nearest(p, 12, false, false, true)
    if (target) this.order(target, target)
    else this.game.say('附近没有目标', 1.2)
  }
  recall() {
    this.pending = null
    applyLocal(this.game, { type: 'recall' })
  }
  purchase(item: Item) {
    const h = this.game.player
    if (this.panel === 'shop' && applyLocal(this.game, { type: 'buy', item })) this.game.sound('buy', h)
    this.publish()
  }
}

import { indicators, effects } from './effects.ts'
import type { Skill } from '../game/config.ts'
import { Troops, fortress } from './units.ts'
import * as T from 'three'
import { Match } from '../game/match.ts'
import { clamp, point } from '../game/map.ts'
import { arena } from './arena.ts'
import { createHero } from './characters.ts'
import { mesh, flat, ring, shadow, group, starGeometry } from './geometry.ts'

export class World {
  scene = new T.Scene()
  camera = new T.OrthographicCamera(-1, 1, 1, -1, 0.1, 110)
  renderer: T.WebGLRenderer
  labels: CanvasRenderingContext2D
  heroes = new Map<number, ReturnType<typeof createHero>>()
  magic: T.Mesh[] = []
  troops = new Troops(this.scene)
  forts = new Map<number, ReturnType<typeof fortress>>()
  mouse = point(0, 0)
  zoom = 1
  clock = 0
  width = 0
  height = 0
  scale = 1
  private vec = new T.Vector3()
  private ray = new T.Raycaster()
  private floor = new T.Plane(new T.Vector3(0, 1, 0), 0)
  private cursor = new T.Vector2()
  private focus = new T.Vector3(-1.4, 0, 1.47)
  constructor(canvas: HTMLCanvasElement, overlay: HTMLCanvasElement, publicMatch: Match) {
    this.labels = overlay.getContext('2d')!
    this.renderer = new T.WebGLRenderer({
      canvas,
      antialias: true,
      alpha: false,
      powerPreference: 'high-performance',
    })
    this.scene.background = new T.Color('#6aab79')
    this.scene.add(new T.HemisphereLight('#fffcf1', '#f3d1ec', 1.56))
    const light = new T.DirectionalLight('#fff6da', 1.87)
    light.position.set(-6, 12, 4)
    this.scene.add(light)
    this.camera.position.set(0, 24, 19)
    this.camera.lookAt(0, 0, 0)
    arena(this.scene)
    for (const e of [publicMatch.player, publicMatch.bot]) {
      const h = createHero(e.team === 'red')
      this.heroes.set(e.id, h)
      this.scene.add(h.root)
      shadow(h.root, 1.04)
      if (e.team === 'blue') {
        ring(h.root, 1.13, 0.075, '#1a75fb', 0.84)
        ring(h.root, 1.064, 0.044, '#ddffff', 0.97, 0.036)
        ring(h.root, 0.994, 0.987, '#1aecff', 0.135, 0.032)
      } else ring(h.root, 0.92, 0.041, '#fa5a42', 0.7)
    }
    for (const e of publicMatch.units.values())
      if (e.structure) this.forts.set(e.id, fortress(this.scene, e))
    this.resize()
  }
  resize() {
    const w = (this.width = innerWidth),
      h = (this.height = innerHeight),
      dpr = Math.min(devicePixelRatio, 1.75)
    this.renderer.setPixelRatio(dpr)
    this.renderer.setSize(w, h, false)
    this.labels.canvas.width = w * dpr
    this.labels.canvas.height = h * dpr
    this.labels.setTransform(dpr, 0, 0, dpr, 0, 0)
    const size = Math.max(16.2, (14 * h) / w) / this.zoom
    this.scale = h / size
    this.camera.left = -w / this.scale / 2
    this.camera.right = -this.camera.left
    this.camera.top = size / 2
    this.camera.bottom = -size / 2
    this.camera.updateProjectionMatrix()
  }
  aim(x: number, y: number) {
    this.cursor.set((x / this.width) * 2 - 1, 1 - (y / this.height) * 2)
    this.ray.setFromCamera(this.cursor, this.camera)
    this.ray.ray.intersectPlane(this.floor, this.vec)
    this.mouse.x = this.vec.x
    this.mouse.z = this.vec.z
    return this.mouse
  }
  screen(x: number, y: number, z: number) {
    const v = this.vec.set(x, y, z).project(this.camera)
    v.x = ((v.x + 1) * this.width) / 2
    v.y = ((1 - v.y) * this.height) / 2
    return v
  }
  pick(game: Match, x: number, y: number) {
    let best = Infinity,
      chosen
    for (const e of game.units.values()) {
      if (!game.visible(e) || e.team === 'blue') continue
      const v = this.screen(e.x, e.height * 0.5, e.z),
        dy = Math.max(0, Math.abs(v.y - y) - this.scale * e.height * 0.27)
      const d = Math.hypot(v.x - x, dy)
      if (d < best && d < Math.max(18, this.scale * (e.radius + 0.25))) {
        best = d
        chosen = e
      }
    }
    return chosen
  }
  render(game: Match, dt: number, pending: Skill | null) {
    if (!game.paused && !game.winner) this.clock += dt
    const p = game.player,
      c = this.labels,
      cam = this.camera,
      time = this.clock
    this.focus.lerp(
      this.vec.set(p.x + 2.2 / this.zoom, 0, p.z - 1.68 / this.zoom),
      1 - Math.exp(-dt * 9),
    )
    cam.position.set(this.focus.x, 24, this.focus.z + 19)
    cam.updateMatrixWorld()
    c.clearRect(0, 0, this.width, this.height)
    c.textAlign = 'center'
    c.textBaseline = 'middle'
    indicators(this, game, pending)
    this.troops.reset()
    for (const e of game.units.values()) {
      const h = this.heroes.get(e.id),
        death = e.alive ? 0 : clamp((game.time - e.deadTime) * 1.75, 0, 1)
      if (h) {
        h.root.position.set(e.x, 0, e.z)
        h.root.visible = death < 1 && (!e.alive || game.visible(e))
        h.animate(time, e.moving, clamp((game.time - e.attackTime) * 2.9, 0, 1), e.facing, death)
        h.flash.intensity = game.time - e.hitTime < 0.14 ? 6 : 0
      } else if (e.structure) {
        const fort = this.forts.get(e.id)!
        fort.root.visible = death < 1
        fort.root.position.y = -death * 4
        fort.gem.rotation.y = time * 0.9
        fort.gem.position.y = 3 + 0.143 * Math.cos(time * 2.2)
      } else if (death < 1 && (!e.alive || game.visible(e))) {
        this.troops.draw(
          e,
          time,
          death,
          game.time - e.hitTime < 0.096,
          clamp((game.time - e.attackTime) * 3.4, 0, 1),
        )
      }
      if (!game.visible(e)) continue
      const v = this.screen(e.x, e.height, e.z),
        x = Math.round(v.x),
        y = Math.round(v.y) - (h ? this.scale * 0.76 + 10 : e.structure ? this.scale * 1.1 : 9)
      if (x < -100 || x > this.width + 100 || y < -50 || y > this.height + 120) continue
      const compact = this.width < 640 || this.height < 540
      const blue = e.team === 'blue',
        w = compact ? 63 : 88
      if (!h) {
        const len = (e.structure ? 96 : e.team === 'wild' ? 54 : 37) * (compact ? 0.72 : 1)
        c.fillStyle = '#1b2846'
        c.beginPath()
        c.roundRect(x - len / 2 - 1, y - 1, len + 2, 7, 3)
        c.fill()
        c.fillStyle = e.team === 'wild' ? '#ffd750' : blue ? '#3eb6ff' : '#ff4c58'
        c.fillRect(x - len / 2 + 1, y, Math.max(0, ((len - 2) * e.hp) / e.maxHp), 4.5)
        continue
      }
      c.font = compact
        ? 'bold 11px "Microsoft YaHei",sans-serif'
        : 'bold 14px "Microsoft YaHei",sans-serif'
      c.fillStyle = '#fff'
      c.strokeStyle = '#112138'
      c.lineWidth = 3
      c.lineJoin = 'round'
      const nameY = y - (compact ? 9 : 13)
      c.strokeText(e.name, x, nameY)
      c.fillText(e.name, x, nameY)
      c.fillStyle = '#12223d'
      c.beginPath()
      c.roundRect(x - w / 2 - 2, y - 2, w + 4, 15, 4)
      c.fill()
      c.fillStyle = blue ? '#40eb85' : '#ff4c59'
      c.fillRect(x - w / 2, y, (w * e.hp) / e.maxHp, 7)
      c.fillStyle = '#ffffff77'
      c.fillRect(x - w / 2, y, (w * e.hp) / e.maxHp, 2)
      c.fillStyle = '#419dff'
      c.fillRect(x - w / 2, y + 8, (w * e.mp) / e.maxMp, 3)
      if (e.shield > 0) {
        c.fillStyle = '#bafaff'
        c.fillRect(x - w / 2, y, Math.min(w, (w * e.shield) / e.maxHp), 6)
      }
      c.fillStyle = '#11213985'
      for (let i = 1; i < 8; i++) c.fillRect(x - w / 2 + (i * w) / 8, y, 1, 7)
      c.beginPath()
      c.arc(x - w / 2 - 5, y + 5, 10, 0, Math.PI * 2)
      c.fillStyle = '#182e4b'
      c.fill()
      c.strokeStyle = blue ? '#64e9ff' : '#ff8369'
      c.lineWidth = 1.8
      c.stroke()
      c.fillStyle = 'white'
      c.font = 'bold 13px Arial'
      c.fillText(String(e.level), x - w / 2 - 5, y + 5.6)
    }
    this.troops.finish()
    effects(this, game)
    this.magic.forEach((s) => (s.visible = false))
    game.shots.forEach((s, i) => {
      if (!this.magic[i])
        this.magic.push(mesh(group(this.scene), starGeometry(0.23, 0.05), flat('#fff163')))
      const m = this.magic[i]
      m.visible = true
      m.scale.setScalar(s.owner.kind === 'minion' ? 0.64 : s.owner.structure ? 1.42 : 1)
      ;(m.material as T.MeshBasicMaterial).color.set(s.owner.team === 'red' ? '#ff503d' : '#ffe42b')
      m.position.set(s.x, s.height, s.z)
      m.rotation.set(-0.7, 0, time * 7)
    })
    this.renderer.render(this.scene, cam)
  }
}

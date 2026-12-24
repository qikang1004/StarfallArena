import { BURST_RADIUS, SKILLS, type Skill } from '../game/config.ts'
import { dist } from '../game/map.ts'
import type { Match } from '../game/match.ts'
import type { World } from './world.ts'
import { tau } from './geometry.ts'

function star(c: CanvasRenderingContext2D, x: number, y: number, r: number, a: number, fill: string) {
  c.beginPath()
  for (let i = 0; i < 10; i++) {
    const l = i % 2 ? r * 0.48 : r
    c.lineTo(x + l * Math.sin(a + (i * Math.PI) / 5), y - l * Math.cos(a + (i * Math.PI) / 5))
  }
  c.closePath()
  c.fillStyle = fill
  c.fill()
}
function disc(
  c: CanvasRenderingContext2D,
  x: number,
  y: number,
  r: number,
  stroke: string,
  fill: string,
  width = 2,
  ratio = 0.785,
) {
  c.beginPath()
  c.ellipse(x, y, r, r * ratio, 0, 0, tau)
  c.fillStyle = fill
  c.fill()
  c.strokeStyle = stroke
  c.lineWidth = width
  c.stroke()
}
export function indicators(world: World, game: Match, pending: Skill | null) {
  const c = world.labels,
    s = world.scale,
    h = game.player
  for (const e of game.units.values()) {
    if (!e.alive) continue
    if (e.structure && e.team === 'red' && dist(h, e) < e.range + 1.3) {
      const { x, y } = world.screen(e.x, 0, e.z)
      c.setLineDash([10, 7])
      disc(c, x, y, e.range * s, '#ff544bbd', '#ff131511')
      c.setLineDash([])
    }
    if (h.target === e.id) {
      const { x, y } = world.screen(e.x, 0, e.z)
      disc(c, x, y, (e.radius + 0.29) * s, '#ff3421', '#f93c232b', 3)
    }
  }
  if (!pending || !h.alive) return
  const p = world.mouse,
    range = SKILLS[pending].range
  const { x, y } = world.screen(h.x, 0, h.z)
  const ratio = Math.min(1, range / (dist(h, p) || 1))
  const end = world.screen(h.x + (p.x - h.x) * ratio, 0, h.z + (p.z - h.z) * ratio)
  disc(c, x, y, s * range, '#ebffff', '#2bcdff21')
  if (pending === 'r') disc(c, end.x, end.y, s * BURST_RADIUS, '#fff7a3', '#ffdb483f', 3)
  else {
    c.beginPath()
    c.moveTo(x, y)
    c.lineTo(end.x, end.y)
    c.lineWidth = s * 0.72
    c.strokeStyle = '#48eeff88'
    c.stroke()
    c.lineWidth = 2
    c.strokeStyle = '#f5ffff'
    c.stroke()
    star(c, end.x, end.y, 13, 0, '#fff5a5')
  }
}
function stream(
  c: CanvasRenderingContext2D,
  x: number,
  y: number,
  dx: number,
  dy: number,
  size: number,
  color: string,
) {
  const f = size / (Math.hypot(dx, dy) || 1)
  dx *= f
  dy *= f
  c.beginPath()
  c.moveTo(x - dy, y + dx)
  c.lineTo(x + dy, y - dx)
  c.lineTo(x - 5 * dx, y - 5 * dy)
  c.closePath()
  c.fillStyle = color
  c.fill()
  star(c, x, y, size * 1.25, x * 0.058, '#ffef66')
  star(c, x, y, size * 0.77, x * 0.058, '#fffef3')
}
export function effects(world: World, game: Match) {
  const c = world.labels,
    s = world.scale,
    t = world.clock
  for (const h of [game.player, game.bot]) {
    if (!game.visible(h)) continue
    const { x, y } = world.screen(h.x, 1.21, h.z)
    if (h.shield > 0) {
      const r = s * (1.41 + 0.042 * Math.sin(7 * t))
      const g = c.createRadialGradient(x, y, 0, x, y, r)
      g.addColorStop(0, '#75ffff05')
      g.addColorStop(0.74, '#74ffff14')
      g.addColorStop(1, h === game.player ? '#4cf9ffab' : '#ff819674')
      c.beginPath()
      c.arc(x, y, r, 0, tau)
      c.fillStyle = g
      c.fill()
      c.lineWidth = 2.8
      c.strokeStyle = '#ebffff'
      c.stroke()
      c.beginPath()
      c.arc(x, y, r * 0.904, 3.55, 4.33)
      c.strokeStyle = '#fff8'
      c.lineWidth = 5
      c.stroke()
      for (let i = 0; i < 3; i++)
        star(
          c,
          x + Math.cos(t * 2 + (i * tau) / 3) * r,
          y + Math.sin(t * 2 + (i * tau) / 3) * r * 0.65,
          7,
          t,
          '#fffcc5',
        )
    }
    if (h.recall > 0) {
      const v = world.screen(h.x, 0, h.z)
      for (let i = 0; i < 4; i++) {
        const k = (i * 0.25 + t * 0.84) % 1
        c.globalAlpha = 1 - k
        disc(c, x, v.y - 3 * s * k, 1.16 * s, '#ceffff', '#54dfff66', 3, 0.52)
      }
      c.globalAlpha = 1
    }
  }
  for (const storm of game.storms) {
    const { x, y } = world.screen(storm.x, 0, storm.z),
      r = BURST_RADIUS * s,
      k = (storm.next - game.time) / 0.58
    disc(c, x, y, r, storm.source === game.player ? '#fffcb6' : '#ff5739', '#ff634d45', 4)
    disc(c, x, y, r * 0.84, '#fff0a2', '#ffd95731')
    for (let i = 0; i < 7; i++) {
      const a = (tau * i) / 7 + storm.waves,
        d = r * ((i % 3) * 0.25 + 0.23)
      stream(
        c,
        x + Math.cos(a) * d + k * s,
        y + Math.sin(a) * d * 0.785 - k * 4.78 * s,
        -1,
        4,
        s * 0.29,
        '#ffce2bcb',
      )
    }
  }
  for (const b of game.bolts) {
    const { x, y } = world.screen(b.x, 1, b.z)
    stream(c, x, y, b.dx, b.dz * 0.785, s * 0.4, b.source === game.player ? '#38bfffde' : '#ff6852e6')
    for (let i = 0; i < 5; i++)
      star(
        c,
        x - b.dx * s * i * 0.43 + Math.cos(i * 2 + t * 24) * s * 0.27,
        y - b.dz * s * i * 0.35 + Math.sin(i + t * 18) * s * 0.28,
        s * 0.102,
        t,
        '#fffab3',
      )
  }
  for (const f of game.fx) {
    const { x, y } = world.screen(f.x, f.height, f.z),
      k = f.age / f.life
    if (x < -240 || x > world.width + 240 || y < -180 || y > world.height + 200) continue
    c.globalAlpha = 1 - k * k
    if (f.kind === 'damage') {
      const bounty = f.text.startsWith('+')
      c.lineWidth = 3.4
      c.strokeStyle = '#462738'
      c.fillStyle = bounty ? '#ffdc35' : f.team === 'blue' ? '#fffbdc' : '#ff9380'
      c.font = `italic 1000 ${bounty ? 19 : Math.round(17 + 6 * Math.sin(Math.PI * k))}px Arial`
      const offset = bounty ? -18 : 23
      c.strokeText(f.text, x + offset, y - 12 - k * 49)
      c.fillText(f.text, x + offset, y - 12 - k * 49)
    } else if (f.kind === 'move') {
      disc(c, x, y, s * (1 - k * 0.66), '#ffffff', '#22beff44', 2.3)
      star(c, x, y, 9, 0, '#eaffff')
    } else {
      const r = radius(f.kind) * s * (0.14 + 0.86 * k),
        color = f.team === 'red' ? '#ff675c' : f.kind === 'trail' ? '#69d8ff' : '#ffda43'
      disc(c, x, y, r, '#fff8bb', color + '38', 2.8)
      for (let i = 0; i < 9; i++) {
        const a = (i * tau) / 9 + 0.31,
          dx = r * Math.cos(a),
          dy = r * Math.sin(a) * 0.78
        star(
          c,
          x + dx,
          y + dy,
          s * (i % 2 ? 0.18 : 0.105) * (1 - k * 0.56),
          k * 3,
          i % 2 ? color : '#fffdf1',
        )
      }
    }
  }
  c.globalAlpha = 1
}
function radius(kind: string) {
  switch (kind) {
    case 'hit':
      return 0.75
    case 'burst':
      return BURST_RADIUS
    case 'death':
      return 1.65
    case 'trail':
      return 0.7
    default:
      return 2.1
  }
}

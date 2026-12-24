import * as T from 'three'
import { type Entity } from '../game/entities.ts'
import { group, mesh, ring, shadow, tau, tube, flat } from './geometry.ts'

export function fortress(scene: T.Scene, e: Entity) {
  const root = group(scene, e.x, 0, e.z),
    blue = e.team === 'blue',
    base = e.kind === 'base'
  const accent = blue ? '#347bec' : '#ec444f',
    glow = blue ? '#55eeff' : '#ff9184',
    gold = '#ffca62',
    stone = '#faf0d3',
    slate = '#405381'
  if (base) root.scale.setScalar(1.33)
  shadow(root, 1.97)
  ring(root, 1.58, 0.094, accent)
  tube(root, slate, 0, 0.24, 0, 1.12, 1.33, 0.48, 8)
  tube(root, gold, 0, 0.48, 0, 1.19, 1.19, 0.105, 8)
  tube(root, stone, 0, 0.93, 0, 0.86, 1.09, 0.85, 8)
  tube(root, accent, 0, 0.77, 0, 1.09, 1.1, 0.17, 8)
  tube(root, slate, 0, 1.54, 0, 1.02, 0.92, 0.5, 8)
  tube(root, gold, 0, 1.832, 0, 1.11, 1.11, 0.135, 8)
  tube(root, accent, 0, 1.962, 0, 1.01, 1.09, 0.17, 8)
  ring(root, 0.89, 0.154, glow, 1, 2.06)
  for (let i = 0; i < 6; i++) {
    const a = (i * tau) / 6,
      x = Math.cos(a),
      z = Math.sin(a)
    tube(root, stone, x * 0.93, 2.05, z * 0.93, 0.275, 0.29, 0.683, 5)
    tube(root, gold, x * 0.93, 2.431, z * 0.93, 0.32, 0.32, 0.13, 5)
    mesh(root, new T.OctahedronGeometry(0.165), flat(glow), x * 0.93, 2.565, z * 0.93)
  }
  const gem = group(root, 0, 2.984)
  const crystal = mesh(
    gem,
    new T.OctahedronGeometry(1),
    new T.MeshStandardMaterial({
      color: accent,
      emissive: accent,
      emissiveIntensity: 0.45,
      flatShading: true,
    }),
  )
  crystal.scale.set(0.637, 1.07, 0.637)
  const frame = mesh(
    gem,
    new T.OctahedronGeometry(1),
    new T.MeshBasicMaterial({ color: glow, wireframe: true }),
  )
  frame.scale.copy(crystal.scale)
  const belt = tube(gem, gold, 0, 0, 0, 0.713, 0.713, 0.106, 4)
  belt.rotation.y = Math.PI / 4
  return { root, gem }
}

// A shared batch per mesh part, with instance matrices updated in place each frame.
export class Troops {
  parts: { im: T.InstancedMesh; local: T.Matrix4; colors: T.Color[]; monster: boolean }[] = []
  private model = new T.Object3D()
  private matrix = new T.Matrix4()
  private flash = new T.Color('#ffffff')
  private counters = [0, 0]
  private capacity = 256
  private shadows = new T.InstancedMesh(
    new T.CircleGeometry(1, 16),
    flat('#152644', 0.27),
    this.capacity * 2,
  )
  private count = 0
  constructor(scene: T.Scene) {
    this.shadows.frustumCulled = false
    scene.add(this.shadows)
    const piece = (
      geo: T.BufferGeometry,
      colors: string[],
      x: number,
      y: number,
      z: number,
      w: number,
      h: number,
      d: number,
      angle = 0,
      monster = false,
    ) => {
      const im = new T.InstancedMesh(
        geo,
        new T.MeshStandardMaterial({ flatShading: true }),
        this.capacity,
      )
      im.frustumCulled = false
      scene.add(im)
      this.model.position.set(x, y, z)
      this.model.rotation.set(-0.2, 0, angle)
      this.model.scale.set(w, h, d)
      this.model.updateMatrix()
      this.parts.push({
        im,
        local: this.model.matrix.clone(),
        colors: colors.map((c) => new T.Color(c)),
        monster,
      })
    }
    const sphere = new T.SphereGeometry(1, 12, 9),
      box = new T.BoxGeometry(1, 1, 1),
      cone = new T.ConeGeometry(1, 1, 7)
    const team = ['#1666e8', '#e93149'],
      navy = ['#16244a', '#391f40'],
      shine = ['#5ef9ff', '#fff59b'],
      gold = ['#ffd24c', '#ffbc3e']
    piece(sphere, navy, 0, 0.33, 0, 0.34, 0.31, 0.29)
    piece(sphere, team, 0, 0.76, 0, 0.46, 0.424, 0.436)
    piece(sphere, navy, 0, 0.79, 0.207, 0.397, 0.29, 0.3)
    piece(sphere, gold, 0, 1.003, 0.227, 0.438, 0.065, 0.265)
    piece(cone, team, 0, 1.191, -0.09, 0.235, 0.326, 0.235, -0.16)
    for (const sign of [-1, 1]) {
      piece(sphere, shine, sign * 0.128, 0.854, 0.485, 0.052, 0.102, 0.035)
      piece(sphere, team, sign * 0.21, 0.118, 0.07, 0.15, 0.129, 0.183)
    }
    piece(box, ['#e6f5ff', '#fff2e5'], 0.542, 0.59, 0.312, 0.139, 0.78, 0.113, -0.32)
    piece(box, gold, 0.467, 0.325, 0.337, 0.37, 0.107, 0.163, -0.32)
    piece(sphere, team, -0.367, 0.451, 0.187, 0.197, 0.248, 0.112)
    piece(sphere, gold, -0.38, 0.461, 0.263, 0.119, 0.137, 0.096)
    piece(sphere, ['#ffebc4', '#ffe8e8'], 0, 0.48, 0, 0.525, 0.536, 0.531, 0, true)
    piece(sphere, ['#ae5de9', '#f44863'], 0, 1, -0.07, 0.73, 0.484, 0.715, 0, true)
    for (const sign of [-1, 1]) {
      piece(sphere, navy, 0.16 * sign, 0.562, 0.496, 0.065, 0.113, 0.064, 0, true)
      piece(sphere, ['#fff4af', '#fff3ae'], 0.293 * sign, 1.32, 0.156, 0.137, 0.114, 0.134, 0, true)
    }
  }
  reset() {
    this.counters.fill(0)
    this.count = 0
  }
  draw(e: Entity, t: number, dead: number, flash: boolean, attack: number) {
    const monster = e.team === 'wild',
      i = this.counters[Number(monster)]++
    if (i >= this.capacity) return
    const s = (1 - dead) * (e.kind === 'boss' ? 2 : e.kind === 'minion' && e.range > 2 ? 0.93 : 1)
    this.model.position.set(e.x + 0.06, 0.025, e.z + 0.035)
    this.model.rotation.set(-Math.PI / 2, 0, 0)
    this.model.scale.set(s * (monster ? 0.71 : 0.51), s * (monster ? 0.57 : 0.41), 1)
    this.model.updateMatrix()
    this.shadows.setMatrixAt(this.count++, this.model.matrix)
    this.model.position.set(e.x, e.moving ? 0.128 * Math.abs(Math.sin(t * 8 + e.id)) : 0, e.z)
    this.model.rotation.set(0, e.facing, Math.sin(t * 3 + e.id) * 0.054 + dead * 1.5, 'YXZ')
    this.model.rotateX(Math.sin(attack * Math.PI) * 0.56)
    this.model.scale.setScalar(s)
    this.model.updateMatrix()
    for (const p of this.parts)
      if (p.monster === monster) {
        p.im.setMatrixAt(i, this.matrix.multiplyMatrices(this.model.matrix, p.local))
        p.im.setColorAt(i, flash ? this.flash : p.colors[Number(e.team === 'red' || e.kind === 'boss')])
      }
  }
  finish() {
    this.shadows.count = this.count
    this.shadows.instanceMatrix.needsUpdate = true
    for (const { im, monster } of this.parts) {
      im.count = Math.min(this.capacity, this.counters[Number(monster)])
      im.instanceMatrix.needsUpdate = true
      if (im.instanceColor) im.instanceColor.needsUpdate = true
    }
  }
}

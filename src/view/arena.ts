import * as T from 'three'
import { BASE, lanes, river, rocks, brush, point, dist } from '../game/map.ts'
import { rng, tau, mesh } from './geometry.ts'

// Paint the arena once at startup. Coordinates here are world metres in the XZ plane.
export function paintGround() {
  const canvas = document.createElement('canvas')
  canvas.width = canvas.height = 4096
  const c = canvas.getContext('2d')!,
    rand = rng(587),
    pick = (a: string[]) => a[Math.floor(rand() * a.length)]
  c.scale(4096 / 96, 4096 / 96)
  c.translate(48, 48)
  c.lineJoin = 'round'
  c.lineCap = 'round'
  function spot(x: number, z: number, w: number, h: number, color: string, angle = 0) {
    c.beginPath()
    c.ellipse(x, z, w, h, angle, 0, tau)
    c.fillStyle = color
    c.fill()
  }
  function wash(x: number, z: number, r: number, color: string) {
    const g = c.createRadialGradient(x, z, 0, x, z, r)
    g.addColorStop(0, color)
    g.addColorStop(1, color.slice(0, 7) + '00')
    c.fillStyle = g
    c.fillRect(x - r, z - r, 2 * r, 2 * r)
  }
  function line(color: string, w: number) {
    c.strokeStyle = color
    c.lineWidth = w
    c.stroke()
  }
  c.fillStyle = '#78c859'
  c.fillRect(-48, -48, 96, 96)
  for (let i = 0; i < 580; i++)
    wash(
      rand() * 84 - 42,
      rand() * 84 - 42,
      1 + rand() * 6,
      pick(['#328e58b0', '#a6d539de', '#cef563aa', '#49bd6490']),
    )
  for (let i = 0; i < 24000; i++) {
    const x = rand() * 76 - 38,
      z = rand() * 76 - 38,
      s = 0.02 + rand() ** 4 * 0.32
    spot(x, z, s, s * 0.56, pick(['#dafb8050', '#cfff7c55', '#21895722', '#50ab4944']), rand() * 3)
    if (i % 5 === 0) spot(x - 0.12, z + 0.09, s * 0.5, s * 0.25, '#e2ff8966', -0.3)
  }
  c.beginPath()
  for (let i = -46; i < 46; i += 0.2) c.lineTo(i, river(i))
  line('#40a76f77', 6.45)
  line('#75c097', 5.83)
  line('#b0efd0', 5.21)
  line('#65e3d8', 5)
  line('#35ccc9', 4.48)
  line('#2cbec6', 3.94)
  line('#30b7ca', 3.17)
  for (let i = 0; i < 1500; i++) {
    const x = rand() * 70 - 35,
      z = river(x) + (rand() - 0.5) * 6.4
    spot(
      x,
      z,
      rand() * 0.38 + 0.03,
      0.013 + rand() * 0.047,
      pick(['#e4fff991', '#7feedaab', '#1c9ec880']),
      rand() * 0.7,
    )
    if (i % 16 === 0) {
      spot(x, z, 0.15, 0.117, '#5ba959')
      spot(x, z - 0.03, 0.13, 0.089, '#9ad958')
    }
  }
  for (const lane of lanes) {
    c.beginPath()
    for (const p of lane) c.lineTo(p.x, p.z)
    line('#8eb95688', 6.85)
    line('#c2cf7d', 6.25)
    line('#e4d397', 5.85)
    line('#e9d9a2', 5.46)
    for (let i = 1; i < lane.length; i++) {
      const a = lane[i - 1],
        b = lane[i],
        len = dist(a, b)
      c.save()
      c.translate(a.x, a.z)
      c.rotate(Math.atan2(b.z - a.z, b.x - a.x))
      for (let k = 0; k < 1100; k++) {
        const x = rand() * len,
          z = (rand() - 0.5) * 6.17
        spot(
          x,
          z,
          0.04 + rand() * 0.15,
          0.027 + rand() * 0.072,
          pick(['#b0936664', '#fff4d0ae', '#eedfa5']),
        )
        if (Math.abs(z) > 2.53)
          spot(x, z * 1.12, rand() * 0.28, rand() * 0.16, pick(['#a4ce5f', '#add062', '#dfdd89']))
      }
      for (let j = -2; j <= 2; j++) {
        let x = rand()
        while (x < len) {
          const w = 1 + rand() * 0.85,
            z = j * 1.04 + (rand() - 0.5) * 0.16,
            h = 0.78 + rand() * 0.22
          if (rand() > (j === 0 ? 0.075 : Math.abs(j) * 0.2)) {
            c.save()
            c.translate(x, z - h / 2)
            c.rotate((rand() - 0.5) * 0.135)
            const d = 0.12 + rand() * 0.14
            c.beginPath()
            c.moveTo(0.04, d)
            c.lineTo(d, 0)
            c.lineTo(w - 0.24, 0.02)
            c.lineTo(w - 0.07, d)
            c.lineTo(w - 0.1, h - 0.15)
            c.lineTo(w - 0.28, h)
            c.lineTo(d, h - 0.016)
            c.lineTo(0.05, h - d)
            c.closePath()
            line('#cab67c', 0.062)
            c.fillStyle = pick(['#f3e6ba', '#f5e6b2', '#ecdfb5', '#f4e7c3', '#efdbab', '#e8d7a2'])
            c.fill()
            c.beginPath()
            c.moveTo(d, 0.052)
            c.lineTo(w - 0.27, 0.075)
            line('#fff6d2', 0.039)
            c.restore()
          }
          x += w
        }
      }
      c.restore()
    }
  }
  for (const b of Object.values(BASE)) {
    for (const [i, r] of [6, 5.65, 5.5, 4.7, 4.5].entries())
      spot(b.x, b.z, r, r, ['#99a5ac', '#e0ded0', '#b3c3c6', '#f7e7c9', '#e0e3d7'][i])
  }
  // Sunstone inlay at the river crossing
  for (const [i, r] of [3.06, 2.96, 2.84, 2.72, 2.57, 2.41, 2.33].entries())
    spot(0, 0, r, r, ['#ac9364', '#f9e8b9', '#c6b385', '#f7ebc5', '#e6d5a8', '#f9e9bf', '#e2d0a1'][i])
  for (let i = 0; i < 16; i++) {
    c.rotate(Math.PI / 8)
    c.beginPath()
    c.moveTo(0, 2.41)
    c.lineTo(0, 2.91)
    line('#c3b282', 0.046)
    if (i % 2 === 0) spot(0, 2.596, 0.07, 0.07, '#c3a264')
  }
  c.beginPath()
  for (let i = 0; i < 16; i++) {
    const r = i % 2 ? 0.79 : i % 4 ? 1.41 : 2.09
    c.lineTo(Math.cos((i * tau) / 16) * r, Math.sin((i * tau) / 16) * r)
  }
  c.closePath()
  line('#ceaf75', 0.16)
  c.fillStyle = '#fff1bd'
  c.fill()
  spot(0, 0, 0.61, 0.61, '#e6c379')
  spot(0, 0, 0.46, 0.46, '#ffe89f')
  for (const b of brush) spot(b.x, b.z, 2.4, 1.27, '#398841ab')
  for (const b of rocks) wash(b.x + 0.3, b.z + 0.28, b.r * 2.45, '#164655cd')
  for (let i = 0; i < 350; i++) {
    const x = rand() * 74 - 37,
      z = rand() * 74 - 37
    if (
      Math.abs(z - river(x)) < 3.4 ||
      Math.abs(z + x) < 4.55 ||
      Math.abs(Math.abs(x) - 28) < 3.3 ||
      Math.abs(Math.abs(z) - 28) < 3.3
    )
      continue
    const col = pick(['#fff8da', '#fff8da', '#ffdb39', '#ffe968', '#ffa5b7'])
    for (let j = 0; j < 9; j++) {
      const dx = x + rand() * 1.8 - 1,
        dz = z + rand() * 1.8 - 1
      spot(dx, dz, 0.13, 0.072, '#47993f', -0.6)
      for (let k = 0; k < 5; k++)
        spot(
          dx + 0.07 * Math.cos((k * tau) / 5),
          dz - 0.073 + 0.07 * Math.sin((k * tau) / 5),
          0.061,
          0.054,
          col,
        )
      spot(dx, dz - 0.073, 0.046, 0.046, '#ffac22')
    }
  }
  for (const b of rocks) {
    const x = b.x + b.r * 0.4,
      z = b.z + b.r * 0.4
    spot(x, z, b.r * 1.7, b.r * 0.95, '#1c4c5e36', -0.74)
    spot(x + b.r * 0.36, z - 0.76 * b.r, b.r * 1.54, b.r * 0.62, '#163a4822', -0.69)
  }
  const texture = new T.CanvasTexture(canvas)
  texture.colorSpace = T.SRGBColorSpace
  texture.anisotropy = 4
  return texture
}

export function arena(scene: T.Scene) {
  const ground = mesh(
    scene,
    new T.PlaneGeometry(96, 96),
    new T.MeshBasicMaterial({ map: paintGround() }),
  )
  ground.rotation.x = -Math.PI / 2
  const rand = rng(717),
    obj = new T.Object3D(),
    color = new T.Color()
  const shapes = {
    stone: new T.DodecahedronGeometry(1),
    crown: new T.IcosahedronGeometry(1, 1),
    cone: new T.ConeGeometry(1, 1, 6),
    trunk: new T.CylinderGeometry(0.7, 1, 1, 7),
    blade: new T.OctahedronGeometry(1),
  }
  type Shape = keyof typeof shapes
  const batches = new Map<Shape, Array<[T.Matrix4, string]>>()
  function add(
    k: Shape,
    c: string,
    x: number,
    y: number,
    z: number,
    w: number,
    h: number,
    d: number,
    tilt = 0,
  ) {
    obj.position.set(x, y, z)
    obj.rotation.set(0, rand() * tau, tilt)
    obj.scale.set(w, h, d)
    obj.updateMatrix()
    if (!batches.has(k)) batches.set(k, [])
    batches.get(k)!.push([obj.matrix.clone(), c])
  }
  function pine(x: number, z: number, s: number) {
    add('trunk', '#98604b', x, 0.6 * s, z, 0.23 * s, 1.25 * s, 0.23 * s)
    for (let i = 0; i < 3; i++) {
      const r = (1.04 - i * 0.175) * s
      add('cone', ['#167763', '#239b6d', '#4cbe69'][i], x, s * (1.32 + i * 0.65), z, r, 1.72 * s, r)
    }
  }
  function bush(x: number, z: number, r: number) {
    for (let i = 0; i < 5; i++) {
      const s = r * (0.36 + rand() * 0.36),
        a = (i * tau) / 5
      add(
        'crown',
        i === 4 ? '#ade34e' : i % 2 ? '#65bf49' : '#289e59',
        x + Math.cos(a) * 0.56 * r,
        r * (0.22 + i * 0.08),
        z + Math.sin(a) * 0.55 * r,
        s,
        s * 0.88,
        s,
      )
    }
  }
  for (const { x, z, r } of rocks) {
    add('stone', '#52677c', x, -0.05, z, r * 1.15, r * 1.28, r * 1.08, 0.28)
    add('stone', '#8194aa', x + 0.08, 0.37 * r, z, r * 0.96, r * 0.99, r, 0.24)
    add('stone', '#72bb50', x, 0.99 * r, z, r * 0.83, r * 0.37, r * 0.86, -0.14)
    pine(x - r * 0.44, z - r * 0.45, 0.83 * r)
    if (r > 1.3) pine(x + 0.51 * r, z - 0.46 * r, 0.54 * r)
    bush(x + r * 0.79, z + 0.54 * r, 0.62 * r)
    bush(x - r * 0.67, z + 0.86 * r, 0.52 * r)
  }
  for (let i = -36; i <= 36; i += 1.5) {
    for (const { x, z } of [point(i, 35), point(i, -35), point(35, i), point(-35, i)]) {
      add('stone', '#576f86', x, 0.09, z, 1.82, 1.35, 1.74)
      pine(x, z, 1 + rand() * 0.85)
      bush(x * 0.963, z * 0.963, 0.91)
    }
  }
  for (const b of brush) {
    for (let i = 0; i < 175; i++) {
      const r = Math.sqrt(rand()),
        a = rand() * tau,
        x = b.x + 2.23 * r * Math.cos(a),
        z = b.z + 1.1 * r * Math.sin(a)
      add(
        'blade',
        i % 3 === 1 ? '#93d539' : i % 2 ? '#4ead3e' : '#329552',
        x,
        0.31,
        z,
        0.129,
        0.32 + 0.53 * rand(),
        0.15,
        rand() * 0.92,
      )
    }
  }
  for (let i = 0; i < 1740; i++) {
    const x = rand() * 66 - 33,
      z = rand() * 66 - 33
    if (
      Math.abs(z + x) < 4.65 ||
      Math.abs(z - river(x)) < 3.21 ||
      Math.abs(Math.abs(x) - 28) < 3.15 ||
      Math.abs(Math.abs(z) - 28) < 3.15
    )
      continue
    for (let k = 0; k < 4; k++)
      add(
        'blade',
        k === 0 ? '#449542' : k === 1 ? '#bbe743' : '#6aba39',
        x + rand() * 0.31,
        0.06,
        z + rand() * 0.24,
        0.048,
        0.093 + rand() * 0.158,
        0.057,
        rand() * 0.9,
      )
  }
  for (let i = 0; i < 125; i++) {
    const x = rand() * 66 - 33,
      z = river(x) + (rand() > 0.5 ? 1 : -1) * (3.03 + rand() * 1.1)
    if (Math.abs(z + x) < 5 || Math.abs(Math.abs(x) - 28) < 3.1 || Math.abs(Math.abs(z) - 28) < 3.1)
      continue
    const s = 0.15 + rand() * 0.48
    add('stone', i % 3 ? '#72999e' : '#a6b2aa', x, 0, z, s, s * 0.75, s * 0.8)
    if (i % 3 === 1) bush(x, z, s * 0.97)
  }
  for (const [k, list] of batches) {
    const im = new T.InstancedMesh(
      shapes[k],
      new T.MeshStandardMaterial({ flatShading: true }),
      list.length,
    )
    list.forEach(([m, c], i) => {
      im.setMatrixAt(i, m)
      im.setColorAt(i, color.set(c))
    })
    scene.add(im)
  }
}

import * as T from 'three'
import { ball, flat, group, mesh, place, starGeometry, tube } from './geometry.ts'

export function createHero(enemy: boolean) {
  const root = new T.Group(),
    body = group(root),
    head = group(body, 0, 1.52, 0)
  const skin = enemy ? '#ff6548' : '#fff5d9',
    cloth = enemy ? '#80365c' : '#2168e5',
    dark = enemy ? '#471834' : '#173681'
  const gold = '#ffbe23',
    shine = flat('#ffffff'),
    ink = flat('#101f47')
  ball(body, cloth, 0, 0.42, 0, 0.416, 0.248, 0.32)
  ball(body, enemy ? '#a92440' : '#ffffff', 0, 0.757, 0, 0.43, 0.42, 0.345)
  tube(body, dark, 0, 0.57, 0, 0.44, 0.42, 0.09)
  ball(body, gold, 0, 0.6, 0.34, 0.13, 0.118, 0.058)
  const arms: T.Group[] = [],
    feet: T.Group[] = []
  for (const sign of [-1, 1]) {
    const foot = group(body, 0.234 * sign, 0.37, 0)
    feet.push(foot)
    ball(foot, '#fff5e5', 0, -0.108, 0, 0.138, 0.137, 0.138)
    ball(foot, cloth, 0, -0.186, 0.06, 0.196, 0.155, 0.25)
    ball(foot, '#fffbef', 0, -0.24, 0.08, 0.198, 0.088, 0.26)
    const arm = group(body, sign * 0.38, 0.886, 0)
    arms.push(arm)
    arm.rotation.z = sign * 0.54
    ball(arm, enemy ? '#ffab2c' : '#ffffff', 0, -0.158, 0, 0.186, 0.26, 0.165)
    ball(arm, cloth, 0, -0.32, 0, 0.163, 0.12, 0.156)
    ball(arm, skin, 0, -0.432, 0.05, 0.15, 0.16, 0.153)
  }
  ball(head, dark, 0, -0.026, -0.029, 0.818, 0.758, 0.749)
  ball(head, skin, 0, 0.006, 0.022, 0.816, 0.749, 0.76)
  if (enemy) {
    for (const sign of [-1, 1]) {
      const h = group(head, sign * 0.592, 0.49, 0)
      h.rotation.z = -sign * 0.45
      tube(h, dark, 0, 0.093, 0, 0.118, 0.219, 0.4)
      tube(h, gold, 0, 0.32, 0, 0.018, 0.124, 0.21)
      ball(head, '#821d45', sign * 0.71, 0.06, 0, 0.24, 0.245, 0.236)
      const brow = ball(head, ink, sign * 0.32, 0.135, 0.71, 0.22, 0.083, 0.046)
      brow.rotation.z = sign * 0.46
      ball(head, flat('#ffed6e'), sign * 0.29, -0.004, 0.736, 0.13, 0.155, 0.044)
      ball(head, ink, sign * 0.29, -0.01, 0.775, 0.044, 0.104, 0.022)
      tube(head, '#fff5de', sign * 0.122, -0.343, 0.714, 0.05, 0.008, 0.138, 6)
    }
    mesh(head, starGeometry(0.123, 0.04), gold, 0, 0.357, 0.668)
  } else {
    for (const s of [-1, 1]) {
      ball(head, cloth, s * 0.776, 0.001, 0, 0.123, 0.253, 0.234)
      ball(head, gold, s * 0.895, 0.003, 0, 0.034, 0.128, 0.125)
      ball(head, flat('#ffaba0'), s * 0.504, -0.238, 0.576, 0.094, 0.046, 0.047).rotation.y = s * 0.6
    }
    const eye = group(head, 0, 0.038, 0.692)
    ball(eye, dark, 0, 0.013, 0, 0.469, 0.471, 0.165)
    ball(eye, shine, 0, -0.007, 0.016, 0.443, 0.44, 0.168)
    ball(eye, ink, 0, 0.001, 0.133, 0.343, 0.357, 0.111)
    ball(eye, flat('#147ff9'), 0, -0.012, 0.151, 0.316, 0.332, 0.113)
    ball(eye, flat('#43e4ff'), 0, -0.08, 0.175, 0.277, 0.25, 0.098)
    ball(eye, ink, 0, 0.034, 0.201, 0.224, 0.249, 0.104)
    ball(eye, shine, -0.102, 0.16, 0.288, 0.096, 0.096, 0.03)
    ball(eye, shine, 0.146, -0.07, 0.29, 0.046)
    mesh(eye, starGeometry(0.064, 0.012), flat('#fff8aa'), 0.145, -0.189, 0.256)
    const arc = new T.CatmullRomCurve3([
      new T.Vector3(0, 0.64, 0),
      new T.Vector3(0.055, 0.962, 0),
      new T.Vector3(0.303, 1.14, 0),
    ])
    mesh(head, new T.TubeGeometry(arc, 15, 0.047, 8), cloth)
    const star = mesh(head, starGeometry(0.236, 0.076), gold, 0.322, 1.182, 0)
    star.rotation.z = -0.22
    mesh(star, starGeometry(0.177, 0.014), flat('#ffec50'), 0, 0.014, 0.094)
  }
  const smile = new T.CatmullRomCurve3([
    new T.Vector3(-0.104, -0.439, 0.63),
    new T.Vector3(0, -0.484, 0.618),
    new T.Vector3(0.104, -0.439, 0.63),
  ])
  mesh(head, new T.TubeGeometry(smile, 12, 0.023, 6), ink)
  const flash = place(body, new T.PointLight('#ffb59d', 0, 2.7), 0, 2, 0.9)
  return {
    root,
    flash,
    animate(time: number, moving: boolean, attack: number, facing: number, dead: number) {
      const t = time * 11,
        a = Math.sin(attack * Math.PI)
      body.rotation.y = facing
      body.rotation.z = dead * 1.8
      body.position.y = (moving ? Math.abs(Math.sin(t)) * 0.115 : Math.sin(time * 3) * 0.035) + a * 0.065
      head.rotation.x = -0.45 - 0.045 * Math.cos(time * 2) + a * 0.16
      head.rotation.y = -Math.sin(facing) * 0.28
      head.rotation.z = 0.056 * Math.sin(time * 2.4)
      feet[0].rotation.x = moving ? Math.sin(t) * 0.77 : 0
      feet[1].rotation.x = -feet[0].rotation.x
      arms[0].rotation.x = -feet[0].rotation.x * 0.72 - 2.07 * a
      arms[1].rotation.x = feet[0].rotation.x * 0.72 - a
      body.scale.setScalar(1 - dead)
    },
  }
}

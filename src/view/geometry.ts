import * as T from 'three'

export const tau = Math.PI * 2
export function rng(seed: number) {
  return () => ((seed = (Math.imul(1664525, seed) + 1013904223) | 0) >>> 0) / 4294967296
}
export function place<O extends T.Object3D>(parent: T.Object3D, object: O, x = 0, y = 0, z = 0) {
  object.position.set(x, y, z)
  parent.add(object)
  return object
}
export const group = (parent: T.Object3D, x = 0, y = 0, z = 0) => place(parent, new T.Group(), x, y, z)
export function mesh(
  parent: T.Object3D,
  g: T.BufferGeometry,
  c: string | T.Material,
  x = 0,
  y = 0,
  z = 0,
) {
  const m = typeof c === 'string' ? new T.MeshToonMaterial({ color: c }) : c
  return place(parent, new T.Mesh(g, m), x, y, z)
}
export function ball(
  parent: T.Object3D,
  c: string | T.Material,
  x: number,
  y: number,
  z: number,
  w: number,
  h = w,
  d = w,
) {
  const b = mesh(parent, new T.SphereGeometry(1, 28, 20), c, x, y, z)
  b.scale.set(w, h, d)
  return b
}
export function tube(
  parent: T.Object3D,
  c: string,
  x: number,
  y: number,
  z: number,
  t: number,
  b: number,
  h: number,
  n = 12,
) {
  return mesh(parent, new T.CylinderGeometry(t, b, h, n), c, x, y, z)
}
export function starGeometry(r = 1, depth = 0.12) {
  const shape = new T.Shape()
  for (let i = 0; i < 10; i++) {
    const a = (Math.PI * i) / 5,
      l = r * (i % 2 ? 0.52 : 1)
    if (i === 0) shape.moveTo(0, l)
    else shape.lineTo(Math.sin(a) * l, Math.cos(a) * l)
  }
  shape.closePath()
  return new T.ExtrudeGeometry(shape, {
    depth,
    bevelSegments: 2,
    bevelSize: 0.055 * r,
    bevelThickness: 0.06 * r,
  })
}
export const flat = (color: string, opacity = 1) =>
  new T.MeshBasicMaterial({ color, transparent: opacity < 1, opacity, depthWrite: opacity === 1 })
export function ring(parent: T.Object3D, r: number, width: number, c: string, opacity = 1, y = 0.034) {
  const o = mesh(parent, new T.RingGeometry(r - width, r, 64), flat(c, opacity), 0, y, 0)
  o.rotation.x = -Math.PI / 2
  return o
}
export function shadow(parent: T.Object3D, r: number) {
  const g = group(parent)
  g.scale.z = 0.83
  for (let i = 0; i < 3; i++)
    ring(g, r * (1 - i * 0.2), r * (1 - i * 0.2), '#163357', 0.15, 0.013 + i * 0.003)
  return g
}

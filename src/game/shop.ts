import type { Entity } from './entities.ts'
export const ITEMS = {
  sword: { name: '攻击之剑', price: 350, bonus: '攻击力 +36', stat: 'ad', value: 36 },
  book: { name: '法术之书', price: 420, bonus: '法术强度 +70', stat: 'power', value: 70 },
  gem: { name: '生命宝石', price: 310, bonus: '生命值 +360', stat: 'maxHp', value: 360 },
  boots: { name: '疾风之靴', price: 260, bonus: '移动速度 +1.1', stat: 'speed', value: 1.1 },
  charm: { name: '魔法护符', price: 220, bonus: '魔法值 +260', stat: 'maxMp', value: 260 },
} as const
export type Item = keyof typeof ITEMS
export const inventory = Object.keys(ITEMS) as Item[]
export function buy(h: Entity, id: Item) {
  const item = ITEMS[id]
  if (h.gold < item.price || h.items.length >= 6 || (id === 'boots' && h.items.includes(id)))
    return false
  h.gold -= item.price
  h.items.push(id)
  h[item.stat] += item.value
  if (id === 'gem' && h.alive) h.hp += item.value
  if (id === 'charm') h.mp += item.value
  return true
}

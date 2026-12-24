export const SKILLS = {
  q: {
    name: '星星弹',
    cd: 3.2,
    mp: 34,
    range: 10,
    desc: '向指定方向射出星弹，命中首个敌人造成魔法伤害。',
  },
  w: { name: '星光护盾', cd: 9, mp: 52, range: 0, desc: '为自己施加持续 3 秒的护盾，吸收伤害。' },
  e: { name: '星辰冲击', cd: 6, mp: 42, range: 5.8, desc: '向目标突进，对沿途敌人各造成一次魔法伤害。' },
  r: {
    name: '星河爆发',
    cd: 23,
    mp: 92,
    range: 10.5,
    desc: '在目标区域召唤 3 波陨星，造成范围伤害并减速。',
  },
}
export type Skill = keyof typeof SKILLS
export const keys = Object.keys(SKILLS) as Skill[]
export const WAVE_PERIOD = 15
export const TOTEM_RANGE = 7.45
export const MAX_LEVEL = 12
export const HERO_RESPAWN = 7
export const RECALL_SECONDS = 3
export const XP_PER_LEVEL = (level: number) => 120 + level * 60
export const BURST_RADIUS = 3.25

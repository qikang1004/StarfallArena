import type { Skill } from './config.ts'
import type { Point } from './map.ts'
import type { Match } from './match.ts'
import { buy, type Item } from './shop.ts'
import { cast, upgrade } from './skills.ts'

// Inputs describe intent only. Damage, prices and cooldowns belong to the simulation.
export type PlayerCommand =
  | { type: 'move'; destination: Point }
  | { type: 'steer'; axis: Point }
  | { type: 'attack'; targetId: number }
  | { type: 'cast'; skill: Skill; aim: Point }
  | { type: 'upgrade'; skill: Skill }
  | { type: 'recall' }
  | { type: 'buy'; item: Item }

export function applyLocal(game: Match, command: PlayerCommand): boolean {
  const h = game.player
  if (game.winner) return false
  if (command.type === 'buy') return buy(h, command.item)
  if (game.paused) return false
  if (command.type === 'steer') {
    game.manual.x = command.axis.x
    game.manual.z = command.axis.z
    if (h.alive && (command.axis.x || command.axis.z)) game.started = true
    return true
  }
  if (command.type === 'upgrade') return upgrade(h, command.skill)
  if (!h.alive) return false
  switch (command.type) {
    case 'move':
      game.order(command.destination)
      return true
    case 'attack': {
      const target = game.units.get(command.targetId)
      if (!target || target.team === h.team || !game.visible(target)) return false
      game.order(target, target)
      return true
    }
    case 'cast':
      return cast(game, h, command.skill, command.aim)
    case 'recall': {
      if (h.dash || h.recall > 0) return false
      game.recall(h)
      return true
    }
  }
}

import type { PlayerCommand } from '../game/commands.ts'
import type { Skill } from '../game/config.ts'
import type { Entity } from '../game/entities.ts'
import { STEP, type Side } from '../game/map.ts'
import type { Match } from '../game/match.ts'
import type { Item } from '../game/shop.ts'

export interface Room {
  id: string
  phase: 'lobby' | 'running' | 'finished'
  seats: ReadonlyArray<{ playerId: string; side: Side; heroId: number; ready: boolean }>
}
export interface InputFrame {
  roomId: string
  sequence: number
  clientTick: number
  command: PlayerCommand
}
export type UnitState = Pick<
  Entity,
  | 'id'
  | 'team'
  | 'kind'
  | 'x'
  | 'z'
  | 'facing'
  | 'moving'
  | 'hp'
  | 'maxHp'
  | 'mp'
  | 'maxMp'
  | 'level'
  | 'shield'
  | 'respawn'
  | 'attackTime'
>
export interface PlayerState {
  heroId: number
  gold: number
  xp: number
  points: number
  energy: number
  items: Item[]
  cooldowns: Record<Skill, number>
  ranks: Record<Skill, number>
}
export interface Snapshot {
  roomId: string
  tick: number
  acknowledgedSequence: number
  score: Record<Side, number>
  winner: Side | null
  units: UnitState[]
  self: PlayerState
}
export type ClientMessage =
  | { type: 'create' }
  | { type: 'join' | 'leave'; roomId: string }
  | { type: 'ready'; roomId: string; ready: boolean }
  | { type: 'input'; frame: InputFrame }
  | { type: 'resync'; roomId: string; lastTick: number }
export type ServerMessage =
  | { type: 'room'; room: Room }
  | { type: 'snapshot'; state: Snapshot }
  | { type: 'rejected'; reason: string; sequence?: number }

// Future adapters authenticate the connection and validate incoming JSON before dispatch.
export interface MatchTransport {
  connect(endpoint: URL): Promise<void>
  send(message: ClientMessage): void
  subscribe(onMessage: (message: ServerMessage) => void): () => void
  close(): void
}
export type WebSocketFactory = (endpoint: URL) => WebSocket
export interface RoomService {
  create(playerId: string): Promise<Room>
  join(roomId: string, playerId: string): Promise<Room>
  leave(roomId: string, playerId: string): Promise<void>
  ready(roomId: string, playerId: string, value: boolean): Promise<Room>
}
export interface MatchAuthority {
  submit(authenticatedPlayerId: string, frame: InputFrame): boolean
  tick(): void
  snapshotFor(playerId: string): Snapshot
}

// A wire-safe view for one recipient. No live object references or opponents' private stats.
export function snapshot(
  game: Match,
  viewer: Entity,
  roomId: string,
  acknowledgedSequence: number,
): Snapshot {
  const units: UnitState[] = []
  for (const e of game.units.values()) {
    if (e.team !== viewer.team && !e.structure && !game.canSee(viewer, e)) continue
    const {
      id,
      team,
      kind,
      x,
      z,
      facing,
      moving,
      hp,
      maxHp,
      mp,
      maxMp,
      level,
      shield,
      respawn,
      attackTime,
    } = e
    units.push({
      id,
      team,
      kind,
      x,
      z,
      facing,
      moving,
      hp,
      maxHp,
      mp,
      maxMp,
      level,
      shield,
      respawn,
      attackTime,
    })
  }
  return {
    roomId,
    tick: Math.round(game.time / STEP),
    acknowledgedSequence,
    score: { ...game.score },
    winner: game.winner,
    units,
    self: {
      heroId: viewer.id,
      gold: viewer.gold,
      xp: viewer.xp,
      points: viewer.points,
      energy: viewer.energy,
      items: [...viewer.items],
      cooldowns: { ...viewer.cooldowns },
      ranks: { ...viewer.ranks },
    },
  }
}

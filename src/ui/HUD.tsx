import { useEffect, useState } from 'react'
import type { Client } from '../client.ts'
import type { Entity } from '../game/entities.ts'
import { MAX_LEVEL, SKILLS, XP_PER_LEVEL, keys, type Skill } from '../game/config.ts'
import { cooldown, strength } from '../game/skills.ts'
import { Minimap } from './Minimap.tsx'
import { Modal, clock, Coin, Slots } from './Modal.tsx'

function Base({ base }: { base: Entity }) {
  const blue = base.team === 'blue',
    pct = Math.ceil((base.hp / base.maxHp) * 100) + '%'
  return (
    <div
      className={'base ' + base.team}
      title={`${blue ? '蓝' : '红'}方水晶 ${base.hp} / ${base.maxHp}`}
    >
      <svg viewBox="0 0 32 42" aria-hidden>
        <path
          fill="currentColor"
          stroke="#fff"
          strokeWidth="1.5"
          d="M16 1 30 14 25 30 16 41 7 30 2 14Z"
        />
        <path d="M16 2 10 17 2 14ZM16 40 21 17 10 17Z" fill="white" opacity=".68" />
        <path d="M30 14 21 17 16 40Z" opacity=".28" />
        <path d="M10 17 16 2 21 17Z" fill="#fff" opacity=".35" />
      </svg>
      <div>
        <strong>{pct}</strong>
        <span>
          <i style={{ width: pct }} />
        </span>
      </div>
    </div>
  )
}
function Vitals({ h }: { h: Entity }) {
  const xp = XP_PER_LEVEL(h.level)
  return (
    <div className="vitals">
      <div
        className="portrait"
        title={`星宝 · 法师　攻击力 ${h.ad}　法强 ${h.power}　攻速 ${h.attackRate.toFixed(2)}`}
      >
        <img src="/icons/portrait.svg" alt="星宝" />
        <span>{h.level}</span>
      </div>
      <div className="bars">
        <div className="identity">
          <strong>星宝</strong>
          <div title="星星能量 · 每施法三次额外攻击附近的敌人">
            {[0, 1, 2].map((n) => (
              <i key={n} className={n < h.energy ? 'lit' : ''}>
                ★
              </i>
            ))}
          </div>
        </div>
        <div className="bar hp">
          <i style={{ width: `${(h.hp / h.maxHp) * 100}%` }} />
          <span>
            {Math.ceil(h.hp)} / {h.maxHp}
            {h.shield > 0 ? ` +${h.shield}` : ''}
          </span>
        </div>
        <div className="bar mp">
          <i style={{ width: `${(h.mp / h.maxMp) * 100}%` }} />
          <span>
            {Math.floor(h.mp)} / {h.maxMp}
          </span>
        </div>
        <div className="bar xp" title={`经验 ${h.xp} / ${xp}`}>
          <i style={{ width: `${h.level === MAX_LEVEL ? 100 : (h.xp / xp) * 100}%` }} />
        </div>
      </div>
    </div>
  )
}
function Ability({ client, k, index }: { client: Client; k: Skill; index: number }) {
  const h = client.game.player,
    cd = h.cooldowns[k],
    spec = SKILLS[k],
    rank = h.ranks[k],
    hotkey = client.wasd ? index + 1 : k.toUpperCase()
  return (
    <div className="ability">
      <button
        className={`skill ${client.pending === k ? 'aiming' : ''} ${h.mp < spec.mp ? 'empty' : ''}`}
        aria-label={spec.name}
        onClick={() => client.spell(k)}
      >
        <img src={`/icons/${k}.svg`} alt="" />
        {cd > 0 && (
          <span
            className="cool"
            style={{
              background: `conic-gradient(#04112ccc ${(cd / cooldown(h, k)) * 360}deg,#09132d44 0deg)`,
            }}
          >
            {cd < 1 ? cd.toFixed(1) : Math.ceil(cd)}
          </span>
        )}
        <kbd>{hotkey}</kbd>
      </button>
      <span className="ranks">
        {[1, 2, 3, 4].map((n) => (
          <i key={n} className={n <= rank ? 'lit' : ''} />
        ))}
      </span>
      {h.points > 0 && rank < 4 && (
        <button
          className="upgrade"
          title={`升级 ${spec.name} (Shift + ${hotkey})`}
          onClick={() => client.upgrade(k)}
        >
          +
        </button>
      )}
      <div className="tip">
        <strong>
          {spec.name}　Lv.{rank}
        </strong>
        <p>{spec.desc}</p>
        <span>
          {k === 'w' ? '护盾' : k === 'r' ? '每波伤害' : '伤害'} {strength(h, k)}　魔法 {spec.mp}　冷却{' '}
          {cooldown(h, k).toFixed(1)} 秒
        </span>
      </div>
    </div>
  )
}
export function HUD({ client }: { client: Client }) {
  const [, draw] = useState(0)
  useEffect(() => {
    client.publish = () => draw((n) => n + 1)
  }, [client])
  const { game } = client,
    h = game.player
  const message = !h.alive
    ? `复活倒计时　${Math.ceil(h.respawn)} 秒`
    : h.recall > 0
      ? `正在回城　${h.recall.toFixed(1)} 秒`
      : client.pending
        ? `${SKILLS[client.pending].name}　·　左键施放　右键取消`
        : game.time < game.noticeEnd
          ? game.notice
          : ''
  return (
    <>
      <Minimap client={client} />
      <div className="scoreboard">
        <Base base={game.bases.blue} />
        <b className="blue">{game.score.blue}</b>
        <div className="match-time">
          <time>{clock(game.time)}</time>
        </div>
        <b className="red">{game.score.red}</b>
        <Base base={game.bases.red} />
      </div>
      <div className="tools">
        <button onClick={() => client.open('help')} title="操作指南" aria-label="操作指南">
          ?
        </button>
        <button onClick={() => client.open('settings')} title="设置" aria-label="设置">
          <svg viewBox="0 0 24 24">
            <path
              fill="currentColor"
              fillRule="evenodd"
              d="M9 2H15L16 5 18 6 21 6 23 10 20 12 20 14 22 17 19 21 16 20 14 21 13 23H8L7 20 5 19 2 19 1 14 3 12 3 10 2 7 5 4 8 5ZM16 12A4 4 0 1 1 8 12A4 4 0 1 1 16 12Z"
            />
          </svg>
        </button>
        <button onClick={() => client.open('pause')} title="暂停 (Esc)" aria-label="暂停">
          <svg viewBox="0 0 24 24">
            <rect x="5" y="3" width="5" height="18" rx="1.3" />
            <rect x="14" y="3" width="5" height="18" rx="1.3" />
          </svg>
        </button>
      </div>
      {message && !game.winner && <div className="notice">{message}</div>}
      <div className="belt">
        <Vitals h={h} />
        <div className="spells">
          {keys.map((k, i) => (
            <Ability key={k} client={client} k={k} index={i} />
          ))}
        </div>
      </div>
      <aside>
        <button
          className="buy"
          title="装备商店 (P)"
          onClick={() => client.open('shop')}
          aria-label="装备商店"
        >
          <img src="/icons/shop.svg" alt="" />
          商店
        </button>
        <div className="gold">
          <Coin />
          {h.gold}
        </div>
        <Slots player={h} />
      </aside>
      <div className="actions">
        <button className="recall" onClick={() => client.recall()} aria-label="回城" title="回城 (B)">
          <img src="/icons/recall.svg" alt="" />
          <kbd>B</kbd>
        </button>
        <button
          className="attack"
          onClick={() => client.attack()}
          aria-label="普攻"
          title="普攻最近的敌人 (空格)"
        >
          <img src="/icons/attack.svg" alt="" />
          <kbd>空格</kbd>
        </button>
      </div>
      <Modal client={client} />
    </>
  )
}

import type { Client } from '../client.ts'
import { inventory, ITEMS } from '../game/shop.ts'
import { keys, SKILLS } from '../game/config.ts'
import type { Entity } from '../game/entities.ts'

export function clock(t: number) {
  return [Math.floor(t / 60), Math.floor(t % 60)].map((n) => String(n).padStart(2, '0')).join(':')
}
export function Coin() {
  return (
    <svg viewBox="0 0 24 24" className="coin" aria-hidden>
      <circle cx="12" cy="13" r="10" fill="#d57614" stroke="#784620" />
      <circle cx="12" cy="11" r="9" fill="#ffca28" stroke="#fff18b" strokeWidth="2" />
      <path d="M12 4 14 9 19 10 15 13 16 18 12 15 8 18 9 13 5 10 10 9Z" fill="#e78a17" />
    </svg>
  )
}
export function Slots({ player }: { player: Entity }) {
  return (
    <div className="slots">
      {Array.from({ length: 6 }, (_, i) => {
        const item = player.items[i]
        return (
          <span key={i} title={item ? `${ITEMS[item].name} · ${ITEMS[item].bonus}` : '空装备栏'}>
            {item ? <img alt={ITEMS[item].name} src={`/icons/${item}.svg`} /> : <i />}
          </span>
        )
      })}
    </div>
  )
}
export function Modal({ client }: { client: Client }) {
  const { panel, game } = client,
    h = game.player
  if (!panel && !game.winner) return null
  const close = () => client.open(null)
  const name = game.winner
    ? game.winner === 'blue'
      ? '胜利'
      : '战败'
    : panel === 'shop'
      ? '装备商店'
      : panel === 'help'
        ? '操作指南'
        : panel === 'pause'
          ? '对局暂停'
          : '游戏设置'
  return (
    <div
      className="backdrop"
      onPointerDown={(e) => {
        if (e.target === e.currentTarget && !game.winner) close()
      }}
    >
      <div role="dialog" aria-label={name} className={`modal ${game.winner ? 'result' : panel}`}>
        {!game.winner && (
          <button aria-label="关闭" className="close" onClick={close}>
            ×
          </button>
        )}
        <h2>{name}</h2>
        {game.winner ? (
          <>
            <p>
              {game.winner === 'blue' ? '敌方' : '我方'}基地水晶已被摧毁　·　{clock(game.time)}
            </p>
            <div className="summary">
              {[
                ['击杀', h.kills],
                ['死亡', h.deaths],
                ['助攻', h.assists],
                ['总金币', h.earned],
              ].map(([k, n]) => (
                <span key={k}>
                  {k}
                  <b>{n}</b>
                </span>
              ))}
            </div>
            <button className="primary" onClick={() => client.restart()}>
              再来一局
            </button>
          </>
        ) : panel === 'shop' ? (
          <>
            <div className="wallet">
              <Coin />
              {h.gold}
              <span>装备 {h.items.length} / 6</span>
            </div>
            <div className="stock">
              {inventory.map((id) => {
                const item = ITEMS[id],
                  owned = id === 'boots' && h.items.includes('boots'),
                  full = h.items.length >= 6
                return (
                  <div key={id}>
                    <img alt="" src={`/icons/${id}.svg`} />
                    <div>
                      <strong>{item.name}</strong>
                      <small>{item.bonus}</small>
                    </div>
                    <button
                      aria-label={`购买${item.name}`}
                      disabled={owned || full || h.gold < item.price}
                      onClick={() => client.purchase(id)}
                    >
                      {owned ? (
                        '已拥有'
                      ) : full ? (
                        '已满'
                      ) : (
                        <>
                          <Coin />
                          {item.price}
                        </>
                      )}
                    </button>
                  </div>
                )
              })}
            </div>
            <Slots player={h} />
            <p>
              攻击 {h.ad}　法强 {h.power}　移速 {h.speed.toFixed(1)}　护甲 {h.armor}　魔抗 {h.resist}
            </p>
            <button className="primary" onClick={close}>
              返回战场
            </button>
          </>
        ) : panel === 'settings' ? (
          <>
            <label>
              战斗音效
              <input
                type="checkbox"
                checked={client.audio.enabled}
                onChange={(e) => {
                  client.audio.enabled = e.target.checked
                  client.audio.unlock()
                }}
              />
            </label>
            <label>
              WASD 移动
              <input type="checkbox" checked={client.wasd} onChange={() => client.switchKeys()} />
            </label>
            <p>{client.wasd ? '数字键 1 / 2 / 3 / 4 释放技能' : 'Q / W / E / R 释放技能'}</p>
            <label>
              镜头缩放
              <input
                type="range"
                min="72"
                max="136"
                value={Math.round(client.world.zoom * 100)}
                onChange={(e) => client.setZoom(Number(e.target.value) / 100)}
              />
            </label>
            <button className="primary" onClick={close}>
              返回战场
            </button>
          </>
        ) : panel === 'help' ? (
          <>
            <p>带领蓝方小兵推进，摧毁右上角的红方水晶。</p>
            <div className="guide">
              <b>鼠标</b>点击地面移动，点击敌人追击并普攻。滚轮缩放。
              <br />
              <b>技能</b>鼠标指向目标按键施法，或点技能后左键选目标。右键取消。每施法 3 次触发额外伤害。
              <br />
              <b>成长</b>升到下一级后点击技能上方的「+」升级。按 P 打开商店。
              <br />
              <b>快捷键</b>空格普攻，B 回城，M 切换 WASD 模式，Esc 暂停。
            </div>
            {keys.map((k, i) => (
              <p className="brief" key={k}>
                <img alt="" src={`/icons/${k}.svg`} />
                <strong>
                  {client.wasd ? i + 1 : k.toUpperCase()} {SKILLS[k].name}
                </strong>
                {SKILLS[k].desc}
              </p>
            ))}
            <button className="primary" onClick={close}>
              返回战场
            </button>
          </>
        ) : (
          <>
            <p>星辉峡谷　·　{clock(game.time)}</p>
            <button className="primary" onClick={close}>
              继续游戏
            </button>
            <button onClick={() => client.open('settings')}>游戏设置</button>
            <button onClick={() => client.open('help')}>操作指南</button>
            <button onClick={() => client.restart()}>重新开局</button>
          </>
        )}
      </div>
    </div>
  )
}

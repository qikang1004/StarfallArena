import type { Client } from '../client.ts'
import { lanes, rocks, dist, point } from '../game/map.ts'

export function Minimap({ client }: { client: Client }) {
  const { game, world } = client
  const width = world.width / world.scale,
    height = world.height / world.scale / 0.784
  const onMap = (e: React.PointerEvent<SVGSVGElement>) => {
    const box = e.currentTarget.getBoundingClientRect()
    const p = point(
      ((e.clientX - box.left) * 72) / box.width - 36,
      ((e.clientY - box.top) * 72) / box.height - 36,
    )
    const target = [...game.units.values()].find(
      (t) => t.team !== 'blue' && game.visible(t) && dist(p, t) < (t.structure ? 3 : 1.75),
    )
    if (client.pending) client.spell(client.pending, p)
    else client.order(p, target)
  }
  return (
    <div className="map-frame" title="点击小地图移动或攻击">
      <svg
        className="map"
        viewBox="-36 -36 72 72"
        onPointerDown={onMap}
        onContextMenu={(e) => e.preventDefault()}
        aria-label="战场小地图"
      >
        <rect x="-36" y="-36" width="72" height="72" fill="#1f5148" />
        <path d="M-36 -36V36H36Z" fill="#195569" />
        <path d="M-36 -36 36 36" stroke="#2894af" strokeWidth="5" />
        {rocks.map((r, i) => (
          <circle key={i} cx={r.x} cy={r.z} r={r.r + 1.2} fill="#143d40" />
        ))}
        {lanes.map((l, i) => (
          <polyline
            key={i}
            points={l.map((p) => `${p.x},${p.z}`).join(' ')}
            fill="none"
            stroke="#a5ae92"
            strokeWidth="3.2"
            strokeLinejoin="round"
          />
        ))}
        <rect
          x={world.camera.position.x - width / 2}
          y={world.camera.position.z - 19 - height / 2}
          width={width}
          height={height}
          fill="#d2fbff14"
          stroke="#e7ffffa0"
          strokeWidth=".56"
        />
        {[...game.units.values()]
          .filter((e) => game.visible(e) && e.kind !== 'hero')
          .map((e) => {
            const color = e.team === 'red' ? '#ff5f65' : e.team === 'wild' ? '#ffcc50' : '#28abff'
            const shape = e.kind === 'base' ? 'M0 -4.3 3 0 0 4.3 -3 0Z' : 'M-2 -2H2V1L0 2.5 -2 1Z'
            return e.structure ? (
              <path
                key={e.id}
                transform={`translate(${e.x} ${e.z})`}
                d={shape}
                fill={color}
                stroke="#fff6ce"
                strokeWidth=".6"
              />
            ) : (
              <circle
                key={e.id}
                cx={e.x}
                cy={e.z}
                r={e.kind === 'boss' ? 1.93 : e.team === 'wild' ? 1.16 : 0.79}
                fill={color}
                stroke="#162e50"
                strokeWidth=".27"
              />
            )
          })}
        {[game.bot, game.player].map(
          (h) =>
            game.visible(h) && (
              <g key={h.id} transform={`translate(${h.x} ${h.z})`}>
                <circle
                  r="3.14"
                  fill={h === game.player ? '#0da5ff' : '#ff394a'}
                  stroke="#fff"
                  strokeWidth=".7"
                />
                <path
                  fill="white"
                  d="M0 2.3 1.65 -1.4 0 -.7 -1.65 -1.4Z"
                  transform={`rotate(${(-h.facing * 180) / Math.PI})`}
                />
              </g>
            ),
        )}
      </svg>
    </div>
  )
}

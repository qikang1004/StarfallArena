import { createRoot } from 'react-dom/client'
import { Client } from './client.ts'
import { HUD } from './ui/HUD.tsx'
import './style.css'

const canvas = document.createElement('canvas'),
  overlay = document.createElement('canvas')
overlay.id = 'overlay'
document.body.prepend(canvas, overlay)
const root = createRoot(document.getElementById('root')!)
function failure() {
  root.render(
    <div className="backdrop">
      <div className="modal">
        <h2>3D 场景无法加载</h2>
        <p>请确认浏览器已启用 WebGL 2 和硬件加速。</p>
        <button className="primary" onClick={() => location.reload()}>
          重新加载
        </button>
      </div>
    </div>,
  )
}
try {
  const client = new Client(canvas, overlay)
  canvas.addEventListener('webglcontextlost', () => {
    client.game.paused = true
    failure()
  })
  root.render(<HUD client={client} />)
} catch (error) {
  failure()
  console.error(error)
}

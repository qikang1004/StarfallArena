import { dist, type Point } from '../game/map.ts'

// Short, original synthesized sounds, unlocked only by a user gesture.
const notes: Record<string, number[]> = {
  hero: [550, 890],
  minion: [224, 145],
  tower: [172, 65],
  base: [240, 75],
  monster: [181, 136],
  boss: [120, 85],
  hit: [782, 322],
  hurt: [183, 96],
  recall: [392, 494, 587, 784],
  death: [440, 330, 247, 165],
  kill: [523, 659, 784, 1047],
  q: [695, 1047, 1400],
  w: [523, 784, 988],
  e: [294, 588],
  r: [440, 659, 880, 1318],
  level: [784, 988, 1175],
  buy: [1175, 1568],
}
export class AudioBus {
  ctx?: AudioContext
  enabled = true
  recent = new Map<string, number>()
  unlock() {
    if (!this.enabled || !window.AudioContext) return
    try {
      this.ctx ??= new AudioContext()
      if (this.ctx.state === 'suspended')
        void this.ctx.resume().catch(() => {
          this.enabled = false
        })
    } catch {
      this.enabled = false
    }
  }
  play(name: string, p: Point, listener: Point) {
    const ctx = this.ctx,
      freq = notes[name]
    if (!this.enabled || !ctx || !freq) return
    const distance = dist(p, listener),
      time = ctx.currentTime
    if (distance > 15 || time - (this.recent.get(name) ?? -1) < 0.12) return
    this.recent.set(name, time)
    const quick = freq.length === 2 && name !== 'buy',
      length = quick ? 0.116 : 0.235
    for (let i = 0; i < (quick ? 1 : freq.length); i++) {
      const o = ctx.createOscillator(),
        gain = ctx.createGain(),
        at = time + 0.087 * i
      o.type = quick ? 'triangle' : 'sine'
      o.frequency.setValueAtTime(freq[i], at)
      if (quick) o.frequency.exponentialRampToValueAtTime(freq[1], at + length)
      const amp = (name === 'minion' ? 0.023 : quick ? 0.064 : 0.083) * (1 - distance / 16)
      gain.gain.setValueAtTime(0.0001, at)
      gain.gain.exponentialRampToValueAtTime(amp, at + 0.012)
      gain.gain.exponentialRampToValueAtTime(0.0001, at + length)
      o.connect(gain).connect(ctx.destination)
      o.start(at)
      o.stop(at + length + 0.001)
    }
  }
}

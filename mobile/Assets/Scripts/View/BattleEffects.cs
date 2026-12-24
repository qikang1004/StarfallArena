using Starfall.Mobile.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Starfall.Mobile.View
{
    public sealed class BattleEffects
    {
        enum Cue { Tap, Strike, Death, Bolt, Shield, Dash, Storm, Pulse }
        struct Effect
        {
            public Cue cue;
            public Unit caster;
            public Vector3 start, end;
            public Color color;
            public float age, life, size;
        }

        // Reserve slots and draw first for spells, so a wave can't evict a shield or storm.
        const int SpellSlots = 8, HitSlots = 24;
        const float FirstPulse = .58f, PulseInterval = .55f, StormRadius = 3.25f;
        static readonly Vector3 ScreenUp = new Vector3(0, .574f, .819f);
        // Lift contact art toward the orthographic camera without shifting it on-screen.
        static readonly Vector3 Foreground = new Vector3(0, .819f, -.574f) * 1.55f;
        static readonly Color Gold = new Color(1, .84f, .23f);
        readonly Effect[] effects = new Effect[SpellSlots + HitSlots];
        readonly LineRenderer[] lines = new LineRenderer[40];
        readonly Vector3[] segment = new Vector3[2], ring = new Vector3[40], star = new Vector3[10];
        readonly AudioSource source;
        static AudioClip[] sounds;
        readonly float[] cooldown = new float[(int)Cue.Pulse + 1];
        int spellSlot, hitSlot, used;
        Vec2 listener;

        public BattleEffects(Transform parent, Material transparent, AudioSource source)
        {
            this.source = source;
            for (int i = 0; i < lines.Length; i++)
            {
                var go = new GameObject("Battle stroke");
                go.transform.SetParent(parent, false);
                var line = lines[i] = go.AddComponent<LineRenderer>();
                line.enabled = false;
                line.sharedMaterial = transparent;
                line.useWorldSpace = true;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
            }
            if (source && (sounds == null || !sounds[0]))
                sounds = new[] { Tone("Tap", 280, 112, .09f), Tone("Strike", 710, 265, .13f),
                    Tone("Death", 442, 82, .46f), Tone("Bolt", 650, 1480, .22f),
                    Tone("Shield", 523, 784, .48f), Tone("Dash", 220, 865, .18f),
                    Tone("Storm", 330, 990, .56f), Tone("Pulse", 285, 61, .28f) };
        }

        static Vector3 At(Vec2 p, float height) => new Vector3(p.X, height, p.Y);
        static Vector3 Center(Unit u) => At(u.Position, u.Kind == UnitKind.Minion ? .64f :
            u.Kind == UnitKind.Tower || u.Kind == UnitKind.Base ? 2.2f : 1.1f);
        static Color Tint(Team team) => team == Team.Blue ? new Color(.16f, .87f, 1) :
            team == Team.Red ? new Color(1, .32f, .22f) : new Color(.84f, .52f, 1);
        static Color Fade(Color c, float alpha) { c.a = Mathf.Clamp01(alpha); return c; }

        public void Hit(Unit attacker, Unit victim, float damage)
        {
            bool small = attacker.Kind == UnitKind.Minion || attacker.Kind == UnitKind.Monster;
            if (small && victim.IsAlive && (victim.Position - listener).LengthSquared > 225) return;
            // Spell damage also raises Hit. Don't draw another projectile from the hero.
            bool spell = false;
            for (int i = 0; i < SpellSlots; i++)
            {
                ref Effect e = ref effects[i];
                if (e.caster != attacker) continue;
                if (e.cue == Cue.Storm && (At(victim.Position, .1f) - e.end).sqrMagnitude < 15)
                {
                    for (int wave = 0; wave < 3; wave++)
                        spell |= Mathf.Abs(e.age - (FirstPulse + wave * PulseInterval)) < .09f;
                }
                else if (e.age == 0 && (e.cue == Cue.Bolt || e.cue == Cue.Dash)) spell = true;
            }
            Cue cue = !victim.IsAlive ? Cue.Death : small ? Cue.Tap : Cue.Strike;
            Vector3 end = Center(victim);
            effects[SpellSlots + hitSlot] = new Effect { cue = cue, start = spell ? end : Center(attacker), end = end,
                color = damage > 0 ? Tint(attacker.Team) : Tint(victim.Team), life = victim.IsAlive ? .22f : .51f,
                size = victim.IsAlive ? Mathf.Clamp(.32f + damage * .002f, .32f, .82f) : victim.Kind == UnitKind.Minion ? .76f : 1.55f };
            hitSlot = (hitSlot + 1) % HitSlots;
            if (!spell || !victim.IsAlive) Play(cue, victim.Position, victim.IsAlive ? small : victim.Kind == UnitKind.Minion);
        }

        public void Spell(Unit caster, Ability ability, Vec2 endpoint)
        {
            Cue cue = ability switch { Ability.Q => Cue.Bolt, Ability.W => Cue.Shield, Ability.E => Cue.Dash, _ => Cue.Storm };
            float life = cue == Cue.Shield ? 3 : cue == Cue.Storm ? FirstPulse + 2 * PulseInterval + .38f : .31f;
            effects[spellSlot] = new Effect { cue = cue, caster = caster, start = Center(caster), life = life,
                end = At(endpoint, cue == Cue.Storm ? .1f : 1.1f), color = Tint(caster.Team) };
            spellSlot = (spellSlot + 1) % SpellSlots;
            Play(cue, caster.Position);
        }

        public void Tick(Vec2 playerPosition, float dt)
        {
            listener = playerPosition;
            if (dt <= 0) return;
            for (int i = 0; i < cooldown.Length; i++) cooldown[i] = Mathf.Max(0, cooldown[i] - dt);
            int previous = used;
            used = 0;
            for (int i = 0; i < effects.Length; i++)
            {
                ref Effect e = ref effects[i];
                if (e.life == 0) continue;
                float previousAge = e.age;
                e.age += dt;
                if (e.age >= e.life || (e.cue == Cue.Shield && (!e.caster.IsAlive ||
                    (e.caster is MobileHero hero && hero.Shield <= 0)))) { e = default; continue; }
                if (used == lines.Length && i >= SpellSlots) continue;
                float t = e.age / e.life;
                if (e.cue == Cue.Storm) Storm(e, previousAge);
                else if (e.cue == Cue.Shield) Shield(e);
                else if (e.cue == Cue.Dash || e.cue == Cue.Bolt) Trail(e, t);
                else Impact(e, t);
            }
            for (int i = used; i < previous; i++) lines[i].enabled = false;
        }

        void Impact(Effect e, float t)
        {
            bool death = e.cue == Cue.Death;
            float travel = Mathf.Clamp01(e.age * 15);
            if (e.start != e.end && e.age < .15f)
                Ray(Vector3.Lerp(e.start, e.end, t*t*2), Vector3.Lerp(e.start, e.end, travel),
                    Fade(e.color, 1 - e.age / .15f), e.cue == Cue.Tap ? .085f : .17f);
            if (travel < 1 && e.start != e.end) return;
            Vector3 center = e.end + Foreground + Vector3.up * (death ? t * .9f : .1f);
            Shape(star, center, ScreenUp, e.size * (1 - t), Fade(Gold, 1 - t*t), .09f, t * 2);
            if (e.cue == Cue.Tap) return;
            int count = death ? 8 : 4;
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Direction(ScreenUp, i * 2 * Mathf.PI / count + .38f) * e.size;
                Ray(center + d*t, center + d*(.7f + t*.7f), Fade(i%2 == 0 ? e.color : Gold, 1-t), .12f*(1-t));
            }
        }

        void Trail(Effect e, float t)
        {
            bool dash = e.cue == Cue.Dash;
            Vector3 head = Vector3.Lerp(e.start, e.end, dash ? 1 : t * 3);
            Vector3 tail = Vector3.Lerp(e.start, e.end, t*t);
            Vector3 side = Vector3.Cross(Vector3.up, e.end - e.start).normalized * .34f;
            Ray(tail, head, Fade(e.color, .86f*(1-t)), dash ? .66f : .36f);
            Ray(tail, head, Fade(Color.white, 1-t), .12f);
            if (dash)
                for (int i = -1; i <= 1; i += 2) Ray(tail + side*i, head + side*i, Fade(e.color, 1-t), .09f);
            Shape(star, head + Foreground, ScreenUp, .37f*(1-t*t), Fade(Gold, 1-t*t), .105f, t*3);
        }

        void Shield(Effect e)
        {
            Vector3 p = Center(e.caster);
            float r = 1.34f + .047f * Mathf.Sin(e.age * 7);
            Shape(ring, p, ScreenUp, r, Fade(e.color, .58f), .18f);
            Shape(ring, p, ScreenUp, r, Color.white, .041f);
            for (int i = 0; i < 3; i++)
                Shape(star, p + Direction(ScreenUp, e.age*2 + i*2.0944f)*r, ScreenUp, .136f, Gold, .06f, e.age);
        }

        void Storm(Effect e, float previousAge)
        {
            Shape(ring, e.end, Vector3.forward, StormRadius, Fade(e.color, (e.life-e.age)*3), .105f);
            for (int wave = 0; wave < 3; wave++)
            {
                float pulse = FirstPulse + wave * PulseInterval;
                float left = pulse - e.age;
                if (previousAge < pulse && e.age >= pulse) Play(Cue.Pulse, new Vec2(e.end.x, e.end.z));
                if (left < -.38f || left > .51f) continue;
                if (left <= 0)
                {
                    float t = -left / .38f;
                    Shape(ring, e.end, Vector3.forward, StormRadius * (.1f + .9f*t), Fade(Gold, 1-t), .24f*(1-t));
                    continue;
                }
                Vector3 fall = new Vector3(1.7f, 6.5f, 1.6f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = e.end + Direction(Vector3.forward, i*2.0944f + wave) * (i == 3 ? 0 : 1.88f);
                    p += fall * (left * 1.96f);
                    Ray(p + fall*.39f, p, Fade(e.color, .8f), .4f);
                    Shape(star, p, ScreenUp, i == 3 ? .54f : .34f, Gold, .135f, left*4);
                }
            }
        }

        static Vector3 Direction(Vector3 up, float a) => Vector3.right * Mathf.Cos(a) + up * Mathf.Sin(a);
        void Shape(Vector3[] path, Vector3 p, Vector3 up, float radius, Color color, float width, float spin = 0)
        {
            for (int i = 0; i < path.Length; i++)
                path[i] = p + Direction(up, spin + i*2*Mathf.PI/path.Length) * (path == star && i%2 == 1 ? radius*.48f : radius);
            Stroke(path, color, width, true);
        }

        void Ray(Vector3 a, Vector3 b, Color color, float width)
        {
            if (a == b) return;
            segment[0] = a; segment[1] = b;
            Stroke(segment, color, width, false);
        }

        void Stroke(Vector3[] path, Color color, float width, bool loop)
        {
            if (used == lines.Length) return;
            LineRenderer line = lines[used++];
            line.loop = loop;
            line.positionCount = path.Length;
            line.SetPositions(path);
            line.startColor = loop ? color : Fade(color, 0);
            line.endColor = color;
            line.startWidth = loop ? width : 0;
            line.endWidth = width;
            line.enabled = true;
        }

        void Play(Cue cue, Vec2 position, bool quiet = false)
        {
            int i = quiet ? (int)Cue.Tap : (int)cue;
            if (!source || source.mute || !source.isActiveAndEnabled || cooldown[i] > 0) return;
            float gain = 1 - Vec2.Distance(listener, position) / (quiet ? 10 : 17);
            if (gain <= 0) return;
            cooldown[i] = quiet ? .17f : .075f;
            source.PlayOneShot(sounds[(int)cue], gain * (quiet ? .16f : .43f));
        }

        static AudioClip Tone(string name, float from, float to, float seconds)
        {
            const int Rate = 22050;
            var samples = new float[(int)(Rate * seconds)];
            float phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (samples.Length - 1f);
                float envelope = Mathf.Min(1, i / 110f) * (1-t) * (1-t);
                phase += 2 * Mathf.PI * Mathf.Lerp(from, to, t*(2-t)) / Rate;
                samples[i] = envelope * (.68f*Mathf.Sin(phase) + .24f*Mathf.Sin(phase * (to > from ? 1.5f : 2)));
            }
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}

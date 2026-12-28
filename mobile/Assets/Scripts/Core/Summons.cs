using System;

namespace Starfall.Mobile.Core
{
    public sealed class SummonedUnit : Unit
    {
        public const float WallThickness = .28f, WallHalfLength = 2.5f;
        internal float Payload;
        public MobileHero Owner { get; }
        public Vec2 Axis { get; }
        public float HalfLength { get; }
        public float Lifetime { get; }
        public float Remaining { get; internal set; }
        public static Vec2 WallAxis(Vec2 origin, Vec2 end)
        {
            var d = (end - origin).Normalized;
            return d.LengthSquared == 0 ? new Vec2(0, 1) : new Vec2(-d.Y, d.X);
        }

        internal SummonedUnit(MobileHero owner, UnitKind kind, Vec2 point, float hp, float duration, Vec2 axis, float half)
            : base(kind, owner.Team, point.OnMap, hp, 0, 0, 0, kind == UnitKind.Clone ? owner.Speed * .8f : 0)
        {
            Owner = owner;
            Lifetime = Remaining = duration;
            Axis = axis;
            HalfLength = half;
        }
    }

    public sealed partial class MatchSimulation
    {
        private readonly System.Collections.Generic.List<SummonedUnit> walls = new System.Collections.Generic.List<SummonedUnit>(24);
        internal SummonedUnit Summon(MobileHero caster, UnitKind kind, Vec2 at, float hp, float duration,
            Vec2 axis = default, float half = 0)
        {
            var unit = new SummonedUnit(caster, kind, at, hp, duration, axis, half);
            units.Add(unit);
            if (kind == UnitKind.Wall) walls.Add(unit);
            return unit;
        }

        // Sweep against a segment with round ends. Square corners on neighbouring
        // segments would close the opening even after a piece of the ring breaks.
        internal Vec2 Constrain(Unit unit, Vec2 desired)
        {
            var start = unit.Position;
            var delta = desired.OnMap - start;
            float distance = delta.Length;
            if (walls.Count == 0 || distance < .00001f) return desired.OnMap;
            float limit = 1;
            for (int i = 0; i < walls.Count; i++)
            {
                var wall = walls[i];
                if (!wall.IsAlive) continue;
                Vec2 a = wall.Axis, n = new Vec2(-a.Y, a.X), diff = start - wall.Position;
                float x = Vec2.Dot(diff, a), y = Vec2.Dot(diff, n);
                float dx = Vec2.Dot(delta, a), dy = Vec2.Dot(delta, n);
                float radius = SummonedUnit.WallThickness + unit.Radius;
                float pastEnd = x - Math.Clamp(x, -wall.HalfLength, wall.HalfLength);
                if (pastEnd * pastEnd + y * y <= radius * radius)
                {
                    // Units caught by a newly placed wall can move away from it.
                    if (pastEnd * dx + y * dy >= 0) continue;
                    return start;
                }
                float near = 0, far = limit;
                if (!Crosses(x, dx, wall.HalfLength + radius, ref near, ref far) ||
                    !Crosses(y, dy, radius, ref near, ref far)) continue;
                float entry = x + near * dx;
                if (Math.Abs(entry) > wall.HalfLength)
                {
                    // The ray entered the bounding box beside a tip. Test the tip itself.
                    float offset = x - Math.Sign(entry) * wall.HalfLength;
                    float toward = -(offset * dx + y * dy);
                    float cross = offset * dy - y * dx;
                    float discriminant = radius * radius * delta.LengthSquared - cross * cross;
                    if (toward <= 0 || discriminant < 0) continue;
                    near = (toward - (float)Math.Sqrt(discriminant)) / delta.LengthSquared;
                    if (near > far) continue;
                }
                limit = Math.Max(0, near - .001f / distance);
            }
            return start + delta * limit;
        }

        private static bool Crosses(float x, float dx, float radius, ref float near, ref float far)
        {
            if (Math.Abs(dx) < .000001f) return Math.Abs(x) <= radius;
            float a = (-radius - x) / dx, b = (radius - x) / dx;
            near = Math.Max(near, Math.Min(a, b));
            far = Math.Min(far, Math.Max(a, b));
            return near <= far;
        }

        internal bool ClearLanding(Unit mover, Vec2 point)
        {
            for (int i = 0; i < walls.Count; i++)
            {
                var wall = walls[i];
                if (!wall.IsAlive) continue;
                Vec2 offset = point - wall.Position;
                float along = Math.Clamp(Vec2.Dot(offset, wall.Axis), -wall.HalfLength, wall.HalfLength);
                float radius = SummonedUnit.WallThickness + mover.Radius;
                if ((offset - wall.Axis * along).LengthSquared <= radius * radius) return false;
            }
            return true;
        }

        private void TickSummon(SummonedUnit unit)
        {
            unit.Remaining = Unit.Countdown(unit.Remaining, Delta);
            if (unit.Remaining == 0 || !unit.Owner.IsAlive) { unit.Hp = 0; return; }
            if (unit.Kind != UnitKind.Clone) return;
            var dir = unit.Owner.LastDirection;
            unit.WalkTo(unit.Position + dir, Delta, this);
            for (int i = 0; i < units.Count; i++)
            {
                Unit enemy = units[i];
                if (!enemy.CanHit(unit) || enemy.Structure || enemy is SummonedUnit || !enemy.Near(unit.Position, 4.5f)) continue;
                if (enemy != Player || Player.Target == unit.Owner) enemy.Target = unit;
            }
        }

        private void CleanupUnits()
        {
            for (int i = walls.Count - 1; i >= 0; i--) if (!walls[i].IsAlive) walls.RemoveAt(i);
            for (int i = units.Count - 1; i >= 0; i--)
            {
                var u = units[i];
                if (u.IsAlive || (u.Kind != UnitKind.Minion && !(u is SummonedUnit))) continue;
                // Despawn is not a kill. Clear target state here without triggering a cooldown refund.
                if (Player.Marked == u) Player.ClearMark();
                if (Bot.Marked == u) Bot.ClearMark();
                units.RemoveAt(i);
            }
        }
    }
}


using System;

namespace Starfall.Mobile.Core
{
    public enum HeroId { Starbud, Ember, Tide, Gale, Moss, Dusk }
    public enum AimMode { Self, Direction, Ground, Target, Homing, Wall }

    // Ground range is measured to the centre. Radius describes the impact or corridor.
    public readonly struct SkillSpec
    {
        public readonly AimMode Aim;
        public readonly float Range, Cost, Cooldown, Radius, Base, Growth, Scaling, AttackScaling, HealthScaling;
        public readonly bool Mobility;
        public readonly float MarkDuration;

        public SkillSpec(AimMode aim, float range, float cost, float cooldown, float radius,
            float strength, float growth, float scaling, float attack = 0, float health = 0, bool moves = false, float markDuration = 0)
        {
            Aim = aim; Range = range; Cost = cost; Cooldown = cooldown; Radius = radius;
            Base = strength; Growth = growth; Scaling = scaling; AttackScaling = attack; HealthScaling = health;
            Mobility = moves; MarkDuration = markDuration;
        }
    }

    public sealed partial class MobileHero
    {
        public HeroId Id { get; }
        public const float StarImpactRadius = 2.15f, FireRadius = 1.42f, VolleyRadius = 2.05f;
        public const float SlashHalfAngle = 62, ChargeDuration = 1.4f;
        private void ConfigureHero()
        {
            if (Id == HeroId.Starbud) return;
            (MaxHp, AttackDamage, Range, AttackPeriod, Speed, Power) = Id switch
            {
                HeroId.Ember => (1430f, 102f, 3.3f, .74f, 5.8f, 34f),
                HeroId.Tide => (1140f, 74f, 5.9f, .84f, 5.5f, 62f),
                HeroId.Gale => (1020f, 96f, 7.1f, .67f, 5.9f, 24f),
                HeroId.Moss => (1720f, 95f, 2.9f, .91f, 5.1f, 28f),
                HeroId.Dusk => (1100f, 116f, 3.1f, .68f, 6.25f, 36f),
                _ => throw new ArgumentOutOfRangeException(nameof(Id))
            };
            Hp = MaxHp;
        }


        // Rows are HeroId, columns Q/W/E/R. Utility skills scale their HP, duration or secondary effect.
        private static readonly SkillSpec[,] Skills =
        {
            { // Starbud
                new SkillSpec(AimMode.Direction, 10, 34, 3.2f, .48f, 146, 36, .97f),
                new SkillSpec(AimMode.Ground, 8, 32, 2.6f, 2.65f, 115, 28, .71f),
                new SkillSpec(AimMode.Direction, 5.8f, 46, 9, .8f, 2.6f, .2f, 0, moves:true),
                new SkillSpec(AimMode.Ground, 10.5f, 95, 23, 3.6f, 85, 24, .5f)
            },
            { // Ember
                new SkillSpec(AimMode.Direction, 4.4f, 38, 4.2f, 4.4f, 56, 17, .24f, .24f),
                new SkillSpec(AimMode.Self, 0, 42, 9, 0, 132, 32, .67f, .36f),
                new SkillSpec(AimMode.Direction, 6.3f, 44, 7, 1.24f, 88, 26, .58f, .36f, moves:true),
                new SkillSpec(AimMode.Direction, 10, 98, 24, 3.45f, 212, 53, 1.05f, .4f)
            },
            { // Tide
                new SkillSpec(AimMode.Homing, 10.8f, 40, 4, 2.25f, 120, 36, .92f),
                new SkillSpec(AimMode.Ground, 8.5f, 68, 11, 3.15f, 35, 8, .16f),
                new SkillSpec(AimMode.Direction, 7.8f, 62, 10, 1.65f, 99, 26, .55f),
                new SkillSpec(AimMode.Ground, 11, 118, 27, 4.2f, 198, 48, 1.12f)
            },
            { // Gale
                new SkillSpec(AimMode.Direction, 8, 34, 4.1f, .48f, 76, 24, .52f, .48f),
                new SkillSpec(AimMode.Target, 10, 30, 9, .9f, .28f, .04f, 0, markDuration:6),
                new SkillSpec(AimMode.Direction, 4.6f, 40, 7, .85f, 24, 11, .23f, .65f, moves:true),
                new SkillSpec(AimMode.Ground, 11.5f, 100, 23, 3.7f, 48, 14, .24f, .2f)
            },
            { // Moss
                new SkillSpec(AimMode.Direction, 8.6f, 37, 4.8f, 2.2f, 153, 38, .81f),
                new SkillSpec(AimMode.Wall, 6.5f, 65, 13, 2.5f, 210, 48, 0, health:.1f),
                new SkillSpec(AimMode.Ground, 6.8f, 62, 12, 2.85f, 93, 26, .52f),
                new SkillSpec(AimMode.Ground, 8, 115, 28, 3.4f, 215, 52, .85f, health:.05f, moves:true)
            },
            { // Dusk
                new SkillSpec(AimMode.Direction, 9.3f, 34, 3.8f, .65f, 73, 23, .38f, .32f),
                new SkillSpec(AimMode.Self, 0, 44, 11, 0, 165, 36, 0, health:.19f),
                new SkillSpec(AimMode.Direction, 4.5f, 48, 9, .85f, 96, 27, 0, health:.12f, moves:true),
                new SkillSpec(AimMode.Target, 10, 95, 24, .95f, 235, 60, 1.12f, .52f, moves:true)
            }
        };

        public SkillSpec Skill(Ability slot) => Rank(slot) > 0 ? Skills[(int)Id, (int)slot] : default;
        public static float RangeFor(Ability slot) => (uint)slot < 4 ? Skills[0,(int)slot].Range : 0;
        public float SkillRange(Ability slot) => Skill(slot).Range + (Id == HeroId.Gale && slot == Ability.Q ? Charge * 6 : 0);
        public float SkillCost(Ability slot) => Skill(slot).Cost;
        public float SkillCooldown(Ability slot) => Skill(slot).Cooldown;
        public float UltimateRadius => Skill(Ability.R).Radius;
        public float Strength(Ability slot)
        {
            var spec = Skill(slot);
            return spec.Base + Rank(slot) * spec.Growth + Power * spec.Scaling + AttackDamage * spec.AttackScaling + MaxHp * spec.HealthScaling;
        }
    }
}

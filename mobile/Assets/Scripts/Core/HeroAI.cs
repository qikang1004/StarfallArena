namespace Starfall.Mobile.Core
{
    public sealed partial class MatchSimulation
    {
        // One decision per evaluation. Failed choices fall through to cheaper alternatives.
        private void DecideSkill(Unit target)
        {
            Vec2 at = target.Position;
            float d = Vec2.Distance(Bot.Position, at);
            bool duel = target == Player, close = d <= 4.25f;
            switch (Bot.Id)
            {
                case HeroId.Starbud:
                    if (d <= 8 && Bot.CanPay(Ability.W) && Bot.Cooldowns[Ability.Q] < 2 && Bot.Mp >= 66)
                    {
                        if (Bot.Cast(Ability.W, at)) return;
                    }
                    if (Time > 1.5f && d <= 10 && Bot.Cast(Ability.Q, at)) return;
                    if (Time > 5 && (duel || target.Structure) && Bot.Cast(Ability.R, at)) return;
                    if (duel && Player.Hp < Player.MaxHp * .25f && d > 5.5f && !Bot.CanReturn) Bot.Cast(Ability.E, at);
                    break;
                case HeroId.Ember:
                    if (duel && (Player.Target == Bot || Player.Charging || close) && Player.AttackTimer < .5f && Bot.Cast(Ability.W, at)) return;
                    if (duel && !close && d <= 7 && Bot.Cast(Ability.E, at)) return;
                    if (d <= 4.5f && Bot.Cast(Ability.Q, at)) return;
                    if (Time > 4 && (duel || target.Structure) && d <= 10) Bot.Cast(Ability.R, at);
                    break;
                case HeroId.Tide:
                    var injured = ThreatenedAlly(true);
                    if (injured != null && Bot.Cast(Ability.W, injured.Position)) return;
                    var cluster = Cluster();
                    if (Time > 3 && (duel || cluster != null) && Bot.Cast(Ability.R, cluster?.Position ?? at)) return;
                    if (d <= 7.8f && !target.Structure && Bot.Cast(Ability.E, cluster?.Position ?? at)) return;
                    Bot.Cast(Ability.Q, at);
                    break;
                case HeroId.Gale:
                    if (Bot.Charging)
                    {
                        if (Bot.Charge > .8f || close) Bot.Cast(Ability.Q, at);
                        return;
                    }
                    if (duel && close && Bot.Cast(Ability.E, d > .01f ? Bot.Position * 2 - at : Bot.Home)) return;
                    if (d <= 10 && Bot.Cast(Ability.W, at, target)) return;
                    if (Bot.Marked == target && Time > 3 && Bot.Cast(Ability.R, at)) return;
                    Bot.BeginCharge();
                    break;
                case HeroId.Moss:
                    var protect = ThreatenedAlly(false);
                    if (protect != null && Player.IsAlive && Bot.Near(Player.Position, 7))
                    {
                        if (Bot.Cast(Ability.E, Player.Position)) return;
                        if (Bot.Cast(Ability.W, (protect.Position + Player.Position) * .5f)) return;
                    }
                    if (duel && d <= 8 && Time > 4 && Bot.Cast(Ability.R, at)) return;
                    if (d <= 6.8f && target.Movable && Bot.Cast(Ability.E, at)) return;
                    if (d <= 8.6f) Bot.Cast(Ability.Q, at);
                    break;
                case HeroId.Dusk:
                    if (duel && Player.Hp < Player.MaxHp * .44f && Bot.Cast(Ability.R, at, Player)) return;
                    if (d <= 9.3f && Bot.Cast(Ability.Q, at)) return;
                    if (duel && d > 4 && Bot.Clone == null && Bot.Cast(Ability.E, at)) return;
                    if (duel && close && Bot.Clone == null) Bot.Cast(Ability.W, at);
                    break;
            }
        }

        private Unit ThreatenedAlly(bool heal)
        {
            Unit result = null;
            float best = .79f;
            for (int i = 0; i < units.Count; i++)
            {
                Unit u = units[i];
                if (!u.IsAlive || u.Team != Bot.Team || !u.Movable || !Bot.Near(u.Position, 8.5f)) continue;
                if (!heal && (u == Bot || !Player.Near(u.Position, 5.5f))) continue;
                float fraction = u.Hp / u.MaxHp;
                if (fraction < best) { best = fraction; result = u; }
            }
            return result;
        }

        private Unit Cluster()
        {
            Unit best = null;
            int most = 1;
            var area = Bot.Skill(Ability.R);
            for (int i = 0; i < units.Count; i++)
            {
                Unit center = units[i];
                if (center.Team != Player.Team || !center.IsAlive || !center.Movable || !Bot.Near(center.Position, area.Range)) continue;
                int hits = 0;
                for (int j = 0; j < units.Count; j++)
                {
                    Unit u = units[j];
                    if (u.Team == Player.Team && u.IsAlive && u.Movable && center.Near(u.Position, area.Radius)) hits++;
                }
                if (hits > most) { most = hits; best = center; }
            }
            return best;
        }
    }
}

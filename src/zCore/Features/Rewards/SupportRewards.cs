using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Enums;
using Exiled.API.Extensions;
using Exiled.API.Features;
using Exiled.Events.EventArgs.Player;
using Mirror;
using PlayerStatsSystem;

namespace zCore.Features
{
    /// <summary>Udział w obrażeniach dotyczy jednego życia celu. Budżet leczenia dotyczy całej rundy.</summary>
    public sealed class SupportRewards
    {
        public Func<bool> DoubleRewards { get; set; } = () => false;
        private int Bonus(int xp) => DoubleRewards() ? 2 * xp : xp;
        public event Action<Player> Assisted;
        public event Action<Player> Escorted;
        public event Action<Player, float> Healed;
        private readonly Config config;
        private readonly LevelSystem levels;
        private readonly Dictionary<Player, Dictionary<Player, float>> hits = new();
        private readonly Dictionary<string, HealingProgress> healing = new();
        private readonly Dictionary<Player, (Player Cuffer, double Time)> escapes = new();

        public SupportRewards(Config config, LevelSystem levels)
        {
            this.config = config;
            this.levels = levels;
        }

        public void Hurt(HurtEventArgs ev)
        {
            // Ostatni cios rozlicza Died, niezależnie od kolejności obu zdarzeń w EXILED.
            if (!Round.InProgress || ev.HandlerOutput != DamageHandlerBase.HandlerOutput.Damaged ||
                ev.Attacker == null || ev.Attacker == ev.Player || ev.Attacker.Role.Side == ev.Player.Role.Side)
                return;
            Record(ev.Player, ev.Attacker, ev.DamageHandler.DealtHealthDamage);
        }

        private void Record(Player target, Player source, float damage)
        {
            if (!(damage > 0) || float.IsInfinity(damage)) return;
            if (!hits.TryGetValue(target, out var contributions))
                hits[target] = contributions = new Dictionary<Player, float>();

            contributions.TryGetValue(source, out float value);
            contributions[source] = value + damage;
        }

        public static bool Qualifies(float damage, float total, int percent) =>
            damage > 0 && total > 0 && damage * 100 >= total * Math.Min(100, Math.Max(1, percent));

        public void Died(DiedEventArgs ev)
        {
            var target = ev.Player;
            var killer = ev.Attacker;
            var side = ev.TargetOldRole.GetSide();
            if (Round.InProgress && killer != null && killer != target && killer.Role.Side != side && config.XpPerAssist > 0)
            {
                Record(target, killer, ev.DamageHandler.DealtHealthDamage);
                if (hits.TryGetValue(target, out var contributions))
                {
                    float total = contributions.Values.Sum();
                    hits.Remove(target);
                    foreach (var hit in contributions)
                    {
                        var helper = hit.Key;
                        if (helper != killer && helper.IsConnected && helper.Role.Side != side &&
                            Qualifies(hit.Value, total, config.AssistPercent))
                        {
                            Assisted?.Invoke(helper);
                            levels.GiveXp(helper, Bonus(config.XpPerAssist), "asysta");
                        }
                    }
                }
            }
            ForgetLife(target);
        }

        // Healed w EXILED nie podaje leczącego. Źródło przekazują aura oraz Fala leczenia.
        public void Heal(Player healer, Player target, int amount)
        {
            float before = target.Health;
            target.Heal(amount, false);
            float actual = target.Health - before;
            if (!Round.InProgress || healer == target || !healer.IsConnected || healer.UserId == null ||
                healer.Role.Side != target.Role.Side || !(actual > 0)) return;

            Healed?.Invoke(healer, actual);
            if (!healing.TryGetValue(healer.UserId, out var progress))
                healing[healer.UserId] = progress = new HealingProgress();
            int xp = progress.Add(actual, config.HealingHpPerReward, config.XpPerHeal, config.HealingXpLimit);
            if (xp > 0) levels.GiveXp(healer, Bonus(xp), "leczenie sojusznika");
        }

        public sealed class HealingProgress
        {
            private double hp;
            private int paid;

            public int Add(float amount, int step, int reward, int limit)
            {
                if (!(amount > 0) || float.IsInfinity(amount) || step <= 0 || reward <= 0 || paid >= limit) return 0;
                hp += amount;
                double steps = Math.Floor(hp / step);
                hp -= steps * step;
                int xp = (int)Math.Min(limit - paid, steps * reward);
                paid += xp;
                return xp;
            }
        }

        public void Escaping(EscapingEventArgs ev)
        {
            escapes.Remove(ev.Player);
            if (!Round.InProgress || !ev.IsAllowed || !ev.Player.IsCuffed) return;
            Player cuffer = ev.Player.Cuffer;
            if (cuffer != null && cuffer != ev.Player && cuffer.IsAlive && cuffer.Role.Side != ev.Player.Role.Side)
                escapes[ev.Player] = (cuffer, NetworkTime.time);
        }

        public void Escaped(EscapedEventArgs ev)
        {
            if (!escapes.TryGetValue(ev.Player, out var escort)) return;
            escapes.Remove(ev.Player);
            if (Round.InProgress && config.XpPerEscort > 0 && NetworkTime.time - escort.Time <= 3 &&
                (ev.EscapeScenario == EscapeScenario.CuffedClassD || ev.EscapeScenario == EscapeScenario.CuffedScientist) &&
                escort.Cuffer.IsConnected && escort.Cuffer.IsAlive)
            {
                Escorted?.Invoke(escort.Cuffer);
                levels.GiveXp(escort.Cuffer, Bonus(config.XpPerEscort), "eskorta skutego gracza");
            }
        }

        public void ForgetLife(Player player) => hits.Remove(player);

        public void Forget(Player player)
        {
            ForgetLife(player);
            escapes.Remove(player);
        }

        public void ResetRound()
        {
            hits.Clear();
            escapes.Clear();
            healing.Clear();
        }
    }
}

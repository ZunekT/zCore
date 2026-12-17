using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;
using zCore.Display;

namespace zCore.Features
{
    /// <summary>
    /// Zbiera dane HUD co 0,8 s i przekazuje je do panelu DisplayKit. Panel wysyła tylko zmienione wartości,
    /// a pasek XP animuje <see cref="HudView"/> w pętli świata.
    /// </summary>
    public sealed class Hud
    {
        private const double RefreshTime = .8;
        private readonly Plugin plugin;
        private readonly HashSet<Player> shown = new();
        private double nextRefresh;

        public Hud(Plugin plugin) => this.plugin = plugin;

        public void Forget(Player player)
        {
            if (player != null) shown.Remove(player);
        }

        public void ResetRound() => HideAll();

        public void HideAll()
        {
            foreach (var p in shown.ToList()) Overlay.RemoveHud(p);
            shown.Clear();
        }

        public static int Interpolate(int from, int to, double elapsed)
        {
            double t = Math.Max(0, Math.Min(1, elapsed / .55));
            return from + (int)Math.Round((to - from) * (1 - (1 - t) * (1 - t)));
        }

        public void Tick(double now)
        {
            if (!plugin.Config.HudEnabled || now < nextRefresh) return;
            nextRefresh = now + RefreshTime;
            foreach (var player in Player.List.ToList()) Refresh(player);
        }

        private void Refresh(Player player)
        {
            if (!player.IsConnected || player.IsNPC) return;
            var p = plugin.Profiles.Get(player);
            if (p == null) return;
            if (p.Career.HideHud || !PlayerSettings.IsHudVisible(player))
            {
                if (shown.Remove(player)) Overlay.RemoveHud(player);
                return;
            }

            shown.Add(player);
            bool compact = p.Career.Compact || PlayerSettings.Compact(player);
            var s = new HudState
            {
                Accent = Dk.Hex(Wardrobe.Equipped(plugin.Config, p, StyleSlot.Hud)?.Color ?? PlayerSettings.Accent(player)),
                Nick = Ui.Safe(player.Nickname),
                Level = p.Level,
                Prestige = p.Prestige,
                Anchor = p.Career.HudAnchor == 1 ? 120 : p.Career.HudAnchor == 2 ? 945 : PlayerSettings.Position(player, plugin.Config.HudPosition),
                Compact = compact,
                ShowXp = PlayerSettings.Show(player, 0),
                Max = plugin.Levels.IsMaxLevel(p),
                Xp = p.Xp,
                Required = plugin.Levels.GetRequiredXp(p.Level),
                Coins = PlayerSettings.Show(player, 1) ? p.Coins : null,
                Animate = PlayerSettings.Show(player, 6),
                FreePoints = plugin.Skills.GetFree(p),
            };

            var progress = new List<string>();
            if (PlayerSettings.Show(player, 2))
                foreach (bool week in new[] { false, true })
                {
                    var missions = plugin.Missions.GetToday(p, DateTime.Now, week);
                    if (missions.Count > 0) progress.Add($"{(week ? "TYDZ." : "DZIEN")} {missions.Count(m => m.Value.IsDone)}/{missions.Count}");
                }
            if (PlayerSettings.Show(player, 3) && plugin.Config.PassEnabled && plugin.Pass.MaxTier > 0)
                progress.Add($"PASS {plugin.Pass.GetTier(p)}/{plugin.Pass.MaxTier}");
            s.Progress = string.Join("    ", progress);

            if (PlayerSettings.Show(player, 4)) s.Streak = plugin.Streaks.Get(p.UserId);

            if (PlayerSettings.Show(player, 5) && player.IsAlive && player.IsHuman)
            {
                int wait = plugin.Hacking.Remaining(p.UserId);
                string ultimate = plugin.Ultimates.Status(p);
                if (wait > 0)
                {
                    s.StatusIcon = "H";
                    s.StatusLabel = "WYTRYCH";
                    s.StatusValue = $"{wait / 60}:{wait % 60:00}";
                }
                else if (ultimate != null)
                {
                    s.StatusIcon = "U";
                    s.StatusLabel = "OSTATECZNA";
                    s.StatusValue = ultimate;
                }
            }

            if (plugin.XpEvent.IsActive) s.Tags.Add($"XP x{plugin.XpEvent.Multiplier:0.##}");
            if (plugin.RoundEvents.Current != RoundEventType.None) s.Tags.Add(RoundEvents.GetName(plugin.RoundEvents.Current).ToUpperInvariant());
            if (plugin.Incidents.Name != null) s.Tags.Add(Ui.Safe(plugin.Incidents.Status));
            if (p.IsPersistent) plugin.Api.AppendHud(player, s.Tags);

            Overlay.ShowHud(player, s);
        }
    }
}

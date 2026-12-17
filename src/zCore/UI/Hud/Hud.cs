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
        private readonly Dictionary<Player, double> refreshAt = new();

        public Hud(Plugin plugin) => this.plugin = plugin;

        public void Forget(Player player)
        {
            if (player == null) return;
            shown.Remove(player);
            refreshAt.Remove(player);
        }

        public void ResetRound() => HideAll();

        public void HideAll()
        {
            foreach (var p in shown.ToList()) Overlay.RemoveHud(p);
            shown.Clear();
            refreshAt.Clear();
        }

        public static int Interpolate(int from, int to, double elapsed)
        {
            double t = Math.Max(0, Math.Min(1, elapsed / .55));
            return from + (int)Math.Round((to - from) * (1 - (1 - t) * (1 - t)));
        }

        public void Tick(double now)
        {
            if (!plugin.Config.HudEnabled) return;
            foreach (var player in Player.List)
            {
                if (!player.IsConnected || player.IsNPC || player.IsHost) continue;
                if (!refreshAt.TryGetValue(player, out double due))
                    due = refreshAt[player] = now + (player.Id % 12) * (RefreshTime / 12);
                if (now < due) continue;
                refreshAt[player] = now + RefreshTime;
                Refresh(player);
            }
        }

        /// <summary>Części HUD do wyłączenia w menu (zakładka HUD). Klucz trafia do <see cref="Career.HudHidden"/>.</summary>
        public static readonly (string Key, string Name, string Note)[] Parts =
        {
            ("xp", "PASEK XP", "Postep do nastepnego poziomu"),
            ("coins", "ZCOINY", "Stan konta po prawej"),
            ("missions", "MISJE", "Dzienne i tygodniowe"),
            ("pass", "BATTLE PASS", "Tier sezonu"),
            ("streak", "SERIA", "Zabojstwa bez smierci"),
            ("status", "ODLICZANIA", "Wytrych i umiejetnosc ostateczna"),
            ("points", "WOLNE PUNKTY", "Punkty umiejetnosci do wydania"),
            ("tags", "WYDARZENIA", "Znaczniki nad panelem"),
            ("anim", "ANIMACJE", "Plynne napelnianie paska XP"),
        };

        public static readonly float[] Scales = { .82f, 1f, 1.18f };

        private void Refresh(Player player)
        {
            if (!player.IsConnected || player.IsNPC) return;
            if (plugin.Menu.IsOpen(player))
            {
                if (shown.Remove(player)) Overlay.RemoveHud(player);
                return;
            }
            var p = plugin.Profiles.Get(player);
            if (p == null) return;
            // W menu i przy ładowaniu HUD znika: menu zasłania ekran, a pigułka na nim tylko przeszkadza.
            if (p.Career.HideHud)
            {
                if (shown.Remove(player)) Overlay.RemoveHud(player);
                return;
            }

            shown.Add(player);
            Overlay.ShowHud(player, State(player, p));
        }

        internal HudState State(Player player, PlayerProfile p)
        {
            var off = p.Career.HudHidden;
            bool Show(string key) => !off.Contains(key);
            var s = new HudState
            {
                Accent = Dk.Hex(string.IsNullOrEmpty(p.Career.HudColor) ? Wardrobe.Equipped(plugin.Config, p, StyleSlot.Hud)?.Color ?? PlayerSettings.Accent(player) : p.Career.HudColor),
                Nick = Ui.Safe(player.Nickname),
                Level = p.Level,
                Prestige = p.Prestige,
                Anchor = p.Career.HudAnchor == 1 ? 120 : p.Career.HudAnchor == 2 ? 945 : plugin.Config.HudPosition,
                Scale = Scales[p.Career.HudSize],
                Compact = p.Career.Compact,
                ShowXp = Show("xp"),
                Max = plugin.Levels.IsMaxLevel(p),
                Xp = p.Xp,
                Required = plugin.Levels.GetRequiredXp(p.Level),
                Coins = Show("coins") ? p.Coins : null,
                Animate = Show("anim"),
                FreePoints = Show("points") ? plugin.Skills.GetFree(p) : 0,
            };

            var progress = new List<string>();
            if (Show("missions"))
                for (int i = 0; i < 2; i++)
                {
                    bool week = i == 1;
                    var missions = plugin.Missions.GetToday(p, DateTime.Now, week);
                    if (missions.Count > 0) progress.Add($"{(week ? "TYDZ" : "DZIEN")} {missions.Count(m => m.Value.IsDone)}/{missions.Count}");
                }
            if (Show("pass") && plugin.Config.PassEnabled && plugin.Pass.MaxTier > 0)
                progress.Add($"PASS {plugin.Pass.GetTier(p)}/{plugin.Pass.MaxTier}");
            s.Progress = string.Join("   /   ", progress);

            if (Show("streak")) s.Streak = plugin.Streaks.Get(p.UserId);

            if (Show("status") && player.IsAlive && player.IsHuman)
            {
                int wait = plugin.Hacking.Remaining(p.UserId);
                string ultimate = plugin.Ultimates.Status(p);
                if (wait > 0)
                {
                    s.StatusLabel = "WYTRYCH";
                    s.StatusValue = $"{wait / 60}:{wait % 60:00}";
                }
                else if (ultimate != null)
                {
                    s.StatusLabel = "ULTI";
                    s.StatusValue = ultimate;
                }
            }

            if (Show("tags"))
            {
                if (plugin.XpEvent.IsActive) s.Tags.Add($"XP x{plugin.XpEvent.Multiplier:0.##}");
                if (plugin.RoundEvents.Current != RoundEventType.None) s.Tags.Add(RoundEvents.GetName(plugin.RoundEvents.Current).ToUpperInvariant());
                if (plugin.Incidents.Name != null) s.Tags.Add(Ui.Safe(plugin.Incidents.Status));
                if (p.IsPersistent) plugin.Api.AppendHud(player, s.Tags);
            }

            return s;
        }

        /// <summary>Od razu po zmianie w menu, bez czekania na odświeżenie co 0,8 s.</summary>
        public void Update(Player player)
        {
            if (plugin.Config.HudEnabled && player != null) Refresh(player);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    public sealed class Hud
    {
        private const int Width = 22;
        private const string Dim = "#ABBACC";
        private readonly Plugin plugin;
        private readonly Dictionary<Player, Frame> frames = new();
        private double nextRefresh, nextAnimation;

        private sealed class Frame
        {
            public float Position;
            public string Before, After, Accent, Last;
            public int Level, From, Target, Current;
            public double Start;
        }

        public Hud(Plugin plugin) => this.plugin = plugin;
        public void Forget(Player player)
        {
            if (player != null) frames.Remove(player);
        }

        public void ResetRound() => HideAll();
        public void HideAll()
        {
            foreach (var p in frames.Keys.ToList()) Hints.RemoveHud(p);
            frames.Clear();
        }

        public static int Interpolate(int from, int to, double elapsed)
        {
            double t = Math.Max(0, Math.Min(1, elapsed / .55));
            return from + (int)Math.Round((to - from) * (1 - (1 - t) * (1 - t)));
        }

        public void Tick(double now)
        {
            if (!plugin.Config.HudEnabled || now < nextAnimation) return;
            nextAnimation = now + .09;
            if (now >= nextRefresh)
            {
                nextRefresh = now + .8;
                foreach (var player in Player.List.ToList()) Refresh(player, now);
            }
            foreach (var pair in frames)
            {
                var f = pair.Value;
                if (f.Current == f.Target) continue;
                f.Current = Interpolate(f.From, f.Target, now - f.Start);
                Send(pair.Key, f);
            }
        }

        private static void Send(Player player, Frame f)
        {
            string bar = f.Target < 0 ? "" : $"  <size=14><color={f.Accent}>{new string('█', f.Current)}</color>" +
                $"<color=#405061>{new string('█', Width - f.Current)}</color></size>";
            string text = f.Before + bar + f.After;
            if (f.Last == text) return;
            f.Last = text;
            Hints.ShowHud(player, f.Position, text);
        }

        private void Refresh(Player player, double now)
        {
            if (!player.IsConnected) return;
            var p = plugin.Profiles.Get(player);
            if (p == null) return;
            if (p.Career.HideHud || !PlayerSettings.IsHudVisible(player))
            {
                if (frames.Remove(player)) Hints.RemoveHud(player);
                return;
            }
            if (!frames.TryGetValue(player, out var f)) frames[player] = f = new Frame();
            bool compact = p.Career.Compact || PlayerSettings.Compact(player);
            bool showXp = PlayerSettings.Show(player, 0);
            bool max = plugin.Levels.IsMaxLevel(p);
            long required = plugin.Levels.GetRequiredXp(p.Level);
            int target = !showXp ? -1 : max ? Width : (int)(Math.Max(0, Math.Min(1, (double)p.Xp / required)) * Width);
            float pos = p.Career.HudAnchor == 1 ? 120 : p.Career.HudAnchor == 2 ? 945 : PlayerSettings.Position(player, plugin.Config.HudPosition);
            if (pos != f.Position) f.Last = null;
            f.Position = pos;
            f.Accent = Wardrobe.Equipped(plugin.Config, p, StyleSlot.Hud)?.Color ?? PlayerSettings.Accent(player);
            if (target != f.Target || p.Level != f.Level)
            {
                bool animate = f.Level > 0 && target >= 0 && f.Target >= 0 && PlayerSettings.Show(player, 6);
                f.From = f.Current = animate ? (p.Level == f.Level ? f.Current : 0) : target;
                f.Target = target;
                f.Level = p.Level;
                f.Start = now;
            }
            string prestige = p.Prestige > 0 ? $"P{p.Prestige}  /  " : "";
            string coins = PlayerSettings.Show(player, 1) ? $"     <color=#F3CE86>{p.Coins} zC</color>" : "";
            string xp = !showXp || compact ? "" : max ? "   MAX" : $"   {p.Xp} / {required} XP";
            f.Before = $"<line-height=25><size=20><color={f.Accent}><b>{prestige}LVL {p.Level}</b></color>";
            var details = new List<string>();
            if (!compact)
            {
                if (PlayerSettings.Show(player, 2))
                    foreach (bool week in new[] { false, true })
                    {
                        var missions = plugin.Missions.GetToday(p, DateTime.Now, week);
                        if (missions.Count > 0) details.Add($"{(week ? "Tydzień" : "Dzień")}  {missions.Count(m => m.Value.IsDone)}/{missions.Count}");
                    }
                if (PlayerSettings.Show(player, 3) && plugin.Config.PassEnabled && plugin.Pass.MaxTier > 0)
                    details.Add($"Pass  {plugin.Pass.GetTier(p)}/{plugin.Pass.MaxTier}");
                int free = plugin.Skills.GetFree(p);
                if (free > 0) details.Add($"+{free} pkt");
                int streak = plugin.Streaks.Get(p.UserId);
                if (streak > 1 && PlayerSettings.Show(player, 4)) details.Add($"Seria  ×{streak}");
                if (p.IsPersistent) plugin.Api.AppendHud(player, details);
                if (plugin.Incidents.Name != null) details.Add(Ui.Safe(plugin.Incidents.Status));
                if (plugin.XpEvent.IsActive) details.Add($"XP ×{plugin.XpEvent.Multiplier:0.##}");
                if (plugin.RoundEvents.Current != RoundEventType.None) details.Add(RoundEvents.GetName(plugin.RoundEvents.Current));
            }
            if (PlayerSettings.Show(player, 5) && player.IsAlive && player.IsHuman)
            {
                string status = plugin.Ultimates.Status(p);
                if (status != null) details.Add(Ui.Color(status, f.Accent));
                int wait = plugin.Hacking.Remaining(p.UserId);
                if (wait > 0) details.Add($"Hakowanie  {wait} s");
            }
            string line = details.Count == 0 ? "" : (compact ? "    " : "\n") +
                $"<size=17><color={Dim}>{string.Join("    ·    ", details)}</color></size>";
            f.After = $"<color=#E6EDF6>{xp}</color>{coins}</size>{line}</line-height>";
            Send(player, f);
        }
    }
}

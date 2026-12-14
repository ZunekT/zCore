using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    /// <summary>Stały pasek na dole ekranu: LVL, XP, zCoiny, a pod nimi misje, battle pass i trwające eventy.</summary>
    public class Hud
    {
        private const int BarWidth = 16;
        private const string Text = "#e6e6e6";
        private const string Dim = "#9a9a9a";
        private const string Empty = "#3a3a3a";

        private readonly Plugin plugin;

        // Ostatnio wysłany tekst. Gracz dostaje nowy hint tylko wtedy, gdy coś się zmieniło.
        private readonly Dictionary<Player, string> shown = new Dictionary<Player, string>();

        public Hud(Plugin plugin)
        {
            this.plugin = plugin;
        }

        public void Update()
        {
            if (!plugin.Config.HudEnabled)
                return;

            foreach (Player player in Player.List.ToList())
                Update(player);
        }

        public void Forget(Player player)
        {
            if (player != null)
                shown.Remove(player);
        }

        public void ResetRound() => shown.Clear();

        public void HideAll()
        {
            foreach (Player player in shown.Keys.ToList())
                Hints.RemoveHud(player);

            shown.Clear();
        }

        /// <param name="first">Główna linia.</param>
        /// <param name="details">Krótkie informacje do drugiej linii.</param>
        public static string Format(string first, IEnumerable<string> details) =>
            $"<line-height=26><size=22><color={Text}>{first}</color></size>\n<size=17><color={Dim}>{string.Join("   |   ", details)}</color></size></line-height>";

        public static string FormatMain(int level, int prestige, long xp, long required, bool isMax, long coins)
        {
            string prestigeText = prestige > 0 ? $"  <color={Hints.Purple}>P{prestige}</color>" : string.Empty;
            string xpText = isMax ? "MAX" : $"{xp}/{required} XP";
            int filled = isMax ? BarWidth : (int)(Math.Max(0, Math.Min(1, (double)xp / Math.Max(1, required))) * BarWidth);

            return $"<b><color={Hints.Gold}>{level} LVL</color></b>{prestigeText}   "
                + $"<size=14><color={Hints.Green}>{new string('█', filled)}</color><color={Empty}>{new string('█', BarWidth - filled)}</color></size>  "
                + $"<size=18>{xpText}</size>   <b><color={Hints.Gold}>{coins} zCoin</color></b>";
        }

        private void Update(Player player)
        {
            PlayerProfile profile = plugin.Profiles.Get(player);

            if (profile == null || !player.IsConnected)
                return;

            if (!PlayerSettings.IsHudVisible(player))
            {
                if (shown.Remove(player))
                    Hints.RemoveHud(player);

                return;
            }

            string text = Build(profile);

            if (shown.TryGetValue(player, out string last) && last == text)
                return;

            shown[player] = text;
            Hints.ShowHud(player, plugin.Config.HudPosition, text);
        }

        private string Build(PlayerProfile profile)
        {
            List<string> details = new List<string>();
            List<KeyValuePair<Mission, MissionProgress>> missions = plugin.Missions.GetToday(profile, DateTime.Now);

            if (missions.Count > 0)
                details.Add($"Misje <color={Text}>{missions.Count(m => m.Value.IsDone)}/{missions.Count}</color>");

            if (plugin.Config.PassEnabled && plugin.Pass.MaxTier > 0)
                details.Add($"Pass <color={Text}>{plugin.Pass.GetTier(profile)}/{plugin.Pass.MaxTier}</color>");

            int points = plugin.Skills.GetFree(profile);

            if (points > 0)
                details.Add($"<color={Hints.Green}>Wolne punkty: {points}</color>");

            int streak = plugin.Streaks.Get(profile.UserId);

            if (streak > 1)
                details.Add($"<color={Hints.Red}>Seria {streak}</color>");

            if (plugin.XpEvent.IsActive)
                details.Add($"<color={Hints.Gold}>x{plugin.XpEvent.Multiplier:0.##} XP</color>");

            if (plugin.RoundEvents.Current != RoundEventType.None)
                details.Add($"<color={Hints.Purple}>{RoundEvents.GetName(plugin.RoundEvents.Current)}</color>");

            bool isMax = plugin.Levels.IsMaxLevel(profile);
            return Format(FormatMain(profile.Level, profile.Prestige, profile.Xp, plugin.Levels.GetRequiredXp(profile.Level), isMax, profile.Coins), details);
        }
    }
}

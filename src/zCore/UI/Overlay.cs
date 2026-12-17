using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using Mirror;
using zCore.Display;
using zCore.Features.Hacking;

namespace zCore
{
    /// <summary>
    /// Cały interfejs pluginu na ekranie gracza, rysowany przez DisplayKit z LabAPI.
    /// Każdy gracz ma własną kanwę: HUD na dole, powiadomienia u góry, wpisy XP po prawej,
    /// monetka i hakowanie pod celownikiem, awans pośrodku i raport na koniec rundy.
    /// </summary>
    public static class Overlay
    {
        public const string Gold = "#ffd700";
        public const string Green = "#7CFC00";
        public const string Red = "#ff6b6b";
        public const string Blue = "#87cefa";
        public const string Purple = "#da70d6";

        private static readonly Dictionary<Player, PlayerScreen> Screens = new();
        private static bool failureLogged;

        private static double Now => NetworkTime.time;

        /// <summary>Powiadomienie u góry ekranu. Mieszczą się trzy naraz, jedno pod drugim.</summary>
        public static void Toast(Player player, string color, string title, string body, float duration = 6f) =>
            Use(player, s => s.Toasts.Show(Now, Dk.Hex(color), title, body, duration));

        /// <summary>Krótki wpis po prawej stronie, np. zdobyte XP. Mieszczą się cztery naraz.</summary>
        public static void AddFeed(Player player, string color, string value, string description) =>
            Use(player, s => s.Feed.Show(Now, Dk.Hex(color), value, description));

        /// <summary>Stan monetki pod środkiem ekranu. Kolejne wywołanie zastępuje poprzednie.</summary>
        public static void Coin(Player player, string color, string header, string text, string footer, float duration) =>
            Use(player, s => s.Center.Coin(Now, Dk.Hex(color), header, text, footer, duration));

        /// <summary>Trwająca minigra hakowania. Terminal znika sam, gdy przestaną przychodzić aktualizacje.</summary>
        public static void Hack(Player player, HackGame game, string target) =>
            Use(player, s => s.Center.Game(Now, game, target));

        /// <summary>Komunikat terminala hakowania i min, np. wynik albo blokada zamka.</summary>
        public static void HackResult(Player player, string color, string title, string text, float duration) =>
            Use(player, s => s.Center.Result(Now, Dk.Hex(color), title, text, duration));

        /// <summary>Napis animacji z garderoby nad środkiem ekranu.</summary>
        public static void Advance(Player player, string color, string text, float seconds) =>
            Use(player, s => s.Banner.Flair(Now, Dk.Hex(color), text, seconds));

        public static void LevelUp(Player player, int level, int prestige, int points, int free) =>
            Use(player, s => s.Banner.LevelUp(Now, level, prestige, points, free));

        internal static void Report(Player player, ReportData data, float seconds) =>
            Use(player, s => s.Report.Show(Now, data, seconds));

        /// <summary>Ogłoszenie dla wszystkich nad powiadomieniami, zamiast broadcastu gry.</summary>
        public static void Announce(string title, string body, float seconds, string color = Gold)
        {
            foreach (Player player in Player.List)
                Use(player, s => s.Toasts.Announce(Now, Dk.Hex(color), title, body, seconds));
        }

        internal static void ShowHud(Player player, HudState state) => Use(player, s => s.Hud.Apply(state, Now));

        public static void RemoveHud(Player player)
        {
            if (player != null && Screens.TryGetValue(player, out PlayerScreen screen))
                Run(screen.Hud.Hide);
        }

        /// <summary>Animacje i wygasanie elementów. Wywoływane z pętli świata co 0,06 s.</summary>
        public static void Tick(double now)
        {
            if (Screens.Count == 0)
                return;

            foreach (KeyValuePair<Player, PlayerScreen> pair in Screens.ToList())
            {
                if (!pair.Key.IsConnected)
                {
                    Forget(pair.Key);
                    continue;
                }

                Run(() => pair.Value.Tick(now));
            }
        }

        /// <summary>Usuwa kanwę gracza, który wyszedł z serwera.</summary>
        public static void Forget(Player player)
        {
            if (player == null || !Screens.TryGetValue(player, out PlayerScreen screen))
                return;

            Screens.Remove(player);
            Run(screen.Destroy);
        }

        /// <summary>Chowa powiadomienia, monetkę, hakowanie, awans i raport z poprzedniej rundy.</summary>
        public static void ResetRound()
        {
            foreach (PlayerScreen screen in Screens.Values)
                Run(screen.Clear);
        }

        public static void DestroyAll()
        {
            foreach (Player player in Screens.Keys.ToList())
                Forget(player);
        }

        private static void Use(Player player, Action<PlayerScreen> action)
        {
            if (player == null || !player.IsConnected || player.IsHost || player.IsNPC || player.ReferenceHub == null)
                return;

            Run(() =>
            {
                if (!Screens.TryGetValue(player, out PlayerScreen screen))
                    Screens[player] = screen = new PlayerScreen(player);

                action(screen);
            });
        }

        private static void Run(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                // Błąd ekranu nie może zatrzymać naliczania XP ani zakupów, więc zgłaszamy go tylko raz.
                if (failureLogged)
                    return;

                failureLogged = true;
                Log.Error($"Interfejs DisplayKit zgłosił błąd. Dalsze błędy tego typu nie będą zapisywane: {e}");
            }
        }
    }
}

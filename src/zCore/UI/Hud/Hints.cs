using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Exiled.API.Features;
using Mirror;
using RueI.API;
using RueI.API.Elements;
using RueI.API.Elements.Parameters;
using UnityEngine;

namespace zCore
{
    /// <summary>
    /// Wszystkie hinty pluginu, wyświetlane przez RueI. Ekran ma niezależne strefy:
    /// powiadomienia u góry, zdobyte XP po prawej, hakowanie i monetka pod środkiem ekranu, a na samym dole HUD.
    /// Pozycje RueI: 0 to dół ekranu, 1000 to góra.
    /// </summary>
    public static class Hints
    {
        public const string Gold = "#ffd700";
        public const string Green = "#7CFC00";
        public const string Red = "#ff6b6b";
        public const string Blue = "#87cefa";
        public const string Purple = "#da70d6";

        private const string Text = "#e6e6e6";
        private const string Dim = "#9a9a9a";
        private const string HudTag = "zcore.hud";
        private const float HackPosition = 430;
        private const float CoinPosition = 340;

        private static readonly Zone Toasts = new Zone("zcore.toast", 860, 62, 3);
        private static readonly Zone Feed = new Zone("zcore.feed", 430, 17, 4);

        private static bool failureLogged;

        /// <summary>False, gdy wartości w hintach wstawia serwer. Wtedy ruch widać tylko przy częstym odświeżaniu.</summary>
        public static bool AnimationsWork { get; private set; } = true;

        /// <summary>Powiadomienie u góry ekranu. Mieszczą się trzy naraz, jedno pod drugim.</summary>
        public static void Toast(Player player, string color, string title, string body, float duration = 6f) =>
            Toasts.Show(player, FormatToast(color, title, body), duration);

        /// <summary>Krótki wpis po prawej stronie, np. zdobyte XP. Mieszczą się cztery naraz.</summary>
        public static void AddFeed(Player player, string color, string value, string description) =>
            Feed.Show(player, $"<align=right><size=22><b><color={color}>{value}</color></b> <color={Dim}>{description}</color></size></align>", 4f);

        /// <summary>Stan monetki pod środkiem ekranu. Kolejne wywołanie zastępuje poprzednie.</summary>
        public static void Coin(Player player, string color, string header, string text, string footer, float duration) =>
            Show(player, "zcore.coin", CoinPosition, FormatCoin(color, header, text, footer), duration);

        /// <summary>Terminal hakowania tuż pod celownikiem. Kolejne wywołanie zastępuje poprzednie.</summary>
        public static void Hack(Player player, string content, float duration) =>
            Show(player, "zcore.hack", HackPosition, content, duration);

        /// <summary>Terminal hakowania z animacjami liczonymi przez grę gracza.</summary>
        public static void Hack(Player player, HintContent content, float duration) =>
            Show(player, "zcore.hack", HackPosition, content, duration);

        public static void Advance(Player player, string body, float seconds) =>
            Show(player, "zcore.advance", 660, body, seconds);

        public static void Summary(Player player, string content, float seconds) =>
            Show(player, "zcore.summary", 560, content, seconds);

        public static void ShowHud(Player player, float position, string content) =>
            Show(player, HudTag, position, content, float.PositiveInfinity);

        public static void RemoveHud(Player player) => Run(player, () => RemoveWithRueI(player, HudTag));

        public static string FormatToast(string color, string title, string body) =>
            $"<line-height=30><size=28><b><color={color}>{title}</color></b></size>\n<size=22><color={Text}>{body}</color></size></line-height>";

        public static string FormatCoin(string color, string header, string text, string footer) =>
            $"<line-height=32><size=20><b><color={color}>{header}</color></b></size>\n"
            + $"<size=28><color={Text}>{text}</color></size>\n"
            + $"<size=18><color={Dim}>{footer}</color></size></line-height>";

        public static void ResetRound()
        {
            Toasts.Reset();
            Feed.Reset();
        }

        private static void Show(Player player, string tag, float position, string content, float duration) =>
            Show(player, tag, position, new HintContent { Text = content }, duration);

        private static void Show(Player player, string tag, float position, HintContent content, float duration) =>
            Run(player, () => ShowWithRueI(player, tag, position, content, duration));

        private static void Run(Player player, Action action)
        {
            if (player == null || !player.IsConnected)
                return;

            try
            {
                action();
            }
            catch (Exception e)
            {
                // Brak RueI nie może zatrzymać naliczania XP ani zakupów, więc tylko raz to zgłaszamy.
                if (failureLogged)
                    return;

                failureLogged = true;
                Log.Error($"Hinty nie działają. Sprawdź, czy RueI.dll jest w LabAPI/plugins/global, a 0Harmony.dll w LabAPI/dependencies/global: {e}");
            }
        }

        // Osobna metoda, żeby brakująca biblioteka RueI rzuciła wyjątek dopiero tutaj, wewnątrz try.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ShowWithRueI(Player player, string tag, float position, HintContent content, float duration)
        {
            Element element = CreateElement(position, content);
            RueDisplay display = RueDisplay.Get(player.ReferenceHub);

            if (float.IsPositiveInfinity(duration))
                display.Show(new Tag(tag), element);
            else
                display.Show(new Tag(tag), element, duration);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RemoveWithRueI(Player player, string tag) => RueDisplay.Get(player.ReferenceHub).Remove(new Tag(tag));

        private static Element CreateElement(float position, HintContent content)
        {
            if (content.Values.Count > 0 && AnimationsWork)
            {
                try
                {
                    // RueI 3.1.2 zapisuje indeksy parametrów względem bieżącej pozycji w buforze.
                    // Terminal musi trafić przed HUD i powiadomienia, inaczej zapis może wyjść poza bufor.
                    return new BasicElement(position, content.Text)
                    {
                        ZIndex = 0,
                        Parameters = content.Values.ConvertAll(CreateParameter),
                    };
                }
                catch (Exception e)
                {
                    AnimationsWork = false;
                    Log.Error($"RueI nie obsługuje animacji, więc hinty hakowania będą mniej płynne: {e}");
                }
            }

            return new BasicElement(position, content.Render(NetworkTime.time));
        }

        private static ContentParameter CreateParameter(HintValue value)
        {
            if (value is HintKey key)
                return new KeybindParameter(key.SettingId);

            HintAnimation animation = (HintAnimation)value;
            return new AnimatedParameter(new AnimatedValue(CreateKeyframes(animation)), animation.Format, animation.IsInteger) { Offset = animation.Start };
        }

        /// <summary>
        /// Styczne równe nachyleniu odcinków dają ruch dokładnie liniowy.
        /// Typ IEnumerable jest celowy: konstruktor AnimatedValue(Keyframe[]) w RueI 3.1.2 zawsze rzuca wyjątek.
        /// </summary>
        private static IEnumerable<Keyframe> CreateKeyframes(HintAnimation animation)
        {
            List<KeyValuePair<double, double>> points = animation.Points;
            Keyframe[] frames = new Keyframe[points.Count];

            for (int i = 0; i < frames.Length; i++)
            {
                // Gra wysyła styczne punktu tylko wtedy, gdy pierwsza z nich nie jest zerem.
                float before = i > 0 ? GetSlope(points[i - 1], points[i]) : GetSlope(points[0], points[1]);
                float after = i < frames.Length - 1 ? GetSlope(points[i], points[i + 1]) : 0;
                frames[i] = new Keyframe((float)points[i].Key, (float)points[i].Value, before, after);
            }

            return frames;
        }

        private static float GetSlope(KeyValuePair<double, double> from, KeyValuePair<double, double> to) =>
            (float)((to.Value - from.Value) / Math.Max(0.0001, to.Key - from.Key));

        /// <summary>Grupa miejsc na ekranie. Nowy hint zajmuje wolne miejsce, a gdy go nie ma, zastępuje ten, który zniknąłby najwcześniej.</summary>
        public class Zone
        {
            private readonly string tag;
            private readonly float top;
            private readonly float spacing;
            private readonly int size;
            private readonly Dictionary<string, DateTime[]> busyUntil = new Dictionary<string, DateTime[]>();

            public Zone(string tag, float top, float spacing, int size)
            {
                this.tag = tag;
                this.top = top;
                this.spacing = spacing;
                this.size = size;
            }

            public void Show(Player player, string content, float duration)
            {
                if (player?.UserId == null)
                    return;

                int slot = Reserve(player.UserId, DateTime.UtcNow, duration);
                Hints.Show(player, $"{tag}.{slot}", top - slot * spacing, content, duration);
            }

            public int Reserve(string userId, DateTime now, float duration)
            {
                if (!busyUntil.TryGetValue(userId, out DateTime[] slots))
                    busyUntil[userId] = slots = new DateTime[size];

                int slot = Array.FindIndex(slots, time => time <= now);

                if (slot < 0)
                    slot = Array.IndexOf(slots, MinTime(slots));

                slots[slot] = now.AddSeconds(duration);
                return slot;
            }

            public void Reset() => busyUntil.Clear();

            private static DateTime MinTime(DateTime[] slots)
            {
                DateTime min = slots[0];

                foreach (DateTime time in slots)
                    min = time < min ? time : min;

                return min;
            }
        }
    }
}

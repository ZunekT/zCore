using System;
using System.Collections.Generic;
using Exiled.API.Features;

namespace zCore
{
    /// <summary>Baner w konsoli serwera po włączeniu pluginu.</summary>
    public static class Banner
    {
        private const int TextWidth = 41;
        private const int InnerWidth = 80;

        private static readonly string[] Emblem =
        {
            "            ████████            ",
            "          ▄▄████████▄▄          ",
            "       ▄████▀▀▀██▀▀▀████▄       ",
            "     ▄███▀     ██     ▀███▄     ",
            "    ███▀    ▄▄▄██▄▄▄    ▀███    ",
            "   ███       ▀████▀       ███   ",
            "  ▄██          ▀▀          ██▄  ",
            "  ███                      ███  ",
            "  ███    ▀▀███    ███▀▀    ███  ",
            "  ███     ▄█▀█    █▀█▄     ███  ",
            " ██████▄▄█▀  ▀    ▀  ▀█▄▄██████ ",
            " ▀██████▀              ▀██████▀ ",
            "  ▀██████▄            ▄██████▀  ",
            "    ▀▀ ▀████▄▄▄▄▄▄▄▄████▀ ▀▀    ",
            "          ▀▀▀██████▀▀▀          ",
        };

        private static readonly string[] Logo =
        {
            "███████╗ ██████╗ ██████╗ ██████╗ ███████╗",
            "╚══███╔╝██╔════╝██╔═══██╗██╔══██╗██╔════╝",
            "  ███╔╝ ██║     ██║   ██║██████╔╝█████╗  ",
            " ███╔╝  ██║     ██║   ██║██╔══██╗██╔══╝  ",
            "███████╗╚██████╗╚██████╔╝██║  ██║███████╗",
            "╚══════╝ ╚═════╝ ╚═════╝ ╚═╝  ╚═╝╚══════╝",
        };

        public static void Show(Plugin plugin)
        {
            List<string> lines = Build(
                FormatInfo("Wersja", plugin.Version.ToString(3)),
                FormatInfo("Gracze", plugin.Profiles.GetRanking(Data.RankingType.Level).Count.ToString()),
                FormatInfo($"Sezon {plugin.Seasons.Number}", plugin.Seasons.TimeLeftText),
                FormatInfo("Hakowanie", plugin.Config.HackingEnabled ? "wg celu" : "wyłączone"));

            // Każda linia osobno, bo konsola przyjmuje jeden kolor na wpis.
            for (int i = 0; i < lines.Count; i++)
                Log.SendRaw(lines[i], GetColor(i));
        }

        /// <summary>Składa baner. Ramka jest potrzebna, bo konsola obcina spacje z początku wpisu i bez niej rysunek by się rozjechał.</summary>
        public static List<string> Build(params string[] info)
        {
            List<string> text = new List<string> { string.Empty };
            text.AddRange(Logo);
            text.Add(string.Empty);
            text.Add("    ZABEZPIECZ · PRZECHOWAJ · AWANSUJ");
            text.Add(new string('─', TextWidth));
            text.AddRange(info);

            List<string> lines = new List<string> { $"╔{new string('═', InnerWidth)}╗" };

            for (int i = 0; i < Emblem.Length; i++)
                lines.Add($"║  {Emblem[i]}   {Fit(i < text.Count ? text[i] : string.Empty)}  ║");

            lines.Add($"╚{"[ SYSTEM AKTYWNY ]".PadLeft(InnerWidth - 4, '═').PadRight(InnerWidth, '═')}╝");
            return lines;
        }

        /// <summary>Błękit na wysokości napisu zCore, niebieski przy haśle i róż przy informacjach.</summary>
        public static ConsoleColor GetColor(int line) =>
            line < 8 ? ConsoleColor.Cyan : line < 11 ? ConsoleColor.Blue : ConsoleColor.Magenta;

        public static string FormatInfo(string name, string value) => $" » {(name + " ").PadRight(12, '.')} {value}";

        private static string Fit(string text) => text.Length > TextWidth ? text.Substring(0, TextWidth) : text.PadRight(TextWidth);
    }
}

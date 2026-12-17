using System;
using System.Text.RegularExpressions;
using Exiled.API.Features;

namespace zCore
{
    /// <summary>Wspólny wygląd tekstów w konsoli gracza.</summary>
    public static class Ui
    {
        private const string Gold = "#ffd700";
        private const string Green = "#7CFC00";
        private const string Red = "#ff6b6b";
        private const string Blue = "#87cefa";
        private const string Gray = "#9a9a9a";
        private const string White = "#ffffff";

        private static readonly Regex Tags = new Regex("</?(color|b|size)(=[^>]*)?>", RegexOptions.Compiled);

        public static string Color(string text, string color) => $"<color={color}>{text}</color>";

        public static string Good(string text) => Color(text, Green);

        public static string Bad(string text) => Color(text, Red);

        public static string Muted(string text) => Color(text, Gray);

        public static string Accent(string text) => Color(text, Blue);

        public static string Highlight(string text) => Color(text, Gold);

        public static string Coins(long amount) => Highlight($"{amount} zCoin");

        public static string Title(string text) => $"\n{Muted("======")} <b>{Highlight("zCore")}</b> {Muted("|")} <b>{Color(text, White)}</b> {Muted("======")}";

        public static string Section(string text) => $"\n<b>{Accent(text)}</b>";

        public static string Row(string label, string value) => $"  {Muted(label + ":")} {Color(value, White)}";

        public static string Command(string command, string description) => $"  {Highlight(command)} {Muted("-")} {Color(description, White)}";

        /// <summary>Pasek postępu z kresek, np. 12 zielonych i 8 szarych.</summary>
        public static string Bar(double progress, int width = 20)
        {
            int filled = (int)(Math.Max(0, Math.Min(1, progress)) * width);
            return $"[{Good(new string('|', filled))}{Muted(new string('|', width - filled))}]";
        }

        /// <summary>Nick bez znaków, którymi gracz mógłby wstrzyknąć własne formatowanie do konsoli albo ekranu DisplayKit.</summary>
        public static string Safe(string nickname) => (nickname ?? "?").Replace('<', '(').Replace('{', '(').Replace('}', ')').Replace('\\', '/');

        public static string StripTags(string text) => Tags.Replace(text, string.Empty);

        /// <summary>Powiadomienie na ekranie i ta sama wiadomość w tablecie i konsoli, żeby dało się do niej wrócić.</summary>
        public static void Notify(Player player, string color, string title, string body)
        {
            Overlay.Toast(player, color, title, body);
            Remember(player, color, title, body);
        }

        /// <summary>Wpis w tablecie i konsoli bez powiadomienia, gdy ekran pokazuje to inaczej, np. banerem awansu.</summary>
        public static void Remember(Player player, string color, string title, string body)
        {
            Plugin.Instance?.Tablet?.Remember(player, title, body);
            Print(player, $"<b>{Color(title, color)}</b> {body}");
        }

        public static void Print(Player player, string text)
        {
            text = $"<b>{Highlight("[zCore]")}</b> {text}";
            player.SendConsoleMessage(Plugin.Instance.Config.ConsoleColors ? text : StripTags(text), "white");
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace zCore.Features.Hacking
{
    /// <summary>
    /// Wygląd terminala hakowania. Ruch znacznika jest wysyłany jako animacja, którą gra gracza rysuje sama w każdej klatce,
    /// więc wystarczy jeden hint na fazę minigry i ruch jest płynny.
    /// </summary>
    public static class HackScreen
    {
        private const string Text = "#e6e6e6";
        private const string Dim = "#9a9a9a";
        private const string Empty = "#3a3a3a";
        private const char Block = '█';

        // Szerokość jednego pola paska. Stała, żeby położenie znacznika zgadzało się z polami.
        private const double CellWidth = 0.6;

        private static readonly Random Noise = new Random();

        public static HintContent Format(HackGame game, string target)
        {
            HintContent content = new HintContent();
            string title = $"<size=24><b><color={GetColor(game.Phase)}>HAKOWANIE: {target}</color></b></size>";

            if (game.Phase == HackPhase.WaitingForKey)
            {
                content.Text = Build(
                    title,
                    $"<size=20><color={Text}>{HackRules.Name(game.Difficulty)}   •   Naciśnij <b>{AddKey(content)}</b>, aby zacząć</color></size>",
                    $"<size=18><color={Dim}>Ustawienia serwera   •   zCore   •   {PlayerSettings.ConfirmLabel}</color></size>");
                return content;
            }

            // W RueI 3.1.2 ostatni parametr musi być blisko początku tekstu. Nazwa klawisza
            // trafia do nagłówka, przed paskiem i jego animowanymi odstępami.
            if (game.Phase == HackPhase.Playing)
                title += $"  <size=20><color={Text}>[<b>{AddKey(content)}</b>]</color></size>";

            content.Text = Build(
                title,
                $"<size=16><color={Hints.Green}><alpha=#88><mspace=0.6em>{AddNoise(content, game.PhaseStart)}</mspace><alpha=#FF></color></size>",
                $"<size=26>{GetBar(game)}</size>{AddPointer(content, game)}",
                $"<size=20><color={Text}>{GetMessage(game)}</color></size>",
                $"<size=18><b>{HackRules.Name(game.Difficulty)}</b>   <color={Dim}>Zabezpieczenia</color> {GetBlocks(game.Cracked, game.Locks, Hints.Green)}   <color={Dim}>Błędy</color> {GetBlocks(game.Misses, game.MaxMisses, Hints.Red)}</size>");
            return content;
        }

        public static string FormatResult(string color, string title, string text) => Build(
            $"<size=24><b><color={color}>{title}</color></b></size>",
            $"<size=20><color={Text}>{text}</color></size>");

        private static string Build(params string[] lines) => $"<line-height=30>{string.Join("\n", lines)}</line-height>";

        private static string GetColor(HackPhase phase)
        {
            switch (phase)
            {
                case HackPhase.Miss: return Hints.Red;
                case HackPhase.Hit: return Hints.Green;
                default: return Hints.Blue;
            }
        }

        private static string GetMessage(HackGame game)
        {
            switch (game.Phase)
            {
                case HackPhase.Connecting: return "Łączenie z zamkiem... Nie ruszaj się i nie zmieniaj przedmiotu";
                case HackPhase.Hit: return "Zabezpieczenie złamane";
                case HackPhase.Miss: return "Pudło!";
                default: return "Potwierdź, gdy znacznik znajdzie się w zielonym polu";
            }
        }

        private static string GetBar(HackGame game)
        {
            switch (game.Phase)
            {
                case HackPhase.Hit: return GetCells(i => Hints.Green);
                case HackPhase.Miss: return GetCells(i => Hints.Red);
                case HackPhase.Playing: return GetCells(i => i >= game.ZoneStart && i < game.ZoneStart + game.ZoneSize ? "#2e8b2e" : Empty);
                default: return GetCells(i => Empty);
            }
        }

        /// <summary>
        /// Znacznik w osobnej linii o wysokości 0, czyli narysowany na pasku. Przed nim i za nim są odstępy o animowanej szerokości.
        /// Ich suma jest stała, a niewidoczne pola po bokach sprawiają, że linia jest wyśrodkowana tak samo jak pasek.
        /// </summary>
        private static string AddPointer(HintContent content, HackGame game)
        {
            if (game.Phase != HackPhase.Connecting && game.Phase != HackPhase.Playing)
                return string.Empty;

            List<KeyValuePair<double, double>> path = game.GetPath();
            string before = content.Add(new HintAnimation(game.PhaseStart, path.Select(p => new KeyValuePair<double, double>(p.Key, p.Value * CellWidth)), "0.###"));
            string after = content.Add(new HintAnimation(game.PhaseStart, path.Select(p => new KeyValuePair<double, double>(p.Key, (HackGame.Width - 1 - p.Value) * CellWidth)), "0.###"));
            string hidden = $"<color=#00000000>{Block}</color>";
            string color = game.Phase == HackPhase.Playing ? "#ffffff" : Hints.Blue;

            return $"<line-height=0>\n<line-height=30><size=26><mspace=0.6em>{hidden}<space={before}em><color={color}>{Block}</color><space={after}em>{hidden}</mspace></size>";
        }

        private static string AddKey(HintContent content) => content.Add(new HintKey(PlayerSettings.ConfirmKeyId));

        /// <summary>Sąsiednie pola tego samego koloru trafiają do jednego tagu, żeby hint był krótki.</summary>
        private static string GetCells(Func<int, string> getColor)
        {
            StringBuilder bar = new StringBuilder("<mspace=0.6em>");
            string current = null;

            for (int i = 0; i < HackGame.Width; i++)
            {
                string color = getColor(i);

                if (color != current)
                {
                    bar.Append(current == null ? string.Empty : "</color>").Append($"<color={color}>");
                    current = color;
                }

                bar.Append(Block);
            }

            return bar.Append("</color></mspace>").ToString();
        }

        private static string GetBlocks(int count, int max, string color) =>
            $"<color={color}>{new string(Block, count)}</color><color={Empty}>{new string(Block, max - count)}</color>";

        /// <summary>Liczby szesnastkowe. Część zmienia się w grze gracza, reszta stoi.</summary>
        private static string AddNoise(HintContent content, double start)
        {
            List<string> bytes = new List<string>();

            for (int i = 0; i < 12; i++)
            {
                if (i % 3 != 0)
                {
                    bytes.Add(Noise.Next(256).ToString("X2"));
                    continue;
                }

                List<KeyValuePair<double, double>> points = Enumerable.Range(0, 9).Select(n => new KeyValuePair<double, double>(n * 1.6, Noise.Next(256))).ToList();
                bytes.Add(content.Add(new HintAnimation(start, points, "X2", true)));
            }

            return string.Join(" ", bytes);
        }
    }
}

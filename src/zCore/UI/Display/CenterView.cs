using System;
using System.Collections.Generic;
using System.Text;
using DisplayKit.Elements;
using DisplayKit.Enums;
using UnityEngine;
using UnityEngine.UIElements;
using zCore.Features.Hacking;
using UiPosition = UnityEngine.UIElements.Position;

namespace zCore.Display
{
    /// <summary>
    /// Środek ekranu pod celownikiem: karta monetki i terminal hakowania.
    /// Terminal czyta stan minigry co klatkę pętli świata, więc znacznik przesuwa serwer.
    /// </summary>
    internal sealed class CenterView
    {
        private const int MaxBlocks = 8;
        private const double NoiseRefresh = .35;

        private static readonly Color Green = Dk.Hex("#5BE08A");
        private static readonly Color Zone = Dk.Hex("#2E8B57");
        private static readonly Color Red = Dk.Hex("#FF6B6B");
        private static readonly Color Blue = Dk.Hex("#8EC9FF");
        private static readonly Color Empty = Dk.Hex("#2A3540");
        private static readonly System.Random Noise = new();

        private readonly Box coin, hack, bar, pointer, footer;
        private readonly Label coinHeader, coinText, coinFooter;
        private readonly Label hackTitle, hackKey, hackNoise, hackMessage, difficulty;
        private readonly List<Box> cells = new();
        private readonly List<Box> locks = new(), misses = new();

        private double coinUntil, hackUntil, nextNoise;
        private HackGame game;
        private (HackPhase Phase, int Zone, int Size, int Hits, int Misses)? drawn;
        private Color? hackTop;
        private string target;
        private double pathStart = double.NaN;
        private List<KeyValuePair<double, double>> path;

        public CenterView(DisplayElement canvas)
        {
            Box layer = Dk.Layer(canvas);
            layer.Raw.Position.Top = Length.Percent(56);

            coin = Dk.Box(layer.E);
            coin.Raw.Size.Width = 408;
            coin.Raw.Align.AlignItems = Align.Center;
            coin.Raw.Background.Color = Dk.Panel;
            Dk.Border(coin.Raw, 1, Dk.Line, 14);
            coin.Raw.Border.LeftWidth = 4;
            Dk.Padding(coin.Raw, 12, 20);
            coinHeader = Dk.Label(coin.E, "", FontType.RobotoMonoBold, 14, Color.white, TextAnchor.MiddleCenter);
            coinHeader.Raw.Text.LetterSpacing = 3f;
            coinText = Dk.Label(coin.E, "", FontType.RobotoBold, 24, Dk.Text, TextAnchor.MiddleCenter);
            coinText.Raw.Text.Wrap = WhiteSpace.Normal;
            coinText.Raw.Spacing.MarginTop = 5;
            coinFooter = Dk.Label(coin.E, "", FontType.RobotoRegular, 15, Dk.Dim, TextAnchor.MiddleCenter);
            coinFooter.Raw.Spacing.MarginTop = 4;
            coin.Show(false);

            hack = Dk.Box(layer.E);
            hack.Raw.Size.Width = 560;
            hack.Raw.Background.Color = Dk.Panel;
            Dk.Border(hack.Raw, 1, Dk.Line, 14);
            hack.Raw.Border.TopWidth = 2;
            Dk.Padding(hack.Raw, 14, 20);

            Box titleRow = Dk.Box(hack.E, true);
            titleRow.Raw.Align.AlignItems = Align.Center;
            hackTitle = Dk.Label(titleRow.E, "", FontType.RobotoBold, 20, Color.white);
            hackTitle.Raw.Text.LetterSpacing = 1f;
            Dk.Spacer(titleRow.E);
            hackKey = Dk.Label(titleRow.E, "", FontType.RobotoMonoMedium, 13, Dk.Dim);

            hackNoise = Dk.Label(hack.E, "", FontType.RobotoMonoRegular, 13, Dk.Fade(Green, .55f));
            hackNoise.Raw.Text.LetterSpacing = 2f;
            hackNoise.Raw.Spacing.MarginTop = 6;

            bar = Dk.Box(hack.E, true);
            bar.Raw.Size.Height = 24;
            bar.Raw.Spacing.MarginTop = 10;
            bar.Raw.Spacing.MarginBottom = 10;

            for (int i = 0; i < HackGame.Width; i++)
            {
                Box cell = Dk.Box(bar.E);
                cell.Raw.Flex.Grow = 1;
                cell.Raw.Spacing.MarginRight = i < HackGame.Width - 1 ? 2 : 0;
                cell.Background(Empty);
                cells.Add(cell);
            }

            pointer = Dk.Box(bar.E);
            pointer.Raw.Position.Position = UiPosition.Absolute;
            pointer.Raw.Position.Top = -5;
            Dk.Size(pointer.Raw, 6, 34);
            pointer.Raw.Spacing.MarginLeft = -3;
            pointer.Raw.Border.Radius = 1;

            hackMessage = Dk.Label(hack.E, "", FontType.RobotoMedium, 17, Dk.Text);
            hackMessage.Raw.Text.Wrap = WhiteSpace.Normal;

            footer = Dk.Box(hack.E, true);
            footer.Raw.Align.AlignItems = Align.Center;
            footer.Raw.Spacing.MarginTop = 10;
            difficulty = Dk.Label(footer.E, "", FontType.RobotoBold, 14, Dk.Text);
            Label lockLabel = Dk.Label(footer.E, "ZABEZPIECZENIA", FontType.RobotoMonoMedium, 11, Dk.Dim);
            lockLabel.Raw.Spacing.MarginLeft = 22;
            lockLabel.Raw.Spacing.MarginRight = 8;
            Blocks(footer.E, locks);
            Label missLabel = Dk.Label(footer.E, "BLEDY", FontType.RobotoMonoMedium, 11, Dk.Dim);
            missLabel.Raw.Spacing.MarginLeft = 22;
            missLabel.Raw.Spacing.MarginRight = 8;
            Blocks(footer.E, misses);
            hack.Show(false);
        }

        public void Coin(double now, Color color, string header, string text, string footer, float duration)
        {
            coinUntil = now + duration;
            coin.BorderColor(Dk.Line);
            coin.Raw.Border.LeftColor = color;
            coinHeader.Set(header, color);
            coinText.Set(text);
            coinFooter.Set(footer);
            coinFooter.Show(!string.IsNullOrEmpty(footer));
            coin.Show(true);
        }

        /// <summary>Trwająca minigra. Wywoływane przy każdej aktualizacji sesji, więc ekran znika sam, gdy sesja ustanie.</summary>
        public void Game(double now, HackGame value, string name)
        {
            if (game != value || target != name)
            {
                drawn = null;
                path = null;
            }
            game = value;
            target = name;
            hackUntil = now + .6;
            if (!hack.Visible) DrawGame(now);
            hack.Show(true);
        }

        public void Result(double now, Color color, string title, string text, float duration)
        {
            game = null;
            hackUntil = now + duration;
            Frame(color, title, text);
            hackKey.Show(false);
            hackNoise.Show(false);
            bar.Show(false);
            footer.Show(false);
            hack.Show(true);
        }

        public bool Visible => coin.Visible || hack.Visible;

        public void Clear()
        {
            coin.Show(false);
            hack.Show(false);
            game = null;
        }

        public void Tick(double now)
        {
            if (coin.Visible)
            {
                if (now >= coinUntil)
                    coin.Show(false);
            }

            if (!hack.Visible)
                return;

            if (now >= hackUntil)
            {
                hack.Show(false);
                game = null;
                return;
            }

            if (game != null)
                DrawGame(now);
        }

        private void DrawGame(double now)
        {
            HackPhase phase = game.Phase;
            var state = (phase, game.ZoneStart, game.ZoneSize, game.Cracked, game.Misses);
            if (drawn == state)
            {
                if (phase is HackPhase.Playing or HackPhase.Connecting) MovePointer(now);
                if (phase != HackPhase.WaitingForKey && now >= nextNoise) RefreshNoise(now);
                return;
            }
            drawn = state;
            Color color = phase == HackPhase.Miss ? Red : phase == HackPhase.Hit ? Green : Blue;
            string title = $"HAKOWANIE: {target}";

            if (phase == HackPhase.WaitingForKey)
            {
                Frame(color, title, $"{HackRules.Name(game.Difficulty)}   /   Nacisnij klawisz, aby zaczac");
                hackKey.Set($"[ {PlayerSettings.ConfirmLabel} ]");
                hackKey.Show(true);
                hackNoise.Show(false);
                bar.Show(false);
                footer.Show(false);
                return;
            }

            Frame(color, title, Message(phase));
            hackKey.Set($"[ {PlayerSettings.ConfirmLabel} ]");
            hackKey.Show(phase == HackPhase.Playing);
            hackNoise.Show(true);
            bar.Show(true);
            footer.Show(true);

            if (now >= nextNoise) RefreshNoise(now);

            for (int i = 0; i < cells.Count; i++)
            {
                bool inZone = i >= game.ZoneStart && i < game.ZoneStart + game.ZoneSize;
                cells[i].Background(phase switch
                {
                    HackPhase.Hit => Green,
                    HackPhase.Miss => Red,
                    HackPhase.Playing when inZone => Zone,
                    _ => Empty,
                });
            }

            bool moving = phase == HackPhase.Connecting || phase == HackPhase.Playing;
            pointer.Show(moving);

            if (moving)
            {
                pointer.Background(phase == HackPhase.Playing ? Color.white : Blue);
                MovePointer(now);
            }

            difficulty.Set(HackRules.Name(game.Difficulty).ToUpperInvariant());
            SetBlocks(locks, game.Cracked, game.Locks, Green);
            SetBlocks(misses, game.Misses, game.MaxMisses, Red);
        }

        /// <summary>Położenie znacznika z trasy obecnej fazy, tak jak wcześniej liczyła je animacja w grze gracza.</summary>
        private void RefreshNoise(double now)
        {
            nextNoise = now + NoiseRefresh;
            StringBuilder bytes = new(47);
            for (int i = 0; i < 16; i++)
            {
                if (i > 0) bytes.Append(' ');
                bytes.Append(Noise.Next(256).ToString("X2"));
            }
            hackNoise.Set(bytes.ToString());
        }

        private void MovePointer(double now) =>
            pointer.LeftPercent((float)((Position(now) + .5) / HackGame.Width * 100));

        private double Position(double now)
        {
            if (path == null || pathStart != game.PhaseStart)
            {
                path = game.GetPath();
                pathStart = game.PhaseStart;
            }

            double time = now - game.PhaseStart;
            int next = 0;
            while (next < path.Count && path[next].Key <= time) next++;

            if (path.Count == 0) return 0;
            if (next == 0) return path[0].Value;
            if (next == path.Count) return path[next - 1].Value;

            KeyValuePair<double, double> a = path[next - 1], b = path[next];
            return a.Value + (b.Value - a.Value) * (time - a.Key) / Math.Max(.0001, b.Key - a.Key);
        }

        private void Frame(Color color, string title, string message)
        {
            if (hackTop != color)
            {
                hackTop = color;
                hack.Raw.Border.TopColor = color;
            }

            hackTitle.Set(title, color);
            hackMessage.Set(message);
        }

        private static string Message(HackPhase phase) => phase switch
        {
            HackPhase.Connecting => "Laczenie z zamkiem... Nie ruszaj sie i nie zmieniaj przedmiotu",
            HackPhase.Hit => "Zabezpieczenie zlamane",
            HackPhase.Miss => "Pudlo!",
            _ => "Potwierdz, gdy znacznik znajdzie sie w zielonym polu",
        };

        private static void Blocks(DisplayElement parent, List<Box> list)
        {
            for (int i = 0; i < MaxBlocks; i++)
            {
                Box block = Dk.Box(parent);
                Dk.Size(block.Raw, 11, 11);
                block.Raw.Spacing.MarginRight = 3;
                block.Background(Empty);
                list.Add(block);
            }
        }

        private static void SetBlocks(List<Box> list, int count, int max, Color color)
        {
            for (int i = 0; i < list.Count; i++)
            {
                list[i].Show(i < max);
                list[i].Background(i < count ? color : Empty);
            }
        }
    }
}

using DisplayKit.Elements;
using DisplayKit.Enums;
using UnityEngine;
using UnityEngine.UIElements;

namespace zCore.Display
{
    /// <summary>
    /// Awans z makiety: złoty romb ze skrzydłami i poziomem, „PRESTIZ II”, „NOWY POZIOM” i zdobyte punkty.
    /// Nad nim krótki napis animacji z garderoby gracza.
    /// </summary>
    internal sealed class BannerView
    {
        private const float Duration = 4.8f;

        private readonly Box root;
        private readonly Emblem emblem;
        private readonly Label rank, title, subtitle;
        private readonly Box flairBox;
        private readonly Label flair;
        private double start, until, flairStart, flairUntil;

        public BannerView(DisplayElement canvas)
        {
            root = Dk.Layer(canvas);
            root.Raw.Position.Top = Length.Percent(13);

            emblem = new Emblem(root.E, .62f);
            rank = Dk.Divider(root.E, "", 120, Dk.Gold, 15);

            title = Dk.Label(root.E, "NOWY POZIOM", FontType.RobotoBold, 56, Color.white, TextAnchor.MiddleCenter);
            title.Raw.Text.LetterSpacing = 1f;
            title.Raw.Spacing.MarginTop = 8;
            Dk.Shadow(title.Raw, 10);

            subtitle = Dk.Label(root.E, "", FontType.RobotoMedium, 20, Dk.Gold, TextAnchor.MiddleCenter);
            subtitle.Raw.Spacing.MarginTop = 6;
            Dk.Shadow(subtitle.Raw);
            root.Show(false);

            flairBox = Dk.Layer(canvas);
            flairBox.Raw.Position.Top = Length.Percent(8);
            flair = Dk.Label(flairBox.E, "", FontType.RobotoBold, 26, Color.white, TextAnchor.MiddleCenter);
            Dk.Shadow(flair.Raw, 8);
            flairBox.Show(false);
        }

        public void LevelUp(double now, int level, int prestige, int points, int free)
        {
            start = now;
            until = now + Duration;
            emblem.ShowNumber(level.ToString());
            rank.Set(prestige > 0 ? $"PRESTIZ   {Dk.Roman(prestige)}" : $"POZIOM   {level}");

            string gained = points > 0 ? $"+{points} {(points == 1 ? "punkt" : "punkty")} umiejetnosci" : "Nowe nagrody w tablecie";
            subtitle.Set(free > 0 ? $"{gained}   /   {free} wolne" : gained);

            root.Opacity(0);
            root.Show(true);
        }

        /// <summary>Animacja z garderoby: kilka kroków z rosnącą liczbą znaczków, ostatni trwa dłużej.</summary>
        public void Flair(double now, Color color, string text, float seconds)
        {
            if (!flairBox.Visible || now >= flairUntil)
                flairStart = now;

            flairUntil = now + seconds;
            flair.Set(text, color);
            flairBox.Show(true);
        }

        public void Clear()
        {
            root.Show(false);
            flairBox.Show(false);
        }

        public void Tick(double now)
        {
            if (root.Visible)
            {
                if (now >= until)
                {
                    root.Show(false);
                }
                else
                {
                    float appear = Dk.Ease((float)((now - start) / .4));
                    float vanish = Mathf.Clamp01((float)((until - now) / .6));
                    root.Opacity(Mathf.Min(appear, vanish));
                    root.Scale(.86f + .14f * appear);
                }
            }

            if (flairBox.Visible)
            {
                if (now >= flairUntil)
                    flairBox.Show(false);
                else
                    flairBox.Animate(now, flairStart, flairUntil, 8f, .15, .25);
            }
        }
    }
}

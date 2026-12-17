using System.Collections.Generic;
using DisplayKit.Elements;
using DisplayKit.Enums;
using UnityEngine;
using UnityEngine.UIElements;
using UiPosition = UnityEngine.UIElements.Position;

namespace zCore.Display
{
    /// <summary>Dane HUD jednego gracza. Liczy je <see cref="zCore.Features.Hud"/>, a rysuje <see cref="HudView"/>.</summary>
    internal sealed class HudState
    {
        public Color Accent;
        public string Nick;
        public int Level, Prestige;

        /// <summary>Pozycja w dawnych jednostkach hintów: 0 to dół ekranu, 1000 to góra.</summary>
        public float Anchor;

        /// <summary>Skala całego HUD: 0,82 / 1 / 1,18.</summary>
        public float Scale = 1;

        public bool Compact, ShowXp, Max, Animate;
        public long Xp, Required;
        public long? Coins;
        public string Progress;

        /// <summary>Licznik po prawej, np. odnowienie wytrycha albo umiejętność ostateczna.</summary>
        public string StatusLabel, StatusValue, StatusIcon;

        public int Streak, FreePoints;
        public readonly List<string> Tags = new();
    }

    /// <summary>
    /// Pigułka na dole ekranu: pasek akcentu z lewej, romb z poziomem, nick i cienki pasek XP, po prawej zCoiny
    /// i mała linia stanu (odliczanie, seria, wolne punkty). Nad nią drobne znaczniki wydarzeń.
    /// </summary>
    internal sealed class HudView
    {
        private const int MaxTags = 5;
        private const float AnimationTime = .55f;

        private readonly Box root, panel, stripe, diamond, fill, glow, right, tagRow;
        private readonly Label level, prestige, nick, xp, progress, coins, state;
        private readonly List<(Box Box, Label Label)> tags = new();

        private float anchor = float.NaN, from, target, current = -1;
        private int shownLevel;
        private double animationStart;
        private Color accent;
        private bool? compact;

        public HudView(DisplayElement canvas)
        {
            root = Dk.Layer(canvas);
            root.Raw.Transform.TransformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100));
            root.Show(false);

            tagRow = Dk.Box(root.E, true);
            tagRow.Raw.Spacing.MarginBottom = 5;
            for (int i = 0; i < MaxTags; i++)
            {
                Box chip = Dk.Box(tagRow.E);
                Dk.Padding(chip.Raw, 2, 7);
                chip.Raw.Spacing.MarginLeft = 2;
                chip.Raw.Spacing.MarginRight = 2;
                chip.Raw.Background.Color = Dk.PanelSoft;
                Dk.Border(chip.Raw, 1, Dk.Line, 9);
                Label text = Dk.Label(chip.E, "", FontType.RobotoMonoBold, 10, Dk.Text);
                text.Raw.Text.LetterSpacing = 1.5f;
                chip.Show(false);
                tags.Add((chip, text));
            }

            panel = Dk.Box(root.E, true);
            panel.Raw.Align.AlignItems = Align.Center;
            panel.Raw.Background.Color = Dk.Hex("#0A121A", .82f);
            Dk.Border(panel.Raw, 1, Dk.Fade(Dk.Line, .8f), 10);
            Dk.Padding(panel.Raw, 8, 14);
            panel.Raw.Spacing.PaddingLeft = 16;

            stripe = Dk.Box(panel.E);
            Dk.Place(stripe.Raw, 0, 10, 3, -1);
            stripe.Raw.Position.Bottom = 10;
            stripe.Raw.Border.Radius = 2;

            Box badge = Dk.Box(panel.E);
            Dk.Size(badge.Raw, 38, 38);
            diamond = Dk.Box(badge.E);
            Dk.Place(diamond.Raw, 7, 7, 24, 24);
            diamond.Raw.Background.Color = Dk.Core;
            diamond.Raw.Border.Width = 2;
            diamond.Raw.Border.Radius = 3;
            Dk.Rotate(diamond.Raw, 45);
            level = Dk.Label(badge.E, "", FontType.RobotoBold, 13, Color.white, TextAnchor.MiddleCenter);
            Dk.Place(level.Raw, 0, 0, 38, 38);

            Box middle = Dk.Box(panel.E);
            middle.Raw.Flex.Grow = 1;
            middle.Raw.Spacing.MarginLeft = 10;

            Box top = Dk.Box(middle.E, true);
            top.Raw.Align.AlignItems = Align.Center;
            nick = Dk.Label(top.E, "", FontType.RobotoBold, 15, Dk.Text);
            nick.Raw.Text.Overflow = TextOverflow.Ellipsis;
            nick.Raw.Size.MaxWidth = 190;
            prestige = Dk.Label(top.E, "", FontType.RobotoMonoBold, 10, Color.white);
            prestige.Raw.Spacing.MarginLeft = 7;
            Dk.Spacer(top.E);
            xp = Dk.Label(top.E, "", FontType.RobotoMonoMedium, 10, Dk.Dim);

            Box track = Dk.Box(middle.E);
            track.Raw.Size.Height = 3;
            track.Raw.Background.Color = Dk.Track;
            track.Raw.Border.Radius = 2;
            track.Raw.Spacing.MarginTop = 5;
            track.Raw.Spacing.MarginBottom = 5;
            glow = Dk.Box(track.E);
            glow.Raw.Position.Position = UiPosition.Absolute;
            glow.Raw.Position.Left = 0;
            glow.Raw.Position.Top = -2;
            glow.Raw.Position.Bottom = -2;
            glow.Raw.Border.Radius = 3;
            glow.WidthPercent(0);
            fill = Dk.Box(track.E);
            fill.Raw.Position.Position = UiPosition.Absolute;
            fill.Raw.Position.Left = 0;
            fill.Raw.Position.Top = 0;
            fill.Raw.Position.Bottom = 0;
            fill.Raw.Border.Radius = 2;
            fill.WidthPercent(0);

            progress = Dk.Label(middle.E, "", FontType.RobotoMonoMedium, 10, Dk.Dim);
            progress.Raw.Text.LetterSpacing = 1f;

            right = Dk.Box(panel.E);
            right.Raw.Spacing.MarginLeft = 16;
            right.Raw.Spacing.PaddingLeft = 14;
            right.Raw.Border.LeftWidth = 1;
            right.Raw.Border.LeftColor = Dk.Line;
            right.Raw.Align.AlignItems = Align.FlexEnd;
            coins = Dk.Label(right.E, "", FontType.RobotoBold, 15, Dk.Gold, TextAnchor.MiddleRight);
            state = Dk.Label(right.E, "", FontType.RobotoMonoBold, 10, Color.white, TextAnchor.MiddleRight);
            state.Raw.Spacing.MarginTop = 4;
            state.Raw.Text.LetterSpacing = 1f;
        }

        public void Hide() => root.Show(false);

        public void Apply(HudState s, double now)
        {
            root.Show(true);
            Place(s.Anchor);
            root.Scale(s.Scale);

            if (accent != s.Accent)
            {
                accent = s.Accent;
                stripe.Background(accent);
                diamond.BorderColor(accent);
                fill.Background(accent);
                glow.Background(Dk.Fade(accent, .22f));
            }
            prestige.Color(accent);
            state.Color(accent);

            if (compact != s.Compact)
            {
                compact = s.Compact;
                panel.Raw.Size.Width = s.Compact ? 330 : 460;
            }

            level.Set(s.Level.ToString());
            prestige.Set(s.Prestige > 0 ? "P" + s.Prestige : "");
            prestige.Show(s.Prestige > 0);
            nick.Set(s.Nick);
            xp.Set(!s.ShowXp ? "" : s.Max ? "MAX" : $"{Dk.Number(s.Xp)} / {Dk.Number(s.Required)}");
            xp.Show(s.ShowXp && !s.Compact);

            float goal = !s.ShowXp ? 0 : s.Max ? 100 : s.Required <= 0 ? 0 : Mathf.Clamp01((float)s.Xp / s.Required) * 100;
            fill.Show(s.ShowXp);
            glow.Show(s.ShowXp);
            if (current < 0 || !s.Animate) current = from = target = goal;
            else if (!Mathf.Approximately(goal, target) || s.Level != shownLevel)
            {
                from = s.Level == shownLevel ? current : 0;
                target = goal;
                animationStart = now;
            }
            shownLevel = s.Level;
            if (Mathf.Approximately(current, target)) Width(current);

            progress.Set(s.Progress ?? "");
            progress.Show(!s.Compact && !string.IsNullOrEmpty(s.Progress));

            var line = new List<string>(3);
            if (!string.IsNullOrEmpty(s.StatusValue)) line.Add($"{s.StatusLabel} {s.StatusValue}");
            if (!s.Compact && s.Streak > 1) line.Add($"x{s.Streak}");
            if (s.FreePoints > 0) line.Add($"+{s.FreePoints} PKT");
            state.Set(string.Join("  ·  ", line));
            state.Show(line.Count > 0);
            coins.Set(s.Coins.HasValue ? $"{Dk.Number(s.Coins.Value)} zC" : "");
            coins.Show(s.Coins.HasValue);
            right.Show(s.Coins.HasValue || line.Count > 0);

            int shown = s.Compact ? 0 : Mathf.Min(MaxTags, s.Tags.Count);
            for (int i = 0; i < MaxTags; i++)
            {
                tags[i].Box.Show(i < shown);
                if (i < shown) tags[i].Label.Set(s.Tags[i]);
            }
            tagRow.Show(shown > 0);
        }

        /// <summary>Płynne napełnianie paska XP, liczone na serwerze co klatkę pętli świata.</summary>
        public void Tick(double now)
        {
            if (!root.Visible || Mathf.Approximately(current, target)) return;
            float t = Mathf.Clamp01((float)((now - animationStart) / AnimationTime));
            current = t >= 1 ? target : Mathf.Lerp(from, target, 1 - (1 - t) * (1 - t));
            Width(current);
        }

        private void Width(float percent)
        {
            fill.WidthPercent(percent);
            glow.WidthPercent(percent);
        }

        /// <summary>Dawne pozycje hintów (0 dół, 1000 góra) przeliczone na odległość od krawędzi ekranu.</summary>
        private void Place(float value)
        {
            if (Mathf.Approximately(anchor, value)) return;
            anchor = value;
            bool top = value > 500;
            root.Raw.Transform.TransformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(top ? 0 : 100));
            root.Raw.Position.Top = top ? Length.Percent(Mathf.Clamp((1000 - value) / 10f, 1, 45)) : StyleKeyword.Auto;
            root.Raw.Position.Bottom = top ? StyleKeyword.Auto : Length.Percent(Mathf.Clamp(value / 10f, 1, 45));
        }
    }
}

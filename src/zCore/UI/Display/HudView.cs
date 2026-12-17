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
    /// Panel na dole ekranu z makiety: romb z poziomem, nick, pasek XP, misje i pass,
    /// a po prawej odnowienie, zCoiny, seria i wolne punkty. Nad panelem krótkie znaczniki wydarzeń.
    /// </summary>
    internal sealed class HudView
    {
        private const int MaxTags = 6;
        private const float AnimationTime = .55f;

        private readonly Box root, panel, accentLine, diamond, fill, right, status, icon, details;
        private readonly Label level, prestige, nick, xp, progress, statusLabel, statusValue, iconText, coins, streak, points, stripes;
        private readonly Box tagRow;
        private readonly List<(Box Box, Label Label)> tags = new();

        private float anchor = float.NaN, from, target, current = -1;
        private int shownLevel;
        private double animationStart;
        private Color accent;
        private bool? compact;

        public HudView(DisplayElement canvas)
        {
            root = Dk.Layer(canvas);
            root.Show(false);

            tagRow = Dk.Box(root.E, true);
            tagRow.Raw.Spacing.MarginBottom = 6;

            for (int i = 0; i < MaxTags; i++)
            {
                Box chip = Dk.Box(tagRow.E);
                Dk.Padding(chip.Raw, 3, 9);
                chip.Raw.Spacing.MarginLeft = 3;
                chip.Raw.Spacing.MarginRight = 3;
                chip.Raw.Background.Color = Dk.PanelSoft;
                Dk.Border(chip.Raw, 1, Dk.Line, 2);
                Label text = Dk.Label(chip.E, "", FontType.RobotoMonoMedium, 13, Dk.Text);
                text.Raw.Text.LetterSpacing = 1f;
                chip.Show(false);
                tags.Add((chip, text));
            }

            panel = Dk.Box(root.E, true);
            panel.Raw.Align.AlignItems = Align.Center;
            panel.Raw.Background.Color = Dk.Panel;
            Dk.Border(panel.Raw, 1, Dk.Line, 3);
            panel.Raw.Spacing.PaddingTop = 11;
            panel.Raw.Spacing.PaddingBottom = 11;
            panel.Raw.Spacing.PaddingLeft = 12;
            panel.Raw.Spacing.PaddingRight = 18;

            accentLine = Dk.Box(panel.E);
            Dk.Place(accentLine.Raw, -1, -1, 150, 3);

            Box badge = Dk.Box(panel.E);
            Dk.Size(badge.Raw, 62, 62);
            diamond = Dk.Box(badge.E);
            Dk.Place(diamond.Raw, 13, 13, 36, 36);
            diamond.Raw.Background.Color = Dk.Core;
            diamond.Raw.Border.Width = 2;
            diamond.Raw.Border.Radius = 3;
            Dk.Rotate(diamond.Raw, 45);
            level = Dk.Label(badge.E, "", FontType.RobotoBold, 19, Color.white, TextAnchor.MiddleCenter);
            Dk.Place(level.Raw, 0, 0, 62, 62);

            Box middle = Dk.Box(panel.E);
            middle.Raw.Flex.Grow = 1;
            middle.Raw.Spacing.MarginLeft = 14;

            Box top = Dk.Box(middle.E, true);
            top.Raw.Align.AlignItems = Align.FlexEnd;
            prestige = Dk.Label(top.E, "", FontType.RobotoMonoBold, 14, Color.white);
            prestige.Raw.Spacing.MarginRight = 12;
            nick = Dk.Label(top.E, "", FontType.RobotoBold, 19, Dk.Text);
            nick.Raw.Text.Overflow = TextOverflow.Ellipsis;
            nick.Raw.Size.MaxWidth = 300;
            Dk.Spacer(top.E);
            xp = Dk.Label(top.E, "", FontType.RobotoMonoRegular, 14, Dk.Dim);

            Box track = Dk.Box(middle.E);
            track.Raw.Size.Height = 5;
            track.Raw.Background.Color = Dk.Track;
            track.Raw.Spacing.MarginTop = 8;
            track.Raw.Spacing.MarginBottom = 8;
            fill = Dk.Box(track.E);
            fill.Raw.Position.Position = UiPosition.Absolute;
            fill.Raw.Position.Left = 0;
            fill.Raw.Position.Top = 0;
            fill.Raw.Position.Bottom = 0;
            fill.WidthPercent(0);

            details = Dk.Box(middle.E, true);
            progress = Dk.Label(details.E, "", FontType.RobotoMonoMedium, 13, Dk.Dim);
            progress.Raw.Text.LetterSpacing = 1f;

            Box separator = Dk.Box(panel.E);
            Dk.Size(separator.Raw, 1, 54);
            separator.Raw.Background.Color = Dk.Line;
            separator.Raw.Spacing.MarginLeft = 18;
            separator.Raw.Spacing.MarginRight = 16;

            right = Dk.Box(panel.E);
            right.Raw.Size.Width = 232;

            Box upper = Dk.Box(right.E, true);
            upper.Raw.Align.AlignItems = Align.Center;
            status = Dk.Box(upper.E, true);
            status.Raw.Align.AlignItems = Align.Center;
            icon = Dk.Box(status.E);
            Dk.Size(icon.Raw, 30, 30);
            icon.Raw.Border.Width = 2;
            icon.Raw.Border.Radius = 15;
            icon.Raw.Align.AlignItems = Align.Center;
            icon.Raw.Align.JustifyContent = Justify.Center;
            iconText = Dk.Label(icon.E, "", FontType.RobotoBold, 14, Color.white, TextAnchor.MiddleCenter);
            Box statusText = Dk.Box(status.E);
            statusText.Raw.Spacing.MarginLeft = 9;
            statusLabel = Dk.Label(statusText.E, "", FontType.RobotoMonoMedium, 10, Dk.Dim);
            statusLabel.Raw.Text.LetterSpacing = 1f;
            statusValue = Dk.Label(statusText.E, "", FontType.RobotoBold, 17, Color.white);
            Dk.Spacer(upper.E);
            coins = Dk.Label(upper.E, "", FontType.RobotoBold, 18, Dk.Gold, TextAnchor.MiddleRight);

            Box lower = Dk.Box(right.E, true);
            lower.Raw.Align.AlignItems = Align.Center;
            lower.Raw.Spacing.MarginTop = 7;
            streak = Dk.Label(lower.E, "", FontType.RobotoMonoMedium, 13, Dk.Text);
            streak.Raw.Text.LetterSpacing = 1f;
            Dk.Spacer(lower.E);
            points = Dk.Label(lower.E, "", FontType.RobotoMonoBold, 13, Color.white);
            stripes = Dk.Label(lower.E, "///", FontType.RobotoMonoBold, 13, Color.white);
            stripes.Raw.Spacing.MarginLeft = 6;
        }

        public void Hide() => root.Show(false);

        public void Apply(HudState s, double now)
        {
            root.Show(true);
            Place(s.Anchor);

            if (accent != s.Accent)
            {
                accent = s.Accent;
                accentLine.Background(accent);
                diamond.BorderColor(accent);
                fill.Background(accent);
                icon.BorderColor(accent);
            }

            prestige.Color(accent);
            statusValue.Color(accent);
            iconText.Color(accent);
            points.Color(accent);
            stripes.Color(accent);

            if (compact != s.Compact)
            {
                compact = s.Compact;
                panel.Raw.Size.Width = s.Compact ? 600 : 820;
            }

            level.Set(s.Level.ToString());
            prestige.Set(s.Prestige > 0 ? "P" + s.Prestige : "");
            prestige.Show(s.Prestige > 0);
            nick.Set(s.Nick);
            xp.Set(!s.ShowXp ? "" : s.Max ? "MAX" : $"{Dk.Number(s.Xp)} / {Dk.Number(s.Required)} XP");
            xp.Show(s.ShowXp && !s.Compact);

            float goal = !s.ShowXp ? 0 : s.Max ? 100 : s.Required <= 0 ? 0 : Mathf.Clamp01((float)s.Xp / s.Required) * 100;
            fill.Show(s.ShowXp);

            if (current < 0 || !s.Animate)
            {
                current = from = target = goal;
            }
            else if (!Mathf.Approximately(goal, target) || s.Level != shownLevel)
            {
                from = s.Level == shownLevel ? current : 0;
                target = goal;
                animationStart = now;
            }

            shownLevel = s.Level;

            if (Mathf.Approximately(current, target))
                fill.WidthPercent(current);
            progress.Set(s.Progress ?? "");
            details.Show(!s.Compact && !string.IsNullOrEmpty(s.Progress));

            bool hasStatus = !string.IsNullOrEmpty(s.StatusValue);
            status.Show(hasStatus);

            if (hasStatus)
            {
                statusLabel.Set(s.StatusLabel);
                statusValue.Set(s.StatusValue);
                iconText.Set(s.StatusIcon);
            }

            coins.Set(s.Coins.HasValue ? $"{Dk.Number(s.Coins.Value)} zC" : "");
            coins.Show(s.Coins.HasValue);

            streak.Set(s.Streak > 1 ? $"SERIA  x{s.Streak}" : "");
            points.Set(s.FreePoints > 0 ? $"+{s.FreePoints} PKT" : "");
            stripes.Show(s.FreePoints > 0);
            right.Show(hasStatus || s.Coins.HasValue || (!s.Compact && (s.Streak > 1 || s.FreePoints > 0)));

            int shown = s.Compact ? 0 : Mathf.Min(MaxTags, s.Tags.Count);

            for (int i = 0; i < MaxTags; i++)
            {
                tags[i].Box.Show(i < shown);

                if (i < shown)
                    tags[i].Label.Set(s.Tags[i]);
            }

            tagRow.Show(shown > 0);
        }

        /// <summary>Płynne napełnianie paska XP, liczone na serwerze co klatkę pętli świata.</summary>
        public void Tick(double now)
        {
            if (!root.Visible || Mathf.Approximately(current, target))
                return;

            float t = Mathf.Clamp01((float)((now - animationStart) / AnimationTime));
            current = Mathf.Lerp(from, target, 1 - (1 - t) * (1 - t));

            if (t >= 1)
                current = target;

            fill.WidthPercent(current);
        }

        /// <summary>Dawne pozycje hintów (0 dół, 1000 góra) przeliczone na odległość od krawędzi ekranu.</summary>
        private void Place(float value)
        {
            if (Mathf.Approximately(anchor, value))
                return;

            anchor = value;
            bool top = value > 500;
            root.Raw.Position.Top = top ? Length.Percent(Mathf.Clamp((1000 - value) / 10f, 1, 45)) : StyleKeyword.Auto;
            root.Raw.Position.Bottom = top ? StyleKeyword.Auto : Length.Percent(Mathf.Clamp(value / 10f, 1, 45));
        }
    }
}

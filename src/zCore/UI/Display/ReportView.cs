using System.Collections.Generic;
using DisplayKit.Elements;
using DisplayKit.Enums;
using UnityEngine;
using UnityEngine.UIElements;
using UiPosition = UnityEngine.UIElements.Position;

namespace zCore.Display
{
    /// <summary>Wynik rundy jednego gracza dla raportu na koniec rundy.</summary>
    internal sealed class ReportData
    {
        public bool Won, Mvp, Honor;
        public Color Accent;
        public string Nick, Title, Specialty, Duration;
        public int Level, Prestige;
        public long Xp, Coins, Spent;
        public int Kills, Best, Hacks, Escapes, Assists, Escorts, Missions;
        public float Healed;
        public int DailyDone, DailyTotal, WeeklyDone, WeeklyTotal;
    }

    /// <summary>
    /// Pełnoekranowy raport rundy z makiety: nagłówek, wynik, trzy karty, tabela statystyk,
    /// paski misji i wyróżnienie z emblematem po prawej. Powstaje dopiero przy pierwszym raporcie.
    /// </summary>
    internal sealed class ReportView
    {
        private const int Segments = 10;

        private readonly Box root;
        private readonly Label sector, headline, nick, info, xp, earned, spent, award, awardTitle, awardText, honor, honorHint, footerRight;
        private readonly Box xpCard, earnedCard;
        private readonly Box xpMark, earnedMark;
        private readonly Dictionary<string, Label> stats = new();
        private readonly (Label Count, List<Box> Parts, Box Row) daily, weekly;
        private readonly Emblem emblem;
        private double start, until;

        public ReportView(DisplayElement canvas)
        {
            root = Dk.Box(canvas);
            Dk.Fill(root.Raw);
            root.Raw.Background.Color = Dk.Hex("#071326", .98f);
            root.Raw.Spacing.PaddingTop = Length.Percent(7);
            root.Raw.Spacing.PaddingBottom = Length.Percent(5);
            root.Raw.Spacing.PaddingLeft = Length.Percent(10);
            root.Raw.Spacing.PaddingRight = Length.Percent(10);

            Box header = Dk.Box(root.E, true);
            header.Raw.Align.AlignItems = Align.Center;
            header.Raw.Spacing.PaddingBottom = 22;
            header.Raw.Border.BottomWidth = 1;
            header.Raw.Border.BottomColor = Dk.Line;
            Label slashes = Mono(header.E, "///", 17, Color.white);
            slashes.Raw.Spacing.MarginRight = 26;
            Mono(header.E, "zCORE", 17, Dk.Text).Raw.Spacing.MarginRight = 30;
            Mono(header.E, "/", 17, Dk.Dim).Raw.Spacing.MarginRight = 30;
            Mono(header.E, "RAPORT RUNDY", 17, Dk.Text);
            Dk.Spacer(header.E);
            sector = Mono(header.E, "", 17, Dk.Text);
            Accented.Add(slashes);

            Box body = Dk.Box(root.E, true);
            body.Raw.Flex.Grow = 1;
            body.Raw.Spacing.MarginTop = 30;

            Box left = Dk.Box(body.E);
            left.Raw.Size.Width = Length.Percent(51);

            headline = Dk.Label(left.E, "", FontType.RobotoBold, 96, Color.white);
            headline.Raw.Text.LetterSpacing = 1f;

            Box who = Dk.Box(left.E, true);
            who.Raw.Align.AlignItems = Align.Center;
            who.Raw.Spacing.MarginTop = 34;
            nick = Dk.Label(who.E, "", FontType.RobotoBold, 30, Color.white);
            nick.Raw.Spacing.MarginRight = 40;
            info = Mono(who.E, "", 20, Dk.Text);
            Accented.Add(nick);

            Box cards = Dk.Box(left.E, true);
            cards.Raw.Spacing.MarginTop = 42;
            cards.Raw.Spacing.MarginBottom = 16;
            xp = Card(cards.E, "DOSWIADCZENIE", out xpCard, out xpMark);
            earned = Card(cards.E, "ZDOBYTO", out earnedCard, out earnedMark);
            spent = Card(cards.E, "WYDANO", out _, out Box spentMark);
            spentMark.Background(Color.white);
            earned.Color(Dk.Gold);
            earnedMark.Background(Dk.Gold);
            Accented.Add(xp);

            Box table = Dk.Box(left.E, true);
            Box first = Column(table.E);
            first.Raw.Spacing.MarginRight = 40;
            Box second = Column(table.E);
            Row(first.E, "kills", "Zabojstwa");
            Row(first.E, "best", "Najlepsza seria");
            Row(first.E, "hacks", "Hakowania");
            Row(first.E, "escapes", "Ucieczki");
            Row(second.E, "assists", "Asysty");
            Row(second.E, "healed", "Leczenie");
            Row(second.E, "escorts", "Eskorty");
            Row(second.E, "missions", "Ukonczone misje");

            Box goals = Dk.Box(left.E, true);
            goals.Raw.Spacing.MarginTop = 26;
            daily = Missions(goals.E, "Misje dzienne");
            daily.Row.Raw.Spacing.MarginRight = 40;
            weekly = Missions(goals.E, "Misje tygodniowe");

            Box right = Dk.Box(body.E);
            right.Raw.Flex.Grow = 1;
            right.Raw.Align.AlignItems = Align.Center;
            right.Raw.Align.JustifyContent = Justify.Center;
            emblem = new Emblem(right.E, .92f);
            award = Dk.Divider(right.E, "", 220, Dk.Gold, 16);
            awardTitle = Dk.Label(right.E, "", FontType.RobotoBold, 78, Color.white, TextAnchor.MiddleCenter);
            awardTitle.Raw.Spacing.MarginTop = 14;
            awardText = Dk.Label(right.E, "", FontType.RobotoMedium, 23, Dk.Gold, TextAnchor.MiddleCenter);
            awardText.Raw.Spacing.MarginTop = 14;

            Box footer = Dk.Box(root.E, true);
            footer.Raw.Align.AlignItems = Align.Center;
            footer.Raw.Spacing.PaddingTop = 22;
            footer.Raw.Border.TopWidth = 1;
            footer.Raw.Border.TopColor = Dk.Line;
            honor = Mono(footer.E, ".honor [ID] [1-5]", 17, Color.white);
            honor.Raw.Spacing.MarginRight = 90;
            honorHint = Dk.Label(footer.E, "Wyroznij gracza", FontType.RobotoMedium, 17, Dk.Text);
            Dk.Spacer(footer.E);
            footerRight = Mono(footer.E, "", 17, Dk.Text);
            Accented.Add(honor);

            root.Show(false);
        }

        /// <summary>Teksty w kolorze akcentu gracza.</summary>
        private List<Label> Accented { get; } = new();

        public bool Visible => root.Visible;

        public void Show(double now, ReportData d, float seconds)
        {
            start = now;
            until = now + seconds;

            foreach (Label label in Accented)
                label.Color(d.Accent);

            xpMark.Background(d.Accent);
            sector.Set(string.IsNullOrEmpty(d.Specialty) ? "" : d.Specialty.ToUpperInvariant());
            headline.Set(d.Won ? "ZWYCIESTWO" : "KONIEC RUNDY");
            nick.Set(d.Nick);

            string level = d.Prestige > 0 ? $"P{d.Prestige}   /   LVL {d.Level}" : $"LVL {d.Level}";
            info.Set(string.IsNullOrEmpty(d.Title) ? level : $"{level}   /   {d.Title}");

            xp.Set($"+{Dk.Number(d.Xp)} XP");
            earned.Set($"+{Dk.Number(d.Coins)} zC");
            spent.Set($"{Dk.Number(d.Spent)} zC");

            stats["kills"].Set(d.Kills.ToString());
            stats["best"].Set(d.Best.ToString());
            stats["hacks"].Set(d.Hacks.ToString());
            stats["escapes"].Set(d.Escapes.ToString());
            stats["assists"].Set(d.Assists.ToString());
            stats["healed"].Set($"{d.Healed:0} HP");
            stats["escorts"].Set(d.Escorts.ToString());
            stats["missions"].Set(d.Missions.ToString());

            Fill(daily, d.DailyDone, d.DailyTotal, d.Accent);
            Fill(weekly, d.WeeklyDone, d.WeeklyTotal, d.Accent);

            if (d.Mvp)
            {
                emblem.ShowCross();
                award.Set("WYROZNIENIE");
                awardTitle.Set("MVP WSPARCIA");
                awardText.Set($"{d.Assists} asyst   /   {d.Healed:0} HP leczenia   /   {d.Escorts} {(d.Escorts == 1 ? "eskorta" : "eskorty")}");
            }
            else
            {
                emblem.ShowNumber(d.Level.ToString());
                award.Set("POSTEP");
                awardTitle.Set($"LVL {d.Level}");
                awardText.Set(d.Prestige > 0 ? $"Prestiz {Dk.Roman(d.Prestige)}   /   +{Dk.Number(d.Xp)} XP w tej rundzie" : $"+{Dk.Number(d.Xp)} XP w tej rundzie");
            }

            honor.Show(d.Honor);
            honorHint.Show(d.Honor);
            footerRight.Set(string.IsNullOrEmpty(d.Duration) ? "zCORE" : $"zCORE   /   {d.Duration}");

            root.Opacity(1);
            root.Show(true);
        }

        public void Clear() => root.Show(false);

        public void Tick(double now)
        {
            if (!root.Visible)
                return;

            if (now >= until)
                root.Show(false);
            else
                root.Opacity(Mathf.Clamp01((float)((until - now) / .3)));
        }

        private static Label Mono(DisplayElement parent, string text, float size, Color color)
        {
            Label label = Dk.Label(parent, text, FontType.RobotoMonoMedium, size, color);
            label.Raw.Text.LetterSpacing = 1.5f;
            return label;
        }

        private static Label Card(DisplayElement parent, string title, out Box card, out Box mark)
        {
            card = Dk.Box(parent);
            card.Raw.Flex.Grow = 1;
            card.Raw.Flex.Basis = 0;
            card.Raw.Spacing.MarginRight = 20;
            card.Raw.Background.Color = Dk.Hex("#111C26");
            Dk.Border(card.Raw, 1, Dk.Line, 3);
            Dk.Padding(card.Raw, 24, 24);

            mark = Dk.Box(card.E);
            Dk.Place(mark.Raw, 22, -1, 72, 3);

            Mono(card.E, title, 14, Dk.Text);
            Label value = Dk.Label(card.E, "", FontType.RobotoBold, 42, Color.white);
            value.Raw.Spacing.MarginTop = 10;
            return value;
        }

        private static Box Column(DisplayElement parent)
        {
            Box column = Dk.Box(parent);
            column.Raw.Flex.Grow = 1;
            column.Raw.Flex.Basis = 0;
            return column;
        }

        private void Row(DisplayElement parent, string key, string name)
        {
            Box row = Dk.Box(parent, true);
            row.Raw.Align.AlignItems = Align.Center;
            Dk.Padding(row.Raw, 17, 0);
            row.Raw.Border.BottomWidth = 1;
            row.Raw.Border.BottomColor = Dk.Line;
            Dk.Label(row.E, name, FontType.RobotoRegular, 19, Dk.Text);
            Dk.Spacer(row.E);
            stats[key] = Dk.Label(row.E, "0", FontType.RobotoMonoBold, 19, Color.white, TextAnchor.MiddleRight);
        }

        private static (Label, List<Box>, Box) Missions(DisplayElement parent, string name)
        {
            Box block = Column(parent);
            Box top = Dk.Box(block.E, true);
            top.Raw.Align.AlignItems = Align.Center;
            Dk.Label(top.E, name, FontType.RobotoBold, 19, Color.white);
            Dk.Spacer(top.E);
            Label count = Mono(top.E, "", 17, Color.white);

            Box bar = Dk.Box(block.E, true);
            bar.Raw.Size.Height = 6;
            bar.Raw.Spacing.MarginTop = 14;
            List<Box> parts = new();

            for (int i = 0; i < Segments; i++)
            {
                Box part = Dk.Box(bar.E);
                part.Raw.Flex.Grow = 1;
                part.Raw.Spacing.MarginRight = 4;
                part.Background(Dk.Track);
                parts.Add(part);
            }

            return (count, parts, block);
        }

        private static void Fill((Label Count, List<Box> Parts, Box Row) goal, int done, int total, Color accent)
        {
            goal.Row.Show(total > 0);
            goal.Count.Set($"{done}  /  {total}", accent);

            for (int i = 0; i < goal.Parts.Count; i++)
            {
                goal.Parts[i].Show(i < total);
                goal.Parts[i].Background(i < done ? accent : Dk.Hex("#3A4652"));
            }
        }
    }

}

using System.Collections.Generic;
using DisplayKit.Elements;
using DisplayKit.Enums;
using UnityEngine;
using UnityEngine.UIElements;

namespace zCore.Display
{
    /// <summary>
    /// Stała liczba miejsc na krótkie wpisy. Nowy wpis zajmuje wolne miejsce, a gdy go brak,
    /// zastępuje ten, który zniknąłby najwcześniej. Elementy powstają raz i są tylko ukrywane.
    /// </summary>
    internal abstract class Slots<T> where T : Slots<T>.Slot
    {
        protected readonly List<T> Items = new();

        public void Tick(double now)
        {
            foreach (T item in Items)
            {
                if (!item.Root.Visible)
                    continue;

                if (now >= item.Until)
                    item.Root.Show(false);
                else
                    item.Root.Animate(now, item.Start, item.Until, Slide, sideways: Sideways);
            }
        }

        public void Clear()
        {
            foreach (T item in Items)
            {
                item.Until = 0;
                item.Root.Show(false);
            }
        }

        protected virtual float Slide => 10f;

        protected virtual bool Sideways => false;

        protected T Take(double now, float duration)
        {
            T chosen = null;

            foreach (T item in Items)
            {
                if (!item.Root.Visible || now >= item.Until)
                {
                    chosen = item;
                    break;
                }

                if (chosen == null || item.Until < chosen.Until)
                    chosen = item;
            }

            chosen.Start = now;
            chosen.Until = now + duration;
            chosen.Root.Opacity(0);
            chosen.Root.Show(true);
            return chosen;
        }

        internal abstract class Slot
        {
            public Box Root;
            public double Start, Until;
        }
    }

    /// <summary>
    /// Powiadomienia w prawym górnym rogu, najwyżej trzy naraz: karta z ikoną w kolorze, tytułem i paskiem czasu,
    /// wsuwana z prawej. Ogłoszenia dla całego serwera idą osobno, na środku u góry.
    /// </summary>
    internal sealed class ToastStack : Slots<ToastStack.Toast>
    {
        private readonly Box announcement, announceLine;
        private readonly Label announceTitle, announceBody;
        private double announceStart, announceUntil;

        public ToastStack(DisplayElement canvas)
        {
            Box center = Dk.Layer(canvas);
            center.Raw.Position.Top = Length.Percent(5f);
            announcement = Dk.Box(center.E);
            announcement.Raw.Size.Width = 640;
            announcement.Raw.Align.AlignItems = Align.Center;
            announcement.Raw.Background.Color = Dk.Hex("#0A1016", .9f);
            Dk.Border(announcement.Raw, 1, Dk.Fade(Dk.Gold, .35f), 12);
            Dk.Padding(announcement.Raw, 14, 28);
            announceLine = Dk.Box(announcement.E);
            Dk.Size(announceLine.Raw, 120, 3);
            announceLine.Raw.Border.Radius = 2;
            announceLine.Raw.Spacing.MarginBottom = 10;
            announceTitle = Dk.Label(announcement.E, "", FontType.RobotoBold, 20, Dk.Gold, TextAnchor.MiddleCenter);
            announceTitle.Raw.Text.LetterSpacing = 5f;
            announceBody = Dk.Label(announcement.E, "", FontType.RobotoMedium, 16, Dk.Text, TextAnchor.MiddleCenter);
            announceBody.Raw.Text.Wrap = WhiteSpace.Normal;
            announceBody.Raw.Spacing.MarginTop = 6;
            announcement.Show(false);

            Box corner = Dk.Box(canvas);
            corner.Raw.Position.Position = UnityEngine.UIElements.Position.Absolute;
            corner.Raw.Position.Top = Length.Percent(3.5f);
            corner.Raw.Position.Right = Length.Percent(1.6f);
            corner.Raw.Align.AlignItems = Align.FlexEnd;
            for (int i = 0; i < 3; i++)
                Items.Add(new Toast(corner.E));
        }

        protected override float Slide => 40f;

        protected override bool Sideways => true;

        public void Show(double now, Color color, string title, string body, float duration)
        {
            Toast toast = Take(now, duration);
            toast.Icon.BorderColor(color);
            toast.Icon.Background(Dk.Fade(color, .12f));
            toast.Glyph.Set(string.IsNullOrEmpty(title) ? "!" : Dk.Clean(title).Substring(0, 1).ToUpperInvariant(), color);
            toast.Bar.Background(color);
            toast.Bar.WidthPercent(100);
            toast.Title.Set(title, color);
            toast.Body.Set(body);
            toast.Body.Show(!string.IsNullOrEmpty(body));
        }

        public void Announce(double now, Color color, string title, string body, float duration)
        {
            announceStart = now;
            announceUntil = now + duration;
            announcement.BorderColor(Dk.Fade(color, .35f));
            announceLine.Background(color);
            announceTitle.Set(title, color);
            announceBody.Set(body);
            announceBody.Show(!string.IsNullOrEmpty(body));
            announcement.Opacity(0);
            announcement.Show(true);
        }

        public new void Tick(double now)
        {
            base.Tick(now);
            // Pasek czasu w krokach co 5%: około 20 zmian na powiadomienie zamiast jednej na klatkę.
            foreach (var t in Items)
                if (t.Root.Visible)
                    t.Bar.WidthPercent(Mathf.Round((float)((t.Until - now) / (t.Until - t.Start)) * 20) * 5);

            if (!announcement.Visible) return;
            if (now >= announceUntil) announcement.Show(false);
            else announcement.Animate(now, announceStart, announceUntil, 14f, .35, .5);
        }

        public new void Clear()
        {
            base.Clear();
            announcement.Show(false);
        }

        internal sealed class Toast : Slot
        {
            public readonly Box Icon, Bar;
            public readonly Label Glyph, Title, Body;

            public Toast(DisplayElement parent)
            {
                Root = Dk.Box(parent, true);
                Root.Raw.Size.Width = 400;
                Root.Raw.Align.AlignItems = Align.Center;
                Root.Raw.Background.Color = Dk.Hex("#0A121A", .9f);
                Dk.Border(Root.Raw, 1, Dk.Fade(Dk.Line, .9f), 10);
                Dk.Padding(Root.Raw, 11, 14);
                Root.Raw.Spacing.MarginBottom = 8;

                Icon = Dk.Box(Root.E);
                Dk.Size(Icon.Raw, 32, 32);
                Icon.Raw.Border.Width = 2;
                Icon.Raw.Border.Radius = 16;
                Icon.Raw.Align.AlignItems = Align.Center;
                Icon.Raw.Align.JustifyContent = Justify.Center;
                Glyph = Dk.Label(Icon.E, "", FontType.RobotoBold, 14, Color.white, TextAnchor.MiddleCenter);

                Box content = Dk.Box(Root.E);
                content.Raw.Flex.Grow = 1;
                content.Raw.Flex.Shrink = 1;
                content.Raw.Spacing.MarginLeft = 12;
                Title = Dk.Label(content.E, "", FontType.RobotoMonoBold, 12, Color.white);
                Title.Raw.Text.LetterSpacing = 2f;
                Body = Dk.Label(content.E, "", FontType.RobotoMedium, 15, Dk.Text);
                Body.Raw.Text.Wrap = WhiteSpace.Normal;
                Body.Raw.Spacing.MarginTop = 3;

                Bar = Dk.Box(Root.E);
                Bar.Raw.Position.Position = UnityEngine.UIElements.Position.Absolute;
                Bar.Raw.Position.Left = 10;
                Bar.Raw.Position.Bottom = 0;
                Bar.Raw.Size.Height = 2;
                Bar.Raw.Border.Radius = 1;
                Root.Show(false);
            }
        }
    }

    /// <summary>Krótkie wpisy po prawej stronie, np. zdobyte XP. Najwyżej cztery naraz, wsuwane z prawej.</summary>
    internal sealed class FeedStack : Slots<FeedStack.Entry>
    {
        public FeedStack(DisplayElement canvas)
        {
            Box layer = Dk.Box(canvas);
            layer.Raw.Position.Position = UnityEngine.UIElements.Position.Absolute;
            layer.Raw.Position.Right = Length.Percent(1.6f);
            layer.Raw.Position.Top = Length.Percent(44);
            layer.Raw.Align.AlignItems = Align.FlexEnd;

            for (int i = 0; i < 4; i++)
                Items.Add(new Entry(layer.E));
        }

        protected override float Slide => 24f;

        protected override bool Sideways => true;

        public void Show(double now, Color color, string value, string description)
        {
            Entry entry = Take(now, 4f);
            entry.Dot.Background(color);
            entry.Value.Set(value, color);
            entry.Description.Set(description);
        }

        internal sealed class Entry : Slot
        {
            public readonly Box Dot;
            public readonly Label Value, Description;

            public Entry(DisplayElement parent)
            {
                Root = Dk.Box(parent, true);
                Root.Raw.Align.AlignItems = Align.Center;
                Root.Raw.Background.Color = Dk.Hex("#0A121A", .78f);
                Dk.Border(Root.Raw, 1, Dk.Fade(Dk.Line, .7f), 12);
                Dk.Padding(Root.Raw, 4, 12);
                Root.Raw.Spacing.MarginBottom = 5;
                Description = Dk.Label(Root.E, "", FontType.RobotoMedium, 13, Dk.Dim);
                Value = Dk.Label(Root.E, "", FontType.RobotoBold, 16, Color.white);
                Value.Raw.Spacing.MarginLeft = 9;
                Dot = Dk.Box(Root.E);
                Dk.Size(Dot.Raw, 6, 6);
                Dot.Raw.Border.Radius = 3;
                Dot.Raw.Spacing.MarginLeft = 9;
                Root.Show(false);
            }
        }
    }
}

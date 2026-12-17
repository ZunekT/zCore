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
                    item.Root.Animate(now, item.Start, item.Until, Slide);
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

    /// <summary>Powiadomienia u góry ekranu, najwyżej trzy naraz. Nad nimi ogłoszenia dla całego serwera.</summary>
    internal sealed class ToastStack : Slots<ToastStack.Toast>
    {
        private readonly Box announcement;
        private readonly Label announceTitle, announceBody;
        private double announceStart, announceUntil;

        public ToastStack(DisplayElement canvas)
        {
            Box layer = Dk.Layer(canvas);
            layer.Raw.Position.Top = Length.Percent(4.5f);

            announcement = Dk.Box(layer.E);
            announcement.Raw.Size.Width = 720;
            announcement.Raw.Align.AlignItems = Align.Center;
            announcement.Raw.Background.Color = Dk.Panel;
            Dk.Border(announcement.Raw, 1, Dk.Fade(Dk.Gold, .45f), 3);
            announcement.Raw.Border.TopWidth = 3;
            announcement.Raw.Border.TopColor = Dk.Gold;
            Dk.Padding(announcement.Raw, 12, 24);
            announcement.Raw.Spacing.MarginBottom = 10;
            announceTitle = Dk.Label(announcement.E, "", FontType.RobotoBold, 22, Dk.Gold, TextAnchor.MiddleCenter);
            announceTitle.Raw.Text.LetterSpacing = 2f;
            announceBody = Dk.Label(announcement.E, "", FontType.RobotoMedium, 18, Dk.Text, TextAnchor.MiddleCenter);
            announceBody.Raw.Text.Wrap = WhiteSpace.Normal;
            announceBody.Raw.Spacing.MarginTop = 4;
            announcement.Show(false);

            for (int i = 0; i < 3; i++)
                Items.Add(new Toast(layer.E));
        }

        public void Show(double now, Color color, string title, string body, float duration)
        {
            Toast toast = Take(now, duration);
            toast.Stripe.Background(color);
            toast.Title.Set(title, color);
            toast.Body.Set(body);
            toast.Body.Show(!string.IsNullOrEmpty(body));
        }

        public void Announce(double now, Color color, string title, string body, float duration)
        {
            announceStart = now;
            announceUntil = now + duration;
            announcement.BorderColor(Dk.Fade(color, .45f));
            announcement.Raw.Border.TopColor = color;
            announceTitle.Set(title, color);
            announceBody.Set(body);
            announceBody.Show(!string.IsNullOrEmpty(body));
            announcement.Opacity(0);
            announcement.Show(true);
        }

        public new void Tick(double now)
        {
            base.Tick(now);

            if (!announcement.Visible)
                return;

            if (now >= announceUntil)
                announcement.Show(false);
            else
                announcement.Animate(now, announceStart, announceUntil, 14f, .35, .5);
        }

        public new void Clear()
        {
            base.Clear();
            announcement.Show(false);
        }

        internal sealed class Toast : Slot
        {
            public readonly Box Stripe;
            public readonly Label Title, Body;

            public Toast(DisplayElement parent)
            {
                Root = Dk.Box(parent, true);
                Root.Raw.Size.Width = 560;
                Root.Raw.Background.Color = Dk.Panel;
                Dk.Border(Root.Raw, 1, Dk.Line, 3);
                Root.Raw.Spacing.MarginBottom = 8;

                Stripe = Dk.Box(Root.E);
                Stripe.Raw.Size.Width = 4;

                Box content = Dk.Box(Root.E);
                content.Raw.Flex.Grow = 1;
                content.Raw.Flex.Shrink = 1;
                Dk.Padding(content.Raw, 10, 16);
                Title = Dk.Label(content.E, "", FontType.RobotoBold, 19, Color.white);
                Title.Raw.Text.LetterSpacing = 1.5f;
                Body = Dk.Label(content.E, "", FontType.RobotoRegular, 17, Dk.Text);
                Body.Raw.Text.Wrap = WhiteSpace.Normal;
                Body.Raw.Spacing.MarginTop = 3;
                Root.Show(false);
            }
        }
    }

    /// <summary>Krótkie wpisy po prawej stronie, np. zdobyte XP. Najwyżej cztery naraz.</summary>
    internal sealed class FeedStack : Slots<FeedStack.Entry>
    {
        public FeedStack(DisplayElement canvas)
        {
            Box layer = Dk.Box(canvas);
            layer.Raw.Position.Position = UnityEngine.UIElements.Position.Absolute;
            layer.Raw.Position.Right = Length.Percent(2.5f);
            layer.Raw.Position.Top = Length.Percent(42);
            layer.Raw.Align.AlignItems = Align.FlexEnd;

            for (int i = 0; i < 4; i++)
                Items.Add(new Entry(layer.E));
        }

        protected override float Slide => 6f;

        public void Show(double now, Color color, string value, string description)
        {
            Entry entry = Take(now, 4f);
            entry.Root.BorderColor(color);
            entry.Value.Set(value, color);
            entry.Description.Set(description);
        }

        internal sealed class Entry : Slot
        {
            public readonly Label Value, Description;

            public Entry(DisplayElement parent)
            {
                Root = Dk.Box(parent, true);
                Root.Raw.Align.AlignItems = Align.Center;
                Root.Raw.Background.Color = Dk.PanelSoft;
                Root.Raw.Border.RightWidth = 3;
                Dk.Padding(Root.Raw, 5, 12);
                Root.Raw.Spacing.MarginBottom = 5;
                Value = Dk.Label(Root.E, "", FontType.RobotoBold, 20, Color.white);
                Description = Dk.Label(Root.E, "", FontType.RobotoMedium, 16, Dk.Dim);
                Description.Raw.Spacing.MarginLeft = 10;
                Root.Show(false);
            }
        }
    }
}

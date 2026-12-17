using DisplayKit.Elements;
using DisplayKit.Interfaces;
using UnityEngine;
using UnityEngine.UIElements;

namespace zCore.Display
{
    /// <summary>
    /// Element ekranu z pamięcią ostatnio wysłanych wartości. DisplayKit wysyła każde przypisanie,
    /// nawet takie samo jak poprzednie, więc zmieniamy właściwość tylko wtedy, gdy wartość jest inna.
    /// </summary>
    internal abstract class Node
    {
        private bool? shown;
        private float opacity = 1, moveX, moveY, scale = 1;
        private Color? background, border;
        private float? width, left;

        protected Node(IDisplayElement raw) => Raw = raw;

        public IDisplayElement Raw { get; }

        public bool Visible => shown != false;

        public void Show(bool visible)
        {
            if (shown == visible)
                return;

            shown = visible;
            Raw.Display.Display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Opacity(float value)
        {
            value = Mathf.Round(Mathf.Clamp01(value) * 40) / 40;

            if (Mathf.Approximately(opacity, value))
                return;

            opacity = value;
            Raw.Display.Opacity = value;
        }

        public void Move(float x, float y)
        {
            x = Mathf.Round(x);
            y = Mathf.Round(y);

            if (Mathf.Approximately(moveX, x) && Mathf.Approximately(moveY, y))
                return;

            moveX = x;
            moveY = y;
            Raw.Transform.Translate = new Translate(x, y);
        }

        public void Scale(float value)
        {
            value = Mathf.Round(value * 100) / 100;

            if (Mathf.Approximately(scale, value))
                return;

            scale = value;
            Raw.Transform.Scale = new Scale(new Vector3(value, value, 1));
        }

        public void Background(Color color)
        {
            if (background == color)
                return;

            background = color;
            Raw.Background.Color = color;
        }

        public void BorderColor(Color color)
        {
            if (border == color)
                return;

            border = color;
            Raw.Border.Color = color;
        }

        /// <summary>Szerokość w procentach rodzica, zaokrąglona do 0,2%, żeby animacja nie zalewała sieci.</summary>
        public void WidthPercent(float percent)
        {
            percent = Mathf.Round(Mathf.Clamp(percent, 0, 100) * 5) / 5;

            if (width == percent)
                return;

            width = percent;
            Raw.Size.Width = Length.Percent(percent);
        }

        public void LeftPercent(float percent)
        {
            percent = Mathf.Round(percent * 5) / 5;

            if (left == percent)
                return;

            left = percent;
            Raw.Position.Left = Length.Percent(percent);
        }

        /// <summary>Wejście i zejście elementu: płynne pojawienie się z przesunięciem i zanik przed końcem.</summary>
        public void Animate(double now, double start, double until, float slide = 10f, double fadeIn = .25, double fadeOut = .3, bool sideways = false)
        {
            float appear = Dk.Ease((float)((now - start) / fadeIn));
            float vanish = Mathf.Clamp01((float)((until - now) / fadeOut));
            Opacity(Mathf.Min(appear, vanish));
            if (sideways) Move((1 - appear) * slide, 0);
            else Move(0, (1 - appear) * -slide);
        }
    }

    internal sealed class Box : Node
    {
        public Box(DisplayElement element) : base(element) => E = element;

        public DisplayElement E { get; }
    }

    internal sealed class Label : Node
    {
        private string text;
        private Color color;

        public Label(DisplayText element, string text, Color color) : base(element)
        {
            T = element;
            this.text = text;
            this.color = color;
        }

        public DisplayText T { get; }

        public void Set(string value)
        {
            value = Dk.Clean(value);

            if (value == text)
                return;

            text = value;
            T.Content = value;
        }

        public void Color(Color value)
        {
            if (value == color)
                return;

            color = value;
            T.Text.Color = value;
        }

        public void Set(string value, Color color)
        {
            Set(value);
            Color(color);
        }
    }
}

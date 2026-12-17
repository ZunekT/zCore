using DisplayKit.Elements;
using DisplayKit.Enums;
using DisplayKit.Interfaces;
using UnityEngine;
using UnityEngine.UIElements;

namespace zCore.Display
{
    /// <summary>
    /// Złoty romb ze skrzydłami z makiet awansu i raportu rundy, złożony z obróconych prostokątów.
    /// Wymiary bazowe przy skali 1: 760 x 330 px, środek rombu w punkcie (380, 165).
    /// </summary>
    internal sealed class Emblem
    {
        private const float BaseWidth = 760, BaseHeight = 330;

        // Środek skrzydła względem środka rombu (lewa strona), długość i obrót w stopniach.
        private static readonly (float X, float Y, float Length, float Angle)[] Wings =
        {
            (-215, -105, 310, 4f),
            (-200, -45, 205, 2.5f),
            (-192, 13, 120, 0f),
            (-132, 65, 120, -3.5f),
        };

        private readonly float k;

        public Emblem(DisplayElement parent, float scale)
        {
            k = scale;
            Root = Dk.Box(parent);
            Dk.Size(Root.Raw, BaseWidth * k, BaseHeight * k);

            foreach (int side in new[] { -1, 1 })
                foreach (var wing in Wings)
                    AddWing(side, wing.X, wing.Y, wing.Length, wing.Angle);

            AddSquare(226, Dk.GoldHalo, 0, Dk.Clear);
            AddSquare(192, Dk.Gold, 5, Hex("#C4831D"));
            AddSquare(140, Dk.Core, 3, Dk.GoldLight);
            AddSquare(122, Dk.Clear, 1.5f, Hex("#3B4756"));

            Sparkle(0, -118, 26);
            Sparkle(-26, -106, 16);
            Sparkle(26, -106, 16);

            Value = Dk.Label(Root.E, "", FontType.RobotoBold, 62 * k, Dk.Cream, TextAnchor.MiddleCenter);
            Dk.Place(Value.Raw, X(-80), Y(-45), 160 * k, 90 * k);
            Dk.Shadow(Value.Raw, 8);

            Cross = Dk.Box(Root.E);
            Dk.Place(Cross.Raw, X(-40), Y(-40), 80 * k, 80 * k);
            Bar(Cross.E, 29 * k, 4 * k, 22 * k, 72 * k);
            Bar(Cross.E, 4 * k, 29 * k, 72 * k, 22 * k);
            Cross.Show(false);
        }

        public Box Root { get; }

        /// <summary>Liczba w rombie, np. poziom.</summary>
        public Label Value { get; }

        /// <summary>Złoty krzyż wsparcia zamiast liczby.</summary>
        public Box Cross { get; }

        public void ShowNumber(string text)
        {
            Value.Set(text);
            Value.Show(true);
            Cross.Show(false);
        }

        public void ShowCross()
        {
            Value.Show(false);
            Cross.Show(true);
        }

        private static Color Hex(string html) => Dk.Hex(html);

        private float X(float offset) => (BaseWidth / 2 + offset) * k;

        private float Y(float offset) => (BaseHeight / 2 + offset) * k;

        private void AddWing(int side, float x, float y, float length, float angle)
        {
            Box wing = Dk.Box(Root.E);
            IDisplayElement e = wing.Raw;
            float centerX = side < 0 ? x : -x;
            Dk.Place(e, X(centerX) - length * k / 2, Y(y) - 9 * k, length * k, 18 * k);
            e.Background.Color = Dk.Gold;
            e.Border.BottomWidth = 4 * k;
            e.Border.BottomColor = Dk.GoldDark;
            e.Border.TopWidth = 1.5f * k;
            e.Border.TopColor = Dk.GoldLight;
            e.Border.Radius = 2 * k;
            Dk.Rotate(e, side < 0 ? angle : -angle);
        }

        private void AddSquare(float side, Color fill, float border, Color borderColor)
        {
            Box square = Dk.Box(Root.E);
            IDisplayElement e = square.Raw;
            Dk.Place(e, X(-side / 2), Y(-side / 2), side * k, side * k);
            e.Background.Color = fill;

            if (border > 0)
                Dk.Border(e, border * k, borderColor, 6 * k);

            Dk.Rotate(e, 45);
        }

        private void Sparkle(float x, float y, float size)
        {
            Label star = Dk.Label(Root.E, "+", FontType.RobotoBold, size * k, Dk.Cream, TextAnchor.MiddleCenter);
            Dk.Place(star.Raw, X(x - 15), Y(y - 15), 30 * k, 30 * k);
        }

        private static void Bar(DisplayElement parent, float left, float top, float width, float height)
        {
            Box bar = Dk.Box(parent);
            Dk.Place(bar.Raw, left, top, width, height);
            bar.Raw.Background.Color = Dk.Gold;
            bar.Raw.Border.BottomWidth = 3;
            bar.Raw.Border.BottomColor = Dk.GoldDark;
            bar.Raw.Border.Radius = 2;
        }
    }
}

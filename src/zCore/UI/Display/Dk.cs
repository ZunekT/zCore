using System.Collections.Generic;
using System.Globalization;
using DisplayKit.Elements;
using DisplayKit.Enums;
using DisplayKit.Interfaces;
using UnityEngine;
using UnityEngine.UIElements;
using UiPosition = UnityEngine.UIElements.Position;

namespace zCore.Display
{
    /// <summary>
    /// Wspólne narzędzia ekranu DisplayKit: paleta z makiet, czyszczenie tekstu i budowanie elementów.
    /// Fonty klienta nie mają części polskich znaków, dlatego cały tekst przechodzi przez <see cref="Clean"/>.
    /// </summary>
    internal static class Dk
    {
        // The client attaches ParentInstance after decoding the initial SortOrder.
        // Repeat it once when the UIDocument exists, even for layers opened later.
        internal static void SetLayer(DisplayCanvas canvas, int order)
        {
            canvas.SortOrder = order;
            canvas.OnPlayerCanvasConstructed += _ => canvas.SortOrder = order;
        }

        // Musi być przed kolorami poniżej: pola statyczne inicjują się w kolejności zapisu.
        private static readonly Dictionary<string, Color> Colors = new();

        public static readonly Color Panel = Hex("#0C161F", .9f);
        public static readonly Color PanelSoft = Hex("#0C161F", .74f);
        public static readonly Color Line = Hex("#253445");
        public static readonly Color Track = Hex("#27333F");
        public static readonly Color Text = Hex("#E9EEF4");
        public static readonly Color Dim = Hex("#9BADBD");
        public static readonly Color Gold = Hex("#F4B740");
        public static readonly Color GoldLight = Hex("#FFD27A");
        public static readonly Color GoldDark = Hex("#A8701A");
        public static readonly Color GoldHalo = Hex("#7A5212", .5f);
        public static readonly Color Core = Hex("#16202B");
        public static readonly Color Cream = Hex("#FFF4DA");
        public static readonly Color Clear = new Color(0, 0, 0, 0);

        /// <summary>Tekst bez polskich znaków i nieobsługiwanych znaczników.</summary>
        public static string Clean(string text) => PlainText.Clean(text);

        /// <summary>Kolor z zapisu #RRGGBB albo #RRGGBBAA. Nieznany zapis daje biały.</summary>
        public static Color Hex(string html, float alpha = -1)
        {
            html ??= string.Empty;
            string key = html + "|" + alpha.ToString(CultureInfo.InvariantCulture);

            if (Colors.TryGetValue(key, out Color color))
                return color;

            if (!ColorUtility.TryParseHtmlString(html ?? string.Empty, out color))
                color = Color.white;

            if (alpha >= 0)
                color.a = alpha;

            Colors[key] = color;
            return color;
        }

        public static Color Fade(Color color, float alpha) => new(color.r, color.g, color.b, alpha);

        public static string Number(long value) => PlainText.Number(value);

        public static string Roman(int value) => PlainText.Roman(value);

        public static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return 1 - (1 - t) * (1 - t) * (1 - t);
        }

        public static DisplayCanvas Canvas()
        {
            DisplayCanvas canvas = DisplayCanvas.Create();
            canvas.DefaultVisibility = CanvasVisibility.Visible;
            canvas.SortOrder = 40;
            canvas.Flex.Grow = 1f;
            canvas.Size.Width = Length.Percent(100);
            canvas.Size.Height = Length.Percent(100);
            return canvas;
        }

        /// <summary>Kontener. Domyślnie układa dzieci w kolumnie, jak UI Toolkit.</summary>
        public static Box Box(DisplayElement parent, bool row = false)
        {
            DisplayElement element = parent.AddElement();

            if (row)
                element.Flex.Direction = FlexDirection.Row;

            return new Box(element);
        }

        /// <summary>Warstwa na całą szerokość ekranu, która środkuje swoją zawartość w poziomie.</summary>
        public static Box Layer(DisplayElement parent)
        {
            Box layer = Box(parent);
            IDisplayElement e = layer.Raw;
            e.Position.Position = UiPosition.Absolute;
            e.Position.Left = 0;
            e.Position.Right = 0;
            e.Align.AlignItems = Align.Center;
            return layer;
        }

        public static Label Label(DisplayElement parent, string text, FontType font, float size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            DisplayText element = parent.AddText(Clean(text));
            element.Text.Font = font;
            element.Text.FontSize = size;
            element.Text.Color = color;
            element.Text.Align = anchor;
            element.Text.Wrap = WhiteSpace.NoWrap;
            NoSpacing(element);
            return new Label(element, text, color);
        }

        /// <summary>Etykiety UI Toolkit mają domyślne marginesy i odstępy. Zerujemy je, żeby układ zgadzał się z makietą.</summary>
        public static void NoSpacing(IDisplayElement e)
        {
            e.Spacing.MarginTop = 0;
            e.Spacing.MarginBottom = 0;
            e.Spacing.MarginLeft = 0;
            e.Spacing.MarginRight = 0;
            e.Spacing.PaddingTop = 0;
            e.Spacing.PaddingBottom = 0;
            e.Spacing.PaddingLeft = 0;
            e.Spacing.PaddingRight = 0;
        }

        public static void Padding(IDisplayElement e, float vertical, float horizontal)
        {
            e.Spacing.PaddingTop = vertical;
            e.Spacing.PaddingBottom = vertical;
            e.Spacing.PaddingLeft = horizontal;
            e.Spacing.PaddingRight = horizontal;
        }

        public static void Size(IDisplayElement e, float width, float height)
        {
            if (width >= 0)
                e.Size.Width = width;

            if (height >= 0)
                e.Size.Height = height;
        }

        /// <summary>Element w stałym miejscu rodzica, liczonym od lewego górnego rogu.</summary>
        public static void Place(IDisplayElement e, float left, float top, float width, float height)
        {
            e.Position.Position = UiPosition.Absolute;
            e.Position.Left = left;
            e.Position.Top = top;
            Size(e, width, height);
        }

        public static void Border(IDisplayElement e, float width, Color color, float radius = 0)
        {
            e.Border.Width = width;
            e.Border.Color = color;

            if (radius > 0)
                e.Border.Radius = radius;
        }

        public static void Shadow(IDisplayElement e, float blur = 6f)
        {
            e.Text.TextShadow = new TextShadow { color = new Color(0, 0, 0, .85f), offset = new Vector2(0, 2), blurRadius = blur };
        }

        /// <summary>Element na cały ekran, nad wcześniejszymi warstwami.</summary>
        public static void Fill(IDisplayElement e)
        {
            e.Position.Position = UiPosition.Absolute;
            e.Position.Left = 0;
            e.Position.Right = 0;
            e.Position.Top = 0;
            e.Position.Bottom = 0;
        }

        public static void Rotate(IDisplayElement e, float degrees) => e.Transform.Rotate = new UnityEngine.UIElements.Rotate(new Angle(degrees, AngleUnit.Degree));

        /// <summary>Wolne miejsce, które rozpycha sąsiadów w wierszu.</summary>
        public static void Spacer(DisplayElement parent) => parent.AddElement().Flex.Grow = 1f;

        /// <summary>Linia z rombami na końcach i podpisem pośrodku, jak „PRESTIZ II” i „WYROZNIENIE”.</summary>
        public static Label Divider(DisplayElement parent, string text, float lineWidth, Color color, float size)
        {
            Box row = Box(parent, true);
            row.Raw.Align.AlignItems = Align.Center;

            Diamond(row.E, 9, color);
            Box left = Box(row.E);
            Size(left.Raw, lineWidth, 2);
            left.Raw.Background.Color = Fade(color, .8f);

            Label label = Label(row.E, text, FontType.RobotoMonoMedium, size, color, TextAnchor.MiddleCenter);
            label.Raw.Text.LetterSpacing = 4f;
            label.Raw.Spacing.MarginLeft = 22;
            label.Raw.Spacing.MarginRight = 22;

            Box right = Box(row.E);
            Size(right.Raw, lineWidth, 2);
            right.Raw.Background.Color = Fade(color, .8f);
            Diamond(row.E, 9, color);
            return label;
        }

        public static void Diamond(DisplayElement parent, float size, Color color)
        {
            Box diamond = Box(parent);
            Size(diamond.Raw, size, size);
            diamond.Raw.Background.Color = color;
            Rotate(diamond.Raw, 45);
        }
    }
}

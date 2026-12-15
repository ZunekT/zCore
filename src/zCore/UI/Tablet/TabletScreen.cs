using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace zCore.Features
{
    internal enum TabletAction
    {
        None, Close, Unlock, PreviousTab, NextTab, Tab, Back, OpenEditor, Favorite, Less, More,
        Row, PreviousPage, NextPage, Scroll, Confirm, Cancel, Cart,
        Character, Delete, Shift, Space, Accept, Clear
    }

    // Jeden układ współrzędnych dla TextToy i promienia kamery. Osiem pasów o równej wysokości.
    internal sealed class TabletScreen
    {
        internal const float Width = .63f, Height = .37f;
        internal const int PageSize = 5;
        internal readonly struct Cell
        {
            internal readonly int Left, Right, Line, Index, Start, Length;
            internal readonly TabletAction Action;
            internal readonly string Key;

            internal Cell(int line, int left, int right, TabletAction action, int index, string key, int start, int length)
            {
                Line = line; Left = left; Right = right;
                Action = action; Index = index; Key = key; Start = start; Length = length;
            }
        }

        private readonly StringBuilder text = new("<align=left><size=18><line-height=2.57em><nobr>");
        private int line;
        private string output;
        internal readonly List<Cell> Cells = new();
        internal string Text => output ??= text.ToString() + "</nobr></line-height></size></align>";

        // X podajemy w procentach szerokości ekranu. Nieaktywna etykieta nie ma pola kliknięcia.
        internal void Add(int row, int left, int right, string label, TabletAction action = TabletAction.None,
            int index = 0, string key = null)
        {
            if (row < line || row >= 8 || left < 0 || left >= right || right > 100)
                throw new ArgumentOutOfRangeException(nameof(row));
            while (line < row) { text.Append('\n'); line++; }
            text.Append("<pos=").Append(left).Append("%>");
            int start = text.Length;
            text.Append(label);
            if (action != TabletAction.None)
                Cells.Add(new Cell(row, left, right, action, index, key, start, text.Length - start));
            output = null;
        }

        internal int Hit(float u, float v)
        {
            if (!(u >= 0 && u < 1 && v >= 0 && v < 1)) return -1;
            int row = (int)(v * 8);
            float x = u * 100;
            for (int i = 0; i < Cells.Count; i++)
            {
                var cell = Cells[i];
                if (cell.Line == row && x >= cell.Left && x < cell.Right) return i;
            }
            return -1;
        }

        internal string Highlight(int hit)
        {
            if (hit < 0 || hit >= Cells.Count) return Text;
            var cell = Cells[hit];
            return Text.Insert(cell.Start + cell.Length, "</mark>").Insert(cell.Start, "<mark=#45DCC440>");
        }

        // Promień w lokalnym układzie ekranu, w metrach. Nie akceptujemy trafień od tyłu.
        internal static bool Project(float x, float y, float z, float dx, float dy, float dz,
            out float u, out float v, out float distance)
        {
            u = v = distance = 0;
            if (!(z < 0 && dz > .001f)) return false;
            distance = -z / dz;
            u = .5f + (x + dx * distance) / Width;
            v = .5f - (y + dy * distance) / Height;
            return distance <= 3.1f && u >= 0 && u < 1 && v >= 0 && v < 1;
        }

        internal static bool Matches(string quoted, string current, bool confirmable) =>
            confirmable && !string.IsNullOrEmpty(quoted) && quoted == current;

        internal static bool Press(ref bool held, bool down)
        {
            bool edge = down && !held;
            held = down;
            return edge;
        }

        internal static int ScrollTarget(int count, float v)
        {
            if (count < 2) return 0;
            double fraction = Math.Max(0, Math.Min(1, (v * 8 - 2) / 5));
            return (int)Math.Round(fraction * (count - 1));
        }

        internal static int Page(int current, int count, int delta) =>
            Math.Max(0, Math.Min(count - 1, (current / PageSize + delta) * PageSize));
    }

    internal sealed class TabletKeyboard
    {
        internal const int Limit = 80;
        private static readonly string[] Keys = { "1234567890", "qwertyuiop", "asdfghjkl-", "zxcvbnm._+", "ąćęłńóśźż/" };
        internal string Draft { get; private set; }
        internal bool Upper { get; private set; }

        internal TabletKeyboard(string value) => Draft = value ?? "";

        internal static bool Valid(string input, IEnumerable<string> blocked) =>
            input != null && input.Length <= Limit && !input.Any(char.IsControl) &&
            input.IndexOfAny(new[] { '<', '>', '{', '}', '\\' }) < 0 &&
            !(blocked?.Any(word => !string.IsNullOrWhiteSpace(word) &&
                input.IndexOf(word.Trim(), StringComparison.OrdinalIgnoreCase) >= 0) ?? false);

        internal void Edit(TabletAction action, int key)
        {
            if (action == TabletAction.Shift) Upper = !Upper;
            if (action == TabletAction.Clear) Draft = "";
            if (action == TabletAction.Delete && Draft.Length > 0)
                Draft = Draft.Substring(0, Draft.Length - (char.IsSurrogatePair(Draft, Math.Max(0, Draft.Length - 2)) ? 2 : 1));
            if (Draft.Length >= Limit) return;
            if (action == TabletAction.Space) Draft += " ";
            if (action == TabletAction.Character && key >= 0 && key < 50)
            {
                char c = Keys[key / 10][key % 10];
                Draft += Upper ? char.ToUpperInvariant(c) : c;
            }
        }

        internal TabletScreen Draw(string title, string accent, string warning)
        {
            var s = new TabletScreen();
            s.Add(0, 0, 64, Ui.Color("<b>" + title + "</b>", accent));
            s.Add(0, 65, 81, $"{Draft.Length}/{Limit}");
            s.Add(0, 82, 100, "Wyczyść", TabletAction.Clear);
            s.Add(1, 0, 100, Ui.Safe(warning ?? (Draft.Length == 0 ? "Wpisz tutaj lub w ustawieniach serwera" :
                (Draft.Length > 43 ? "…" + Draft.Substring(Draft.Length - 42) : Draft) + "▏")));
            for (int r = 0; r < Keys.Length; r++)
                for (int col = 0; col < 10; col++)
                {
                    char key = Keys[r][col];
                    s.Add(r + 2, col * 10, col * 10 + 10, "  " + (Upper ? char.ToUpperInvariant(key) : key) + "  ",
                        TabletAction.Character, r * 10 + col);
                }
            s.Add(7, 0, 15, Upper ? "abc" : "ABC", TabletAction.Shift);
            s.Add(7, 15, 37, "Spacja", TabletAction.Space);
            s.Add(7, 37, 55, "Kasuj", TabletAction.Delete);
            s.Add(7, 55, 77, "Anuluj", TabletAction.Cancel);
            s.Add(7, 77, 100, Ui.Color("Zapisz", accent), TabletAction.Accept);
            return s;
        }
    }
}

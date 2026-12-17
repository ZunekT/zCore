using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace zCore.Display
{
    /// <summary>Tekst dla ekranu DisplayKit. Bez zależności od Unity, więc testy sprawdzają go poza grą.</summary>
    internal static class PlainText
    {
        // Klient rysuje <color> i <b>. Znaczniki TextMeshPro z dawnych hintów (size, align, mspace...) usuwamy.
        private static readonly Regex Unsupported = new("</?(?!(?:color|b|i)\\b)[a-zA-Z-]+(?:=[^>]*)?>", RegexOptions.Compiled);

        private static readonly NumberFormatInfo Spaced = new() { NumberGroupSeparator = " ", NumberGroupSizes = new[] { 3 } };

        /// <summary>Tekst bez polskich znaków i symboli spoza ASCII, które font klienta pokazuje jako puste kratki.</summary>
        public static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            bool ascii = true;
            foreach (char c in text)
                if (c > 127 || c == '<') { ascii = false; break; }
            if (ascii) return text;
            if (text.IndexOf('<') >= 0) text = Unsupported.Replace(text, string.Empty);
            StringBuilder mapped = new(text.Length);

            foreach (char c in text)
            {
                switch (c)
                {
                    case 'ł': mapped.Append('l'); break;
                    case 'Ł': mapped.Append('L'); break;
                    case '•': case '·': case '›': mapped.Append(c == '›' ? '>' : '/'); break;
                    case '×': mapped.Append('x'); break;
                    case '–': case '—': case '−': mapped.Append('-'); break;
                    case '…': mapped.Append("..."); break;
                    case '█': case '■': mapped.Append('#'); break;
                    case '◆': case '◇': case '★': case '✦': mapped.Append('*'); break;
                    case '●': case '○': mapped.Append('o'); break;
                    case '△': mapped.Append('^'); break;
                    case '„': case '”': case '“': mapped.Append('"'); break;
                    case '’': case '‘': mapped.Append('\''); break;
                    case ' ': mapped.Append(' '); break;
                    default: mapped.Append(c); break;
                }
            }

            string decomposed = mapped.ToString().Normalize(NormalizationForm.FormD);
            StringBuilder plain = new(decomposed.Length);

            foreach (char c in decomposed)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    plain.Append(c);

            return plain.ToString().Normalize(NormalizationForm.FormC);
        }

        /// <summary>Liczba z odstępem co trzy cyfry, np. 1 248.</summary>
        public static string Number(long value) => value.ToString("#,0", Spaced);

        public static string Roman(int value)
        {
            if (value <= 0 || value > 3999)
                return value.ToString(CultureInfo.InvariantCulture);

            int[] numbers = { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
            string[] letters = { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };
            StringBuilder roman = new();

            for (int i = 0; i < numbers.Length; i++)
                for (; value >= numbers[i]; value -= numbers[i])
                    roman.Append(letters[i]);

            return roman.ToString();
        }
    }
}

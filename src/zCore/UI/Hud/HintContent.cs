using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace zCore
{
    /// <summary>Tekst hinta z wartościami, które gra gracza wstawia i animuje sama. Nie używa typów z RueI.</summary>
    public class HintContent
    {
        public string Text { get; set; } = string.Empty;

        public List<HintValue> Values { get; } = new List<HintValue>();

        /// <summary>Dodaje wartość i zwraca jej miejsce w tekście, np. {0}.</summary>
        public string Add(HintValue value)
        {
            Values.Add(value);
            return "{" + (Values.Count - 1) + "}";
        }

        /// <summary>Tekst z wartościami z podanej chwili, gotowy do wysłania bez animacji.</summary>
        public string Render(double now)
        {
            string text = Text;

            for (int i = 0; i < Values.Count; i++)
                text = text.Replace("{" + i + "}", Values[i].Render(now));

            return text;
        }
    }

    public abstract class HintValue
    {
        public abstract string Render(double now);
    }

    /// <summary>Nazwa klawisza, który gracz przypisał w ustawieniach serwera.</summary>
    public class HintKey : HintValue
    {
        public HintKey(int settingId)
        {
            SettingId = settingId;
        }

        public int SettingId { get; }

        // Nazwę przypisanego klawisza zna tylko gra gracza.
        public override string Render(double now) => "swój klawisz";
    }

    /// <summary>Liczba zmieniająca się liniowo między punktami (czas od startu, wartość).</summary>
    public class HintAnimation : HintValue
    {
        /// <param name="start">Początek animacji w czasie sieciowym gry (NetworkTime.time).</param>
        /// <param name="points">Punkty w kolejności czasu.</param>
        /// <param name="format">Format liczby.</param>
        /// <param name="isInteger">Czy zaokrąglać do liczby całkowitej.</param>
        public HintAnimation(double start, IEnumerable<KeyValuePair<double, double>> points, string format, bool isInteger = false)
        {
            Start = start;
            Points = points.ToList();
            Format = format;
            IsInteger = isInteger;
        }

        public double Start { get; }

        public List<KeyValuePair<double, double>> Points { get; }

        public string Format { get; }

        public bool IsInteger { get; }

        public double GetValue(double now)
        {
            double time = now - Start;
            int next = Points.FindIndex(p => p.Key > time);

            if (next <= 0)
                return next == 0 ? Points[0].Value : Points[Points.Count - 1].Value;

            KeyValuePair<double, double> from = Points[next - 1];
            KeyValuePair<double, double> to = Points[next];
            return from.Value + (to.Value - from.Value) * (time - from.Key) / (to.Key - from.Key);
        }

        public override string Render(double now) => IsInteger
            ? ((int)Math.Round(GetValue(now))).ToString(Format, CultureInfo.InvariantCulture)
            : GetValue(now).ToString(Format, CultureInfo.InvariantCulture);
    }
}

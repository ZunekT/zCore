using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Exiled.API.Features;

namespace zCore
{
    public sealed class Administration
    {
        private readonly string file;
        private readonly Queue<string> recent = new();
        private readonly Dictionary<string, Samples> timers = new();

        internal sealed class Samples
        {
            private readonly double[] values = new double[600];
            private int count, index;
            private long refresh;
            private string display;

            internal void Add(double milliseconds)
            {
                values[index] = milliseconds;
                index = (index + 1) % values.Length;
                if (count < values.Length) count++;
            }

            internal string Describe(long now)
            {
                if (display != null && now < refresh) return display;
                refresh = now + Stopwatch.Frequency;
                if (count == 0) return "Brak próbek";
                var sorted = values.Take(count).OrderBy(x => x).ToArray();
                double Percentile(double ratio) => sorted[(int)Math.Ceiling(count * ratio) - 1];
                return display = $"P95 {Percentile(.95):0.00}  P99 {Percentile(.99):0.00}  max {sorted[count - 1]:0.00}";
            }
        }

        public Administration(string directory)
        {
            file = Path.Combine(directory, "admin.log");
            if (File.Exists(file))
                foreach (string line in File.ReadLines(file)) Remember(line);
        }

        public void Sample(long start) => Sample("Świat", start);

        internal void Sample(string name, long start)
        {
            long delta = Stopwatch.GetTimestamp() - start;
            if (!timers.TryGetValue(name, out var samples)) timers.Add(name, samples = new Samples());
            samples.Add(delta * 1000d / Stopwatch.Frequency);
        }

        public string Performance => timers.TryGetValue("Świat", out var samples)
            ? samples.Describe(Stopwatch.GetTimestamp()) : "Brak próbek";

        internal IEnumerable<(string Label, string Text)> Measurements()
        {
            long now = Stopwatch.GetTimestamp();
            foreach (var pair in timers)
                yield return (pair.Key, pair.Value.Describe(now));
        }
        public IEnumerable<string> Recent => recent.Reverse();
        private void Remember(string line)
        {
            recent.Enqueue(line);
            if (recent.Count > 30) recent.Dequeue();
        }

        public void Audit(string actor, string operation, bool success)
        {
            string line = $"{DateTime.Now:MM-dd HH:mm} {(success ? "OK" : "BŁĄD")} {Ui.Safe(actor)} • {Ui.Safe(operation)}"
                .Replace('\n', ' ').Replace('\r', ' ');
            Remember(line);
            try { File.AppendAllText(file, line + Environment.NewLine); }
            catch (Exception e) { Log.Error("Dziennik administracji • " + e.Message); }
        }
    }
}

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
        private long ticks;
        private int samples;
        private double peak;
        public Administration(string directory)
        {
            file = Path.Combine(directory, "admin.log");
            if (File.Exists(file))
                foreach (string line in File.ReadLines(file)) Remember(line);
        }

        public void Sample(long start)
        {
            long delta = Stopwatch.GetTimestamp() - start;
            if (samples >= 600) { samples = 0; peak = 0; ticks = 0; }
            ticks += delta;
            samples++;
            peak = Math.Max(peak, delta * 1000d / Stopwatch.Frequency);
        }

        public string Performance => $"Pętla UI i mapy • {ticks * 1000d / Stopwatch.Frequency / Math.Max(1, samples):0.00} ms • szczyt {peak:0.00} ms";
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

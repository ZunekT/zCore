using System;
using System.IO;
using Exiled.API.Features;
using YamlDotNet.Serialization;

namespace zCore.Features
{
    /// <summary>Czasowy mnożnik XP. Zapisany na dysku, więc przetrwa restart serwera.</summary>
    public class XpEvent
    {
        private readonly string path;
        private State state;

        public XpEvent(string path)
        {
            this.path = path;

            if (!File.Exists(path))
                return;

            try
            {
                state = new DeserializerBuilder().Build().Deserialize<State>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Log.Error($"Nie udało się odczytać eventu XP z {path}: {e.Message}");
            }
        }

        public bool IsActive => state != null && TimeLeft > TimeSpan.Zero;

        public double Multiplier => IsActive ? state.Multiplier : 1;

        public TimeSpan TimeLeft => state == null ? TimeSpan.Zero : new DateTime(state.EndsAtUtcTicks, DateTimeKind.Utc) - DateTime.UtcNow;

        public string Description
        {
            get
            {
                TimeSpan left = TimeLeft;
                string time = left.TotalDays >= 1 ? $"{(int)left.TotalDays} d {left.Hours} h"
                    : left.TotalHours >= 1 ? $"{left.Hours} h {left.Minutes} min"
                    : $"{Math.Max(1, (int)Math.Ceiling(left.TotalMinutes))} min";
                return $"x{Multiplier:0.##} XP, zostało {time}";
            }
        }

        public void Start(double multiplier, TimeSpan duration)
        {
            state = new State { Multiplier = multiplier, EndsAtUtcTicks = (DateTime.UtcNow + duration).Ticks };

            try
            {
                File.WriteAllText(path, new SerializerBuilder().Build().Serialize(state));
            }
            catch (Exception e)
            {
                Log.Error($"Event XP działa, ale nie przetrwa restartu. Błąd zapisu: {e.Message}");
            }
        }

        public void Stop()
        {
            state = null;

            try
            {
                File.Delete(path);
            }
            catch (Exception e)
            {
                Log.Error($"Nie udało się usunąć {path}: {e.Message}");
            }
        }

        /// <summary>Zwraca true dokładnie raz: gdy event właśnie się skończył.</summary>
        public bool CheckExpired()
        {
            if (state == null || IsActive)
                return false;

            Stop();
            return true;
        }

        public class State
        {
            public double Multiplier { get; set; }

            public long EndsAtUtcTicks { get; set; }
        }
    }
}

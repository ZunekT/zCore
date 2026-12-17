using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Exiled.API.Features;
using Exiled.API.Interfaces;
using MEC;
using UnityEngine;

namespace zCore.Staff
{
    /// <summary>Dane i akcje panelu DEV: TPS z 5 minut, wyjątki pogrupowane po miejscu, ostatnie logi, live config, pluginy, konserwacja.</summary>
    public sealed class DevTools
    {
        public sealed class Knob
        {
            public string Name;
            public string Property;
            public Func<int> Get;
            public Action<int> Set;
            public int Step, Min, Max, Original;
        }

        private readonly Plugin plugin;
        private readonly object sync = new();
        private readonly Queue<string> lines = new();
        private readonly Dictionary<string, int> exceptions = new();
        private readonly Queue<DateTime> recentExceptions = new();
        public readonly float[] Tps = new float[30];
        private int tpsIndex;
        private double nextTps;
        private CoroutineHandle countdown;
        public List<Knob> Knobs { get; private set; } = new();
        public bool RestartAfterRound { get; private set; }
        public DateTime Started { get; } = DateTime.Now;

        public DevTools(Plugin plugin) => this.plugin = plugin;

        public void Register()
        {
            Application.logMessageReceivedThreaded += OnLog;
            Knobs = BuildKnobs();
        }

        public void Unregister()
        {
            Application.logMessageReceivedThreaded -= OnLog;
            Timing.KillCoroutines(countdown);
        }

        // ---- dashboard ----

        public void Tick(double now)
        {
            if (now < nextTps) return;
            nextTps = now + 10;
            Tps[tpsIndex] = (float)Server.SmoothTps;
            tpsIndex = (tpsIndex + 1) % Tps.Length;
        }

        /// <summary>TPS od najstarszego do najnowszego.</summary>
        public IEnumerable<float> TpsHistory() => Enumerable.Range(0, Tps.Length).Select(i => Tps[(tpsIndex + i) % Tps.Length]);

        public int ExceptionsLastHour
        {
            get
            {
                lock (sync)
                {
                    while (recentExceptions.Count > 0 && recentExceptions.Peek() < DateTime.Now.AddHours(-1)) recentExceptions.Dequeue();
                    return recentExceptions.Count;
                }
            }
        }

        public List<(string Place, int Count)> TopExceptions()
        {
            lock (sync) return exceptions.OrderByDescending(e => e.Value).Take(8).Select(e => (e.Key, e.Value)).ToList();
        }

        public List<string> Lines(bool onlyErrors, bool onlyCore)
        {
            lock (sync)
                return lines.Reverse().Where(l => (!onlyErrors || l.StartsWith("E ", StringComparison.Ordinal) || l.StartsWith("W ", StringComparison.Ordinal)) &&
                    (!onlyCore || l.IndexOf("zcore", StringComparison.OrdinalIgnoreCase) >= 0)).Take(50).ToList();
        }

        // Wątek dowolny: tylko kolejki pod blokadą.
        private void OnLog(string text, string stack, LogType type)
        {
            char level = type switch { LogType.Error or LogType.Exception or LogType.Assert => 'E', LogType.Warning => 'W', _ => 'I' };
            string line = $"{level} {DateTime.Now:HH:mm:ss} {Firstline(text)}";
            lock (sync)
            {
                lines.Enqueue(line.Length > 160 ? line.Substring(0, 160) : line);
                while (lines.Count > 200) lines.Dequeue();
                if (level != 'E') return;
                recentExceptions.Enqueue(DateTime.Now);
                string place = Firstline(stack);
                if (string.IsNullOrWhiteSpace(place)) place = Firstline(text);
                if (place.Length > 90) place = place.Substring(0, 90);
                exceptions.TryGetValue(place, out int n);
                exceptions[place] = n + 1;
            }
        }

        private static string Firstline(string text) => (text ?? "").Split('\n').FirstOrDefault()?.Trim() ?? "";

        public string Versions => $"gra {Server.Version}  /  Exiled {Exiled.Loader.Loader.Version}  /  zCore {plugin.Version}";

        public long HeapMb => GC.GetTotalMemory(false) / (1024 * 1024);

        // ---- live config ----

        private List<Knob> BuildKnobs()
        {
            var c = plugin.Config;
            var list = new List<Knob>();
            void Add(string name, string property, Func<int> get, Action<int> set, int step, int min, int max) =>
                list.Add(new Knob { Name = name, Property = property, Get = get, Set = set, Step = step, Min = min, Max = max, Original = get() });
            Add("XP z rozgrywki %", nameof(c.GameplayXpPercent), () => c.GameplayXpPercent, v => c.GameplayXpPercent = v, 5, 1, 200);
            Add("Nagrody zC %", nameof(c.RewardPercent), () => c.RewardPercent, v => c.RewardPercent = v, 5, 0, 200);
            Add("XP za zabojstwo", nameof(c.XpPerKill), () => c.XpPerKill, v => c.XpPerKill = v, 5, 0, 1000);
            Add("XP za ucieczke", nameof(c.XpPerEscape), () => c.XpPerEscape, v => c.XpPerEscape = v, 5, 0, 1000);
            for (int i = 1; i < c.MinimapTierLevels.Count; i++)
            {
                int index = i;
                Add($"Minimapa T{i + 1} od LVL", nameof(c.MinimapTierLevels), () => c.MinimapTierLevels[index], v => c.MinimapTierLevels[index] = v, 1, 1, 500);
            }
            Add("Cena skrzynki", nameof(c.CratePrice), () => c.CratePrice, v => c.CratePrice = v, 5, 0, 10000);
            Add("Cena losu", nameof(c.LotteryTicketPrice), () => c.LotteryTicketPrice, v => c.LotteryTicketPrice = v, 1, 1, 10000);
            foreach (var product in c.Products.Take(6))
            {
                var p = product;
                Add($"Sklep: {p.Name}", nameof(c.Products), () => (int)p.Price, v => p.Price = v, 5, 0, 100000);
            }
            foreach (var reward in c.CrateRewards.Take(6))
            {
                var r = reward;
                Add($"Skrzynka: {r.Name}", nameof(c.CrateRewards), () => r.Weight, v => r.Weight = v, 1, 0, 1000);
            }
            return list;
        }

        public void Nudge(Knob knob, int direction, string actor)
        {
            int before = knob.Get();
            int value = Mathf.Clamp(before + direction * knob.Step, knob.Min, knob.Max);
            if (value == before) return;
            knob.Set(value);
            plugin.Admin.Audit(actor, knob.Name, "config", $"{before} -> {value}", true);
        }

        public void RevertAll(string actor)
        {
            foreach (var k in Knobs.Where(k => k.Get() != k.Original)) k.Set(k.Original);
            plugin.Admin.Audit(actor, "config", "config", "Cofnieto do wartosci z pliku", true);
        }

        public bool SaveAll(string actor, out string message)
        {
            try
            {
                foreach (string property in Knobs.Where(k => k.Get() != k.Original).Select(k => k.Property).Distinct())
                    SystemSettings.SaveGroupOf(Path.Combine(Paths.Configs, "zCore"), plugin.Config, property);
                foreach (var k in Knobs) k.Original = k.Get();
                plugin.Admin.Audit(actor, "config", "config", "Zapisano do plikow systems", true);
                message = "Zapisano do zCore/systems.";
                return true;
            }
            catch (Exception e)
            {
                message = "Nie zapisano: " + e.Message;
                plugin.Admin.Audit(actor, "config", "config", message, false);
                return false;
            }
        }

        // ---- pluginy ----

        public IEnumerable<IPlugin<IConfig>> Plugins => Exiled.Loader.Loader.Plugins;

        /// <summary>Cudzy plugin: tylko is_enabled: false w configu, zadziała po restarcie. Wyłączanie w locie jest ryzykowne.</summary>
        public bool DisableNextRestart(IPlugin<IConfig> target, string actor, out string message)
        {
            try
            {
                target.Config.IsEnabled = false;
                var all = new SortedDictionary<string, IConfig>(Exiled.Loader.Loader.Plugins.ToDictionary(p => p.Prefix, p => p.Config));
                bool ok = Exiled.Loader.ConfigManager.Save(all);
                message = ok ? $"{target.Name} wylaczy sie po restarcie." : "EXILED nie zapisal configu.";
                plugin.Admin.Audit(actor, target.Name, "plugin", message, ok);
                return ok;
            }
            catch (Exception e)
            {
                message = "Blad: " + e.Message;
                return false;
            }
        }

        public void ToggleRestartAfterRound(string actor)
        {
            RestartAfterRound = !RestartAfterRound;
            plugin.Admin.Audit(actor, "serwer", "restart", RestartAfterRound ? "restart po rundzie" : "anulowano restart po rundzie", true);
        }

        /// <summary>Z EventHandlers przy końcu rundy.</summary>
        public void RoundEnded()
        {
            if (!RestartAfterRound) return;
            RestartAfterRound = false;
            Timing.CallDelayed(plugin.Config.SummarySeconds + 2f, () => Server.Restart());
        }

        public void AnnounceRestart(int seconds, string actor)
        {
            Timing.KillCoroutines(countdown);
            countdown = Timing.RunCoroutine(Countdown(seconds));
            plugin.Admin.Audit(actor, "serwer", "restart", $"ogloszony za {seconds} s", true);
        }

        private IEnumerator<float> Countdown(int seconds)
        {
            for (int left = seconds; left > 0; left -= left > 30 ? 30 : left > 10 ? 10 : 1)
            {
                if (left == seconds || left <= 10 || left % 30 == 0) Overlay.Announce("RESTART SERWERA", $"za {left} s", 4f, Overlay.Red);
                yield return Timing.WaitForSeconds(left > 30 ? 30 : left > 10 ? 10 : 1);
            }
            Server.Restart();
        }

        // ---- konserwacja ----

        public void ToggleMaintenance(string actor)
        {
            var staff = plugin.Staff;
            staff.Data.Maintenance = !staff.Data.Maintenance;
            staff.Save();
            plugin.Admin.Audit(actor, "serwer", "konserwacja", staff.Data.Maintenance ? "przerwa techniczna" : "koniec przerwy", true);
            if (!staff.Data.Maintenance) return;
            foreach (var p in Player.List.Where(p => !p.IsNPC && staff.Of(p).Weight < 30).ToList())
                p.Kick(plugin.Config.StaffMaintenanceMessage);
        }

        public string BackupNow(string actor)
        {
            plugin.Profiles.SaveAll();
            string folder = plugin.Profiles.BackupNow();
            plugin.Admin.Audit(actor, "baza", "backup", folder ?? "blad", folder != null);
            return folder == null ? "Backup nie powiodl sie (log serwera)." : "Backup: " + Path.GetFileName(folder);
        }

        public IEnumerable<string> Backups() => plugin.Profiles.BackupFolders();
    }
}

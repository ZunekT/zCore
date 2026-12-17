using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;
using zCore.Display;

namespace zCore.Features
{
    public sealed class RoundReport
    {
        private readonly Plugin plugin;
        private readonly Dictionary<string, Score> scores = new();
        private bool active;

        public sealed class Score
        {
            public string Specialty;
            public int Minutes, Purchases, Medicines;
            public int Kills, Assists, Best, Hacks, Missions, Deaths, Escapes, Escorts, Flips;
            public float Healed;
            public long Coins, Spent, Xp;
            public bool Won, Returning;
            public readonly Dictionary<string, int> Victims = new();
        }

        public RoundReport(Plugin plugin)
        {
            this.plugin = plugin;
            plugin.Levels.Earned += (_, p, xp) => { if (active) Get(p.UserId).Xp += xp; };
            plugin.Wallet.Changed += (p, delta) =>
            {
                if (!active) return;
                if (delta > 0) Get(p.UserId).Coins += delta;
                else Get(p.UserId).Spent -= delta;
            };
            plugin.Missions.Completed += (p, count) => { if (active) Get(p.UserId).Missions += count; };
            plugin.Support.Assisted += p => Get(p.UserId).Assists++;
            plugin.Support.Escorted += p => Get(p.UserId).Escorts++;
            plugin.Support.Healed += (p, hp) => Get(p.UserId).Healed += hp;
            plugin.Levels.ReturnBonus = HasReturn;
        }

        public Score Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return new Score();
            if (!scores.TryGetValue(id, out var score)) scores.Add(id, score = new Score());
            return score;
        }

        public void Start()
        {
            scores.Clear();
            active = true;
        }

        public void Reset()
        {
            active = false;
            scores.Clear();
        }

        public static void CheckReturn(PlayerProfile p, Config c, DateTime now)
        {
            if (!p.IsPersistent) return;
            if (p.LastSeenUtc > 0 && (now.Ticks - p.LastSeenUtc) / TimeSpan.TicksPerDay >= c.ReturnAfterDays &&
                (now.Ticks - p.LastReturnUtc) / TimeSpan.TicksPerDay >= c.ReturnCooldownDays)
            {
                p.ReturnRounds = c.ReturnBonusRounds;
                p.LastReturnUtc = now.Ticks;
            }
            p.LastSeenUtc = now.Ticks;
            p.IsDirty = true;
        }

        // Zużywamy rundę przy pierwszej nagrodzie, aby wyjście przed końcem nie odnawiało mnożnika.
        private bool HasReturn(PlayerProfile p)
        {
            if (!active || !p.IsPersistent) return false;
            var score = Get(p.UserId);
            if (!score.Returning && p.ReturnRounds > 0)
            {
                score.Returning = true;
                p.ReturnRounds--;
                plugin.Profiles.Save(p);
            }
            return score.Returning;
        }

        public int Kill(PlayerProfile p, string target, int xp)
        {
            var score = Get(p.UserId);
            score.Kills++;
            if (target == null) return xp;
            score.Victims.TryGetValue(target, out int times);
            score.Victims[target] = times + 1;
            return KillReward(xp, times, plugin.Config.RepeatKillPercent);
        }

        public static int KillReward(int xp, int previous, int percent) =>
            previous == 0 ? xp : previous == 1 ? (int)((long)xp * percent / 100) : 0;

        public static readonly Dictionary<string, string> Secrets = new()
        {
            ["echo"] = "Bez śladu", ["feniks"] = "Druga szansa", ["klucz"] = "Otwarty świat",
            ["serce"] = "Dyżur nocny", ["delta"] = "Trzy filary", ["zorza"] = "Szczęśliwa siódemka"
        };

        public static IEnumerable<string> Discover(Score s)
        {
            if (s.Escapes > 0 && s.Kills == 0 && s.Deaths == 0) yield return "echo";
            if (s.Won && s.Deaths >= 2) yield return "feniks";
            if (s.Hacks >= 3 && s.Escapes > 0) yield return "klucz";
            if (s.Healed >= 100 && s.Assists > 0) yield return "serce";
            if (s.Escorts > 0 && s.Assists > 0 && s.Hacks > 0) yield return "delta";
            if (s.Flips >= 7 && s.Won) yield return "zorza";
        }

        public void Finish()
        {
            active = false;
            var players = Player.List.Where(p => p.IsConnected && !p.IsHost && !p.IsNPC && !string.IsNullOrEmpty(p.UserId)).ToList();
            float Support(Score s) => s.Assists * 20 + s.Escorts * 40 + Math.Min(150, s.Healed);
            float best = players.Select(p => Support(Get(p.UserId))).DefaultIfEmpty(0).Max();
            var participants = players.Where(x => plugin.Activity.HasPlayed(x.UserId))
                .Select(x => plugin.Profiles.Get(x)).Where(x => x != null).ToList();
            plugin.Honor.OpenBallot(participants, DateTime.UtcNow);
            plugin.Economy.RoundEnded(participants);
            foreach (var player in players)
            {
                var p = plugin.Profiles.Get(player);
                if (p == null) continue;
                var s = Get(p.UserId);
                if (p.IsPersistent && (s.Minutes > 0 || s.Xp > 0 || s.Deaths > 0))
                {
                    int old = Mastery.Level(plugin.Config, p, s.Specialty);
                    int gain = Mastery.Train(plugin.Config, p, s.Specialty, s);
                    int level = Mastery.Level(plugin.Config, p, s.Specialty);
                    if (level > old) Wardrobe.Animate(plugin.Config, p, player, $"{s.Specialty} • M{level}");
                    if (gain > 0) Ui.Print(player, $"Mistrzostwo {s.Specialty} +{gain} • M{level}");
                    p.Career.RecordRound($"{DateTime.Now:dd.MM HH:mm} {(s.Won ? "W" : "–")} +{s.Xp} XP {s.Coins - s.Spent:+0;-0;0} zC • {s.Kills}/{s.Deaths}/{s.Assists}", s.Specialty);
                    p.IsDirty = true;
                    if (plugin.Activity.HasPlayed(player.UserId))
                        Ui.Print(player, "Wyróżnij gracza przez .honor [ID] [1–5] lub w tablecie.");
                }
                if (plugin.Config.SecretsEnabled)
                    foreach (string key in Discover(s).Where(k => !p.Secrets.Contains(k)))
                    {
                        p.Secrets.Add(key);
                        p.IsDirty = true;
                        Ui.Notify(player, Overlay.Purple, "SEKRET ODKRYTY", $"{Secrets[key]}   •   .styl");
                    }
                if (!plugin.Config.SummaryEnabled) continue;
                var daily = plugin.Missions.GetToday(p, DateTime.Now);
                var weekly = plugin.Missions.GetToday(p, DateTime.Now, true);
                var title = plugin.Config.Cosmetics.Find(x => x.Id == p.TitleId && x.Slot == StyleSlot.Tytul && x.Owned(p));
                TimeSpan time = Round.ElapsedTime;
                Overlay.Report(player, new ReportData
                {
                    Won = s.Won,
                    Mvp = best > 0 && Support(s) == best,
                    Honor = plugin.Activity.HasPlayed(player.UserId),
                    Accent = Dk.Hex(PlayerSettings.Accent(player)),
                    Nick = Ui.Safe(player.Nickname),
                    Title = title?.Name,
                    Specialty = s.Specialty,
                    Duration = $"{(int)time.TotalMinutes:00}:{time.Seconds:00}",
                    Level = p.Level,
                    Prestige = p.Prestige,
                    Xp = s.Xp,
                    Coins = s.Coins,
                    Spent = s.Spent,
                    Kills = s.Kills,
                    Best = s.Best,
                    Hacks = s.Hacks,
                    Escapes = s.Escapes,
                    Assists = s.Assists,
                    Escorts = s.Escorts,
                    Missions = s.Missions,
                    Healed = s.Healed,
                    DailyDone = daily.Count(x => x.Value.IsDone),
                    DailyTotal = daily.Count,
                    WeeklyDone = weekly.Count(x => x.Value.IsDone),
                    WeeklyTotal = weekly.Count,
                }, plugin.Config.SummarySeconds);
            }
        }
    }
}

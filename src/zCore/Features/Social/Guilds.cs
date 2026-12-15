using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using YamlDotNet.Serialization;
using zCore.Data;

namespace zCore.Features
{
    public sealed class Guild
    {
        public string Tag { get; set; }
        public string Name { get; set; }
        public string Owner { get; set; }
        public string Color { get; set; } = "#78DFC8";
        public string Emblem { get; set; } = "◆";
        public List<string> Members { get; set; } = new();
        public List<string> Activity { get; set; } = new();
        public List<string> Collection { get; set; } = new();
        public int Xp { get; set; }
        public int Season { get; set; }
        public int Score { get; set; }
        public string Week { get; set; }
        public int Completed { get; set; }
        [YamlIgnore] public int Level => Math.Min(50, 1 + Xp / 250);
        [YamlIgnore] public string Label => Ui.Color($"{Emblem} [{Tag}] {Name}", Color);

        internal Guild Copy()
        {
            var next = (Guild)MemberwiseClone();
            next.Members = Members.ToList();
            next.Activity = Activity.ToList();
            next.Collection = Collection.ToList();
            return next;
        }

        internal void Log(string message)
        {
            Activity.Insert(0, $"{DateTime.Now:dd.MM HH:mm}  {Ui.Safe(message)}");
            if (Activity.Count > 20) Activity.RemoveRange(20, Activity.Count - 20);
        }

        public int Weekly(DateTime now) => Week == WeekKey(now) ? Completed : 0;
        private static string WeekKey(DateTime now) => Missions.Monday(now).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        internal void Record(string nick, int season, DateTime now, int goal)
        {
            var week = WeekKey(now);
            if (string.CompareOrdinal(Week, week) < 0) { Completed = 0; Week = week; }
            if (Season < season) { Score = 0; Season = season; }
            bool reached = week == Week && ++Completed == goal;
            int points = 10 + (reached ? 100 : 0);
            Xp += points;
            if (Season == season) Score += points;
            if (reached)
            {
                string unlock = new[] { "guild_sign", "guild_frame", "guild_color", "guild_tablet" }
                    .FirstOrDefault(id => !Collection.Contains(id));
                if (unlock != null) Collection.Add(unlock);
                Log("Cel tygodnia • +100 XP " + unlock);
            }
            Log($"{nick} • ukończony kontrakt");
        }
    }

    public sealed class Guilds
    {
        private readonly Config config;
        private readonly ProfileStore profiles;
        private readonly Wallet wallet;
        private readonly ISerializer writer = new SerializerBuilder().Build();
        private readonly IDeserializer reader = new DeserializerBuilder().Build();
        private readonly Dictionary<string, (string Tag, DateTime Until)> invites = new();
        private readonly Dictionary<string, Guild> groups = new();
        private readonly Dictionary<string, Guild> membership = new();

        public Guilds(Config config, ProfileStore profiles, Wallet wallet, string root)
        {
            this.config = config;
            this.profiles = profiles;
            this.wallet = wallet;
            var directory = Path.Combine(root, "guilds");
            if (Directory.Exists(directory))
            {
                foreach (var path in Directory.EnumerateFiles(directory, "*.yml"))
                {
                    var g = reader.Deserialize<Guild>(File.ReadAllText(path));
                    if (g == null || Path.GetFileName(path) != ProfileStore.GuildFile(g.Tag))
                        throw new InvalidDataException("Niespójna nazwa pliku gildii: " + path);
                    Index(g);
                }
            }
            else
            {
                // Przerwana migracja nie może odsłonić częściowej listy. Plik 2.0 zostaje jako kopia.
                var legacy = Path.Combine(root, "guilds.yml");
                if (File.Exists(legacy))
                {
                    var old = reader.Deserialize<List<Guild>>(File.ReadAllText(legacy))
                        ?? throw new InvalidDataException("Pusty plik guilds.yml.");
                    foreach (var g in old) Index(g);
                }
                var staging = directory + ".import-" + Guid.NewGuid().ToString("N");
                Directory.CreateDirectory(staging);
                try
                {
                    foreach (var g in groups.Values)
                        AtomicFile.Write(Path.Combine(staging, ProfileStore.GuildFile(g.Tag)), writer.Serialize(g));
                    Directory.Move(staging, directory);
                }
                finally
                {
                    if (Directory.Exists(staging)) Directory.Delete(staging, true);
                }
            }
            profiles.Loaded += p =>
            {
                Sync(p);
                if (p.IsPersistent && p.Career.GuildCredits.Count > 0) FlushCredits(p);
            };
        }

        private void Index(Guild g)
        {
            if (g?.Tag == null || groups.ContainsKey(g.Tag) || g.Members == null ||
                !g.Members.Contains(g.Owner) || g.Activity == null || g.Collection == null)
                throw new InvalidDataException("Nieprawidłowe dane gildii.");
            groups.Add(g.Tag, g);
            foreach (var member in g.Members)
            {
                if (string.IsNullOrEmpty(member) || membership.ContainsKey(member))
                    throw new InvalidDataException("Nieprawidłowe lub powtórzone członkostwo w gildii.");
                membership.Add(member, g);
            }
        }

        public Guild Of(PlayerProfile p) => p?.IsPersistent == true && p.UserId != null &&
            membership.TryGetValue(p.UserId, out var g) ? g : null;
        public IEnumerable<Guild> Top(int season) => groups.Values.Where(g => g.Season == season)
            .OrderByDescending(g => g.Score).ThenBy(g => g.Tag);
        public string Invitation(PlayerProfile p) => invites.TryGetValue(p.UserId, out var i) && i.Until > DateTime.UtcNow ? i.Tag : null;

        private void Sync(PlayerProfile p)
        {
            var g = Of(p);
            p.Career.GuildTag = g?.Tag;
            p.Career.Shared = g?.Collection.ToList() ?? new();
        }

        public int Combat(PlayerProfile p)
        {
            if (p?.Career.GuildTag == null) return 0;
            var g = Of(p);
            return g == null ? 0 : Math.Min(config.GuildCombatCap, 1 + (g.Level - 1) / 5);
        }

        private bool Update(PlayerProfile p, Guild next, int price = 0)
        {
            // Dopóki dziennik nie przyjmie obu plików, indeksy wskazują stan sprzed zmiany.
            string key = "guild:" + next.Tag;
            string state = next.Members.Count == 0 ? string.Empty : writer.Serialize(next);
            var prior = p.Career.GuildTag;
            p.Career.GuildTag = next.Members.Contains(p.UserId) ? next.Tag : null;
            bool ok = price > 0
                ? wallet.Settle(profiles, "Założenie gildii", key, state, (p, -price))
                : profiles.Commit(new[] { p }, key, state);
            if (!ok)
            {
                p.Career.GuildTag = prior;
                return false;
            }
            if (groups.TryGetValue(next.Tag, out var before))
            {
                foreach (var member in before.Members) membership.Remove(member);
                groups.Remove(next.Tag);
            }
            if (next.Members.Count > 0) Index(next);
            Sync(p);
            if (before == null || !next.Collection.SequenceEqual(before.Collection))
                foreach (var id in next.Members)
                    if (id != p.UserId && profiles.Cached(id) is PlayerProfile online) Sync(online);
            return true;
        }

        internal void QueueCredit(PlayerProfile p, int season)
        {
            var guild = Of(p);
            if (guild == null) return;
            p.Career.GuildCredits.Add(new GuildCredit
            {
                Tag = guild.Tag, Season = season, LocalTicks = DateTime.Now.Ticks
            });
            p.IsDirty = true;
        }

        // Usunięcie oczekujących wpisów i nowe punkty gildii trafiają do wspólnego dziennika.
        internal bool FlushCredits(PlayerProfile p)
        {
            var credits = p.Career.GuildCredits;
            if (credits.Count == 0) return true;
            var next = Of(p)?.Copy();
            if (next == null || credits.Any(x => x.Tag != next.Tag)) return false;
            foreach (var credit in credits)
                next.Record(p.Nickname, credit.Season, new DateTime(credit.LocalTicks), config.GuildWeeklyGoal);
            p.Career.GuildCredits = new();
            if (Update(p, next)) return true;
            p.Career.GuildCredits = credits;
            p.IsDirty = true;
            return false;
        }

        public void Advance(PlayerProfile p, int season)
        {
            if (Of(p) == null) return;
            QueueCredit(p, season);
            if (!FlushCredits(p)) profiles.Save(p);
        }

        public bool Create(PlayerProfile p, string tag, string name)
        {
            tag = tag.ToUpperInvariant();
            if (!p.IsPersistent || Of(p) != null || p.Coins < config.GuildPrice || groups.ContainsKey(tag) ||
                !Regex.IsMatch(tag, @"^[A-Z0-9]{2,5}\z") || !Regex.IsMatch(name, @"^[\p{L}0-9][\p{L}0-9 -]{1,23}$")) return false;
            var g = new Guild { Tag = tag, Name = name, Owner = p.UserId, Members = new() { p.UserId }, Season = profiles.Season };
            g.Log(p.Nickname + " • założenie");
            return Update(p, g, config.GuildPrice);
        }

        public bool Invite(PlayerProfile owner, PlayerProfile target)
        {
            var g = Of(owner);
            if (target?.IsPersistent != true || g == null || g.Owner != owner.UserId ||
                Of(target) != null || g.Members.Count >= config.GuildSize || Invitation(target) != null) return false;
            invites[target.UserId] = (g.Tag, DateTime.UtcNow.AddSeconds(60));
            return true;
        }

        public bool Join(PlayerProfile p)
        {
            var tag = Invitation(p);
            if (tag == null || !groups.TryGetValue(tag, out var g) || !p.IsPersistent ||
                Of(p) != null || g.Members.Count >= config.GuildSize) return false;
            if (profiles.Extensions?.CanJoin(p, tag) == false || Invitation(p) != tag ||
                !groups.TryGetValue(tag, out var current) || current != g || Of(p) != null) return false;
            var next = g.Copy();
            next.Members.Add(p.UserId);
            next.Log(p.Nickname + " • dołącza");
            if (!Update(p, next)) return false;
            invites.Remove(p.UserId);
            return true;
        }

        public bool Leave(PlayerProfile p)
        {
            if (Of(p) == null || !FlushCredits(p)) return false;
            var g = Of(p).Copy();
            g.Members.Remove(p.UserId);
            g.Log(p.Nickname + " • odchodzi");
            if (g.Members.Count > 0 && g.Owner == p.UserId) g.Owner = g.Members.First();
            bool ok = Update(p, g);
            if (ok && g.Members.Count == 0)
                foreach (var id in invites.Where(x => x.Value.Tag == g.Tag).Select(x => x.Key).ToList()) invites.Remove(id);
            return ok;
        }

        public bool Decorate(PlayerProfile p, string color, string emblem)
        {
            var g = Of(p);
            if (g == null || g.Owner != p.UserId || !Regex.IsMatch(color, "^#[a-fA-F0-9]{6}$") ||
                !new[] { "◆", "★", "Δ", "◎", "♛", "♥" }.Contains(emblem)) return false;
            var next = g.Copy();
            next.Color = color;
            next.Emblem = emblem;
            next.Log("Zmieniono herb");
            return Update(p, next);
        }
    }
}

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

        internal void Log(string message)
        {
            Activity.Insert(0, $"{DateTime.Now:dd.MM HH:mm}  {Ui.Safe(message)}");
            if (Activity.Count > 20) Activity.RemoveRange(20, Activity.Count - 20);
        }

        public int Weekly(DateTime now) => Week == WeekKey(now) ? Completed : 0;
        private static string WeekKey(DateTime now) => Missions.Monday(now).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        internal void Record(string nick, int season, DateTime now, int goal)
        {
            if (Week != WeekKey(now)) { Completed = 0; Week = WeekKey(now); }
            if (Season != season) { Score = 0; Season = season; }
            Completed++;
            int points = 10 + (Completed == goal ? 100 : 0);
            Xp += points;
            Score += points;
            if (Completed == goal)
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
        private List<Guild> groups;
        private const string FileName = "guilds.yml";

        public Guilds(Config config, ProfileStore profiles, Wallet wallet, string root)
        {
            this.config = config;
            this.profiles = profiles;
            this.wallet = wallet;
            string path = Path.Combine(root, FileName);
            groups = File.Exists(path) ? reader.Deserialize<List<Guild>>(File.ReadAllText(path)) : new();
            if (groups == null || groups.Any(g => !g.Members.Contains(g.Owner)) ||
                groups.SelectMany(g => g.Members).GroupBy(x => x).Any(g => g.Count() != 1))
                throw new InvalidDataException("Sprawdź członkostwo w guilds.yml.");
            profiles.Loaded += Sync;
        }

        public Guild Of(PlayerProfile p) => p?.IsPersistent == true ? groups.Find(g => g.Members.Contains(p.UserId)) : null;
        public IEnumerable<Guild> Top(int season) => groups.Where(g => g.Season == season)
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

        private bool Update(PlayerProfile p, Action change, int price = 0)
        {
            string before = writer.Serialize(groups);
            change();
            Sync(p);
            string state = writer.Serialize(groups);
            bool ok = price > 0
                ? wallet.Settle(profiles, "Założenie gildii", FileName, state, (p, -price))
                : profiles.Commit(new[] { p }, FileName, state);
            if (!ok) groups = reader.Deserialize<List<Guild>>(before);
            foreach (var online in profiles.LoadedProfiles) Sync(online);
            return ok;
        }

        public void Advance(PlayerProfile p, int season)
        {
            var g = Of(p);
            if (g != null) Update(p, () => g.Record(p.Nickname, season, DateTime.Now, config.GuildWeeklyGoal));
        }

        public bool Create(PlayerProfile p, string tag, string name)
        {
            tag = tag.ToUpperInvariant();
            if (!p.IsPersistent || Of(p) != null || p.Coins < config.GuildPrice || groups.Any(g => g.Tag == tag) ||
                !Regex.IsMatch(tag, @"^[A-Z0-9]{2,5}$") || !Regex.IsMatch(name, @"^[\p{L}0-9][\p{L}0-9 -]{1,23}$")) return false;
            var g = new Guild { Tag = tag, Name = name, Owner = p.UserId, Members = new() { p.UserId }, Season = profiles.Season };
            g.Log(p.Nickname + " • założenie");
            return Update(p, () => groups.Add(g), config.GuildPrice);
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
            var g = groups.Find(x => x.Tag == tag);
            if (!p.IsPersistent || g == null || Of(p) != null || g.Members.Count >= config.GuildSize) return false;
            if (!Update(p, () => { g.Members.Add(p.UserId); g.Log(p.Nickname + " • dołącza"); })) return false;
            invites.Remove(p.UserId);
            return true;
        }

        public bool Leave(PlayerProfile p)
        {
            var g = Of(p);
            if (g == null) return false;
            bool ok = Update(p, () =>
            {
                g.Members.Remove(p.UserId);
                g.Log(p.Nickname + " • odchodzi");
                if (g.Members.Count == 0) groups.Remove(g);
                else if (g.Owner == p.UserId) g.Owner = g.Members.First();
            });
            if (ok && g.Members.Count == 0)
                foreach (var id in invites.Where(x => x.Value.Tag == g.Tag).Select(x => x.Key).ToList()) invites.Remove(id);
            return ok;
        }

        public bool Decorate(PlayerProfile p, string color, string emblem)
        {
            var g = Of(p);
            return g != null && g.Owner == p.UserId && Regex.IsMatch(color, "^#[a-fA-F0-9]{6}$") &&
                new[] { "◆", "★", "Δ", "◎", "♛", "♥" }.Contains(emblem) &&
                Update(p, () => { g.Color = color; g.Emblem = emblem; g.Log("Zmieniono herb"); });
        }
    }
}

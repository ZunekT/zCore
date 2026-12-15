using System;
using System.Collections.Generic;
using System.Linq;
using zCore.Features;

namespace zCore.Data
{
    public sealed class RoleStats
    {
        public int Minutes { get; set; }
        public int Kills { get; set; }
        public int Deaths { get; set; }
        public int Escapes { get; set; }
        internal RoleStats Copy() => (RoleStats)MemberwiseClone();
    }

    public sealed partial class Career
    {
        public string CardNumber { get; set; }
        public bool HideCard { get; set; }
        public List<string> Showcase { get; set; } = new();
        public Dictionary<string, RoleStats> Roles { get; set; } = new();
        public Dictionary<string, int> SpecialtyRounds { get; set; } = new();

        internal RoleStats Role(string role)
        {
            if (!Roles.TryGetValue(role, out var stats)) Roles.Add(role, stats = new());
            return stats;
        }

        internal void RecordRound(string summary, string specialty)
        {
            Rounds.Insert(0, summary);
            if (Rounds.Count > 30) Rounds.RemoveRange(30, Rounds.Count - 30);
            if (string.IsNullOrEmpty(specialty)) return;
            SpecialtyRounds.TryGetValue(specialty, out int n);
            SpecialtyRounds[specialty] = n + 1;
        }

        internal string Favorite(Config config)
        {
            var id = SpecialtyRounds.OrderByDescending(x => x.Value).ThenBy(x => x.Key).FirstOrDefault().Key;
            return config.Specializations.Find(x => x.Id == id)?.Name ?? "Brak danych";
        }

        internal static bool Visible(PlayerProfile p) => p?.IsPersistent == true && !p.Career.HideCard;

        internal bool ToggleBadge(PlayerProfile p, Cosmetic badge)
        {
            if (badge?.Slot != StyleSlot.Odznaka || p.Career != this) return false;
            if (Showcase.Remove(badge.Id)) return true;
            if (Showcase.Count >= 5 || !badge.Owned(p)) return false;
            Showcase.Add(badge.Id);
            return true;
        }

        internal string Badges(Config config, PlayerProfile p)
        {
            var names = Showcase.Take(5).Select(id => config.Cosmetics.Find(x =>
                x.Id == id && x.Slot == StyleSlot.Odznaka && x.Owned(p))?.Name).Where(x => x != null);
            string label = string.Join("  ", names);
            return label.Length == 0 ? "—" : label;
        }
    }

    public partial class ProfileStore
    {
        private readonly Dictionary<string, string[]> earned = new();
        private readonly Dictionary<string, int> holders = new();

        private void IndexAwards(string id, List<string> keys)
        {
            if (earned.TryGetValue(id, out var prior))
            {
                if (keys != null && prior.SequenceEqual(keys)) return;
                foreach (var key in prior)
                    if (--holders[key] == 0) holders.Remove(key);
                earned.Remove(id);
            }
            if (keys == null || keys.Count == 0) return;
            var unique = keys.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToArray();
            earned[id] = unique;
            foreach (var key in unique)
            {
                holders.TryGetValue(key, out int count);
                holders[key] = count + 1;
            }
        }

        internal IEnumerable<(string Name, int Owners)> Rarest(PlayerProfile p, Config c)
        {
            if (!p.IsPersistent) yield break;
            var names = c.AchievementPaths.SelectMany(a => a.Tiers.Select(t => (Key: a.GetKey(t), t.Name)))
                .Where(x => p.Achievements.Contains(x.Key))
                .Select(x => (x.Name, Owners: holders.TryGetValue(x.Key, out int n) ? n : 1));
            foreach (var award in names.OrderBy(x => x.Owners).ThenBy(x => x.Name).Take(3)) yield return award;
        }
    }
}

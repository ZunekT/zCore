using System;
using System.Collections.Generic;
using System.Linq;
using zCore.Data;

namespace zCore.Features
{
    public enum SkillBranch
    {
        Survival,
        Combat,
        Hacker,
        Economy,
        Support,
    }

    public class Skill
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public SkillBranch Branch { get; set; }

        public SkillEffect Effect { get; set; }

        /// <summary>Bonus za każdy poziom umiejętności.</summary>
        public int Amount { get; set; }

        public int MaxRank { get; set; } = 3;

        /// <summary>Ile punktów trzeba wcześniej wydać w tej gałęzi.</summary>
        public int RequiredPoints { get; set; }
    }

    /// <summary>
    /// Drzewko umiejętności. Punkty daje LVL, a każdy kolejny poziom tej samej umiejętności kosztuje o 1 punkt więcej.
    /// Działanie bonusów jest w SkillEffects i w systemach, których dotyczą.
    /// </summary>
    public class SkillTree
    {
        public const int SetCount = 3;

        private const int MaxSetName = 20;

        private readonly Config config;
        private readonly ProfileStore profiles;
        private readonly LevelSystem levels;
        private readonly Wallet wallet;

        public SkillTree(Config config, ProfileStore profiles, LevelSystem levels, Wallet wallet)
        {
            this.config = config;
            this.profiles = profiles;
            this.levels = levels;
            this.wallet = wallet;
        }

        public static string GetName(SkillBranch branch)
        {
            switch (branch)
            {
                case SkillBranch.Survival: return "Przetrwanie";
                case SkillBranch.Combat: return "Walka";
                case SkillBranch.Hacker: return "Haker";
                case SkillBranch.Economy: return "Ekonomia";
                default: return "Wsparcie";
            }
        }

        public static SkillBranch? FindBranch(string name)
        {
            foreach (SkillBranch branch in Enum.GetValues(typeof(SkillBranch)))
            {
                if (string.Equals(GetName(branch), name, StringComparison.OrdinalIgnoreCase))
                    return branch;
            }

            return null;
        }

        /// <summary>Koszt wszystkich poziomów do podanego włącznie: 1 + 2 + 3...</summary>
        public static int GetTotalCost(int rank) => rank * (rank + 1) / 2;

        public int GetRank(PlayerProfile profile, Skill skill) => GetRank(profile.Skills, skill);

        public int GetSpent(PlayerProfile profile) => GetSpent(profile.Skills);

        public int GetSpent(PlayerProfile profile, SkillBranch branch) =>
            config.SkillTree.Where(s => s.Branch == branch).Sum(s => GetTotalCost(GetRank(profile, s)));

        public int GetSpent(Dictionary<string, int> skills) => config.SkillTree.Sum(s => GetTotalCost(GetRank(skills, s)));

        /// <summary>Liczba wolnych punktów. Po zmianie configu mogłaby wyjść ujemna, więc nie schodzi poniżej zera.</summary>
        public int GetFree(PlayerProfile profile) => Math.Max(0, levels.GetSkillPoints(profile) - GetSpent(profile));

        internal Config Settings => config;
        public int Health(PlayerProfile p) => Math.Min(config.HealthCap, p.PermanentHealth + GetBonus(p, SkillEffect.Health));
        public int Speed(PlayerProfile p) => Math.Min(config.SpeedCap, p.PermanentSpeed + GetBonus(p, SkillEffect.Speed));
        public int Stamina(PlayerProfile p) => Math.Min(config.StaminaCap, p.PermanentStamina + GetBonus(p, SkillEffect.Stamina));

        public int GetBonus(PlayerProfile profile, SkillEffect effect)
        {
            if (profile == null) return 0;
            var spec = profile.Specialization == null ? null : config.Specializations.Find(s => s.Id == profile.Specialization);
            int bonus = Mastery.Bonus(config, profile, spec, effect);
            if (profile.Skills.Count == 0 || config.SkillPointInterval <= 0) return bonus;

            foreach (Skill skill in config.SkillTree)
            {
                if (skill.Effect == effect)
                    bonus += GetRank(profile, skill) * skill.Amount;
            }

            return bonus;
        }

        /// <summary>Powiększa liczbę o bonus liczony w procentach.</summary>
        public int AddPercent(PlayerProfile profile, SkillEffect effect, int amount) =>
            (int)Math.Round(amount * (1 + GetBonus(profile, effect) / 100.0), MidpointRounding.AwayFromZero);

        /// <summary>Szuka po id albo po numerze z listy .umiejetnosci.</summary>
        public Skill Find(string query)
        {
            Skill skill = config.SkillTree.FirstOrDefault(s => string.Equals(s.Id, query, StringComparison.OrdinalIgnoreCase));

            if (skill == null && int.TryParse(query, out int number) && number >= 1 && number <= config.SkillTree.Count)
                skill = config.SkillTree[number - 1];

            return skill;
        }

        /// <summary>Usuwa z profilu umiejętności, których nie ma już w drzewku. Ich punkty wracają do gracza.</summary>
        public bool RemoveUnknown(PlayerProfile profile)
        {
            List<string> unknown = profile.Skills.Keys.Where(id => config.SkillTree.All(s => s.Id != id)).ToList();

            foreach (string id in unknown)
                profile.Skills.Remove(id);

            if (unknown.Count > 0)
                profiles.Save(profile);

            return unknown.Count > 0;
        }

        public bool TryLearn(PlayerProfile profile, Skill skill, out string error)
        {
            int rank = GetRank(profile, skill);
            int cost = rank + 1;
            int free = GetFree(profile);
            error = null;

            if (rank >= skill.MaxRank)
                error = $"Masz już maksymalny poziom tej umiejętności ({rank}/{skill.MaxRank}).";
            else if (GetSpent(profile, skill.Branch) < skill.RequiredPoints)
                error = $"Najpierw wydaj {skill.RequiredPoints} pkt w gałęzi {GetName(skill.Branch)} (masz {GetSpent(profile, skill.Branch)}).";
            else if (free < cost)
                error = $"Ten poziom kosztuje {cost} pkt, a masz {free}. Nowy punkt dostajesz co {config.SkillPointInterval} LVL.";

            if (error != null)
                return false;

            profile.Skills[skill.Id] = rank + 1;
            profiles.Save(profile);
            return true;
        }

        public int ResetPrice(PlayerProfile profile) =>
            profile.Season > 0 && profile.Career.FreeResetSeason != profile.Season ? 0 : config.SkillResetPrice;

        public bool TryReset(PlayerProfile profile, out string error)
        {
            error = null;
            int price = ResetPrice(profile);
            if (GetSpent(profile) == 0)
                error = "Nie masz wydanych punktów.";
            else if (profile.Coins < price)
                error = $"Reset kosztuje {price} zCoin, a masz {profile.Coins}.";
            if (error != null) return false;

            var previous = profile.Skills;
            int lastReset = profile.Career.FreeResetSeason;
            profile.Skills = new();
            profile.Career.FreeResetSeason = profile.Season;
            if (!profile.IsPersistent)
            {
                wallet.Change(profile, -price, "Reset umiejętności");
                return true;
            }
            if (price == 0 ? profiles.Commit(new[] { profile })
                : wallet.Settle(profiles, "Reset umiejętności", null, null, (profile, -price))) return true;

            profile.Skills = previous;
            profile.Career.FreeResetSeason = lastReset;
            error = "Błąd zapisu. Punkty i saldo pozostają bez zmian.";
            return false;
        }

        public bool TrySaveSet(PlayerProfile profile, int slot, string name, out string error)
        {
            error = null;

            if (slot < 1 || slot > SetCount)
                error = $"Numer zestawu musi być od 1 do {SetCount}.";
            else if (GetSpent(profile) == 0)
                error = "Nie masz wydanych punktów, więc nie ma czego zapisać.";

            if (error != null)
                return false;

            name = string.IsNullOrWhiteSpace(name) ? $"Zestaw {slot}" : name.Trim();

            profile.SkillSets.RemoveAll(s => s.Slot == slot);
            profile.SkillSets.Add(new SkillSet
            {
                Slot = slot,
                Name = name.Length > MaxSetName ? name.Substring(0, MaxSetName) : name,
                Ultimate = profile.Ultimate,
                Skills = new Dictionary<string, int>(profile.Skills),
            });
            profiles.Save(profile);
            return true;
        }

        public bool TryLoadSet(PlayerProfile profile, int slot, out string error)
        {
            SkillSet set = profile.SkillSets.FirstOrDefault(s => s.Slot == slot);
            error = null;

            if (set == null)
                error = $"Zestaw {slot} jest pusty.";
            else if (GetSpent(set.Skills) > levels.GetSkillPoints(profile))
                error = $"Ten zestaw kosztuje {GetSpent(set.Skills)} pkt, a masz łącznie {levels.GetSkillPoints(profile)}.";

            if (error != null)
                return false;

            profile.Skills = new Dictionary<string, int>(set.Skills);
            profile.Ultimate = set.Ultimate;
            profiles.Save(profile);
            return true;
        }

        private static int GetRank(Dictionary<string, int> skills, Skill skill) =>
            skills.TryGetValue(skill.Id, out int rank) ? Math.Max(0, Math.Min(rank, skill.MaxRank)) : 0;
    }
}

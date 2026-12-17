using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Enums;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features.Hacking;

namespace zCore.Features
{
    /// <summary>
    /// Umiejętności ostateczne: po jednej na gałąź drzewka, a gracz może mieć wybraną tylko jedną.
    /// Przetrwanie i Walka działają same, pozostałe uruchamia klawisz albo .ulti uzyj.
    /// </summary>
    public class Ultimates
    {
        public Action<Player, Player, int> HealAlly { get; set; } = (_, target, amount) => target.Heal(amount, false);

        private const int FreePurchaseLimit = 25;
        private const int KillsForRage = 3;
        private const int RageDamage = 15;
        private const int RageSeconds = 20;
        private const int HealAmount = 50;
        private const float HealRange = 8f;

        // Śmierć, której nie da się przetrwać: i tak zabiłaby zaraz potem albo wywołał ją administrator.
        private static readonly HashSet<DamageType> Unavoidable = new HashSet<DamageType>
        {
            DamageType.Unknown, DamageType.Custom, DamageType.Silent, DamageType.Warhead, DamageType.Decontamination,
            DamageType.Crushed, DamageType.PocketDimension, DamageType.Recontainment, DamageType.FriendlyFireDetector,
        };

        private readonly Config config;
        private readonly ProfileStore profiles;
        private readonly SkillTree skills;
        private readonly HackSystem hacking;
        private readonly Dictionary<string, DateTime> readyAt = new();

        public Func<bool> TimeShift { get; set; } = () => false;
        public int Remaining(string id) => readyAt.TryGetValue(id, out var time)
            ? (int)Math.Max(0, Math.Ceiling((time - DateTime.UtcNow).TotalSeconds)) : 0;

        public string Status(PlayerProfile p)
        {
            if (!p.Ultimate.HasValue || !Has(p, p.Ultimate.Value)) return null;
            var branch = p.Ultimate.Value;
            string name = GetName(branch);
            string id = p.UserId;
            if (branch == SkillBranch.Combat)
            {
                if (rageUntil.TryGetValue(id, out var until) && until > DateTime.UtcNow)
                    return $"{name}  {Math.Ceiling((until - DateTime.UtcNow).TotalSeconds)} s";
                lifeKills.TryGetValue(id, out int kills);
                return kills >= KillsForRage ? "Szał • następne życie" : $"Szał  {kills}/{KillsForRage}";
            }
            if (used.Contains(id)) return name + " • następna runda";
            if (branch == SkillBranch.Survival) return name + " • pasywna";
            int seconds = Remaining(id);
            return seconds > 0 ? $"{name}  {seconds / 60}:{seconds % 60:00}" : name + " • gotowa";
        }

        private readonly HashSet<string> used = new HashSet<string>();
        private readonly HashSet<string> freePurchases = new HashSet<string>();
        private readonly Dictionary<string, int> lifeKills = new Dictionary<string, int>();
        private readonly Dictionary<string, DateTime> rageUntil = new Dictionary<string, DateTime>();
        private readonly Dictionary<string, DateTime> protectedUntil = new Dictionary<string, DateTime>();

        public Ultimates(Config config, ProfileStore profiles, SkillTree skills, HackSystem hacking)
        {
            this.config = config;
            this.profiles = profiles;
            this.skills = skills;
            this.hacking = hacking;
        }

        public static string GetName(SkillBranch branch)
        {
            switch (branch)
            {
                case SkillBranch.Survival: return "Nieśmiertelny";
                case SkillBranch.Combat: return "Szał bojowy";
                case SkillBranch.Hacker: return "Wytrych";
                case SkillBranch.Economy: return "Na koszt firmy";
                default: return "Fala leczenia";
            }
        }

        public static string GetDescription(SkillBranch branch)
        {
            switch (branch)
            {
                case SkillBranch.Survival: return "raz na rundę śmiertelne trafienie zostawia 1 HP i daje 2 s nietykalności (działa samo)";
                case SkillBranch.Combat: return $"po {KillsForRage} zabójstwach w jednym życiu +{RageDamage}% obrażeń na {RageSeconds} s (działa samo)";
                case SkillBranch.Hacker: return "od razu kończy trwające hakowanie sukcesem (klawisz)";
                case SkillBranch.Economy: return $"raz na rundę następny zakup do {FreePurchaseLimit} zCoin jest darmowy (klawisz)";
                default: return $"leczy Ciebie i sojuszników obok o {HealAmount} HP (klawisz)";
            }
        }

        public void ResetRound()
        {
            used.Clear();
            readyAt.Clear();
            freePurchases.Clear();
            lifeKills.Clear();
            rageUntil.Clear();
            protectedUntil.Clear();
        }

        /// <summary>Czy gracz wybrał tę umiejętność i nadal ma dość punktów w jej gałęzi.</summary>
        public bool Has(PlayerProfile profile, SkillBranch branch) =>
            profile != null && profile.Ultimate == branch && config.SkillPointInterval > 0 && skills.GetSpent(profile, branch) >= config.UltimateRequiredPoints;

        public bool TrySelect(PlayerProfile profile, SkillBranch branch, out string error)
        {
            int spent = skills.GetSpent(profile, branch);

            if (spent < config.UltimateRequiredPoints)
            {
                error = $"Najpierw wydaj {config.UltimateRequiredPoints} pkt w gałęzi {SkillTree.GetName(branch)} (masz {spent}).";
                return false;
            }

            error = null;
            profile.Ultimate = branch;
            profiles.Save(profile);
            return true;
        }

        public void OnKeyPressed(Player player)
        {
            if (!TryUse(player, out string error))
                Overlay.Toast(player, Overlay.Red, "UMIEJĘTNOŚĆ OSTATECZNA", error, 3f);
        }

        public bool TryUse(Player player, out string error)
        {
            PlayerProfile profile = profiles.Get(player);
            SkillBranch? branch = profile?.Ultimate;

            if (branch == null || !Has(profile, branch.Value))
                error = "Nie masz wybranej umiejętności. Wpisz w konsoli .ulti";
            else if (branch == SkillBranch.Survival || branch == SkillBranch.Combat)
                error = $"{GetName(branch.Value)} działa bez klawisza";
            else if (!Round.IsStarted || Round.IsEnded || !player.IsAlive || !player.IsHuman)
                error = "Możesz jej użyć tylko w rundzie jako żywy człowiek";
            else if (Remaining(profile.UserId) > 0)
                error = $"Odnowienie za {Remaining(profile.UserId)} s";
            else if (used.Contains(profile.UserId))
                error = "Już jej użyłeś w tej rundzie";
            else
                error = Run(player, profile, branch.Value);

            if (error != null)
                return false;

            if (config.ActiveUltimateCooldown > 0 && branch != SkillBranch.Economy)
                readyAt[profile.UserId] = DateTime.UtcNow.AddSeconds(config.ActiveUltimateCooldown * (TimeShift() ? .5 : 1));
            else
                used.Add(profile.UserId);
            profile.UltimatesUsed++;
            profile.IsDirty = true;
            Overlay.Toast(player, Overlay.Purple, GetName(branch.Value).ToUpperInvariant(), GetUsedText(branch.Value), 4f);
            return true;
        }

        public bool HasFreePurchase(PlayerProfile profile, long price) =>
            price > 0 && price <= FreePurchaseLimit && freePurchases.Contains(profile.UserId);

        public void TakeFreePurchase(PlayerProfile profile) => freePurchases.Remove(profile.UserId);

        /// <summary>Zwraca true, gdy gracz przeżywa śmiertelne trafienie.</summary>
        public bool TrySurvive(Player player, DamageType type)
        {
            if (player == null || !player.IsHuman || Unavoidable.Contains(type) || !Round.IsStarted || Round.IsEnded)
                return false;

            PlayerProfile profile = profiles.Get(player);

            if (!Has(profile, SkillBranch.Survival) || !used.Add(profile.UserId))
                return false;

            protectedUntil[profile.UserId] = DateTime.UtcNow.AddSeconds(2);
            profile.UltimatesUsed++;
            profile.IsDirty = true;
            player.Health = 1;
            Overlay.Toast(player, Overlay.Purple, "NIEŚMIERTELNY", "Przeżywasz śmiertelne trafienie. Uciekaj!", 4f);
            return true;
        }

        public bool IsProtected(Player player, DamageType type) =>
            player.UserId != null && !Unavoidable.Contains(type) && protectedUntil.TryGetValue(player.UserId, out DateTime until) && until > DateTime.UtcNow;

        public int GetDamageBonus(PlayerProfile profile) =>
            rageUntil.TryGetValue(profile.UserId, out DateTime until) && until > DateTime.UtcNow ? RageDamage : 0;

        public void OnKill(Player killer, PlayerProfile profile)
        {
            if (killer.IsHuman && CountKill(profile))
                Overlay.Toast(killer, Overlay.Purple, "SZAŁ BOJOWY", $"+{RageDamage}% obrażeń przez {RageSeconds} s", 4f);
        }

        /// <summary>Dolicza zabójstwo w tym życiu i zwraca true, gdy właśnie zaczyna się szał.</summary>
        public bool CountKill(PlayerProfile profile)
        {
            int kills = (lifeKills.TryGetValue(profile.UserId, out int current) ? current : 0) + 1;
            lifeKills[profile.UserId] = kills;

            if (kills != KillsForRage || !Has(profile, SkillBranch.Combat))
                return false;

            profile.UltimatesUsed++;
            profile.IsDirty = true;
            rageUntil[profile.UserId] = DateTime.UtcNow.AddSeconds(RageSeconds);
            return true;
        }

        public void ForgetLife(string userId)
        {
            if (userId == null)
                return;

            lifeKills.Remove(userId);
            rageUntil.Remove(userId);
            protectedUntil.Remove(userId);
        }

        private static string GetUsedText(SkillBranch branch)
        {
            switch (branch)
            {
                case SkillBranch.Hacker: return "Zabezpieczenia złamane";
                case SkillBranch.Economy: return $"Następny zakup do {FreePurchaseLimit} zCoin jest darmowy";
                default: return $"Ty i sojusznicy obok dostajecie {HealAmount} HP";
            }
        }

        /// <summary>Uruchamia umiejętność i zwraca błąd albo null.</summary>
        private string Run(Player player, PlayerProfile profile, SkillBranch branch)
        {
            if (branch == SkillBranch.Hacker)
                return hacking.TryFinish(player) ? null : "Najpierw zacznij hakować";

            if (branch == SkillBranch.Economy)
            {
                freePurchases.Add(profile.UserId);
                return null;
            }

            List<Player> targets = SkillEffects.GetAllies(Player.List.Where(p => p.IsAlive && p.IsHuman), player, HealRange).ToList();
            targets.Add(player);
            targets.RemoveAll(p => p.Health >= p.MaxHealth);

            if (targets.Count == 0)
                return "Nikt obok nie jest ranny";

            foreach (Player target in targets)
            {
                HealAlly(player, target, HealAmount);

                if (target != player)
                    Overlay.Toast(target, Overlay.Green, "FALA LECZENIA", $"Leczy Cię {Ui.Safe(player.Nickname)}", 3f);
            }

            return null;
        }
    }
}

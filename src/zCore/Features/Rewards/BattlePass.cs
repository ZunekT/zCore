using InventorySystem.Items;
using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    public class PassReward
    {
        public int Tier { get; set; }

        /// <summary>Nagroda tylko dla graczy, którzy kupili wersję premium.</summary>
        public bool Premium { get; set; }

        public int Coins { get; set; }

        public int Xp { get; set; }

        public int SkillPoints { get; set; }

        public ItemType Item { get; set; } = ItemType.None;

        internal API.PassPrize Extension { get; set; }

        public string Describe()
        {
            if (Extension != null) return $"{Ui.Safe(Extension.Name)} • {Coins} zCoin";
            List<string> parts = new List<string>();

            if (Coins > 0)
                parts.Add($"{Coins} zCoin");

            if (Xp > 0)
                parts.Add($"{Xp} XP");

            if (SkillPoints > 0)
                parts.Add(SkillPoints == 1 ? "punkt umiejętności" : $"punkty umiejętności: {SkillPoints}");

            if (Item != ItemType.None)
                parts.Add($"przedmiot {Item}");

            return string.Join(" + ", parts);
        }

        /// <summary>Pod tym kluczem profil pamięta odebraną nagrodę.</summary>
        public string GetKey() => Extension != null ? "api:" + Extension.Id : Premium ? $"{Tier}p" : Tier.ToString();
    }

    /// <summary>Battle pass: XP zdobyte w sezonie odblokowuje kolejne poziomy z nagrodami.</summary>
    public class BattlePass
    {
        private readonly Config config;
        private readonly ProfileStore profiles;
        private readonly LevelSystem levels;
        private readonly Wallet wallet;
        private readonly SkillTree skills;

        public BattlePass(Config config, ProfileStore profiles, LevelSystem levels, Wallet wallet, SkillTree skills)
        {
            this.config = config;
            this.profiles = profiles;
            this.levels = levels;
            this.wallet = wallet;
            this.skills = skills;
        }

        public int MaxTier => config.BattlePassRewards.Count == 0 ? 0 : config.BattlePassRewards.Max(r => r.Tier);

        public int GetTier(PlayerProfile profile) => (int)Math.Min(MaxTier, profile.SeasonXp / Math.Max(1, config.PassXpPerTier));

        internal IEnumerable<PassReward> Rewards(PlayerProfile profile)
        {
            foreach (var reward in config.BattlePassRewards) yield return reward;
            var api = profiles.Extensions;
            if (!profile.IsPersistent || api == null) yield break;
            var prizes = api.PassPrizes.Items;
            if (prizes.Count == 0) yield break;
            int max = MaxTier;
            foreach (var prize in prizes)
                if (prize.Tier <= max && api.WithinCap(prize.Coins))
                    yield return new PassReward { Extension = prize, Coins = prize.Coins, Tier = prize.Tier, Premium = prize.Premium };
        }

        public List<PassReward> GetAvailable(PlayerProfile profile)
        {
            int tier = GetTier(profile);

            return Rewards(profile)
                .Where(r => r.Tier > 0 && r.Tier <= tier && (!r.Premium || profile.HasPremiumPass) && !profile.ClaimedRewards.Contains(r.GetKey()))
                .OrderBy(r => r.Tier)
                .ToList();
        }

        /// <summary>Dolicza XP sezonu i zwraca true, gdy odblokowało się coś do odebrania.</summary>
        public bool AddXp(PlayerProfile profile, long amount)
        {
            int oldTier = GetTier(profile);
            profile.SeasonXp += amount;
            profile.IsDirty = true;
            int tier = GetTier(profile);

            return tier > oldTier && GetAvailable(profile).Any(r => r.Tier > oldTier);
        }

        public void OnXpEarned(Player player, PlayerProfile profile, long amount)
        {
            // Ułamki przepadają, ale bonus nigdy nie odejmuje XP.
            amount += amount * skills.GetBonus(profile, SkillEffect.PassXp) / 100;

            if (AddXp(profile, amount) && config.PassEnabled)
                Ui.Notify(player, Overlay.Purple, $"BATTLE PASS {GetTier(profile)}", "Nowa nagroda! Odbierz ją w konsoli: .pass odbierz");
        }

        public bool TryBuyPremium(PlayerProfile profile, out string error)
        {
            error = null;

            if (!profile.IsPersistent)
                error = "Twój profil nie jest zapisywany, więc premium by przepadło. Wyłącz Do Not Track w ustawieniach gry.";
            else if (profile.HasPremiumPass)
                error = "Masz już premium w tym sezonie.";
            else if (profile.Coins < config.PassPremiumPrice)
                error = $"Premium kosztuje {config.PassPremiumPrice} zCoin, a masz {profile.Coins}.";

            if (error != null)
                return false;

            profile.HasPremiumPass = true;
            wallet.Change(profile, -config.PassPremiumPrice, "Battle pass premium");
            profiles.Save(profile);
            return true;
        }

        /// <summary>Wydaje wszystko, co się da. Przedmioty, których teraz nie można dostać, czekają dalej.</summary>
        public List<PassReward> Claim(Player player, PlayerProfile profile, out string itemProblem)
        {
            List<PassReward> claimed = new List<PassReward>();
            itemProblem = null;

            foreach (PassReward reward in GetAvailable(profile))
            {
                if (reward.Extension != null)
                {
                    if (profiles.Extensions?.Claim(profile, reward.Extension, GetTier(profile), profile.Season) == true)
                        claimed.Add(reward);
                    else itemProblem = "Nie udało się zatwierdzić nagrody API.";
                    continue;
                }

                if (reward.Item != ItemType.None)
                {
                    if (!Shop.CanUseInRound(player, Audience.Human, config.PassItemsAvailableAfter, out string problem) || !Shop.CanReceiveItem(player, out problem))
                    {
                        itemProblem = problem;
                        continue;
                    }

                    if (player.AddItem(reward.Item) == null)
                    {
                        itemProblem = "Nie udało się wydać przedmiotu. Zgłoś to administracji.";
                        continue;
                    }
                }

                profile.ClaimedRewards.Add(reward.GetKey());
                profile.BonusSkillPoints += reward.SkillPoints;
                wallet.Change(profile, reward.Coins, $"Battle pass, poziom {reward.Tier}");
                claimed.Add(reward);
            }

            if (claimed.Count > 0)
            {
                int xp = claimed.Sum(r => r.Xp);
                if (xp > 0 && !levels.GiveXp(player, xp, "battle pass", false))
                    itemProblem = "Przyznanie XP zostało anulowane.";
                profiles.Save(profile);
            }

            return claimed;
        }

        /// <summary>Na koniec sezonu oddaje nieodebrane zCoiny, XP i punkty. Przedmioty przepadają.</summary>
        public void GiveLeftovers(PlayerProfile profile)
        {
            if (!config.PassEnabled)
                return;

            List<PassReward> rewards = GetAvailable(profile);
            long coins = 0;
            foreach (var reward in rewards.Where(r => r.Extension != null))
                if (profiles.Extensions?.Claim(profile, reward.Extension, GetTier(profile), profile.Season) == true)
                    coins += reward.Coins;
            coins += wallet.Change(profile, rewards.Where(r => r.Extension == null).Sum(r => (long)r.Coins), "Nieodebrane nagrody battle passa");
            int points = rewards.Sum(r => r.SkillPoints);
            int xp = rewards.Sum(r => r.Xp);

            profile.BonusSkillPoints += points;
            if (!levels.TryApplyXp(profile, xp, "nieodebrane nagrody battle passa", out _)) xp = 0;

            if (coins > 0 || points > 0 || xp > 0)
                profile.Notices.Add($"Nieodebrane nagrody battle passa z poprzedniego sezonu: {coins} zCoin, {xp} XP, punkty umiejętności: {points}");
        }
    }
}

using InventorySystem.Items;
using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    public class CrateReward
    {
        public string Name { get; set; } = string.Empty;

        /// <summary>Szansa względem sumy wag wszystkich nagród.</summary>
        public int Weight { get; set; }

        public ItemType Item { get; set; } = ItemType.None;

        public int Coins { get; set; }
    }

    public class Crates
    {
        private readonly Config config;
        private readonly ProfileStore profiles;
        private readonly LevelSystem levels;
        private readonly Wallet wallet;
        private readonly SkillTree skills;
        private readonly Random random = new Random();
        private readonly Dictionary<string, int> opened = new Dictionary<string, int>();

        public Crates(Config config, ProfileStore profiles, LevelSystem levels, Wallet wallet, SkillTree skills)
        {
            this.config = config;
            this.profiles = profiles;
            this.levels = levels;
            this.wallet = wallet;
            this.skills = skills;
        }

        public IEnumerable<CrateReward> Rewards => config.CrateRewards.Where(r => r.Weight > 0);

        public void ResetRound() => opened.Clear();

        public int GetOpened(string userId) => opened.TryGetValue(userId, out int count) ? count : 0;

        public double GetChance(PlayerProfile profile, CrateReward reward) => 100.0 * GetWeight(profile, reward) / Rewards.Sum(r => GetWeight(profile, r));

        /// <summary>Wybiera nagrodę dla liczby z przedziału od 0 do 1 (bez 1).</summary>
        public CrateReward Pick(PlayerProfile profile, double roll)
        {
            double left = roll * Rewards.Sum(r => GetWeight(profile, r));

            foreach (CrateReward reward in Rewards)
            {
                left -= GetWeight(profile, reward);

                if (left < 0)
                    return reward;
            }

            return Rewards.LastOrDefault();
        }

        public bool TryOpen(Player player, PlayerProfile profile, out string response)
        {
            if (Plugin.Instance?.Staff?.On("crates", player) == false) { response = "Skrzynki są chwilowo wyłączone."; return false; }
            if (!CanOpen(player, profile, out response))
                return false;

            CrateReward reward = Pick(profile, random.NextDouble());

            if (reward == null || (reward.Item != ItemType.None && player.AddItem(reward.Item) == null))
            {
                response = "Skrzynka jest źle skonfigurowana. Nic nie zapłaciłeś. Zgłoś to administracji.";
                return false;
            }

            profile.CratesOpened++;
            opened[profile.UserId] = GetOpened(profile.UserId) + 1;
            wallet.Change(profile, -config.CratePrice, $"Skrzynka: {reward.Name}");

            if (reward.Coins > 0)
                wallet.Change(profile, reward.Coins, "Wygrana ze skrzynki");

            profiles.Save(profile);

            Overlay.Toast(player, Overlay.Purple, "SKRZYNKA", reward.Name);
            response = $"{Ui.Good("Ze skrzynki wypada:")} <b>{reward.Name}</b> (szansa {GetChance(profile, reward):0.#}%). Masz {Ui.Coins(profile.Coins)}.";
            return true;
        }

        /// <summary>Umiejętność powiększa wagę rzadkich nagród, czyli tych poniżej średniej.</summary>
        private double GetWeight(PlayerProfile profile, CrateReward reward)
        {
            int luck = skills.GetBonus(profile, SkillEffect.CrateLuck);
            return luck > 0 && reward.Weight < Rewards.Average(r => r.Weight) ? reward.Weight * (1 + luck / 100.0) : reward.Weight;
        }

        private bool CanOpen(Player player, PlayerProfile profile, out string error)
        {
            int count = GetOpened(profile.UserId);
            error = null;

            if (!levels.MeetsLevel(profile, config.CrateRequiredLevel))
                error = $"Skrzynki są dostępne od {config.CrateRequiredLevel} LVL. Masz {profile.Level}.";
            else if (config.CrateLimit > 0 && count >= config.CrateLimit)
                error = $"Osiągnięto limit skrzynek na tę rundę ({count}/{config.CrateLimit}).";
            else if (profile.Coins < config.CratePrice)
                error = $"Nie stać Cię. Cena: {config.CratePrice} zCoin, masz: {profile.Coins} zCoin.";

            return error == null
                && Shop.CanUseInRound(player, Audience.Human, config.CrateAvailableAfter, out error)
                && Shop.CanReceiveItem(player, out error);
        }
    }
}

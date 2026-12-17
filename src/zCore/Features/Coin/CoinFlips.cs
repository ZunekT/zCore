using InventorySystem.Items;
using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using Exiled.API.Features.Items;
using MEC;
using PlayerRoles;
using Scp914;
using zCore.Data;

namespace zCore.Features.Coin
{
    /// <summary>Obsługuje rzut monetą: limity, losowanie efektu i komunikaty.</summary>
    public class CoinFlips
    {
        // Tyle trwa animacja rzutu, więc efekt pojawia się razem z wynikiem.
        private const float FlipTime = 2f;

        private readonly Config config;
        private readonly ProfileStore profiles;
        private readonly SkillTree skills;
        private readonly Random random = new Random();

        // Numery seryjne monet, które przeszły przez SCP-914.
        private readonly HashSet<ushort> charged = new HashSet<ushort>();

        // Monety z SCP-914 zaliczone już do osiągnięcia.
        private readonly HashSet<ushort> counted = new HashSet<ushort>();
        private readonly Dictionary<ushort, int> usesLeft = new Dictionary<ushort, int>();
        private readonly Dictionary<string, DateTime> nextFlip = new Dictionary<string, DateTime>();

        public CoinFlips(Config config, ProfileStore profiles, Wallet wallet, SkillTree skills)
        {
            this.config = config;
            this.profiles = profiles;
            this.skills = skills;
            Actions = new CoinActions(profiles, wallet, random);
            All = CoinCatalog.Create(Actions, config);
        }

        /// <summary>Wywoływane po każdym rzucie gracza, który dał efekt.</summary>
        public event Action<Player, CoinEffect> Flipped;

        /// <summary>Event rundy: każdy rzut losuje dwa efekty.</summary>
        public Func<bool> Anomaly { get; set; } = () => false;
        public Func<bool> IsDouble { get; set; } = () => false;

        public CoinActions Actions { get; }

        public IReadOnlyList<CoinEffect> All { get; }

        public List<CoinEffect> Enabled => All.Where(e => !config.CoinDisabledEffects.Contains(e.Id)).ToList();

        public static string GetName(CoinKind kind)
        {
            switch (kind)
            {
                case CoinKind.Positive: return "Pozytywny";
                case CoinKind.Neutral: return "Neutralny";
                default: return "Negatywny";
            }
        }

        public static string GetColor(CoinKind kind)
        {
            switch (kind)
            {
                case CoinKind.Positive: return "#7CFC00";
                case CoinKind.Neutral: return "#87cefa";
                default: return "#ff6b6b";
            }
        }

        public static string GetName(CoinRarity rarity)
        {
            switch (rarity)
            {
                case CoinRarity.Common: return "Zwykły";
                case CoinRarity.Uncommon: return "Niezwykły";
                case CoinRarity.Rare: return "Rzadki";
                case CoinRarity.Epic: return "Epicki";
                case CoinRarity.Legendary: return "Legendarny";
                default: return "Mityczny";
            }
        }

        public static string GetColor(CoinRarity rarity)
        {
            switch (rarity)
            {
                case CoinRarity.Common: return "#c8c8c8";
                case CoinRarity.Uncommon: return "#5fd35f";
                case CoinRarity.Rare: return "#4da6ff";
                case CoinRarity.Epic: return "#b266ff";
                case CoinRarity.Legendary: return "#ffaa00";
                default: return "#ff4d6d";
            }
        }

        public void ResetRound()
        {
            usesLeft.Clear();
            nextFlip.Clear();
            charged.Clear();
            counted.Clear();
            Actions.ResetRound();
        }

        public bool IsCharged(ushort serial) => !config.CoinRequiresScp914 || charged.Contains(serial);

        /// <summary>SCP-914 na Fine zamienia zwykłą monetę w monetę z efektami. Zwraca false, gdy plugin nie ma tu nic do zrobienia.</summary>
        public bool OnUpgrade(ItemType item, Scp914KnobSetting setting) =>
            config.CoinEnabled && config.CoinRequiresScp914 && item == ItemType.Coin && setting == Scp914KnobSetting.Fine;

        /// <summary>Zwraca false, gdy moneta już wcześniej dawała efekty. Ponowne ulepszenie nie odnawia rzutów.</summary>
        public bool Charge(ushort serial) => charged.Add(serial);

        public void OnItemChanged(Player player, Item item)
        {
            if (!config.CoinEnabled || !config.CoinRequiresScp914 || item == null || item.Type != ItemType.Coin || !player.IsHuman)
                return;

            if (!charged.Contains(item.Serial))
                Overlay.Coin(player, "#9a9a9a", "ZWYKŁA MONETA", "Nie daje żadnych efektów", "Wrzuć ją do SCP-914 na ustawieniu Fine", 3f);
            else
                Overlay.Coin(player, Overlay.Gold, "MONETA Z SCP-914", "Rzuć nią, a wylosujesz efekt", FormatUses(GetUses(item.Serial)), 3f);
        }

        /// <summary>
        /// Szansa każdego efektu: najpierw rodzaj, potem rzadkość w tym rodzaju, a na końcu równo między efektami tej samej rzadkości.
        /// Suma szans to zawsze 1.
        /// </summary>
        public Dictionary<CoinEffect, double> GetChances(IEnumerable<CoinEffect> effects, PlayerProfile profile)
        {
            double luck = 1 + skills.GetBonus(profile, SkillEffect.CoinLuck) / 100.0;
            Dictionary<CoinEffect, double> weights = new Dictionary<CoinEffect, double>();

            foreach (IGrouping<CoinKind, CoinEffect> kind in effects.GroupBy(e => e.Kind))
            {
                List<IGrouping<CoinRarity, CoinEffect>> rarities = kind.GroupBy(e => e.Rarity).Where(r => GetWeight(r.Key) > 0).ToList();
                double raritySum = rarities.Sum(r => GetWeight(r.Key));

                foreach (IGrouping<CoinRarity, CoinEffect> rarity in rarities)
                {
                    foreach (CoinEffect effect in rarity)
                        weights[effect] = GetWeight(kind.Key) * (kind.Key == CoinKind.Positive ? luck : 1) * GetWeight(rarity.Key) / raritySum / rarity.Count();
                }
            }

            double sum = weights.Values.Sum();
            return weights.Where(w => w.Value > 0).ToDictionary(w => w.Key, w => w.Value / sum);
        }

        /// <summary>Wybiera efekt dla liczby z przedziału od 0 do 1 (bez 1).</summary>
        public CoinEffect Pick(IEnumerable<CoinEffect> effects, PlayerProfile profile, double roll)
        {
            Dictionary<CoinEffect, double> chances = GetChances(effects, profile);

            foreach (KeyValuePair<CoinEffect, double> chance in chances)
            {
                roll -= chance.Value;

                if (roll < 0)
                    return chance.Key;
            }

            return chances.Keys.LastOrDefault();
        }

        public void OnFlip(Player player, Item coin)
        {
            PlayerProfile profile = profiles.Get(player);

            if (!config.CoinEnabled || profile == null || coin == null || !player.IsHuman || !Round.IsStarted || Round.IsEnded)
                return;

            if (!IsCharged(coin.Serial))
            {
                OnItemChanged(player, coin);
                return;
            }

            // Moneta wyrzucona podczas ostatniego rzutu nie daje kolejnych losowań.
            if (config.CoinUses > 0 && usesLeft.TryGetValue(coin.Serial, out int uses) && uses == 0)
            {
                if (!nextFlip.TryGetValue(profile.UserId, out DateTime pending) || pending <= DateTime.UtcNow)
                    player.RemoveItem(coin, true);

                return;
            }

            DateTime now = DateTime.UtcNow;

            if (nextFlip.TryGetValue(profile.UserId, out DateTime next) && next > now)
            {
                // Podczas animacji nie zasłaniamy napisu o kręcącej się monetce.
                if ((next - now).TotalSeconds < config.CoinCooldown - FlipTime)
                    Overlay.Coin(player, "#9a9a9a", "MONETKA", "Moneta musi odpocząć", $"Jeszcze {Math.Ceiling((next - now).TotalSeconds)} s", 2f);

                return;
            }

            if (charged.Contains(coin.Serial) && counted.Add(coin.Serial))
                profile.UpgradedCoins++;

            nextFlip[profile.UserId] = now.AddSeconds(Math.Max(FlipTime, config.CoinCooldown));
            bool isSaved = random.Next(100) < skills.GetBonus(profile, SkillEffect.CoinSaver);
            int left = isSaved ? GetUses(coin.Serial) : TakeUse(coin.Serial);

            Overlay.Coin(player, Overlay.Gold, "MONETKA", "Moneta wiruje w powietrzu...", FormatUses(left), FlipTime + 0.5f);

            ushort serial = coin.Serial;
            RoleTypeId role = player.Role.Type;

            Timing.CallDelayed(FlipTime, () =>
            {
                if (Plugin.Instance == null || Plugin.Instance.Coins != this || !player.IsConnected)
                    return;

                // Zużyta moneta znika przed efektem, żeby zwolnić miejsce na nagrodę.
                if (left == 0)
                    player.RemoveItem(serial, true);

                if (!player.IsAlive || player.Role.Type != role || Round.IsEnded)
                    return;

                CoinEffect effect = RunRandom(player, FormatUses(left));

                if (effect != null)
                    Flipped?.Invoke(player, effect);

                if (IsDouble())
                    RunSecond(player);
            });
        }

        // Z opóźnieniem, żeby gracz zdążył przeczytać pierwszy efekt.
        private void RunSecond(Player player)
        {
            RoleTypeId role = player.Role.Type;

            Timing.CallDelayed(2.5f, () =>
            {
                if (Plugin.Instance?.Coins == this && player.IsConnected && player.IsAlive && player.Role.Type == role && !Round.IsEnded)
                    RunRandom(player, "Drugi efekt z eventu Podwójne monetki");
            });
        }

        /// <summary>Losuje, aż trafi na efekt, który da się teraz wykonać, i go zwraca.</summary>
        public CoinEffect RunRandom(Player player, string footer)
        {
            List<CoinEffect> candidates = Enabled;

            while (candidates.Count > 0)
            {
                CoinEffect effect = Pick(candidates, profiles.Get(player), random.NextDouble());

                if (effect == null || Run(player, effect, footer))
                    return effect;

                candidates.Remove(effect);
            }

            return null;
        }

        public bool Run(Player player, CoinEffect effect, string footer)
        {
            string text = effect.Run(player);

            if (text == null)
                return false;

            string header = $"{GetName(effect.Rarity).ToUpperInvariant()}  <color={GetColor(effect.Kind)}>{GetName(effect.Kind).ToUpperInvariant()}</color>";

            Overlay.Coin(player, GetColor(effect.Rarity), header, text, footer, 6f);
            Ui.Print(player, $"Monetka: {Ui.Color(GetName(effect.Rarity), GetColor(effect.Rarity))}, {Ui.Color(GetName(effect.Kind).ToLowerInvariant(), GetColor(effect.Kind))} - {text}");

            if (effect.Rarity == CoinRarity.Mythic && config.CoinAnnounceMythic)
            {
                foreach (Player other in Player.List)
                {
                    if (other != player)
                        Overlay.Toast(other, GetColor(CoinRarity.Mythic), "MITYCZNA MONETKA", $"{Ui.Safe(player.Nickname)}: {effect.Name}");
                }
            }

            return true;
        }

        /// <summary>Zużywa jeden rzut i zwraca, ile zostało (-1 = bez limitu).</summary>
        public int TakeUse(ushort serial)
        {
            if (config.CoinUses <= 0)
                return -1;

            int left = Math.Max(0, GetUses(serial) - 1);
            usesLeft[serial] = left;
            return left;
        }

        private int GetUses(ushort serial) =>
            config.CoinUses <= 0 ? -1 : usesLeft.TryGetValue(serial, out int left) ? left : config.CoinUses;

        private static string FormatUses(int left) =>
            left < 0 ? string.Empty : left == 0 ? "To był ostatni rzut tą monetą" : $"Pozostałe rzuty: {left}";

        private static double GetWeight(Dictionary<CoinRarity, int> weights, CoinRarity rarity) =>
            weights.TryGetValue(rarity, out int weight) ? Math.Max(0, weight) : 0;

        private double GetWeight(CoinRarity rarity) => GetWeight(config.CoinRarityChances, rarity);

        private double GetWeight(CoinKind kind)
        {
            switch (kind)
            {
                case CoinKind.Positive: return Math.Max(0, config.CoinPositiveChance) * (Anomaly() ? 2 : 1);
                case CoinKind.Neutral: return Math.Max(0, config.CoinNeutralChance);
                default: return Math.Max(0, config.CoinNegativeChance);
            }
        }
    }
}

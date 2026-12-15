using System.Collections.Generic;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.API
{
    public sealed partial class CoreApi
    {
        private PlayerProfile Resolve(Player player) =>
            closed || player == null || !player.IsConnected || player.DoNotTrack ? null : store.Get(player);

        private bool Live(PlayerProfile p) => !closed && p?.IsPersistent == true &&
            p.UserId != null && store.Cached(p.UserId) == p;

        public bool TryGrantCoins(Player player, int coins, string operationId) =>
            GrantCoins(Resolve(player), coins, operationId);

        internal bool GrantCoins(PlayerProfile p, int amount, string key) =>
            Live(p) && amount > 0 && amount <= cap && key != null && store.RecordReceipt(p, key, wallet, amount);

        public long? Balance(Player player, Currency currency)
        {
            var p = Resolve(player);
            return Live(p) && Currencies.Has(currency) ? BalanceOf(p, currency.Id) : null;
        }

        private static long BalanceOf(PlayerProfile p, string id) => id == Currency.Coins
            ? p.Coins : p.Career.ExtensionBalances.TryGetValue(id, out long value) ? value : 0;

        public bool TryCredit(Player player, Currency currency, int amount, string operationId) =>
            Credit(Resolve(player), currency, amount, operationId);

        internal bool Credit(PlayerProfile p, Currency currency, int amount, string key)
        {
            if (!Live(p) || !Currencies.Has(currency) || key == null || amount <= 0 || amount > cap) return false;
            var balances = p.Career.ExtensionBalances;
            bool exists = balances.TryGetValue(currency.Id, out long before);
            if (before < 0 || before > long.MaxValue - amount) return false;
            balances[currency.Id] = before + amount;
            if (store.RecordReceipt(p, key, scope: "currency/" + currency.Id)) return true;
            if (exists) balances[currency.Id] = before;
            else balances.Remove(currency.Id);
            return false;
        }

        public bool Owns(Player player, StoreProduct product)
        {
            var p = Resolve(player);
            return Live(p) && Products.Has(product) && p.Career.ExtensionProducts.Contains(product.Id);
        }

        public bool TryPurchase(Player player, StoreProduct product) => Purchase(Resolve(player), product);

        internal bool Purchase(PlayerProfile p, StoreProduct product)
        {
            if (!Live(p) || !Products.Has(product)) return false;
            var currency = Currencies.Find(product.CurrencyId);
            if (currency == null && product.CurrencyId != Currency.Coins) return false;
            var owned = p.Career.ExtensionProducts;
            if (owned.Contains(product.Id) || BalanceOf(p, product.CurrencyId) < product.Price ||
                !CanBuy(p, product.Id, product.Price, product.CurrencyId, true) ||
                !Products.Has(product) || (currency != null && !Currencies.Has(currency))) return false;

            long before = BalanceOf(p, product.CurrencyId);
            if (before < product.Price || !owned.Add(product.Id)) return false;
            if (currency == null)
            {
                if (wallet.Settle(store, "Sklep API • " + product.Id, null, null, (p, -product.Price))) return true;
            }
            else
            {
                p.Career.ExtensionBalances[currency.Id] = before - product.Price;
                if (store.Commit(new[] { p })) return true;
                p.Career.ExtensionBalances[currency.Id] = before;
            }
            owned.Remove(product.Id);
            return false;
        }

        private bool Unlock(PlayerProfile p, ICollection<string> unlocked, string key, int coins, string scope)
        {
            if (!Live(p) || coins > cap || unlocked.Contains(key)) return false;
            unlocked.Add(key);
            if (store.RecordReceipt(p, key, wallet, coins, scope, out bool duplicate)) return true;
            // Przywrócenie starszej kopii profilu nie cofa potwierdzeń wypłaty.
            if (duplicate) p.IsDirty = true;
            else unlocked.Remove(key);
            return false;
        }

        internal bool WithinCap(int amount) => amount > 0 && amount <= cap;

        internal bool Claim(PlayerProfile p, PassPrize prize, int tier, int season) =>
            Live(p) && PassPrizes.Has(prize) && p.Season == season && prize.Tier <= tier &&
            (!prize.Premium || p.HasPremiumPass) &&
            Unlock(p, p.ClaimedRewards, "api:" + prize.Id, prize.Coins, "pass/" + season);

        private readonly HashSet<string> checking = new();

        internal bool UnlockAchievement(PlayerProfile p, Player player, ExtensionAchievement entry)
        {
            if (!Live(p) || !Achievements.Has(entry) || entry.Coins > cap ||
                p.Career.ExtensionAchievements.Contains("api:" + entry.Id) || !checking.Add(p.UserId)) return false;
            try
            {
                return Safe(() => entry.Completed(player), false) && Achievements.Has(entry) &&
                    Unlock(p, p.Career.ExtensionAchievements, "api:" + entry.Id, entry.Coins, "achievement");
            }
            finally { checking.Remove(p.UserId); }
        }
    }
}

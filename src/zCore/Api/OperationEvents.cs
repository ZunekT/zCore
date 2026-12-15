using System;
using System.Collections.Generic;
using zCore.Data;

namespace zCore.API
{
    public abstract class PendingOperation
    {
        internal PendingOperation(PlayerProfile profile)
        {
            UserId = profile.UserId;
            Profile = new ProfileView(profile);
        }

        public string UserId { get; }
        public ProfileView Profile { get; }
        public bool Cancelled { get; private set; }
        public void Cancel() => Cancelled = true;
    }

    public sealed class PurchaseEvent : PendingOperation
    {
        internal PurchaseEvent(PlayerProfile p, string id, long price, string currency, bool extension) : base(p)
        {
            ProductId = id;
            Price = price;
            CurrencyId = currency;
            IsExtension = extension;
        }
        public string ProductId { get; }
        public long Price { get; }
        public string CurrencyId { get; }
        public bool IsExtension { get; }
    }

    public sealed class XpEventArgs : PendingOperation
    {
        internal XpEventArgs(PlayerProfile p, long amount, string reason) : base(p)
        {
            BaseAmount = amount;
            Reason = reason;
        }
        public long BaseAmount { get; }
        public string Reason { get; }
    }

    public sealed class GuildJoinEvent : PendingOperation
    {
        internal GuildJoinEvent(PlayerProfile p, string tag) : base(p) => Tag = tag;
        public string Tag { get; }
    }

    public sealed class ContractEvent : PendingOperation
    {
        internal ContractEvent(PlayerProfile p, string name, int tier, string id) : base(p)
        {
            Name = name;
            Tier = tier;
            ExtensionId = id;
        }
        public string Name { get; }
        public int Tier { get; }
        public string ExtensionId { get; }
    }

    public sealed partial class CoreApi
    {
        public event Action<PurchaseEvent> BuyingProduct;
        public event Action<XpEventArgs> GrantingXp;
        public event Action<GuildJoinEvent> JoiningGuild;
        public event Action<ContractEvent> CompletingContract;

        private readonly HashSet<(Type, string)> active = new();

        internal bool ObservesPurchases => BuyingProduct != null || active.Count != 0;

        internal bool CanBuy(PlayerProfile p, string id, long price, string currency = Currency.Coins, bool extension = false) =>
            !p.IsPersistent || (BuyingProduct == null && active.Count == 0) ||
            Allow(p, BuyingProduct, new PurchaseEvent(p, id, price, currency, extension));

        internal bool CanGrant(PlayerProfile p, long amount, string reason) =>
            !p.IsPersistent || (GrantingXp == null && active.Count == 0) ||
            Allow(p, GrantingXp, new XpEventArgs(p, amount, reason));

        internal bool CanJoin(PlayerProfile p, string tag) =>
            !p.IsPersistent || (JoiningGuild == null && active.Count == 0) ||
            Allow(p, JoiningGuild, new GuildJoinEvent(p, tag));

        internal bool CanComplete(PlayerProfile p, string name, int tier, string id) =>
            !p.IsPersistent || (CompletingContract == null && active.Count == 0) ||
            Allow(p, CompletingContract, new ContractEvent(p, name, tier, id));

        private bool Allow<T>(PlayerProfile p, Action<T> handlers, T operation) where T : PendingOperation
        {
            var key = (typeof(T), p.UserId);
            if (handlers == null) return !active.Contains(key);
            if (!active.Add(key)) return false;
            try
            {
                foreach (Action<T> handler in handlers.GetInvocationList())
                {
                    if (!CoreApi.Safe(() => { handler(operation); return true; }, false) ||
                        operation.Cancelled || closed || store.Cached(p.UserId) != p) return false;
                }
                return true;
            }
            finally { active.Remove(key); }
        }
    }
}

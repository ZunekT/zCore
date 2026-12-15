using System;
using Exiled.API.Features;

namespace zCore.API
{
    // Plugin dostarcza mechanikę. zCore sprawdza uprawnienie do akcji przed jej pokazaniem
    // i powtórnie po potwierdzeniu przez gracza.
    public abstract class PlayerAction : Extension
    {
        internal PlayerAction(string id, string name, Func<Player, bool> available, Func<Player, string> activate)
            : base(id, name)
        {
            Available = available ?? throw new ArgumentNullException(nameof(available));
            Activate = activate ?? throw new ArgumentNullException(nameof(activate));
        }
        internal Func<Player, bool> Available { get; }
        internal Func<Player, string> Activate { get; }
    }

    public sealed class CustomItem : PlayerAction
    {
        public CustomItem(string id, string name, Func<Player, bool> available, Func<Player, string> give)
            : base(id, name, available, give) { }
    }

    public sealed class Subclass : PlayerAction
    {
        public Subclass(string id, string name, Func<Player, bool> available, Func<Player, string> select)
            : base(id, name, available, select) { }
    }

    public sealed class Relic : PlayerAction
    {
        public Relic(string id, string name, Func<Player, bool> available, Func<Player, string> equip)
            : base(id, name, available, equip) { }
    }

    public sealed class Minigame : PlayerAction
    {
        public Minigame(string id, string name, Func<Player, bool> available, Func<Player, string> start)
            : base(id, name, available, start) { }
    }

    public sealed class AdminTab : Extension
    {
        public AdminTab(string id, string name, Func<Player, string> read, Func<Player, string> activate = null)
            : base(id, name)
        {
            Read = read ?? throw new ArgumentNullException(nameof(read));
            Activate = activate;
        }
        internal Func<Player, string> Read { get; }
        internal Func<Player, string> Activate { get; }
    }

    public sealed class HudElement : Extension
    {
        public HudElement(string id, string name, Func<Player, string> render) : base(id, name) =>
            Render = render ?? throw new ArgumentNullException(nameof(render));
        internal Func<Player, string> Render { get; }
    }

    public sealed class Currency : Extension
    {
        public const string Coins = "zcoin";
        public Currency(string id, string name) : base(id, name)
        {
            if (id == Coins) throw new ArgumentException("ID zarezerwowane przez zCore.", nameof(id));
        }
    }

    public sealed class StoreProduct : Extension
    {
        public StoreProduct(string id, string name, int price, string currencyId = Currency.Coins) : base(id, name)
        {
            if (price <= 0) throw new ArgumentOutOfRangeException(nameof(price));
            if (!ValidId(currencyId)) throw new ArgumentException("Niepoprawne ID waluty.", nameof(currencyId));
            Price = price;
            CurrencyId = currencyId;
        }
        public string CurrencyId { get; }
        public int Price { get; }
    }

    public sealed class PassPrize : Extension
    {
        public PassPrize(string id, string name, int tier, int coins, bool premium = false) : base(id, name)
        {
            if (tier <= 0) throw new ArgumentOutOfRangeException(nameof(tier));
            if (coins <= 0) throw new ArgumentOutOfRangeException(nameof(coins));
            Tier = tier;
            Coins = coins;
            Premium = premium;
        }
        public int Tier { get; }
        public int Coins { get; }
        public bool Premium { get; }
    }

    public sealed class ExtensionAchievement : Extension
    {
        public ExtensionAchievement(string id, string name, Func<Player, bool> completed, int coins) : base(id, name)
        {
            if (coins <= 0) throw new ArgumentOutOfRangeException(nameof(coins));
            Completed = completed ?? throw new ArgumentNullException(nameof(completed));
            Coins = coins;
        }
        internal Func<Player, bool> Completed { get; }
        public int Coins { get; }
    }
}

using InventorySystem.Items;
using Exiled.API.Enums;

namespace zCore.Features
{
    public enum ProductType
    {
        Item,
        RoundSpeed,
        Heal,
        Shield,
        HumeShield,
        Effect,
        HackingDevice,

        // Zachowujemy numery istniejących typów. Stałe są pozycje od PermanentSpeed do StartItem.
        PermanentSpeed,
        PermanentHealth,
        PermanentStamina,
        PermanentHackZone,
        StartItem,
        Mine,
    }

    public enum Audience
    {
        Human,
        Scp,
        All,
    }

    public class ShopProduct
    {
        public static ShopProduct Mine() => new ShopProduct
        {
            Id = "mina", Name = "Mina z hologramem", Price = 30, Type = ProductType.Mine,
            Limit = 2, RequiredLevel = 10, AvailableAfter = 180,
        };

        public static ShopProduct Device() => new ShopProduct
        {
            Id = "haker", Name = "Urządzenie hakerskie (1 użycie)", Price = 25, Type = ProductType.HackingDevice,
            Limit = 1, RequiredLevel = 5, AvailableAfter = 120,
        };

        /// <summary>Nazwa używana w komendzie .kup.</summary>
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public int Price { get; set; }

        public int PriceIncrease { get; set; }

        public ProductType Type { get; set; }

        public Audience Audience { get; set; } = Audience.Human;

        public ItemType Item { get; set; } = ItemType.None;

        public EffectType Effect { get; set; } = EffectType.None;

        public int Amount { get; set; }

        public float Duration { get; set; }

        public int Limit { get; set; }

        public int RequiredLevel { get; set; }

        /// <summary>Ile sekund od startu rundy produkt jest zablokowany.</summary>
        public int AvailableAfter { get; set; }

        public bool IsPermanent() => Type >= ProductType.PermanentSpeed && Type <= ProductType.StartItem;
    }
}

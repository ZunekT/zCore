using InventorySystem.Items;
using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using Exiled.API.Features.Roles;
using zCore.Data;
using zCore.Features.Hacking;

namespace zCore.Features
{
    public class Shop
    {
        public Func<bool> Crisis { get; set; } = () => false;
        public event Action<PlayerProfile, ShopProduct> Purchased;
        public bool Promotion(ShopProduct item) => config.Products.Count > 0 &&
            config.Products[Math.Abs(Wardrobe.Week(DateTime.Today)) % config.Products.Count].Id == item.Id;

        private readonly Config config;
        private readonly ProfileStore profiles;
        private readonly LevelSystem levels;
        private readonly Wallet wallet;
        private readonly SpeedBoost speed;
        private readonly PermanentUpgrades upgrades;
        private readonly HackSystem hacking;
        private readonly SkillTree skills;
        private readonly Ultimates ultimates;

        // Klucz: UserId + id produktu. Po UserId, żeby wyjście i powrót na serwer nie resetowało limitu.
        private readonly Dictionary<string, int> roundPurchases = new Dictionary<string, int>();

        public Shop(Config config, ProfileStore profiles, LevelSystem levels, Wallet wallet, SpeedBoost speed, PermanentUpgrades upgrades, HackSystem hacking, SkillTree skills, Ultimates ultimates)
        {
            this.config = config;
            this.profiles = profiles;
            this.levels = levels;
            this.wallet = wallet;
            this.speed = speed;
            this.upgrades = upgrades;
            this.hacking = hacking;
            this.skills = skills;
            this.ultimates = ultimates;
        }

        public IReadOnlyList<ShopProduct> Products => config.Products;

        public void ResetRound() => roundPurchases.Clear();

        /// <summary>Szuka produktu po id albo po numerze z listy .sklep.</summary>
        public ShopProduct Find(string query)
        {
            ShopProduct product = config.Products.FirstOrDefault(p => string.Equals(p.Id, query, StringComparison.OrdinalIgnoreCase));

            if (product == null && int.TryParse(query, out int number) && number >= 1 && number <= config.Products.Count)
                product = config.Products[number - 1];

            return product;
        }

        public int GetPurchaseCount(PlayerProfile profile, ShopProduct product)
        {
            int count;

            if (product.IsPermanent())
                return profile.PermanentPurchases.TryGetValue(product.Id, out count) ? count : 0;

            return roundPurchases.TryGetValue(GetRoundKey(profile, product), out count) ? count : 0;
        }

        public long GetPrice(PlayerProfile profile, ShopProduct product)
        {
            long price = product.Price;

            if (product.IsPermanent())
                price += (long)product.PriceIncrease * GetPurchaseCount(profile, product);

            if (Crisis()) price = (long)Math.Ceiling(price * 1.25m);
            if (Promotion(product)) price = (long)Math.Ceiling(price * (100 - config.MarketDiscount) / 100m);
            double discount = Math.Min(100, skills.GetBonus(profile, SkillEffect.ShopDiscount)) / 100.0;
            price = Math.Max(0, (long)Math.Round(price * (1 - discount), MidpointRounding.AwayFromZero));
            return ultimates.HasFreePurchase(profile, price) ? 0 : price;
        }

        public bool TryBuy(Player player, ShopProduct product, out string response)
        {
            PlayerProfile profile = profiles.Get(player);

            if (profile == null)
            {
                response = "Nie udało się wczytać Twojego profilu.";
                return false;
            }

            int count = GetPurchaseCount(profile, product);
            long price = GetPrice(profile, product);

            if (!levels.MeetsLevel(profile, product.RequiredLevel))
            {
                response = $"Ten produkt jest dostępny od {product.RequiredLevel} LVL. Masz {profile.Level}.";
                return false;
            }

            if (product.Limit > 0 && count >= product.Limit)
            {
                response = product.IsPermanent()
                    ? $"Masz już maksymalny poziom tego ulepszenia ({count}/{product.Limit})."
                    : $"Osiągnięto limit zakupów na tę rundę ({count}/{product.Limit}).";
                return false;
            }

            if ((product.Type == ProductType.PermanentHealth && profile.PermanentHealth + product.Amount > config.HealthCap) ||
                (product.Type == ProductType.PermanentSpeed && profile.PermanentSpeed + product.Amount > config.SpeedCap) ||
                (product.Type == ProductType.PermanentStamina && profile.PermanentStamina + product.Amount > config.StaminaCap) ||
                (product.Type == ProductType.RoundSpeed && !player.IsScp &&
                    skills.Speed(profile) + speed.GetRoundSpeed(profile.UserId, false) + product.Amount > config.TotalSpeedCap))
            {
                response = "Osiągnięto limit tego bonusu. Nie pobrano zCoinów.";
                return false;
            }

            if (profile.Coins < price)
            {
                response = $"Nie stać Cię. Cena: {price} zCoin, masz: {profile.Coins} zCoin.";
                return false;
            }

            var api = profiles.Extensions;
            if (api?.ObservesPurchases == true && (!api.CanBuy(profile, product.Id, price) ||
                profile.Coins < price || GetPurchaseCount(profile, product) != count || GetPrice(profile, product) != price))
            {
                response = "Zakup anulowany. Nie pobrano zCoinów.";
                return false;
            }

            // Produkt jest wydawany przed pobraniem zapłaty, więc nieudany zakup nic nie kosztuje.
            bool delivered = product.IsPermanent()
                ? TryDeliverPermanent(player, profile, product, out response)
                : TryDeliver(player, profile, product, out response);

            if (!delivered)
                return false;

            profile.ItemsBought++;

            if (product.IsPermanent())
                profile.PermanentPurchases[product.Id] = count + 1;
            else
                roundPurchases[GetRoundKey(profile, product)] = count + 1;

            if (price == 0)
                ultimates.TakeFreePurchase(profile);

            wallet.Change(profile, -price, $"Sklep: {product.Name}");
            profiles.Save(profile);

            Purchased?.Invoke(profile, product);
            response = $"{Ui.Good("Kupiono:")} {product.Name} za {Ui.Coins(price)}. Zostało Ci {Ui.Coins(profile.Coins)}.";
            return true;
        }

        /// <summary>Wspólne warunki zakupów działających tylko w trakcie rundy.</summary>
        public static bool CanUseInRound(Player player, Audience audience, int availableAfter, out string error)
        {
            error = null;

            if (!Round.IsStarted || Round.IsEnded)
            {
                error = "To możesz kupić tylko w trakcie rundy.";
                return false;
            }

            int wait = (int)Math.Ceiling(availableAfter - Round.ElapsedTime.TotalSeconds);
            bool isHuman = player.IsAlive && player.IsHuman;

            // SCP-079 nie ma postaci, więc leczenie, tarcza i szybkość na niego nie działają.
            bool isScp = player.IsAlive && player.IsScp && player.Role is FpcRole;

            if (wait > 0)
                error = $"To będzie dostępne za {wait / 60}:{wait % 60:00}.";
            else if (audience == Audience.Human && !isHuman)
                error = "To możesz kupić tylko jako żywy człowiek.";
            else if (audience == Audience.Scp && !isScp)
                error = "To możesz kupić tylko jako żywy SCP (oprócz SCP-079).";
            else if (!isHuman && !isScp)
                error = "To możesz kupić tylko jako żywa postać (oprócz SCP-079).";

            return error == null;
        }

        public static bool CanReceiveItem(Player player, out string error)
        {
            error = null;

            if (!player.IsHuman)
                error = "Przedmioty mogą dostawać tylko ludzie.";
            else if (player.IsCuffed)
                error = "Nie możesz dostawać przedmiotów, gdy jesteś skuty.";
            else if (player.IsInventoryFull)
                error = "Masz pełny ekwipunek.";

            return error == null;
        }

        private static string GetRoundKey(PlayerProfile profile, ShopProduct product) => profile.UserId + "|" + product.Id;

        // Stałe ulepszenia można kupić zawsze, także w lobby i po śmierci.
        private bool TryDeliverPermanent(Player player, PlayerProfile profile, ShopProduct product, out string error)
        {
            error = null;

            if (!profile.IsPersistent)
            {
                error = "Twój profil nie jest zapisywany, więc stałe ulepszenie by przepadło. Wyłącz Do Not Track w ustawieniach gry.";
                return false;
            }

            switch (product.Type)
            {
                case ProductType.PermanentSpeed:
                    profile.PermanentSpeed += product.Amount;
                    speed.Apply(player);
                    break;

                case ProductType.PermanentHealth:
                    profile.PermanentHealth += product.Amount;
                    upgrades.Apply(player);
                    break;

                case ProductType.PermanentStamina:
                    profile.PermanentStamina += product.Amount;
                    upgrades.Apply(player);
                    break;

                case ProductType.PermanentHackZone:
                    profile.PermanentHackZone += product.Amount;
                    break;

                case ProductType.StartItem when product.Item != ItemType.None:
                    profile.StartItems.Add(product.Item);
                    break;

                default:
                    error = "Produkt jest źle skonfigurowany. Zgłoś to administracji.";
                    break;
            }

            return error == null;
        }

        private bool TryDeliver(Player player, PlayerProfile profile, ShopProduct product, out string error)
        {
            if (!CanUseInRound(player, product.Audience, product.AvailableAfter, out error))
                return false;

            switch (product.Type)
            {
                case ProductType.RoundSpeed:
                    speed.AddRoundSpeed(profile.UserId, product.Amount, product.Audience);
                    speed.Apply(player);
                    break;

                case ProductType.Item:
                    if (CanReceiveItem(player, out error) && (product.Item == ItemType.None || player.AddItem(product.Item) == null))
                        error = "Nie udało się wydać przedmiotu. Zgłoś to administracji.";
                    break;

                case ProductType.Mine:
                    if (CanReceiveItem(player, out error))
                        error = hacking.Mines.TryGive(player);
                    break;

                case ProductType.HackingDevice:
                    if (CanReceiveItem(player, out error) && !hacking.TryGiveDevice(player))
                        error = "Hakowanie jest wyłączone albo urządzenie jest źle skonfigurowane.";
                    break;

                case ProductType.Heal:
                    if (player.Health >= player.MaxHealth)
                        error = "Masz już pełne zdrowie.";
                    else
                        player.Heal(product.Amount > 0 ? product.Amount : player.MaxHealth, false);
                    break;

                case ProductType.Shield:
                    player.AddAhp(product.Amount, Math.Max(75, product.Amount));
                    break;

                case ProductType.HumeShield:
                    if (player.HumeShield >= player.MaxHumeShield)
                        error = "Twoja tarcza Hume jest pełna albo jej nie masz.";
                    else
                        player.HumeShield = Math.Min(player.MaxHumeShield, player.HumeShield + product.Amount);
                    break;

                case ProductType.Effect:
                    byte intensity = (byte)Math.Max(1, Math.Min(byte.MaxValue, product.Amount));

                    if (!player.EnableEffect(product.Effect, intensity, product.Duration, false))
                        error = "Nie udało się nałożyć efektu. Zgłoś to administracji.";
                    break;

                default:
                    error = "Nieznany typ produktu. Zgłoś to administracji.";
                    break;
            }

            return error == null;
        }
    }
}

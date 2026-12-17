using InventorySystem.Items;
using System;
using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using Exiled.API.Enums;
using Exiled.API.Extensions;
using Exiled.API.Features;
using Exiled.API.Features.Items;
using Exiled.API.Features.Pickups;
using Exiled.API.Features.Roles;
using PlayerRoles;
using UnityEngine;
using zCore.Data;
using Random = System.Random;

namespace zCore.Features.Coin
{
    /// <summary>Klocki, z których zbudowane są efekty monetki. Każda metoda zwraca null, gdy nie da się jej teraz wykonać.</summary>
    public class CoinActions
    {
        // Korytarze, w których środek pokoju jest zwykłą podłogą (bez przepaści, wody, Tesli i zamkniętych pomieszczeń).
        private static readonly HashSet<RoomType> SafeRooms = new HashSet<RoomType>
        {
            RoomType.LczCurve, RoomType.LczStraight, RoomType.LczCrossing, RoomType.LczTCross,
            RoomType.HczCurve, RoomType.HczStraight, RoomType.HczCrossing, RoomType.HczIntersection,
            RoomType.EzCurve, RoomType.EzStraight, RoomType.EzCrossing, RoomType.EzTCross,
        };

        private static readonly Dictionary<ItemType, ItemType> BetterCard = new Dictionary<ItemType, ItemType>
        {
            [ItemType.KeycardJanitor] = ItemType.KeycardScientist,
            [ItemType.KeycardScientist] = ItemType.KeycardResearchCoordinator,
            [ItemType.KeycardResearchCoordinator] = ItemType.KeycardContainmentEngineer,
            [ItemType.KeycardZoneManager] = ItemType.KeycardFacilityManager,
            [ItemType.KeycardContainmentEngineer] = ItemType.KeycardFacilityManager,
            [ItemType.KeycardFacilityManager] = ItemType.KeycardO5,
            [ItemType.KeycardGuard] = ItemType.KeycardMTFPrivate,
            [ItemType.KeycardMTFPrivate] = ItemType.KeycardMTFOperative,
            [ItemType.KeycardMTFOperative] = ItemType.KeycardMTFCaptain,
            [ItemType.KeycardMTFCaptain] = ItemType.KeycardO5,
            [ItemType.KeycardChaosInsurgency] = ItemType.KeycardO5,
        };

        // None oznacza, że karta przepada.
        private static readonly Dictionary<ItemType, ItemType> WorseCard = new Dictionary<ItemType, ItemType>
        {
            [ItemType.KeycardO5] = ItemType.KeycardFacilityManager,
            [ItemType.KeycardFacilityManager] = ItemType.KeycardContainmentEngineer,
            [ItemType.KeycardContainmentEngineer] = ItemType.KeycardResearchCoordinator,
            [ItemType.KeycardResearchCoordinator] = ItemType.KeycardScientist,
            [ItemType.KeycardZoneManager] = ItemType.KeycardJanitor,
            [ItemType.KeycardScientist] = ItemType.KeycardJanitor,
            [ItemType.KeycardJanitor] = ItemType.None,
            [ItemType.KeycardMTFCaptain] = ItemType.KeycardMTFOperative,
            [ItemType.KeycardMTFOperative] = ItemType.KeycardMTFPrivate,
            [ItemType.KeycardMTFPrivate] = ItemType.KeycardGuard,
            [ItemType.KeycardChaosInsurgency] = ItemType.KeycardGuard,
            [ItemType.KeycardGuard] = ItemType.KeycardJanitor,
        };

        private readonly ProfileStore profiles;
        private readonly Wallet wallet;
        private readonly Random random;
        private readonly HashSet<string> resized = new HashSet<string>();

        public CoinActions(ProfileStore profiles, Wallet wallet, Random random)
        {
            this.profiles = profiles;
            this.wallet = wallet;
            this.random = random;
        }

        /// <summary>Karta lepsza o podaną liczbę poziomów (najwyżej O5).</summary>
        public static ItemType GetBetterCard(ItemType card, int levels)
        {
            for (int i = 0; i < levels && BetterCard.ContainsKey(card); i++)
                card = BetterCard[card];

            return card;
        }

        public static ItemType GetWorseCard(ItemType card) => WorseCard[card];

        public string Heal(Player player, float amount, string text)
        {
            if (player.Health >= player.MaxHealth)
                return null;

            player.Health = Math.Min(player.MaxHealth, player.Health + amount);
            return text;
        }

        public string Shield(Player player, float amount, string text)
        {
            player.AddAhp(amount, Math.Max(75, amount));
            return text;
        }

        public string ChangeMaxHealth(Player player, float amount, string text)
        {
            float max = player.MaxHealth + amount;

            if (max < 20)
                return null;

            player.MaxHealth = max;
            player.Health = amount > 0 ? player.Health + amount : Math.Min(player.Health, max);
            return text;
        }

        /// <summary>Zabiera HP, ale nigdy nie zabija.</summary>
        public string Damage(Player player, float amount, string text)
        {
            if (player.Health <= 1)
                return null;

            player.Health = Math.Max(1, player.Health - amount);
            return text;
        }

        public string Effect(Player player, EffectType type, byte intensity, float duration, string text) =>
            player.EnableEffect(type, intensity, duration, false) ? text : null;

        /// <summary>Dodaje szybkość do tej, którą gracz już ma (np. z ulepszeń ze sklepu).</summary>
        public string Speed(Player player, int percent, float duration, string text)
        {
            if (!player.TryGetEffect(out MovementBoost current))
                return null;

            byte intensity = (byte)Math.Min(byte.MaxValue, current.Intensity + percent);
            return Effect(player, EffectType.MovementBoost, intensity, duration, text);
        }

        /// <summary>Przy pełnym ekwipunku przedmiot ląduje na ziemi.</summary>
        public string Give(Player player, string text, params ItemType[] items)
        {
            foreach (ItemType item in items)
            {
                if (player.IsInventoryFull)
                    Pickup.CreateAndSpawn(item, player.Position, Quaternion.identity, player);
                else
                    player.AddItem(item);
            }

            return text;
        }

        public string GiveRandom(Player player, string text, params ItemType[] pool) => Give(player, text, Pick(pool));

        public string GiveWeapon(Player player, string text, params ItemType[] pool)
        {
            Give(player, text, Pick(pool));
            GiveAmmo(player, 60, text);
            return text;
        }

        public string GiveAmmo(Player player, ushort amount, string text)
        {
            List<AmmoType> types = player.Items.OfType<Firearm>().Select(f => f.AmmoType).Where(t => t != AmmoType.None).Distinct().ToList();

            if (types.Count == 0)
                return null;

            foreach (AmmoType type in types)
                player.AddAmmo(type, amount);

            return text;
        }

        public string UpgradeCard(Player player, int levels, string text)
        {
            Item card = Pick(player.Items.Where(i => BetterCard.ContainsKey(i.Type)).ToList());

            if (card == null)
                return null;

            ItemType better = GetBetterCard(card.Type, levels);
            player.RemoveItem(card, true);
            return Give(player, text, better);
        }

        public string DowngradeCard(Player player, string text, string lostText)
        {
            Item card = Pick(player.Items.Where(i => WorseCard.ContainsKey(i.Type)).ToList());

            if (card == null)
                return null;

            ItemType worse = GetWorseCard(card.Type);
            player.RemoveItem(card, true);
            return worse == ItemType.None ? lostText : Give(player, text, worse);
        }

        public string LoseRandomItem(Player player, string text)
        {
            Item item = PickItem(player);

            if (item == null)
                return null;

            player.RemoveItem(item, true);
            return text;
        }

        public string ExchangeItem(Player player, string text, params ItemType[] pool)
        {
            Item item = PickItem(player);

            if (item == null)
                return null;

            ItemType old = item.Type;
            player.RemoveItem(item, true);
            return Give(player, text, Pick(pool.Where(t => t != old).ToList()));
        }

        public string DropEverything(Player player, string text)
        {
            if (player.Items.Count == 0)
                return null;

            player.DropItems();
            return text;
        }

        public string ClearInventory(Player player, string text)
        {
            if (player.Items.Count == 0)
                return null;

            player.ClearInventory(true);
            return text;
        }

        public string ChangeCoins(Player player, int amount)
        {
            PlayerProfile profile = profiles.Get(player);

            if (profile == null)
                return null;

            // Gracz z mniejszą liczbą zCoinów traci tylko tyle, ile ma.
            long change = wallet.Change(profile, amount, "Monetka");

            if (change == 0)
                return null;

            profiles.Save(profile);
            return change > 0 ? $"Znajdujesz {change} zCoin" : $"Gubisz {-change} zCoin";
        }

        public string TeleportRandom(Player player, string text)
        {
            Room room = Pick(Room.List.Where(r => SafeRooms.Contains(r.Type) && r != player.CurrentRoom && IsZoneSafe(r.Zone)).ToList());

            if (room == null)
                return null;

            player.Position = room.Position + Vector3.up;
            return text;
        }

        public string TeleportToSurface(Player player, string text)
        {
            if (player.Zone == ZoneType.Surface)
                return null;

            Vector3 position = RoleTypeId.NtfPrivate.GetRandomSpawnLocation().Position;

            if (position == Vector3.zero)
                return null;

            player.Position = position;
            return text;
        }

        public string TeleportToPocket(Player player, string text)
        {
            Room pocket = Room.Get(RoomType.Pocket);

            if (player.IsInPocketDimension || pocket == null)
                return null;

            player.EnableEffect(EffectType.PocketCorroding, 1, 0f, false);
            player.Position = pocket.Position + Vector3.up;
            return text;
        }

        public string SwapPlaces(Player player, bool withScp, string text)
        {
            if (player.IsInPocketDimension || player.Lift != null)
                return null;

            Player other = Pick(Player.List.Where(p => p != player && p.IsAlive && p.Role is FpcRole
                && (withScp ? p.IsScp : p.IsHuman) && !p.IsInPocketDimension && p.Lift == null).ToList());

            if (other == null)
                return null;

            Vector3 position = player.Position;
            player.Position = other.Position;
            other.Position = position;

            Overlay.Toast(other, Overlay.Blue, "ZAMIANA MIEJSC", "Czyjaś monetka przeniosła Cię w inne miejsce");
            return text;
        }

        public string Resize(Player player, float scale, string text)
        {
            if (player.Scale != Vector3.one)
                return null;

            player.Scale = Vector3.one * scale;
            resized.Add(player.UserId);
            return text;
        }

        /// <summary>Przywraca normalny rozmiar po śmierci lub zmianie roli.</summary>
        public void RestoreSize(Player player)
        {
            if (resized.Remove(player.UserId))
                player.Scale = Vector3.one;
        }

        public void ResetRound() => resized.Clear();

        public string RoomBlackout(Player player, float duration, string text)
        {
            Room room = player.CurrentRoom;

            if (room == null)
                return null;

            room.TurnOffLights(duration);
            return text;
        }

        public string ZoneBlackout(Player player, float duration, string text)
        {
            ZoneType zone = player.Zone;

            if (zone != ZoneType.LightContainment && zone != ZoneType.HeavyContainment && zone != ZoneType.Entrance)
                return null;

            Map.TurnOffAllLights(duration, zone);
            return text;
        }

        public string SpawnGrenade(Player player, string text)
        {
            ExplosiveGrenade grenade = (ExplosiveGrenade)Item.Create(ItemType.GrenadeHE);
            grenade.FuseTime = 3f;
            grenade.SpawnActive(player.Position + Vector3.up * 0.5f, player);
            return text;
        }

        private static bool IsZoneSafe(ZoneType zone)
        {
            if (Warhead.IsDetonated)
                return false;

            // Minuta zapasu, żeby nie przenosić nikogo do strefy tuż przed dekontaminacją.
            return zone != ZoneType.LightContainment
                || (!Map.IsLczDecontaminated && (!Map.IsDecontaminationEnabled || Map.RemainingDecontaminationTime > 60));
        }

        private Item PickItem(Player player) => Pick(player.Items.Where(i => i.Type != ItemType.Coin).ToList());

        private T Pick<T>(IList<T> list) => list.Count == 0 ? default : list[random.Next(list.Count)];
    }
}

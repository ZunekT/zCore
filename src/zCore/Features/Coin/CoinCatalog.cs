using InventorySystem.Items;
using System.Collections.Generic;
using Exiled.API.Enums;
using Exiled.API.Features;
using static zCore.Features.Coin.CoinKind;
using static zCore.Features.Coin.CoinRarity;

namespace zCore.Features.Coin
{
    /// <summary>Lista wszystkich 50 efektów monetki.</summary>
    public static class CoinCatalog
    {
        public static List<CoinEffect> Create(CoinActions a, Config config) => new List<CoinEffect>
        {
            // ---------- Pozytywne (23) ----------
            new CoinEffect("leczenie", Positive, Common, "+25 HP", p => a.Heal(p, 25, "Leczysz 25 HP")),
            new CoinEffect("tarcza", Positive, Common, "+20 AHP", p => a.Shield(p, 20, "Dostajesz 20 AHP")),
            new CoinEffect("amunicja", Positive, Common, "Amunicja do Twojej broni", p => a.GiveAmmo(p, 40, "Dostajesz amunicję do swojej broni")),
            new CoinEffect("tabletki", Positive, Common, "Tabletki przeciwbólowe", p => a.Give(p, "Dostajesz tabletki przeciwbólowe", ItemType.Painkillers)),
            new CoinEffect("energia", Positive, Common, "Nieskończona stamina na 30 s", p => a.Effect(p, EffectType.Invigorated, 1, 30, "Przez 30 s się nie męczysz")),

            new CoinEffect("pelne_hp", Positive, Uncommon, "Pełne wyleczenie", p => a.Heal(p, p.MaxHealth, "Wracasz do pełnego zdrowia")),
            new CoinEffect("max_hp_10", Positive, Uncommon, "+10 maks. HP do śmierci", p => a.ChangeMaxHealth(p, 10, "Twoje maksymalne HP rośnie o 10")),
            new CoinEffect("sprint", Positive, Uncommon, "+15% szybkości na 20 s", p => a.Speed(p, 15, 20, "Przez 20 s biegasz o 15% szybciej")),
            new CoinEffect("karta_plus_1", Positive, Uncommon, "Karta lepsza o 1 poziom", p => a.UpgradeCard(p, 1, "Twoja karta jest lepsza o 1 poziom")),
            new CoinEffect("przydatny_item", Positive, Uncommon, "Losowy przydatny przedmiot", p => a.GiveRandom(p, "Dostajesz przydatny przedmiot", ItemType.Medkit, ItemType.Adrenaline, ItemType.Radio, ItemType.GrenadeFlash, ItemType.ArmorLight)),
            new CoinEffect("zcoin_plus_3", Positive, Uncommon, $"+{config.Reward(3)} zCoin", p => a.ChangeCoins(p, config.Reward(3))),

            new CoinEffect("pancerz", Positive, Rare, "30% mniej obrażeń przez 30 s", p => a.Effect(p, EffectType.DamageReduction, 60, 30, "Przez 30 s dostajesz o 30% mniej obrażeń")),
            new CoinEffect("niewidzialnosc", Positive, Rare, "Niewidzialność na 12 s", p => a.Effect(p, EffectType.Invisible, 1, 12, "Jesteś niewidzialny przez 12 s")),
            new CoinEffect("max_hp_25", Positive, Rare, "+25 maks. HP do śmierci", p => a.ChangeMaxHealth(p, 25, "Twoje maksymalne HP rośnie o 25")),
            new CoinEffect("item_scp", Positive, Rare, "Losowy przedmiot SCP", p => a.GiveRandom(p, "Dostajesz przedmiot SCP", ItemType.SCP500, ItemType.SCP268, ItemType.SCP1853, ItemType.SCP2176)),
            new CoinEffect("granaty", Positive, Rare, "Granat odłamkowy i błyskowy", p => a.Give(p, "Dostajesz dwa granaty", ItemType.GrenadeHE, ItemType.GrenadeFlash)),

            new CoinEffect("karta_plus_2", Positive, Epic, "Karta lepsza o 2 poziomy", p => a.UpgradeCard(p, 2, "Twoja karta jest lepsza o 2 poziomy")),
            new CoinEffect("bron", Positive, Epic, "Losowa broń z amunicją", p => a.GiveWeapon(p, "Dostajesz broń z amunicją", ItemType.GunE11SR, ItemType.GunCrossvec, ItemType.GunAK, ItemType.GunShotgun)),
            new CoinEffect("zcoin_plus_15", Positive, Epic, $"+{config.Reward(15)} zCoin", p => a.ChangeCoins(p, config.Reward(15))),

            new CoinEffect("karta_o5", Positive, Legendary, "Karta O5", p => a.Give(p, "Dostajesz kartę O5", ItemType.KeycardO5)),
            new CoinEffect("max_hp_50", Positive, Legendary, "+50 maks. HP do śmierci", p => a.ChangeMaxHealth(p, 50, "Twoje maksymalne HP rośnie o 50")),

            new CoinEffect("jackpot", Positive, Mythic, $"Jackpot: +{config.Reward(100)} zCoin", p => a.ChangeCoins(p, config.Reward(100))),
            new CoinEffect("niesmiertelnosc", Positive, Mythic, "Brak obrażeń przez 15 s", p => a.Effect(p, EffectType.DamageReduction, 200, 15, "Przez 15 s nic nie może Cię zranić")),

            // ---------- Neutralne (10) ----------
            new CoinEffect("nic", Neutral, Common, "Nic się nie dzieje", p => "Nic się nie dzieje..."),
            new CoinEffect("dziwny_dzwiek", Neutral, Common, "Niepokojący dźwięk w placówce", p =>
            {
                Map.PlayAmbientSound();
                return "Słyszysz coś niepokojącego...";
            }),
            new CoinEffect("maly", Neutral, Common, "Malejesz do końca życia", p => a.Resize(p, 0.8f, "Malejesz")),

            new CoinEffect("teleport", Neutral, Uncommon, "Teleport w losowe miejsce", p => a.TeleportRandom(p, "Trafiasz w losowe miejsce placówki")),
            new CoinEffect("ciemny_pokoj", Neutral, Uncommon, "Gaśnie światło w pokoju", p => a.RoomBlackout(p, 15, "Światło w pokoju gaśnie na 15 s")),

            new CoinEffect("zamiana_gracz", Neutral, Rare, "Zamiana miejsc z losowym człowiekiem", p => a.SwapPlaces(p, false, "Zamieniasz się miejscami z innym graczem")),
            new CoinEffect("zamiana_itemu", Neutral, Rare, "Przedmiot zmienia się w inny", p => a.ExchangeItem(p, "Jeden z Twoich przedmiotów zmienia się w inny", ItemType.Medkit, ItemType.Flashlight, ItemType.Radio, ItemType.GrenadeFlash, ItemType.Painkillers, ItemType.Adrenaline, ItemType.KeycardScientist)),

            new CoinEffect("ciemna_strefa", Neutral, Epic, "Gaśnie światło w całej strefie", p => a.ZoneBlackout(p, 20, "Cała strefa tonie w ciemności na 20 s")),
            new CoinEffect("powierzchnia", Neutral, Legendary, "Teleport na powierzchnię", p => a.TeleportToSurface(p, "Trafiasz na powierzchnię")),
            new CoinEffect("zamiana_scp", Neutral, Mythic, "Zamiana miejsc z losowym SCP", p => a.SwapPlaces(p, true, "Zamieniasz się miejscami z SCP")),

            // ---------- Negatywne (17) ----------
            new CoinEffect("rana", Negative, Common, "-15 HP", p => a.Damage(p, 15, "Tracisz 15 HP")),
            new CoinEffect("spowolnienie", Negative, Common, "30% wolniej przez 10 s", p => a.Effect(p, EffectType.Slowness, 30, 10, "Przez 10 s chodzisz o 30% wolniej")),
            new CoinEffect("ogluszenie", Negative, Common, "Brak słuchu przez 15 s", p => a.Effect(p, EffectType.Deafened, 1, 15, "Przez 15 s prawie nic nie słyszysz")),
            new CoinEffect("wstrzas", Negative, Common, "Wstrząs mózgu na 10 s", p => a.Effect(p, EffectType.Concussed, 1, 10, "Kręci Ci się w głowie przez 10 s")),
            new CoinEffect("zmeczenie", Negative, Common, "Wyczerpanie na 15 s", p => a.Effect(p, EffectType.Exhausted, 1, 15, "Przez 15 s brakuje Ci tchu")),

            new CoinEffect("wyrzucenie", Negative, Uncommon, "Wyrzucasz cały ekwipunek", p => a.DropEverything(p, "Cały ekwipunek wypada Ci z rąk")),
            new CoinEffect("karta_minus_1", Negative, Uncommon, "Karta gorsza o 1 poziom", p => a.DowngradeCard(p, "Twoja karta jest gorsza o 1 poziom", "Twoja karta rozpada się w pył")),
            new CoinEffect("utrata_itemu", Negative, Uncommon, "Tracisz losowy przedmiot", p => a.LoseRandomItem(p, "Jeden z Twoich przedmiotów znika")),
            new CoinEffect("unieruchomienie", Negative, Uncommon, "Unieruchomienie na 5 s", p => a.Effect(p, EffectType.Ensnared, 1, 5, "Nie możesz się ruszyć przez 5 s")),
            new CoinEffect("zcoin_minus_5", Negative, Uncommon, "-5 zCoin", p => a.ChangeCoins(p, -5)),

            new CoinEffect("max_hp_minus_20", Negative, Rare, "-20 maks. HP do śmierci", p => a.ChangeMaxHealth(p, -20, "Twoje maksymalne HP spada o 20")),
            new CoinEffect("granat_pod_nogi", Negative, Rare, "Odbezpieczony granat pod nogami", p => a.SpawnGrenade(p, "Masz granat pod nogami, UCIEKAJ!")),
            new CoinEffect("oslepienie", Negative, Rare, "Oślepienie na 6 s", p => a.Effect(p, EffectType.Flashed, 1, 6, "Nic nie widzisz przez 6 s")),

            new CoinEffect("wymiar_kieszonkowy", Negative, Epic, "Teleport do wymiaru SCP-106", p => a.TeleportToPocket(p, "Trafiasz do wymiaru kieszonkowego")),
            new CoinEffect("pusty_ekwipunek", Negative, Epic, "Tracisz cały ekwipunek", p => a.ClearInventory(p, "Cały Twój ekwipunek znika")),

            new CoinEffect("1_hp", Negative, Legendary, "Zostaje Ci 1 HP", p => a.Damage(p, float.MaxValue, "Zostaje Ci 1 HP")),
            new CoinEffect("smierc", Negative, Mythic, "Natychmiastowa śmierć", p =>
            {
                p.Kill("Pechowa monetka");
                return "Monetka wybrała śmierć";
            }),
        };
    }
}

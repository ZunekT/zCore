using System.Collections.Generic;

namespace zCore.Features
{
    /// <summary>Rodzaje bonusów. Nazwy trafiają do configu, więc nie należy ich zmieniać.</summary>
    public enum SkillEffect
    {
        // Przetrwanie
        Health,
        Stamina,
        DamageResistance,
        Speed,
        SecondWind,
        Regeneration,
        ExplosionResistance,
        FallResistance,
        TeslaResistance,
        ScpResistance,

        // Walka
        Damage,
        ScpDamage,
        HealOnKill,
        HeadshotDamage,
        ExecuteDamage,
        OpenerDamage,
        SpeedOnKill,
        ShieldOnKill,
        GrenadeDamage,
        RevengeDamage,

        // Haker
        HackSpeed,
        HackZone,
        HackMisses,
        HackConnect,
        HackSkipLock,
        HackCooldown,
        HackMove,
        HackXp,
        DeviceSaver,
        HackTime,

        // Ekonomia
        Xp,
        ShopDiscount,
        CoinOnKill,
        CrateLuck,
        DailyCoins,
        MissionXp,
        PassXp,
        TransferTax,
        CoinLuck,
        CoinSaver,

        // Wsparcie
        Healing,
        ShieldOnMedical,
        Aura,
        StartAmmo,
        StartPainkillers,
        StartFlashlight,
        EscapeXp,
        WinXp,
        TeamSpirit,
        LastStand,
    }

    /// <summary>Domyślne 50 umiejętności, po 10 w każdej gałęzi.</summary>
    public static class SkillCatalog
    {
        // Ile punktów w gałęzi odblokowuje środkowe i ostatnie umiejętności.
        private const int Middle = 4;
        private const int Late = 10;

        public static List<Skill> Create() => new List<Skill>
        {
            New("twardziel", "Twardziel: +3 HP", SkillBranch.Survival, SkillEffect.Health, 3),
            New("maratonczyk", "Maratończyk: stamina zużywa się o 4% wolniej", SkillBranch.Survival, SkillEffect.Stamina, 4),
            New("ladowanie", "Miękkie lądowanie: -10% obrażeń od upadku", SkillBranch.Survival, SkillEffect.FallResistance, 10),
            New("izolacja", "Izolacja: -10% obrażeń od tesli", SkillBranch.Survival, SkillEffect.TeslaResistance, 10),
            New("gruba_skora", "Gruba skóra: -1% obrażeń", SkillBranch.Survival, SkillEffect.DamageResistance, 1, Middle),
            New("saper", "Saper: -5% obrażeń od wybuchów", SkillBranch.Survival, SkillEffect.ExplosionResistance, 5, Middle),
            New("regeneracja", "Regeneracja: +1 HP co 10 s, gdy od 15 s nic Cię nie trafiło", SkillBranch.Survival, SkillEffect.Regeneration, 1, Middle),
            New("sprinter", "Sprinter: +1% szybkości", SkillBranch.Survival, SkillEffect.Speed, 1, Late),
            New("odporny_scp", "Odporny na SCP: -2% obrażeń od SCP", SkillBranch.Survival, SkillEffect.ScpResistance, 2, Late),
            New("drugi_oddech", "Drugi oddech: raz na życie +10 AHP, gdy spadniesz poniżej 20 HP", SkillBranch.Survival, SkillEffect.SecondWind, 10, Late),

            New("strzelec", "Strzelec: +1% obrażeń", SkillBranch.Combat, SkillEffect.Damage, 1),
            New("grenadier", "Grenadier: +4% obrażeń od granatów", SkillBranch.Combat, SkillEffect.GrenadeDamage, 4),
            New("zemsta", "Zemsta: +3% obrażeń graczowi, który Cię ostatnio zabił", SkillBranch.Combat, SkillEffect.RevengeDamage, 3),
            New("adrenalina_walki", "Adrenalina: +3 HP za zabójstwo", SkillBranch.Combat, SkillEffect.HealOnKill, 3),
            New("lowca_scp", "Łowca SCP: +2% obrażeń przeciw SCP", SkillBranch.Combat, SkillEffect.ScpDamage, 2, Middle),
            New("pierwsza_krew", "Pierwsza krew: +5% obrażeń celom z pełnym HP", SkillBranch.Combat, SkillEffect.OpenerDamage, 5, Middle),
            New("pancerz_z_lupu", "Pancerz z łupu: +3 AHP za zabójstwo", SkillBranch.Combat, SkillEffect.ShieldOnKill, 3, Middle),
            New("snajper", "Snajper: +2% obrażeń w głowę", SkillBranch.Combat, SkillEffect.HeadshotDamage, 2, Late),
            New("egzekutor", "Egzekutor: +2% obrażeń celom poniżej 30% HP", SkillBranch.Combat, SkillEffect.ExecuteDamage, 2, Late),
            New("rozped", "Rozpęd: +3% szybkości na 5 s po zabójstwie", SkillBranch.Combat, SkillEffect.SpeedOnKill, 3, Late),

            New("zimna_krew", "Zimna krew: znacznik wolniejszy o 4%", SkillBranch.Hacker, SkillEffect.HackSpeed, 4),
            New("szybkie_lacze", "Szybkie łącze: łączenie z zamkiem krótsze o 20%", SkillBranch.Hacker, SkillEffect.HackConnect, 20),
            New("tylne_wejscie", "Tylne wejście: +2 s na każde zabezpieczenie", SkillBranch.Hacker, SkillEffect.HackTime, 2),
            New("lup_z_sieci", "Łup z sieci: +5 XP za hakowanie", SkillBranch.Hacker, SkillEffect.HackXp, 5),
            New("krotka_blokada", "Krótka blokada: przerwa po porażce krótsza o 15%", SkillBranch.Hacker, SkillEffect.HackCooldown, 15, Middle),
            New("stabilna_reka", "Stabilna ręka: podczas hakowania możesz się ruszyć o 10 cm dalej", SkillBranch.Hacker, SkillEffect.HackMove, 10, Middle),
            New("oszczedny_sprzet", "Oszczędny sprzęt: 10% szans, że urządzenie się nie zużyje", SkillBranch.Hacker, SkillEffect.DeviceSaver, 10, Middle),
            New("precyzja", "Precyzja: zielone pole większe o 1", SkillBranch.Hacker, SkillEffect.HackZone, 1, Late),
            New("druga_szansa", "Druga szansa: +1 dozwolony błąd", SkillBranch.Hacker, SkillEffect.HackMisses, 1, Late),
            New("skrot", "Skrót: 8% szans na jedno zabezpieczenie mniej", SkillBranch.Hacker, SkillEffect.HackSkipLock, 8, Late),

            New("pilny_uczen", "Pilny uczeń: +2% XP", SkillBranch.Economy, SkillEffect.Xp, 2),
            New("wykonawca", "Wykonawca: +10% XP z misji", SkillBranch.Economy, SkillEffect.MissionXp, 10),
            New("wierny_gracz", "Wierny gracz: +1 zCoin do nagrody dziennej", SkillBranch.Economy, SkillEffect.DailyCoins, 1),
            New("tani_przelew", "Tani przelew: podatek od przelewów niższy o 1 punkt procentowy", SkillBranch.Economy, SkillEffect.TransferTax, 1),
            New("oszczedny", "Oszczędny: ceny w sklepie niższe o 4%", SkillBranch.Economy, SkillEffect.ShopDiscount, 4, Middle),
            New("pasazer", "Pasażer sezonu: +3% XP do battle passa", SkillBranch.Economy, SkillEffect.PassXp, 3, Middle),
            New("twarda_moneta", "Wytrzymała moneta: 8% szans, że rzut się nie zużyje", SkillBranch.Economy, SkillEffect.CoinSaver, 8, Middle),
            New("lowca_nagrod", "Łowca nagród: 10% szans na 1 zCoin za zabójstwo", SkillBranch.Economy, SkillEffect.CoinOnKill, 10, Late),
            New("lepsze_skrzynki", "Lepsze skrzynki: rzadkie nagrody częstsze o 10%", SkillBranch.Economy, SkillEffect.CrateLuck, 10, Late),
            New("szczesciarz", "Szczęściarz: pozytywne efekty monetki częstsze o 5%", SkillBranch.Economy, SkillEffect.CoinLuck, 5, Late),

            New("medyk", "Medyk: każde Twoje leczenie mocniejsze o 4%", SkillBranch.Support, SkillEffect.Healing, 4),
            New("latarnik", "Latarnik: 20% szans na latarkę na start", SkillBranch.Support, SkillEffect.StartFlashlight, 20),
            New("zapas", "Zapas amunicji: +20% amunicji na start", SkillBranch.Support, SkillEffect.StartAmmo, 20),
            New("uciekinier", "Uciekinier: +10% XP za ucieczkę", SkillBranch.Support, SkillEffect.EscapeXp, 10),
            New("zwyciezca", "Zwycięzca: +10% XP za wygraną rundę", SkillBranch.Support, SkillEffect.WinXp, 10, Middle),
            New("opatrunek", "Dobry opatrunek: +3 AHP po użyciu leków", SkillBranch.Support, SkillEffect.ShieldOnMedical, 3, Middle),
            New("przygotowany", "Przygotowany: 15% szans na leki przeciwbólowe na start", SkillBranch.Support, SkillEffect.StartPainkillers, 15, Middle),
            New("aura", "Aura: co 10 s leczy sojuszników obok o 1 HP", SkillBranch.Support, SkillEffect.Aura, 1, Late),
            New("duch_druzyny", "Duch drużyny: +1% szybkości, gdy obok jest 2 sojuszników", SkillBranch.Support, SkillEffect.TeamSpirit, 1, Late),
            New("ostatni_bastion", "Ostatni bastion: -2% obrażeń, gdy zostajesz ostatni ze swojej strony", SkillBranch.Support, SkillEffect.LastStand, 2, Late),
        };

        private static Skill New(string id, string name, SkillBranch branch, SkillEffect effect, int amount, int requiredPoints = 0) =>
            new Skill { Id = id, Name = name, Branch = branch, Effect = effect, Amount = amount, RequiredPoints = requiredPoints };
    }
}

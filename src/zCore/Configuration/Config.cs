using InventorySystem.Items;
using System.Collections.Generic;
using System.ComponentModel;
using Exiled.API.Enums;
using Exiled.API.Interfaces;
using UnityEngine;
using zCore.Features;
using zCore.Features.Coin;
using zCore.Features.Hacking;

namespace zCore
{
    public class Config : IConfig
    {
        [Description("Czy plugin jest włączony.")]
        public bool IsEnabled { get; set; } = true;

        [Description("Czy pokazywać logi debugowania.")]
        public bool Debug { get; set; } = false;

        [Description("Czy komendy w konsoli gracza mają być kolorowe.")]
        public bool ConsoleColors { get; set; } = true;

        public bool IncidentsEnabled { get; set; } = true;
        public int IncidentDelay { get; set; } = 120;
        public int IncidentInterval { get; set; } = 300;
        public Dictionary<Incident, Scenario> Incidents { get; set; } = Scenario.Defaults();

        public int ApiRewardCap { get; set; } = 100;
        public int GuildPrice { get; set; } = 150;
        public int GuildSize { get; set; } = 20;
        public int GuildCombatCap { get; set; } = 3;
        public int GuildWeeklyGoal { get; set; } = 15;
        public int MasteryPerLevel { get; set; } = 40;
        public int ContractReward { get; set; } = 3;
        public int ContractXp { get; set; } = 40;
        public int HonorCooldownHours { get; set; } = 72;
        public int MarketDiscount { get; set; } = 20;

        public int CheckpointCap { get; set; } = 35;
        public int GameplayXpPercent { get; set; } = 75;
        public int RewardPercent { get; set; } = 50;
        public int HealthCap { get; set; } = 15;
        public int StaminaCap { get; set; } = 25;
        public int SpeedCap { get; set; } = 7;
        public int TotalSpeedCap { get; set; } = 15;
        public int DamageCap { get; set; } = 20;
        public int ResistanceCap { get; set; } = 20;
        public int RepeatKillPercent { get; set; } = 40;
        public int BackupDays { get; set; } = 7;
        /// <summary>SteamID właścicieli (np. 76561198000000000@steam). Mają wszystko niezależnie od bazy rang.</summary>
        public List<string> StaffOwners { get; set; } = new();
        /// <summary>Katalog staff.yml. Puste = zCore. Wspólny katalog = te same rangi na kilku serwerach.</summary>
        public string StaffDirectory { get; set; } = "";
        public string StaffServerId { get; set; } = "main";
        public List<string> StaffReasons { get; set; } = new() { "Cheaty", "Teamkill", "Obraza graczy", "Trolling", "Spam na mikrofonie", "Nick niezgodny z regulaminem", "Ucieczka od admina" };
        public List<string> StaffRankReasons { get; set; } = new() { "Rekrutacja", "Zakup VIP", "Awans", "Okres probny" };
        public List<string> StaffBroadcasts { get; set; } = new() { "Przerwa techniczna za 5 minut", "Zakaz teamkilli, kara to ban", "Event za chwile, zostancie na serwerze" };
        public int StaffWarnKick { get; set; } = 3;
        public int StaffTrialDays { get; set; } = 14;
        public string StaffMaintenanceMessage { get; set; } = "Przerwa techniczna. Wroc za kilka minut.";
        public List<string> ReportReasons { get; set; } = new() { "Cheaty", "Teamkill", "Obrazanie", "Trolling", "Bug abuse" };
        /// <summary>Webhook Discord na zgłoszenia, gdy nikt z ekipy nie jest online. Puste = wyłączone.</summary>
        public string ReportWebhook { get; set; } = "";
        public string VipInfo { get; set; } = "Przedluzenie VIP: zapytaj administracje na Discordzie";
        /// <summary>Jedna klasa specjalna na tylu graczy (min. 1 na rundę).</summary>
        public int VipClassPerPlayers { get; set; } = 5;
        public int VipXpPercent { get; set; } = 10;
        public int VipJoinCooldownMinutes { get; set; } = 30;
        /// <summary>Nazwa pokoju na minimapie od Patrona na ten sezon (opcjonalnie).</summary>
        public string VipPatronRoom { get; set; } = "";
        public bool TabletEnabled { get; set; } = true;
        /// <summary>Menu lobby na DisplayKit (wymaga serwera z DisplayKit, obecnie gałąź public-beta).</summary>
        public bool MenuEnabled { get; set; } = true;
        public string MenuTitle { get; set; } = "zCORE";
        /// <summary>Menu w trakcie rundy (minimapa, profil, misje, ranking) pod klawiszem z ustawień serwera albo .menu.</summary>
        public bool MenuInRoundEnabled { get; set; } = true;
        public KeyCode MenuSuggestedKey { get; set; } = KeyCode.K;
        /// <summary>Czy minimapa pokazuje przeciwników (nick i rolę). Sojusznicy są widoczni zawsze, widzowie widzą wszystkich.</summary>
        public bool MinimapShowEnemies { get; set; } = true;
        /// <summary>Sugerowany klawisz znacznika: w menu najedź na pokój i naciśnij, żeby postawić albo zdjąć znacznik z trasą GPS.</summary>
        public KeyCode MinimapMarkerKey { get; set; } = KeyCode.B;
        /// <summary>Poziom potrzebny do tierów minimapy 1–5 (prestiż odblokowuje wszystkie, widz widzi jak tier 5).</summary>
        public List<int> MinimapTierLevels { get; set; } = new() { 1, 15, 30, 50, 75 };
        /// <summary>Przedmioty uznawane za wartościowe (złota obwódka na mapie i filtr "tylko wartościowe" od tieru 4).</summary>
        public List<ItemType> MinimapValuableItems { get; set; } = new()
        {
            ItemType.MicroHID, ItemType.Jailbird, ItemType.ParticleDisruptor, ItemType.GunSCP127, ItemType.SCP500, ItemType.SCP268,
            ItemType.SCP207, ItemType.AntiSCP207, ItemType.SCP1576, ItemType.SCP1853, ItemType.SCP2176, ItemType.SCP244a, ItemType.SCP244b,
            ItemType.SCP018, ItemType.SCP1344, ItemType.KeycardO5, ItemType.KeycardFacilityManager, ItemType.KeycardMTFCaptain,
            ItemType.KeycardChaosInsurgency, ItemType.KeycardContainmentEngineer, ItemType.GunE11SR, ItemType.GunFRMG0, ItemType.GunLogicer,
            ItemType.GunShotgun, ItemType.ArmorHeavy,
        };
        public bool TabletPointerEnabled { get; set; } = true;
        public List<string> TabletBlockedWords { get; set; } = new();
        public float TabletDistance { get; set; } = .66f;
        public bool ShopMenu { get; set; } = true;
        public bool CompleteProducts { get; set; } = true;
        public List<string> DisabledProducts { get; set; } = new();
        public int DuelMaxStake { get; set; } = 30;
        public int DuelsPerDay { get; set; } = 3;
        public int DuelTaxPercent { get; set; } = 5;
        public int ReturnAfterDays { get; set; } = 14;
        public int ReturnBonusRounds { get; set; } = 3;
        public int ReturnCooldownDays { get; set; } = 30;
        public int WeeklyCount { get; set; } = 3;
        public int WeeklyBonus { get; set; } = 12;
        public List<Mission> WeeklyMissions { get; set; } = Features.Missions.WeeklyDefaults();
        public List<Specialty> Specializations { get; set; } = Specialty.Defaults();
        public List<Cosmetic> Cosmetics { get; set; } = Cosmetic.Defaults();
        public bool SecretsEnabled { get; set; } = true;
        public bool SummaryEnabled { get; set; } = true;
        public int SummarySeconds { get; set; } = 10;
        public int ActiveUltimateCooldown { get; set; } = 300;
        public int PromoMaxReward { get; set; } = 250;

        public int Reward(int coins) => coins <= 0 || RewardPercent == 0 ? 0 :
            (int)System.Math.Min(int.MaxValue, System.Math.Max(1L, (long)coins * RewardPercent / 100));

        [Description("XP wymagane na kolejny poziom = base_xp * poziom ^ xp_growth. Przy 100 i 1.15: 18 LVL = ok. 2 800 XP, 100 LVL = ok. 20 000 XP.")]
        public int BaseXp { get; set; } = 100;

        public double XpGrowth { get; set; } = 1.15;

        [Description("Maksymalny poziom.")]
        public int MaxLevel { get; set; } = 100;

        [Description("Checkpoint co tyle poziomów. Nagroda rośnie do checkpoint_cap po przeliczeniu reward_percent.")]
        public int CheckpointInterval { get; set; } = 10;

        public int CheckpointReward { get; set; } = 30;

        [Description("XP za poszczególne akcje.")]
        public int XpPerKill { get; set; } = 25;

        public int XpPerScpKill { get; set; } = 100;

        public int XpPerEscape { get; set; } = 75;

        [Description("XP dla żywych członków drużyny, która wygrała rundę.")]
        public int XpPerWin { get; set; } = 50;

        [Description("XP za każdą minutę gry w trakcie rundy. Dostają je tylko żywi gracze. afk_seconds: po ilu sekundach bez ruchu czas przestaje się liczyć (0 = liczy się zawsze).")]
        public int XpPerMinute { get; set; } = 5;

        public int AfkSeconds { get; set; } = 90;

        [Description("XP za udane hakowanie i ile razy na rundę gracz może je dostać.")]
        public int XpPerHack { get; set; } = 30;

        public int XpHackLimit { get; set; } = 3;

        [Description("XP za pomoc. Asystę dostaje gracz z podanym udziałem procentowym w obrażeniach przeciwnika w jego bieżącym życiu.")]
        public int XpPerAssist { get; set; } = 15;
        public int AssistPercent { get; set; } = 25;
        public int XpPerEscort { get; set; } = 40;
        [Description("XP za każde pełne healing_hp_per_reward przywróconych HP sojusznika. Limit dotyczy bazowego XP na rundę.")]
        public int XpPerHeal { get; set; } = 5;
        public int HealingHpPerReward { get; set; } = 10;
        public int HealingXpLimit { get; set; } = 50;

        [Description("HUD na dole ekranu: LVL, XP, zCoiny, misje, battle pass. Gracz może go ukryć w ustawieniach gry, w zakładce serwera. hud_position: 0 to dół ekranu, 1000 to góra.")]
        public bool HudEnabled { get; set; } = true;

        public float HudPosition { get; set; } = 60;

        [Description("Czy pokazywać graczowi wpis po prawej stronie po zdobyciu XP (baner nowego poziomu jest zawsze).")]
        public bool ShowXpHints { get; set; } = true;

        [Description("Prestiż: po osiągnięciu max_level gracz może wrócić na 1 LVL. Każdy prestiż daje stały bonus do XP.")]
        public int MaxPrestige { get; set; } = 10;

        public int PrestigeXpBonusPercent { get; set; } = 5;

        [Description("Czy pokazywać prestiż jako rangę na liście graczy (tylko osobom bez rangi serwerowej).")]
        public bool ShowPrestigeBadge { get; set; } = true;

        public string PrestigeBadgeColor { get; set; } = "yellow";

        [Description("Nagroda dzienna: daily_reward pierwszego dnia i +daily_streak_bonus za każdy kolejny dzień z rzędu, maksymalnie do dnia daily_max_streak.")]
        public int DailyReward { get; set; } = 3;

        public int DailyStreakBonus { get; set; } = 1;

        public int DailyMaxStreak { get; set; } = 5;

        [Description("Minimalny LVL do nagrody dziennej. Utrudnia zbieranie zCoinów na dodatkowych kontach.")]
        public int DailyRequiredLevel { get; set; } = 3;

        [Description("Misje dzienne: ile losuje się każdemu graczowi (0 = wyłączone) i bonus zCoin za zrobienie wszystkich.")]
        public int MissionsPerDay { get; set; } = 3;

        public int MissionsBonus { get; set; } = 5;

        [Description("Pula misji. stat: Kills, ScpKills, Escapes, Wins, PlayMinutes, Hacks, CoinFlips. Nie zmieniaj id w ciągu dnia, bo gracze stracą postęp.")]
        public List<Mission> Missions { get; set; } = new List<Mission>
        {
            new Mission { Id = "kills_5", Name = "Zabij 5 graczy", Stat = MissionStat.Kills, Goal = 5, Coins = 4, Xp = 50 },
            new Mission { Id = "kills_12", Name = "Zabij 12 graczy", Stat = MissionStat.Kills, Goal = 12, Coins = 8, Xp = 100 },
            new Mission { Id = "scp_1", Name = "Zabij SCP", Stat = MissionStat.ScpKills, Goal = 1, Coins = 8, Xp = 100 },
            new Mission { Id = "escape_1", Name = "Ucieknij z placówki", Stat = MissionStat.Escapes, Goal = 1, Coins = 5, Xp = 75 },
            new Mission { Id = "win_2", Name = "Wygraj 2 rundy", Stat = MissionStat.Wins, Goal = 2, Coins = 6, Xp = 75 },
            new Mission { Id = "time_30", Name = "Graj przez 30 minut", Stat = MissionStat.PlayMinutes, Goal = 30, Coins = 3, Xp = 40 },
            new Mission { Id = "time_60", Name = "Graj przez 60 minut", Stat = MissionStat.PlayMinutes, Goal = 60, Coins = 6, Xp = 80 },
            new Mission { Id = "hack_2", Name = "Zhakuj 2 przejścia", Stat = MissionStat.Hacks, Goal = 2, Coins = 5, Xp = 60 },
            new Mission { Id = "coin_5", Name = "Rzuć monetą 5 razy", Stat = MissionStat.CoinFlips, Goal = 5, Coins = 4, Xp = 40 },
        };

        [Description("Serie zabójstw bez śmierci: po ilu zabójstwach jest bonus XP i jaki.")]
        public bool KillStreaksEnabled { get; set; } = true;

        public Dictionary<int, int> KillStreakRewards { get; set; } = new Dictionary<int, int> { [3] = 25, [5] = 50, [10] = 150 };

        [Description("XP za zabicie gracza, który miał serię. Dalej: czy ogłaszać serie wszystkim i czy SCP też mają serie.")]
        public int KillStreakEndXp { get; set; } = 30;

        public bool KillStreakAnnounce { get; set; } = true;

        public bool KillStreakForScp { get; set; } = false;

        [Description("Drzewko umiejętności: co ile LVL jest punkt (0 = wyłączone) i cena resetu w zCoinach.")]
        public int SkillPointInterval { get; set; } = 5;

        public int SkillResetPrice { get; set; } = 50;

        [Description("Umiejętności ostateczne: ile punktów trzeba wydać w gałęzi i klawisz sugerowany graczom.")]
        public int UltimateRequiredPoints { get; set; } = 20;

        public KeyCode UltimateSuggestedKey { get; set; } = KeyCode.J;

        [Description("Umiejętności (działają tylko na ludzi). branch: Survival, Combat, Hacker, Economy, Support. effect: rodzaj bonusu. amount: bonus za jeden poziom. max_rank: liczba poziomów, kolejne kosztują 1, 2, 3... pkt. required_points: ile punktów trzeba wcześniej wydać w tej gałęzi. Nie zmieniaj id, bo gracze stracą tę umiejętność (punkty do nich wrócą).")]
        public List<Skill> SkillTree { get; set; } = SkillCatalog.Create();
        [Description("Sezony: ile dni trwa sezon (0 = bez końca) i nagrody zCoin za miejsca w rankingu sezonu. Koniec sezonu zeruje tylko ranking sezonu i battle pass.")]
        public int SeasonDays { get; set; } = 60;

        public Dictionary<int, int> SeasonRewards { get; set; } = new Dictionary<int, int> { [1] = 300, [2] = 200, [3] = 100 };

        [Description("Battle pass: XP zdobyte grą na jeden poziom, cena premium na sezon i po ilu sekundach rundy można odbierać przedmioty.")]
        public bool PassEnabled { get; set; } = true;

        public int PassXpPerTier { get; set; } = 600;

        public int PassPremiumPrice { get; set; } = 250;

        public int PassItemsAvailableAfter { get; set; } = 120;

        [Description("Nagrody battle passa. Na każdym poziomie może być jedna darmowa i jedna premium, a w niej coins, xp, skill_points i item.")]
        public List<PassReward> BattlePassRewards { get; set; } = CreatePassRewards();

        [Description("Eventy rundy: szansa w % na event w każdej rundzie i waga każdego z nich (0 = wyłączony).")]
        public bool RoundEventsEnabled { get; set; } = true;

        public int RoundEventChance { get; set; } = 25;

        public Dictionary<RoundEventType, int> RoundEventWeights { get; set; } = new Dictionary<RoundEventType, int>
        {
            [RoundEventType.DarkFacility] = 20,
            [RoundEventType.DoubleCoin] = 20,
            [RoundEventType.FastScps] = 20,
            [RoundEventType.DoubleXp] = 20,
            [RoundEventType.CoinForAll] = 20,
        };

        [Description("O ile procent szybsze są SCP w evencie Szybkie SCP.")]
        public int RoundEventScpSpeed { get; set; } = 10;

        [Description("Loteria: cena losu, limit losów na gracza, co ile rund losowanie, ilu graczy musi kupić los i podatek od puli w procentach.")]
        public bool LotteryEnabled { get; set; } = true;

        public int LotteryTicketPrice { get; set; } = 5;

        public int LotteryMaxTickets { get; set; } = 10;

        public int LotteryRounds { get; set; } = 3;

        public int LotteryMinPlayers { get; set; } = 3;

        public int LotteryTaxPercent { get; set; } = 10;

        [Description("Czy ogłaszać top 3 graczy na koniec rundy.")]
        public bool ShowTopOnRoundEnd { get; set; } = true;

        [Description("Podatek od przelewów w procentach. Podatek z ułamkiem jest zaokrąglany w górę.")]
        public decimal TransferTaxPercent { get; set; } = 5;

        [Description("Skrzynki: cena, limit na rundę (0 = bez limitu), minimalny LVL i po ilu sekundach rundy są dostępne.")]
        public int CratePrice { get; set; } = 20;

        public int CrateLimit { get; set; } = 2;

        public int CrateRequiredLevel { get; set; } = 1;

        public int CrateAvailableAfter { get; set; } = 120;

        [Description("Nagrody ze skrzynek. Szansa = weight / suma wszystkich weight. Nagrodą jest item albo coins.")]
        public List<CrateReward> CrateRewards { get; set; } = new List<CrateReward>
        {
            new CrateReward { Name = "Apteczka", Weight = 25, Item = ItemType.Medkit },
            new CrateReward { Name = "Granat błyskowy", Weight = 20, Item = ItemType.GrenadeFlash },
            new CrateReward { Name = "Adrenalina", Weight = 15, Item = ItemType.Adrenaline },
            new CrateReward { Name = "Granat odłamkowy", Weight = 12, Item = ItemType.GrenadeHE },
            new CrateReward { Name = "SCP-500", Weight = 8, Item = ItemType.SCP500 },
            new CrateReward { Name = "Karta dowódcy NTF", Weight = 8, Item = ItemType.KeycardMTFCaptain },
            new CrateReward { Name = "40 zCoin", Weight = 7, Coins = 40 },
            new CrateReward { Name = "Karta O5", Weight = 3, Item = ItemType.KeycardO5 },
            new CrateReward { Name = "Jailbird", Weight = 2, Item = ItemType.Jailbird },
        };

        [Description("Monetka: rzut monetą w trakcie rundy losuje efekt. coin_uses: ile rzutów wytrzymuje jedna moneta (0 = bez limitu). coin_cooldown: przerwa między rzutami w sekundach.")]
        public bool CoinEnabled { get; set; } = true;

        [Description("Czy zwykłe monety nic nie robią, dopóki nie przejdą przez SCP-914 na ustawieniu Fine.")]
        public bool CoinRequiresScp914 { get; set; } = true;

        public int CoinUses { get; set; } = 3;

        public float CoinCooldown { get; set; } = 5;

        [Description("Szanse na rodzaj efektu monetki (liczy się proporcja, nie muszą dawać 100).")]
        public int CoinPositiveChance { get; set; } = 45;

        public int CoinNeutralChance { get; set; } = 20;

        public int CoinNegativeChance { get; set; } = 35;

        [Description("Szanse na rzadkość efektu monetki (liczy się proporcja).")]
        public Dictionary<CoinRarity, int> CoinRarityChances { get; set; } = new Dictionary<CoinRarity, int>
        {
            [CoinRarity.Common] = 45,
            [CoinRarity.Uncommon] = 27,
            [CoinRarity.Rare] = 15,
            [CoinRarity.Epic] = 8,
            [CoinRarity.Legendary] = 4,
            [CoinRarity.Mythic] = 1,
        };

        [Description("Czy pokazywać wszystkim, że ktoś trafił mityczny efekt.")]
        public bool CoinAnnounceMythic { get; set; } = true;

        [Description("Id wyłączonych efektów monetki, np. smierc. Listę id pokazuje komenda: zcore moneta")]
        public List<string> CoinDisabledEffects { get; set; } = new List<string>();

        [Description("Hakowanie: Rebelia Chaosu swoją kartą nie otwiera drzwi od razu, tylko musi przejść minigrę.")]
        public bool HackingEnabled { get; set; } = true;

        [Description("EveryTime = drzwi trzeba hakować przy każdym otwarciu. Once = raz zhakowane drzwi otwierają się i zamykają na kartę Chaosu bez hakowania do końca rundy.")]
        public HackingMode HackingMode { get; set; } = HackingMode.EveryTime;

        [Description("Tylko dla trybu Once: czy po śmierci albo wyjściu gracza drzwi, które zhakował, znów trzeba hakować.")]
        public bool HackingResetOnDeath { get; set; } = true;

        [Description("Sugerowany klawisz potwierdzania w minigrze. Zachowuje dotychczasowe przypisanie.")]
        public KeyCode HackingSuggestedKey { get; set; } = KeyCode.H;

        [Description("Sugerowany klawisz rozpoczynania hakowania. Gracz przypisuje go w ustawieniach serwera w sekcji zCore.")]
        public KeyCode HackingStartSuggestedKey { get; set; } = KeyCode.K;

        [Description("Hakowane drzwi i liczba zabezpieczeń do złamania. Drzwi spoza listy otwierają się kartą normalnie.")]
        public Dictionary<DoorType, int> HackingDoors { get; set; } = new Dictionary<DoorType, int>
        {
            [DoorType.GateA] = 3,
            [DoorType.GateB] = 3,
            [DoorType.SurfaceGate] = 3,
            [DoorType.Scp914Door] = 3,
            [DoorType.Scp049Gate] = 3,
            [DoorType.Scp173Gate] = 3,
            [DoorType.Scp173NewGate] = 3,
            [DoorType.GR18Gate] = 3,
            [DoorType.HIDChamber] = 4,
            [DoorType.HIDLab] = 4,
            [DoorType.NukeSurface] = 4,
        };

        [Description("Liczba zabezpieczeń panelu startu głowicy (0 = bez hakowania).")]
        public int HackingWarheadPanel { get; set; } = 5;

        [Description("Po ilu błędach hakowanie się nie udaje i na ile sekund blokuje to gracza.")]
        public int HackingMaxMisses { get; set; } = 3;

        public float HackingCooldown { get; set; } = 15;

        [Description("Trudność zapasowa dla celów bez wpisu w tabelach poniżej. Easy, Normal, Hard lub Extreme.")]
        public HackingDifficulty HackingDifficulty { get; set; } = HackingDifficulty.Normal;

        [Description("Trudność dla konkretnych drzwi. Listę dostępnych przejść i liczbę zabezpieczeń ustala hacking_doors.")]
        public Dictionary<DoorType, HackingDifficulty> HackingDoorDifficulties { get; set; } = new()
        {
            [DoorType.GateA] = HackingDifficulty.Normal,
            [DoorType.GateB] = HackingDifficulty.Normal,
            [DoorType.SurfaceGate] = HackingDifficulty.Normal,
            [DoorType.Scp914Door] = HackingDifficulty.Hard,
            [DoorType.Scp049Gate] = HackingDifficulty.Hard,
            [DoorType.Scp173Gate] = HackingDifficulty.Hard,
            [DoorType.Scp173NewGate] = HackingDifficulty.Hard,
            [DoorType.GR18Gate] = HackingDifficulty.Hard,
            [DoorType.HIDChamber] = HackingDifficulty.Extreme,
            [DoorType.HIDLab] = HackingDifficulty.Extreme,
            [DoorType.NukeSurface] = HackingDifficulty.Extreme,
        };

        [Description("Pozostałe cele. Poziom zmienia szybkość, pole, czas oraz limit błędów (Easy i Normal 3, Hard 2, Extreme 1, przed premią z drzewka).")]
        public Dictionary<HackTarget, HackingDifficulty> HackingTargetDifficulties { get; set; } = new()
        {
            [HackTarget.Lights] = HackingDifficulty.Easy,
            [HackTarget.Elevator] = HackingDifficulty.Normal,
            [HackTarget.Tesla] = HackingDifficulty.Hard,
            [HackTarget.Mine] = HackingDifficulty.Hard,
            [HackTarget.Warhead] = HackingDifficulty.Extreme,
        };

        [Description("Liczba zabezpieczeń i czas działania w sekundach. Wartość 0 wyłącza hakowanie danego celu.")]
        public int TeslaLocks { get; set; } = 3;
        public int TeslaSeconds { get; set; } = 30;
        public int ElevatorLocks { get; set; } = 3;
        public int ElevatorSeconds { get; set; } = 15;
        public int LightsLocks { get; set; } = 2;
        public int LightsSeconds { get; set; } = 20;
        public int MineLocks { get; set; } = 2;

        public bool MinesEnabled { get; set; } = true;
        public int MineLimit { get; set; } = 2;
        public float MineArmSeconds { get; set; } = 2;
        public float MineRadius { get; set; } = 1.5f;
        [Description("Dodaj brakujące pozycje mina i haker na końcu starszej listy produktów przy starcie pluginu.")]
        public bool IncludeHackingProducts { get; set; } = true;

        [Description("Dodatkowy mnożnik szybkości znacznika, niezależny od poziomu trudności (1 = bez zmian, mniej = łatwiej).")]
        public float HackingSpeed { get; set; } = 1;

        [Description("Jak wygląda urządzenie hakerskie ze sklepu (typ produktu HackingDevice). Musi to być karta, bo tylko ją można przyłożyć do czytnika.")]
        public ItemType HackingDeviceItem { get; set; } = ItemType.KeycardJanitor;

        [Description("Osiągnięcia. Każde ma poziomy (tiers) od najłatwiejszego i po zdobyciu jednego ewoluuje w następny. stat: Kills, ScpKills, Deaths, Escapes, Wins, PlayMinutes, Level, Prestige, Hacks, CoinFlips, MythicCoins, BestStreak, Rounds, Missions, DailyStreak, Crates, Purchases, SkillPoints, Ultimates, UpgradedCoins. Nie zmieniaj id ani goal, bo po nich zapisywane są zdobyte poziomy.")]
        public List<Achievement> AchievementPaths { get; set; } = AchievementCatalog.Create();
        [Description("Produkty w sklepie. Typy na rundę: Item (przedmiot), RoundSpeed (+amount% szybkości do końca rundy), Heal (leczenie o amount, 0 = do pełna), Shield (amount AHP), HumeShield (odnawia amount tarczy SCP), Effect (efekt o sile amount na duration sekund), HackingDevice (jednorazowe urządzenie hakerskie). Typy stałe: PermanentSpeed (+amount%), PermanentHealth (+amount HP), PermanentStamina (stamina zużywa się o amount% wolniej), PermanentHackZone (zielone pole przy hakowaniu większe o amount), StartItem (przedmiot przy każdym spawnie). audience: Human, Scp albo All. limit: ile razy na rundę, a dla typów stałych ile razy w ogóle (0 = bez limitu). price_increase: o ile drożeje każdy kolejny zakup typu stałego. required_level: minimalny LVL. available_after: po ilu sekundach rundy można kupić.")]
        public List<ShopProduct> Products { get; set; } = new List<ShopProduct>
        {
            new ShopProduct { Id = "apteczka", Name = "Apteczka", Price = 5, Type = ProductType.Item, Item = ItemType.Medkit },
            new ShopProduct { Id = "adrenalina", Name = "Adrenalina", Price = 8, Type = ProductType.Item, Item = ItemType.Adrenaline },
            new ShopProduct { Id = "flash", Name = "Granat błyskowy", Price = 8, Type = ProductType.Item, Item = ItemType.GrenadeFlash, Limit = 2 },
            new ShopProduct { Id = "moneta", Name = "Monetka (wrzuć do SCP-914 na Fine, a da losowe efekty)", Price = 10, Type = ProductType.Item, Item = ItemType.Coin, Limit = 2 },
            new ShopProduct { Id = "granat", Name = "Granat odłamkowy", Price = 15, Type = ProductType.Item, Item = ItemType.GrenadeHE, Limit = 2, AvailableAfter = 60 },
            new ShopProduct { Id = "karta_ntf", Name = "Karta dowódcy NTF", Price = 30, Type = ProductType.Item, Item = ItemType.KeycardMTFCaptain, Limit = 1, RequiredLevel = 5, AvailableAfter = 180 },
            new ShopProduct { Id = "karta_o5", Name = "Karta O5", Price = 80, Type = ProductType.Item, Item = ItemType.KeycardO5, Limit = 1, RequiredLevel = 20, AvailableAfter = 300 },
            new ShopProduct { Id = "szybkosc", Name = "+5% szybkości do końca rundy", Price = 15, Type = ProductType.RoundSpeed, Amount = 5, Limit = 2 },
            new ShopProduct { Id = "leczenie", Name = "Pełne wyleczenie", Price = 10, Type = ProductType.Heal, Limit = 2 },
            new ShopProduct { Id = "tarcza", Name = "Tarcza 50 AHP", Price = 15, Type = ProductType.Shield, Amount = 50, Limit = 1 },
            new ShopProduct { Id = "niewidzialnosc", Name = "Niewidzialność na 10 s", Price = 25, Type = ProductType.Effect, Effect = EffectType.Invisible, Amount = 1, Duration = 10, Limit = 1, RequiredLevel = 10 },

            ShopProduct.Device(),
            ShopProduct.Mine(),
            new ShopProduct { Id = "scp_leczenie", Name = "Leczenie 250 HP", Price = 20, Type = ProductType.Heal, Audience = Audience.Scp, Amount = 250, Limit = 2 },
            new ShopProduct { Id = "scp_tarcza", Name = "Odnowienie 200 tarczy Hume", Price = 20, Type = ProductType.HumeShield, Audience = Audience.Scp, Amount = 200, Limit = 2 },
            new ShopProduct { Id = "scp_szybkosc", Name = "+5% szybkości do końca rundy", Price = 25, Type = ProductType.RoundSpeed, Audience = Audience.Scp, Amount = 5, Limit = 1 },

            new ShopProduct { Id = "szybkosc_perm", Name = "+3% szybkości", Price = 60, PriceIncrease = 60, Type = ProductType.PermanentSpeed, Amount = 3, Limit = 2 },
            new ShopProduct { Id = "hp_perm", Name = "+5 HP", Price = 50, PriceIncrease = 50, Type = ProductType.PermanentHealth, Amount = 5, Limit = 3 },
            new ShopProduct { Id = "stamina_perm", Name = "Stamina zużywa się o 10% wolniej", Price = 50, PriceIncrease = 50, Type = ProductType.PermanentStamina, Amount = 10, Limit = 2 },
            new ShopProduct { Id = "pole_perm", Name = "Zielone pole przy hakowaniu większe o 1", Price = 100, PriceIncrease = 100, Type = ProductType.PermanentHackZone, Amount = 1, Limit = 2 },
            new ShopProduct { Id = "start_latarka", Name = "Latarka przy każdym spawnie", Price = 40, Type = ProductType.StartItem, Item = ItemType.Flashlight, Limit = 1 },
            new ShopProduct { Id = "start_apteczka", Name = "Apteczka przy każdym spawnie", Price = 200, Type = ProductType.StartItem, Item = ItemType.Medkit, Limit = 1, RequiredLevel = 15 },
        };

        /// <summary>30 poziomów: darmowa nagroda co drugi poziom, premium na każdym. zCoiny z premium (150) nie mogą zwracać jego ceny.</summary>
        private static List<PassReward> CreatePassRewards()
        {
            List<PassReward> rewards = new List<PassReward>();

            for (int tier = 1; tier <= 30; tier++)
            {
                if (tier % 10 == 0)
                    rewards.Add(new PassReward { Tier = tier, Coins = tier, SkillPoints = 1 });
                else if (tier % 2 == 0)
                    rewards.Add(new PassReward { Tier = tier, Coins = 5 });

                PassReward premium = new PassReward { Tier = tier, Premium = true };

                switch (tier % 5)
                {
                    case 1: premium.Coins = 10; break;
                    case 2: premium.Xp = 150; break;
                    case 3: premium.Coins = 10; break;
                    case 4: premium.Item = tier < 10 ? ItemType.Medkit : tier < 20 ? ItemType.SCP500 : ItemType.KeycardMTFCaptain; break;
                    default: premium.Coins = 5; premium.SkillPoints = tier % 10 == 0 ? 1 : 0; break;
                }

                rewards.Add(premium);
            }

            return rewards;
        }
    }
}

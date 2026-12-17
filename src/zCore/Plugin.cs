using System;
using System.IO;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;
using zCore.Features.Coin;
using zCore.Features.Hacking;

namespace zCore
{
    public class Plugin : Plugin<Config>
    {
        private EventHandlers handlers;
        private PlayerSettings settings;

        internal void ForgetSettings(Exiled.API.Features.Player player) => settings?.Forget(player);
        public static Plugin Instance { get; private set; }

        public override string Name => "zCore";

        public override string Prefix => "zcore";

        public override string Author => "zCore";

        public override Version Version { get; } = new Version(2, 1, 0, 7);

        public Administration Admin { get; private set; }
        public EconomyReport Economy { get; private set; }
        public Incidents Incidents { get; private set; }
        public Contracts Contracts { get; private set; }
        public Guilds Guilds { get; private set; }
        public Honor Honor { get; private set; }
        public API.CoreApi Api { get; private set; }
        public ProfileStore Profiles { get; private set; }

        public Wallet Wallet { get; private set; }

        public XpEvent XpEvent { get; private set; }

        public LevelSystem Levels { get; private set; }

        public DailyReward Daily { get; private set; }

        public AchievementTracker Achievements { get; private set; }

        public Missions Missions { get; private set; }

        public KillStreaks Streaks { get; private set; }

        public SkillTree Skills { get; private set; }

        public Ultimates Ultimates { get; private set; }

        public SkillEffects Effects { get; private set; }

        public Activity Activity { get; private set; }

        public BattlePass Pass { get; private set; }

        public Seasons Seasons { get; private set; }

        public RoundEvents RoundEvents { get; private set; }

        public Lottery Lottery { get; private set; }

        public Promotions Promotions { get; private set; }
        public Duels Duels { get; private set; }
        public RoundReport Report { get; private set; }

        public Hud Hud { get; private set; }

        public LobbyMenu Menu { get; private set; }
        public global::zCore.Staff.StaffSystem Staff { get; private set; }
        public global::zCore.Staff.Moderation Moderation { get; private set; }
        public global::zCore.Staff.Reports Reports { get; private set; }
        public global::zCore.Staff.DevTools Dev { get; private set; }
        public global::zCore.Staff.VipSystem Vip { get; private set; }
        private HarmonyLib.Harmony harmony;

        public SpeedBoost Speed { get; private set; }

        public PermanentUpgrades Upgrades { get; private set; }

        public Shop Shop { get; private set; }

        public Crates Crates { get; private set; }

        public Transfers Transfers { get; private set; }

        public CoinFlips Coins { get; private set; }

        public HackSystem Hacking { get; private set; }
        public SupportRewards Support { get; private set; }

        public override void OnEnabled()
        {
            string directory = Path.Combine(Paths.Configs, "zCore");

            SystemSettings.Load(Config, directory);
            Profiles = new ProfileStore(Path.Combine(directory, "players"), Config);
            Profiles.Backup(Config.BackupDays, DateTime.Today);
            Wallet = new Wallet(Path.Combine(directory, "transactions"));
            Api = new API.CoreApi(Profiles, Wallet, Config.ApiRewardCap);
            Incidents = new Incidents(this);
            Contracts = new Contracts(this);
            Guilds = new Guilds(Config, Profiles, Wallet, directory);
            Honor = new Honor(Config, Profiles);
            XpEvent = new XpEvent(Path.Combine(directory, "xp_event.yml"));
            Levels = new LevelSystem(Config, Profiles, Wallet, XpEvent);
            Skills = new SkillTree(Config, Profiles, Levels, Wallet);
            Daily = new DailyReward(Config, Profiles, Levels, Wallet, Skills);
            Achievements = new AchievementTracker(Config, Profiles, Wallet, Skills);
            Missions = new Missions(Config, Profiles, Levels, Wallet, Skills);
            Streaks = new KillStreaks(Config, Levels);
            Pass = new BattlePass(Config, Profiles, Levels, Wallet, Skills);
            Seasons = new Seasons(Config, Path.Combine(directory, "season.yml"), Profiles, Wallet, Pass);
            Lottery = new Lottery(Config, Path.Combine(directory, "lottery.yml"), Profiles, Wallet);
            Speed = new SpeedBoost(Profiles, Skills);
            Upgrades = new PermanentUpgrades(Profiles, Skills);
            RoundEvents = new RoundEvents(Config, Levels, Speed);
            Hacking = new HackSystem(Config, Profiles, Skills);
            Support = new SupportRewards(Config, Levels);
            Ultimates = new Ultimates(Config, Profiles, Skills, Hacking);
            Effects = new SkillEffects(Profiles, Skills, Speed, Wallet, Ultimates);
            Effects.GuildBonus = Guilds.Combat;
            Effects.HealAlly = Support.Heal;
            Ultimates.HealAlly = Support.Heal;
            Activity = new Activity(Config);
            Shop = new Shop(Config, Profiles, Levels, Wallet, Speed, Upgrades, Hacking, Skills, Ultimates);
            Crates = new Crates(Config, Profiles, Levels, Wallet, Skills);
            Transfers = new Transfers(Config, Profiles, Wallet, Skills);
            Coins = new CoinFlips(Config, Profiles, Wallet, Skills);
            Promotions = new Promotions(Config, Profiles, Wallet, directory);
            Duels = new Duels(this);
            Hud = new Hud(this);
            Menu = new LobbyMenu(this);

            Levels.Earned += Pass.OnXpEarned;
            Levels.GetXpBonus = profile => Skills.GetBonus(profile, SkillEffect.Xp) + (Vip?.XpBonus(profile.UserId) ?? 0);
            Coins.IsDouble = () => RoundEvents.Current == RoundEventType.DoubleCoin;

            Coins.Anomaly = () => Incidents.Current == Incident.Anomaly;
            Shop.Crisis = () => Incidents.Current == Incident.Crisis;
            Shop.Purchased += (p, product) =>
            {
                if (Round.InProgress) Report.Get(p.UserId).Purchases++;
            };
            Support.DoubleRewards = () => Incidents.Current == Incident.GoldenHour;
            Ultimates.TimeShift = () => Incidents.Current == Incident.TimeShift;
            Admin = new Administration(directory);
            Staff = new global::zCore.Staff.StaffSystem(this, directory);
            Moderation = new global::zCore.Staff.Moderation(this);
            Reports = new global::zCore.Staff.Reports(this);
            Dev = new global::zCore.Staff.DevTools(this);
            Vip = new global::zCore.Staff.VipSystem(this);
            Economy = new EconomyReport(directory, Profiles, Wallet);
            Lottery.TaxPaid += Economy.Fee;
            Shop.Purchased += Economy.Purchase;
            Report = new RoundReport(this);
            if (Round.InProgress) { Report.Start(); Incidents.BeginRound(); }
            Instance = this;
            handlers = new EventHandlers(this);
            handlers.Register();

            settings = new PlayerSettings(Config, Hacking.OnConfirmKeyPressed, Hacking.OnHackKeyPressed, Ultimates.OnKeyPressed);
            StaticUnityMethods.OnLateUpdate += Overlay.Frame;
            settings.Register();
            Staff.Register();
            Moderation.Register();
            Dev.Register();
            Vip.Register();

            if (Config.MenuEnabled)
            {
                harmony = new HarmonyLib.Harmony("zcore.menu");
                harmony.CreateClassProcessor(typeof(MicroHidInputPatch)).Patch();
                Menu.Register();
                if (Config.MenuInRoundEnabled) Minimap.Register();
            }

            base.OnEnabled();
            Banner.Show(this);
        }

        public override void OnDisabled()
        {
            StaticUnityMethods.OnLateUpdate -= Overlay.Frame;
            handlers?.Unregister();
            settings?.Unregister();
            Vip?.Unregister();
            Dev?.Unregister();
            Moderation?.Unregister();
            Staff?.Unregister();
            Menu?.Unregister();
            Minimap.Unregister();
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
            Hacking?.ResetRound();
            Hud?.HideAll();
            Overlay.DestroyAll();
            Incidents?.Stop();
            Economy?.Flush();
            Api?.Close();
            Profiles?.SaveAll();

            handlers = null;
            settings = null;
            Instance = null;

            base.OnDisabled();
        }
    }
}

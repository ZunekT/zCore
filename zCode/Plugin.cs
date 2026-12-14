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

        public static Plugin Instance { get; private set; }

        public override string Name => "zCore";

        public override string Prefix => "zcore";

        public override string Author => "zCore";

        public override Version Version { get; } = new Version(1, 8, 1);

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

        public Hud Hud { get; private set; }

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
            Instance = this;

            string directory = Path.Combine(Paths.Configs, "zCore");

            Profiles = new ProfileStore(Path.Combine(directory, "players"));
            Wallet = new Wallet(Path.Combine(directory, "transactions"));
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
            Effects.HealAlly = Support.Heal;
            Ultimates.HealAlly = Support.Heal;
            Activity = new Activity(Config);
            Shop = new Shop(Config, Profiles, Levels, Wallet, Speed, Upgrades, Hacking, Skills, Ultimates);
            Crates = new Crates(Config, Profiles, Levels, Wallet, Skills);
            Transfers = new Transfers(Config, Profiles, Wallet, Skills);
            Coins = new CoinFlips(Config, Profiles, Wallet, Skills);
            Hud = new Hud(this);

            Levels.Earned += Pass.OnXpEarned;
            Levels.GetXpBonus = profile => Skills.GetBonus(profile, SkillEffect.Xp);
            Coins.IsDouble = () => RoundEvents.Current == RoundEventType.DoubleCoin;

            handlers = new EventHandlers(this);
            handlers.Register();

            settings = new PlayerSettings(Config, Hacking.OnConfirmKeyPressed, Hacking.OnHackKeyPressed, Ultimates.OnKeyPressed);
            settings.Register();

            base.OnEnabled();
            Banner.Show(this);
        }

        public override void OnDisabled()
        {
            handlers.Unregister();
            settings.Unregister();
            Hacking.ResetRound();
            Hud.HideAll();
            Profiles.SaveAll();

            handlers = null;
            settings = null;
            Instance = null;

            base.OnDisabled();
        }
    }
}

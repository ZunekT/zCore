namespace zCore.Data
{
    public enum RankingType
    {
        Level,
        Coins,
        Kills,
        Season,
    }

    /// <summary>Skrót profilu trzymany w pamięci, żeby .top nie czytał wszystkich plików z dysku.</summary>
    public class RankingEntry
    {
        public RankingEntry(PlayerProfile profile, Config config = null)
        {
            Signature = config == null ? Ui.Safe(profile.Nickname) : Features.Cosmetic.Signature(config, profile);
            UserId = profile.UserId;
            Nickname = profile.Nickname;
            Prestige = profile.Prestige;
            Level = profile.Level;
            Xp = profile.Xp;
            Coins = profile.Coins;
            Kills = profile.Kills;
            Season = profile.Season;
            SeasonXp = profile.SeasonXp;
        }

        public string Signature { get; }

        public string UserId { get; }

        public string Nickname { get; }

        public int Prestige { get; }

        public int Level { get; }

        public long Xp { get; }

        public long Coins { get; }

        public int Kills { get; }

        public int Season { get; }

        public long SeasonXp { get; }
    }
}

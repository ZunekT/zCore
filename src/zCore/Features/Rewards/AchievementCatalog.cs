using System.Collections.Generic;
using System.Linq;

namespace zCore.Features
{
    /// <summary>Domyślne 20 osiągnięć. Każde ma 4 poziomy.</summary>
    public static class AchievementCatalog
    {
        public static List<Achievement> Create() => new List<Achievement>
        {
            New("kills", AchievementStat.Kills, Tier("Pierwsza krew", 1, 5), Tier("Zabójca", 100, 40), Tier("Maszyna do zabijania", 500, 120), Tier("Kostucha", 2000, 250)),
            New("scp", AchievementStat.ScpKills, Tier("Pierwszy SCP", 1, 15), Tier("Łowca anomalii", 25, 80), Tier("Pogromca anomalii", 100, 150), Tier("Koszmar Fundacji", 300, 300)),
            New("streak", AchievementStat.BestStreak, Tier("Rozgrzewka", 3, 10), Tier("Nie do zatrzymania", 5, 25), Tier("Legenda placówki", 10, 80), Tier("Jednoosobowa armia", 15, 150)),
            New("deaths", AchievementStat.Deaths, Tier("Pechowiec", 10, 5), Tier("Mięso armatnie", 100, 10), Tier("Stały klient kostnicy", 500, 40), Tier("Nieumarły", 2000, 100)),
            New("escape", AchievementStat.Escapes, Tier("Wolność!", 1, 10), Tier("Uciekinier", 10, 30), Tier("Mistrz ucieczek", 50, 100), Tier("Houdini", 200, 200)),
            New("wins", AchievementStat.Wins, Tier("Pierwsza wygrana", 1, 5), Tier("Zwycięzca", 25, 50), Tier("Dominator", 100, 120), Tier("Niepokonany", 400, 250)),
            New("rounds", AchievementStat.Rounds, Tier("Nowy pracownik", 5, 5), Tier("Personel placówki", 50, 30), Tier("Starszy personel", 250, 80), Tier("Rada O5", 1000, 200)),
            New("time", AchievementStat.PlayMinutes, Tier("Gość (1 h)", 60, 5), Tier("Stały bywalec (10 h)", 600, 30), Tier("Weteran (100 h)", 6000, 150), Tier("Mieszkaniec placówki (300 h)", 18000, 300)),
            New("level", AchievementStat.Level, Tier("Pierwsze kroki", 10, 10), Tier("Doświadczony", 25, 25), Tier("Ekspert", 50, 60), Tier("Setka", 100, 150)),
            New("prestige", AchievementStat.Prestige, Tier("Nowy początek", 1, 200), Tier("Od nowa, ale lepiej", 3, 300), Tier("Wielokrotny", 5, 400), Tier("Wieczny powrót", 10, 600)),
            New("hack", AchievementStat.Hacks, Tier("Skrypciarz", 1, 5), Tier("Haker", 10, 20), Tier("Cyberduch", 100, 80), Tier("Administrator sieci", 400, 200)),
            New("coin", AchievementStat.CoinFlips, Tier("Orzeł czy reszka", 5, 5), Tier("Hazardzista", 100, 40), Tier("Nałogowiec", 400, 100), Tier("Pan losu", 1000, 200)),
            New("mythic", AchievementStat.MythicCoins, Tier("Mityczne szczęście", 1, 50), Tier("Ulubieniec losu", 3, 80), Tier("Wybraniec", 10, 150), Tier("Mit", 25, 300)),
            New("scp914", AchievementStat.UpgradedCoins, Tier("Ciekawski", 1, 5), Tier("Operator SCP-914", 10, 25), Tier("Alchemik", 50, 70), Tier("Mistrz ustawienia Fine", 200, 150)),
            New("missions", AchievementStat.Missions, Tier("Na zlecenie", 3, 5), Tier("Wykonawca", 30, 30), Tier("Agent specjalny", 150, 100), Tier("Operacja zakończona", 500, 250)),
            New("daily", AchievementStat.DailyStreak, Tier("Trzy dni z rzędu", 3, 5), Tier("Cały tydzień", 7, 20), Tier("Cały miesiąc", 30, 100), Tier("Sto dni", 100, 300)),
            New("crates", AchievementStat.Crates, Tier("Pierwsza skrzynka", 1, 5), Tier("Zbieracz", 20, 30), Tier("Kolekcjoner", 100, 90), Tier("Magazynier", 400, 200)),
            New("shop", AchievementStat.Purchases, Tier("Pierwsze zakupy", 1, 5), Tier("Klient", 25, 25), Tier("Stały klient", 150, 80), Tier("VIP", 600, 200)),
            New("skills", AchievementStat.SkillPoints, Tier("Uczeń", 3, 5), Tier("Specjalista", 15, 30), Tier("Mistrz", 60, 120), Tier("Arcymistrz", 150, 300)),
            New("ultimate", AchievementStat.Ultimates, Tier("Ostateczność", 1, 10), Tier("As w rękawie", 10, 40), Tier("Pełna moc", 50, 100), Tier("Ponad limit", 200, 250)),
        };

        private static Achievement New(string id, AchievementStat stat, params AchievementTier[] tiers) =>
            new Achievement { Id = id, Stat = stat, Tiers = tiers.ToList() };

        private static AchievementTier Tier(string name, int goal, int reward) =>
            new AchievementTier { Name = name, Goal = goal, Reward = reward };
    }
}

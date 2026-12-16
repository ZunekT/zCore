using InventorySystem.Items;
using System.Collections.Generic;
using YamlDotNet.Serialization;
using zCore.Features;

namespace zCore.Data
{
    public partial class PlayerProfile
    {
        public Career Career { get; set; } = new();

        public string UserId { get; set; }

        public string Nickname { get; set; }

        public int Prestige { get; set; }

        public int Level { get; set; } = 1;

        /// <summary>XP zdobyte na obecnym poziomie (zeruje się po awansie).</summary>
        public long Xp { get; set; }

        /// <summary>Zmieniać tylko przez Wallet, żeby zmiana trafiła do historii.</summary>
        public long Coins { get; set; }

        public string Specialization { get; set; }
        public string TitleId { get; set; }
        public string BadgeId { get; set; }
        public string ColorId { get; set; }
        public List<string> Collection { get; set; } = new();
        public List<string> Secrets { get; set; } = new();
        public string MissionWeek { get; set; }
        public List<MissionProgress> Weekly { get; set; } = new();
        public long LastSeenUtc { get; set; }
        public long LastReturnUtc { get; set; }
        public int ReturnRounds { get; set; }
        public string DuelDay { get; set; }
        public int DuelsToday { get; set; }

        public int Kills { get; set; }

        public int ScpKills { get; set; }

        public int Deaths { get; set; }

        public int Escapes { get; set; }

        public int Wins { get; set; }

        public int PlayMinutes { get; set; }

        /// <summary>Udane hakowania.</summary>
        public int Hacks { get; set; }

        public int CoinFlips { get; set; }

        public int MythicCoins { get; set; }

        /// <summary>Najdłuższa seria zabójstw bez śmierci.</summary>
        public int BestStreak { get; set; }

        /// <summary>Rundy, w których gracz był aktywny przynajmniej minutę.</summary>
        public int RoundsPlayed { get; set; }

        public int MissionsDone { get; set; }

        public int BestDailyStreak { get; set; }

        public int CratesOpened { get; set; }

        public int ItemsBought { get; set; }

        public int UltimatesUsed { get; set; }

        /// <summary>Monety z SCP-914, którymi gracz rzucił przynajmniej raz.</summary>
        public int UpgradedCoins { get; set; }

        /// <summary>Suma kupionych na stałe procentów szybkości.</summary>
        public int PermanentSpeed { get; set; }

        /// <summary>Suma kupionych na stałe punktów HP.</summary>
        public int PermanentHealth { get; set; }

        /// <summary>O ile procent wolniej zużywa się stamina.</summary>
        public int PermanentStamina { get; set; }

        /// <summary>O ile pól większe jest zielone pole przy hakowaniu.</summary>
        public int PermanentHackZone { get; set; }

        /// <summary>Przedmioty dostawane przy każdym spawnie.</summary>
        public List<ItemType> StartItems { get; set; } = new List<ItemType>();

        /// <summary>Przełączniki minimapy z zakładki USTAWIENIA (klucz z MenuView.MinimapToggles); brak klucza to wartość domyślna.</summary>
        public Dictionary<string, bool> MinimapOptions { get; set; } = new Dictionary<string, bool>();

        /// <summary>Ile razy gracz kupił dany stały produkt.</summary>
        public Dictionary<string, int> PermanentPurchases { get; set; } = new Dictionary<string, int>();

        /// <summary>Zdobyte poziomy osiągnięć, np. kills_100.</summary>
        public List<string> Achievements { get; set; } = new List<string>();

        /// <summary>Dzień ostatniej nagrody dziennej w formacie rrrr-MM-dd.</summary>
        public string LastDaily { get; set; }

        public int DailyStreak { get; set; }

        /// <summary>Dzień, na który wylosowano misje, w formacie rrrr-MM-dd.</summary>
        public string MissionDay { get; set; }

        public List<MissionProgress> Missions { get; set; } = new List<MissionProgress>();

        /// <summary>Id umiejętności i jej poziom.</summary>
        public Dictionary<string, int> Skills { get; set; } = new Dictionary<string, int>();

        /// <summary>Gałąź wybranej umiejętności ostatecznej.</summary>
        public SkillBranch? Ultimate { get; set; }

        /// <summary>Zapisane układy punktów.</summary>
        public List<SkillSet> SkillSets { get; set; } = new List<SkillSet>();

        /// <summary>Punkty umiejętności zdobyte poza LVL, np. z battle passa.</summary>
        public int BonusSkillPoints { get; set; }

        /// <summary>Sezon, którego dotyczą trzy następne pola.</summary>
        public int Season { get; set; }

        public long SeasonXp { get; set; }

        public bool HasPremiumPass { get; set; }

        public List<string> ClaimedRewards { get; set; } = new List<string>();

        /// <summary>Wiadomości czekające na wejście gracza, np. o wygranej w loterii.</summary>
        public List<string> Notices { get; set; } = new List<string>();

        /// <summary>Ostatnie zmiany stanu zCoinów. Pełna historia jest w plikach logów.</summary>
        public List<string> History { get; set; } = new List<string>();

        /// <summary>False, gdy profil istnieje tylko w pamięci (Do Not Track albo błąd odczytu pliku).</summary>
        [YamlIgnore]
        public bool IsPersistent { get; set; } = true;

        [YamlIgnore]
        public bool IsDirty { get; set; }
    }

    public class SkillSet
    {
        public int Slot { get; set; }

        public string Name { get; set; } = string.Empty;

        public SkillBranch? Ultimate { get; set; }

        public Dictionary<string, int> Skills { get; set; } = new Dictionary<string, int>();
    }

    public class MissionProgress
    {
        public string Id { get; set; } = string.Empty;

        public int Progress { get; set; }

        public bool IsDone { get; set; }
    }
}

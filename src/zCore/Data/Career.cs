using System.Collections.Generic;

namespace zCore.Data
{
    public sealed class GuildCredit
    {
        public string Tag { get; set; }
        public int Season { get; set; }
        public long LocalTicks { get; set; }
    }

    // Dodatki 2.0 pozostają w jednym dokumencie z saldem i ekwipunkiem gracza.
    public sealed partial class Career
    {
        public Dictionary<string, int> Training { get; set; } = new();
        public List<string> Alternative { get; set; } = new();
        public Dictionary<string, long> ExtensionBalances { get; set; } = new();
        public HashSet<string> ExtensionProducts { get; set; } = new();
        public HashSet<string> ExtensionAchievements { get; set; } = new();
        public int ReceiptCount { get; set; }
        public List<string> Receipts { get; set; } = new();
        public List<string> Favorites { get; set; } = new();
        public List<string> Rounds { get; set; } = new();
        public Dictionary<string, int> Honor { get; set; } = new();
        public Dictionary<string, long> Endorsed { get; set; } = new();
        public Dictionary<string, string> Styles { get; set; } = new();
        public int Reputation { get; set; }
        public string GuildTag { get; set; }
        public long VoteUntil { get; set; }
        public string Voted { get; set; }
        [YamlDotNet.Serialization.YamlIgnore]
        public List<string> Shared { get; set; } = new();
        public string Ballot { get; set; }
        public bool SkipLockScreen { get; set; }
        public List<string> AppOrder { get; set; } = new();
        public List<string> Mail { get; set; } = new();
        public bool Quiet { get; set; }
        public bool Compact { get; set; }
        public bool HideHud { get; set; }
        public int HudAnchor { get; set; }
        /// <summary>Kolor HUD i menu ("" = mięta), rozmiar 0–2 i schowane części HUD (klucze z <see cref="Features.Hud.Parts"/>).</summary>
        public string HudColor { get; set; } = "";
        public bool SmoothPointer { get; set; }
        public int HudSize { get; set; } = 1;
        public List<string> HudHidden { get; set; } = new();
        public List<GuildCredit> GuildCredits { get; set; } = new();
        public int FreeResetSeason { get; set; }
        public int Contracts { get; set; }

        public void Normalize()
        {
            if (HudAnchor < 0 || HudAnchor > 2) HudAnchor = 0;
            if (HudSize < 0 || HudSize > 2) HudSize = 1;
            HudColor ??= "";
            HudHidden ??= new();
            AppOrder ??= new();
            Mail ??= new();
            Showcase ??= new();
            Roles ??= new();
            SpecialtyRounds ??= new();
            Training ??= new();
            Alternative ??= new();
            GuildCredits ??= new();
            ExtensionBalances ??= new();
            ExtensionProducts ??= new();
            ExtensionAchievements ??= new();
            Receipts ??= new();
            Favorites ??= new();
            Rounds ??= new();
            Honor ??= new();
            Endorsed ??= new();
            Styles ??= new();
        }
    }
}

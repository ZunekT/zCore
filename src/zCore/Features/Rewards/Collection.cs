using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    public sealed class Specialty
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public SkillEffect Effect { get; set; }
        public int Amount { get; set; }
        public string Detail { get; set; }

        private static Specialty New(string id, string name, SkillEffect effect, int amount, string detail) =>
            new() { Id = id, Name = name, Effect = effect, Amount = amount, Detail = detail };

        public static List<Specialty> Defaults() => new()
        {
            New("ratownik", "Ratownik", SkillEffect.Aura, 1, "HP dla sojuszników w aurze co 10 s"),
            New("medyk", "Medyk", SkillEffect.Healing, 8, "% skuteczności leczenia"),
            New("sanitariusz", "Sanitariusz", SkillEffect.ShieldOnMedical, 4, "AHP po lekach"),
            New("przewodnik", "Przewodnik", SkillEffect.TeamSpirit, 2, "% szybkości przy dwóch sojusznikach"),
            New("aptekarz", "Aptekarz", SkillEffect.StartPainkillers, 25, "% szans na leki na start"),
            New("atleta", "Atleta", SkillEffect.Stamina, 6, "% oszczędności staminy"),
            New("kurier", "Kurier", SkillEffect.Speed, 2, "% szybkości"),
            New("straznik", "Strażnik", SkillEffect.Health, 5, "HP"),
            New("akrobata", "Akrobata", SkillEffect.FallResistance, 12, "% odporności na upadek"),
            New("ocalaly", "Ocalały", SkillEffect.SecondWind, 10, "AHP przy niskim HP raz na życie"),
            New("technik", "Technik", SkillEffect.HackTime, 1, "s na zabezpieczenie"),
            New("analityk", "Analityk", SkillEffect.HackSpeed, 6, "% spowolnienia znacznika"),
            New("operator", "Operator", SkillEffect.HackCooldown, 15, "% krótszej blokady"),
            New("serwisant", "Serwisant", SkillEffect.DeviceSaver, 12, "% szans na zachowanie urządzenia"),
            New("informatyk", "Informatyk", SkillEffect.HackXp, 5, "bazowych XP za hakowanie"),
            New("badacz", "Badacz", SkillEffect.Xp, 3, "% XP"),
            New("kupiec", "Kupiec", SkillEffect.ShopDiscount, 5, "% rabatu w sklepie"),
            New("kolekcjoner", "Kolekcjoner", SkillEffect.CrateLuck, 12, "% do wagi rzadkich nagród"),
            New("agent", "Agent", SkillEffect.MissionXp, 12, "% XP za misje"),
            New("kronikarz", "Kronikarz", SkillEffect.PassXp, 6, "% XP sezonowego"),
            New("odkrywca", "Odkrywca", SkillEffect.EscapeXp, 15, "% XP za ucieczkę"),
            New("strateg", "Strateg", SkillEffect.WinXp, 12, "% XP za wygraną"),
            New("zwiadowca", "Zwiadowca", SkillEffect.StartFlashlight, 60, "% szans na latarkę"),
            New("numizmatyk", "Numizmatyk", SkillEffect.CoinSaver, 10, "% szans na darmowy rzut"),
            New("szczesciarz", "Szczęściarz", SkillEffect.CoinLuck, 5, "% do szansy na pozytywny efekt"),
        };
    }

    public enum StyleSlot { Tytul, Odznaka, Kolor, Tablet, Hud, Animacja, Ramka }

    public sealed class Cosmetic
    {
        public string Id { get; set; }
        public StyleSlot Slot { get; set; }
        public string Name { get; set; }
        public string Color { get; set; }
        public int Price { get; set; }
        public int Prestige { get; set; }
        public string Secret { get; set; }

        public bool Guild { get; set; }
        public string Specialty { get; set; }
        public string Rarity { get; set; } = "Zwykła";
        public int MasteryLevel { get; set; }
        public int Honor { get; set; }
        public int Variant { get; set; }
        public int SeasonCycle { get; set; }
        public bool Rotating { get; set; }

        public bool Owned(PlayerProfile p) => (Secret == null || p.Secrets.Contains(Secret)) &&
            p.Prestige >= Prestige && p.Career.Reputation >= Honor &&
            (!Guild || p.Career.Shared.Contains(Id)) && ((Price == 0 && MasteryLevel == 0) || p.Collection.Contains(Id));
        public static List<Cosmetic> Defaults() => new()
        {
            new() { Id="noc", Name="Nocna zmiana", Price=45 },
            new() { Id="archiwista", Name="Archiwista", Price=80 },
            new() { Id="duch", Name="Duch placówki", Price=140 },
            new() { Id="weteran", Name="Weteran", Prestige=1 },
            new() { Id="rada", Name="Głos Rady", Prestige=5 },
            new() { Id="legenda", Name="Poza czasem", Prestige=10 },
            new() { Id="echo", Name="Ciche echo", Secret="echo" },
            new() { Id="feniks", Name="Feniks", Secret="feniks" },
            new() { Id="klucz", Name="Klucznik", Secret="klucz" },
            new() { Id="orbit", Slot=StyleSlot.Odznaka, Name="[◎]", Price=35 },
            new() { Id="diament", Slot=StyleSlot.Odznaka, Name="[◆]", Price=65 },
            new() { Id="gwiazda", Slot=StyleSlot.Odznaka, Name="[★]", Prestige=2 },
            new() { Id="korona", Slot=StyleSlot.Odznaka, Name="[♛]", Prestige=7 },
            new() { Id="serce", Slot=StyleSlot.Odznaka, Name="[♥]", Secret="serce" },
            new() { Id="delta", Slot=StyleSlot.Odznaka, Name="[Δ]", Secret="delta" },
            new() { Id="mieta", Slot=StyleSlot.Kolor, Name="Mięta", Color="#69E7BD", Price=30 },
            new() { Id="lod", Slot=StyleSlot.Kolor, Name="Lód", Color="#84CDFF", Price=30 },
            new() { Id="koral", Slot=StyleSlot.Kolor, Name="Koral", Color="#FF9282", Price=45 },
            new() { Id="irys", Slot=StyleSlot.Kolor, Name="Irys", Color="#C7A3FF", Prestige=3 },
            new() { Id="zloto", Slot=StyleSlot.Kolor, Name="Złoto", Color="#FFCE69", Prestige=4 },
            new() { Id="zorza", Slot=StyleSlot.Kolor, Name="Zorza", Color="#78F4FF", Secret="zorza" }
        };

        public static string Signature(Config c, PlayerProfile p)
        {
            Cosmetic Get(string id, StyleSlot slot) => c.Cosmetics.Find(x => x.Id == id && x.Slot == slot && x.Owned(p));
            var title = Get(p.TitleId, StyleSlot.Tytul);
            string label = $"{Get(p.BadgeId, StyleSlot.Odznaka)?.Name} {Ui.Safe(p.Nickname)}".Trim();
            if (title != null) label += "  •  " + title.Name;
            if (!string.IsNullOrEmpty(p.Career.GuildTag)) label = $"[{Ui.Safe(p.Career.GuildTag)}] " + label;
            return Ui.Color(Wardrobe.Frame(c, p, label), Get(p.ColorId, StyleSlot.Kolor)?.Color ?? "#ECF3FF");
        }
    }
}

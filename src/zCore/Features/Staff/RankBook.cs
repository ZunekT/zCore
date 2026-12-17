using System;
using System.Collections.Generic;
using System.Linq;

namespace zCore.Staff
{
    /// <summary>Ranga ekipy albo VIP. Waga rozstrzyga, kto może działać na kim (Właściciel 100 … Gracz 0).</summary>
    public sealed class Rank
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        /// <summary>Kolor odznaki z listy gry (red, pink, silver, cyan…), ten sam w menu.</summary>
        public string Color { get; set; } = "default";
        public string Tag { get; set; } = "";
        public int Weight { get; set; }
        public List<string> Nodes { get; set; } = new();
        public string Inherits { get; set; } = "";
        /// <summary>Uprawnienia Remote Admina gry (maska PlayerPermissions). 0 = bez RA.</summary>
        public ulong RemoteAdmin { get; set; }
        public byte KickPower { get; set; }
    }

    /// <summary>Gracz ↔ ranga. Until null = na stałe. Trial = okres próbny do zatwierdzenia w ADMIN.</summary>
    public sealed class Grant
    {
        public string UserId { get; set; } = "";
        public string Nick { get; set; } = "";
        public string RankId { get; set; } = "";
        public DateTime? Until { get; set; }
        public string By { get; set; } = "";
        public DateTime At { get; set; }
        public string Reason { get; set; } = "";
        public bool Trial { get; set; }
        public bool Warned { get; set; }
        /// <summary>Puste = wszystkie serwery sieci.</summary>
        public List<string> Servers { get; set; } = new();
    }

    /// <summary>Wynikowe uprawnienia gracza z informacją, skąd pochodzi każdy węzeł.</summary>
    public sealed class Access
    {
        public static readonly Access None = new();
        public int Weight { get; set; }
        public Rank Top { get; set; }
        public bool Owner { get; set; }
        public List<(string Node, string Source)> Nodes { get; } = new();

        public bool Has(string node) => Owner || RankBook.Matches(Nodes.Select(n => n.Node), node);
    }

    /// <summary>
    /// Rangi, przypisania i wyjątki per gracz. Bez Unity i bez EXILED, żeby dało się to sprawdzić testami.
    /// Zasady wagi: nie działasz na kimś z wagą ≥ twojej, nie nadajesz rangi ≥ twojej i węzła, którego sam nie masz.
    /// </summary>
    public sealed class RankBook
    {
        public List<Rank> Ranks { get; set; } = new();
        public List<Grant> Grants { get; set; } = new();
        /// <summary>Dodatkowe węzły albo zakazy (z minusem) dla jednego gracza, bez tworzenia rangi.</summary>
        public Dictionary<string, List<string>> Overrides { get; set; } = new();

        /// <summary>Dopasowanie węzła: zakaz (-węzeł) wygrywa, * i prefiks.* działają jak wildcard.</summary>
        public static bool Matches(IEnumerable<string> nodes, string node)
        {
            bool allowed = false;
            foreach (string raw in nodes)
            {
                if (string.IsNullOrEmpty(raw)) continue;
                bool deny = raw[0] == '-';
                string pattern = deny ? raw.Substring(1) : raw;
                if (!Covers(pattern, node)) continue;
                if (deny) return false;
                allowed = true;
            }
            return allowed;
        }

        private static bool Covers(string pattern, string node) =>
            pattern == "*" || pattern == node || pattern == node + ".*" ||
            pattern.EndsWith(".*", StringComparison.Ordinal) && node.StartsWith(pattern.Substring(0, pattern.Length - 1), StringComparison.Ordinal);

        public Rank Find(string id) => Ranks.Find(r => string.Equals(r.Id, id, StringComparison.OrdinalIgnoreCase));

        public IEnumerable<Grant> Active(string userId, DateTime now, string server = null) =>
            Grants.Where(g => g.UserId == userId && (g.Until == null || g.Until > now) &&
                (server == null || g.Servers.Count == 0 || g.Servers.Contains(server)) && Find(g.RankId) != null);

        public Access Resolve(string userId, DateTime now, IEnumerable<string> owners, string server = null)
        {
            var access = new Access();
            if (owners != null && owners.Contains(userId))
            {
                access.Owner = true;
                access.Weight = int.MaxValue;
                access.Nodes.Add(("*", "właściciel (config)"));
            }
            foreach (var grant in Active(userId, now, server))
            {
                var rank = Find(grant.RankId);
                if (access.Top == null || rank.Weight > access.Top.Weight) access.Top = rank;
                if (!access.Owner) access.Weight = Math.Max(access.Weight, rank.Weight);
                foreach (var (node, source) in Chain(rank)) access.Nodes.Add((node, source));
            }
            if (Overrides.TryGetValue(userId, out var extra))
                foreach (string node in extra) access.Nodes.Add((node, "wyjątek gracza"));
            return access;
        }

        /// <summary>Węzły rangi razem z odziedziczonymi. Odporne na pętle dziedziczenia.</summary>
        public IEnumerable<(string Node, string Source)> Chain(Rank rank)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var r = rank; r != null && seen.Add(r.Id); r = Find(r.Inherits))
                foreach (string node in r.Nodes) yield return (node, r == rank ? r.Name : "z: " + r.Name);
        }

        public static bool CanTarget(Access actor, Access target) => actor.Owner || actor.Weight > target.Weight;

        public static bool CanAssign(Access actor, Rank rank) => actor.Owner || rank.Weight < actor.Weight;

        public bool CanGiveNode(Access actor, string node) => actor.Owner || !node.StartsWith("-", StringComparison.Ordinal) && actor.Has(node);

        public Grant Give(string userId, string nick, Rank rank, TimeSpan? length, string by, string reason, bool trial, DateTime now)
        {
            // Ta sama ranga drugi raz przedłuża przypisanie zamiast je dublować.
            var grant = Grants.Find(g => g.UserId == userId && g.RankId == rank.Id);
            if (grant == null) Grants.Add(grant = new Grant { UserId = userId, RankId = rank.Id });
            grant.Nick = nick;
            grant.By = by;
            grant.At = now;
            grant.Reason = reason;
            grant.Trial = trial;
            grant.Warned = false;
            grant.Until = length == null ? null : now + length;
            return grant;
        }

        public bool Revoke(string userId, string rankId) => Grants.RemoveAll(g => g.UserId == userId && g.RankId == rankId) > 0;

        public bool Extend(string userId, string rankId, TimeSpan length, DateTime now)
        {
            var grant = Grants.Find(g => g.UserId == userId && g.RankId == rankId);
            if (grant?.Until == null) return false;
            grant.Until = (grant.Until > now ? grant.Until.Value : now) + length;
            grant.Warned = false;
            return true;
        }

        /// <summary>Usuwa wygasłe przypisania i zwraca te, które wygasają w ciągu doby (do ostrzeżenia „wygasa jutro”).</summary>
        public (List<Grant> Expired, List<Grant> Tomorrow) Sweep(DateTime now)
        {
            var expired = Grants.Where(g => g.Until != null && g.Until <= now).ToList();
            Grants.RemoveAll(expired.Contains);
            var tomorrow = Grants.Where(g => g.Until != null && !g.Warned && g.Until - now <= TimeSpan.FromDays(1)).ToList();
            foreach (var g in tomorrow) g.Warned = true;
            return (expired, tomorrow);
        }

        public void Reset(string userId)
        {
            Grants.RemoveAll(g => g.UserId == userId);
            Overrides.Remove(userId);
        }

        public int Members(Rank rank, DateTime now) => Grants.Count(g => g.RankId == rank.Id && (g.Until == null || g.Until > now));

        /// <summary>Szablony z projektu. Wagi i węzły to punkt wyjścia; edycja w grze na ekranie RANGI.</summary>
        public static Rank Template(string id) => Defaults().FirstOrDefault(r => r.Id == id);

        public static List<Rank> Defaults()
        {
            const ulong ra = ulong.MaxValue >> 2;
            return new List<Rank>
            {
                new() { Id = "wlasciciel", Name = "Właściciel", Color = "red", Tag = "WŁAŚCICIEL", Weight = 100, Nodes = { "*" }, RemoteAdmin = ulong.MaxValue, KickPower = 255 },
                new() { Id = "headadmin", Name = "Head Admin", Color = "crimson", Tag = "HEAD ADMIN", Weight = 80, Inherits = "admin",
                    Nodes = { "zcore.admin.*", "zcore.perms.edit", "zcore.dev.*" }, RemoteAdmin = ra, KickPower = 200 },
                new() { Id = "admin", Name = "Admin", Color = "tomato", Tag = "ADMIN", Weight = 60, Inherits = "moderator",
                    Nodes = { "zcore.admin.ban.perm", "zcore.admin.cheat", "zcore.admin.economy", "zcore.admin.round.*", "zcore.admin.rank" }, RemoteAdmin = ra, KickPower = 150 },
                new() { Id = "moderator", Name = "Moderator", Color = "cyan", Tag = "MODERATOR", Weight = 40, Inherits = "pomocnik",
                    Nodes = { "zcore.admin.kick", "zcore.admin.ban", "zcore.admin.role", "zcore.admin.teleport", "zcore.admin.round.view", "zcore.admin.items" }, RemoteAdmin = 0x7, KickPower = 100 },
                new() { Id = "pomocnik", Name = "Pomocnik", Color = "aqua", Tag = "POMOCNIK", Weight = 30, Inherits = "vip",
                    Nodes = { "zcore.admin.panel", "zcore.admin.warn", "zcore.admin.mute", "zcore.admin.reports", "zcore.admin.notes" }, KickPower = 50 },
                new() { Id = "patron", Name = "Patron", Color = "orange", Tag = "PATRON", Weight = 25, Inherits = "sponsor", Nodes = { "zcore.vip.patron" } },
                new() { Id = "sponsor", Name = "Sponsor", Color = "magenta", Tag = "SPONSOR", Weight = 20, Inherits = "vip", Nodes = { "zcore.vip.sponsor" } },
                new() { Id = "vip", Name = "VIP", Color = "yellow", Tag = "VIP", Weight = 10, Nodes = { "zcore.vip.panel", "zcore.vip.class", "zcore.vip.cosmetic", "zcore.vip.bonus" } },
            };
        }
    }

    /// <summary>Węzły z polskimi opisami, w kategoriach z ekranu RANGI.</summary>
    public static class Nodes
    {
        public const string Panel = "zcore.admin.panel", Warn = "zcore.admin.warn", Mute = "zcore.admin.mute", Kick = "zcore.admin.kick",
            Ban = "zcore.admin.ban", BanPerm = "zcore.admin.ban.perm", Role = "zcore.admin.role", Teleport = "zcore.admin.teleport",
            Cheat = "zcore.admin.cheat", Items = "zcore.admin.items", Economy = "zcore.admin.economy", RankGive = "zcore.admin.rank",
            Reports = "zcore.admin.reports", Notes = "zcore.admin.notes", RoundView = "zcore.admin.round.view", RoundControl = "zcore.admin.round.control",
            Audit = "zcore.admin.audit", PermsEdit = "zcore.perms.edit", Dev = "zcore.dev.panel", DevModules = "zcore.dev.modules",
            DevConfig = "zcore.dev.config", DevPlugins = "zcore.dev.plugins", DevTools = "zcore.dev.tools", DevMaintenance = "zcore.dev.maintenance",
            Vip = "zcore.vip.panel", VipClass = "zcore.vip.class", VipCosmetic = "zcore.vip.cosmetic", VipBonus = "zcore.vip.bonus",
            Sponsor = "zcore.vip.sponsor", Patron = "zcore.vip.patron";

        public static readonly (string Category, string Node, string Text)[] All =
        {
            ("MODERACJA", Panel, "Dostęp do panelu ADMIN"),
            ("MODERACJA", Warn, "Ostrzeżenia"),
            ("MODERACJA", Mute, "Wyciszenie i interkom"),
            ("MODERACJA", Kick, "Wyrzucenie z serwera"),
            ("MODERACJA", Reports, "Zgłoszenia graczy"),
            ("MODERACJA", Notes, "Notatki adminów"),
            ("MODERACJA", Audit, "Oś czasu audytu"),
            ("BAN", Ban, "Ban do 30 dni"),
            ("BAN", BanPerm, "Ban na stałe"),
            ("RUNDA", Role, "Zmiana roli"),
            ("RUNDA", Teleport, "Teleport"),
            ("RUNDA", Items, "Dawanie przedmiotów"),
            ("RUNDA", Cheat, "Heal, godmode, noclip, freeze"),
            ("RUNDA", RoundView, "Podgląd rundy"),
            ("RUNDA", RoundControl, "Blokady, respawn, restart, CASSIE"),
            ("EKONOMIA", Economy, "zCoiny i XP graczy"),
            ("EKONOMIA", RankGive, "Nadawanie niższych rang"),
            ("EKONOMIA", PermsEdit, "Edycja rang i uprawnień"),
            ("DEV", Dev, "Panel DEV"),
            ("DEV", DevModules, "Przełączniki modułów i panic"),
            ("DEV", DevConfig, "Live config"),
            ("DEV", DevPlugins, "Pluginy i restart"),
            ("DEV", DevTools, "Narzędzia testowe"),
            ("DEV", DevMaintenance, "Przerwa techniczna i backupy"),
            ("VIP", Vip, "Zakładka VIP odblokowana"),
            ("VIP", VipClass, "Klasy specjalne"),
            ("VIP", VipCosmetic, "Kolor nicku i efekty"),
            ("VIP", VipBonus, "Bonus XP i 2 głosy"),
            ("VIP", Sponsor, "Poziom Sponsor"),
            ("VIP", Patron, "Poziom Patron"),
        };
    }
}

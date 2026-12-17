using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CommandSystem;
using Exiled.API.Features;
using Exiled.Events.EventArgs.Player;
using Exiled.Permissions.Extensions;

namespace zCore.Staff
{
    /// <summary>
    /// Rangi w grze: odznaka, kolor, grupa Remote Admina i grupa Exiled.Permissions budowane z bazy zCore, bez config_remoteadmin.
    /// Sesje paneli (logowanie FaceID raz na rundę), tryb służby i wygasanie rang czasowych.
    /// </summary>
    public sealed class StaffSystem
    {
        private readonly Plugin plugin;
        private readonly string path;
        private readonly Dictionary<string, Access> cache = new();
        /// <summary>Zalogowani do panelu w tej rundzie i węzły, które mieli przy logowaniu.</summary>
        private readonly Dictionary<Player, Access> sessions = new();
        private readonly Dictionary<Player, DateTime> duty = new();
        private readonly HashSet<Player> offDuty = new();
        private readonly Dictionary<Player, DateTime> joined = new();

        public DateTime Joined(Player player) => player != null && joined.TryGetValue(player, out var at) ? at : DateTime.UtcNow;
        private DateTime nextSweep;

        public StaffData Data { get; }
        public RankBook Book => Data.Book;
        /// <summary>Wołane przy końcu sesji, np. żeby menu pokazało „Sesja zakończona” i zamknęło panel.</summary>
        public event Action<Player, string> SessionEnded;

        public StaffSystem(Plugin plugin, string directory)
        {
            this.plugin = plugin;
            string dir = string.IsNullOrWhiteSpace(plugin.Config.StaffDirectory) ? directory : plugin.Config.StaffDirectory;
            path = Path.Combine(dir, "staff.yml");
            Data = StaffData.Load(path);
            Save();
        }

        public void Register()
        {
            Exiled.Events.Handlers.Player.Verified += OnVerified;
            Exiled.Events.Handlers.Player.Left += OnLeft;
            Exiled.Events.Handlers.Player.ReservedSlot += OnReservedSlot;
            foreach (var p in Player.List) Apply(p);
        }

        public void Unregister()
        {
            Exiled.Events.Handlers.Player.Verified -= OnVerified;
            Exiled.Events.Handlers.Player.Left -= OnLeft;
            Exiled.Events.Handlers.Player.ReservedSlot -= OnReservedSlot;
            foreach (var p in duty.Keys.ToList()) CloseDuty(p);
            Save();
        }

        public bool Save() => Data.Save(path);

        // ---- uprawnienia ----

        public Access Of(Player player)
        {
            if (player == null || player.IsHost || player.IsNPC || string.IsNullOrEmpty(player.UserId)) return Access.None;
            return Of(player.UserId);
        }

        public Access Of(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return Access.None;
            if (!cache.TryGetValue(userId, out var access))
                cache[userId] = access = Book.Resolve(userId, DateTime.UtcNow, plugin.Config.StaffOwners, plugin.Config.StaffServerId);
            return access;
        }

        public bool Has(Player player, string node) => Of(player).Has(node) && (!IsCheat(node) || !offDuty.Contains(player));

        private static bool IsCheat(string node) => node == Nodes.Cheat;

        /// <summary>Komendy RA/konsoli: konsola serwera, ranga zCore albo stare uprawnienie z Exiled.Permissions.</summary>
        public static bool Allows(ICommandSender sender, string node)
        {
            if (sender is ServerConsoleSender) return true;
            var staff = Plugin.Instance?.Staff;
            var player = Player.Get(sender);
            if (staff != null && player != null && staff.Has(player, node)) return true;
            return sender.CheckPermission(node);
        }

        /// <summary>Po każdej zmianie rang: nowa odznaka i grupa od razu, bez rejoina. Utrata dostępu kończy sesję panelu.</summary>
        public void Changed(string userId)
        {
            cache.Remove(userId);
            Save();
            var player = Player.Get(userId);
            if (player == null) return;
            Apply(player);
            if (sessions.TryGetValue(player, out var before))
            {
                var now = Of(player);
                if (before.Nodes.Any(n => !now.Has(n.Node)) || now.Weight < before.Weight) End(player, "SESJA ZAKONCZONA");
            }
        }

        public void ChangedAll()
        {
            cache.Clear();
            Save();
            foreach (var p in Player.List) Changed(p.UserId);
        }

        // ---- odznaka, grupa RA i Exiled.Permissions ----

        public void Apply(Player player)
        {
            if (player == null || player.IsHost || player.IsNPC) return;
            try
            {
                var access = Of(player);
                var rank = access.Top ?? (access.Owner ? Book.Find("wlasciciel") : null);
                if (rank == null) return;
                var vip = Data.Vip.TryGetValue(player.UserId, out var c) ? c : null;
                string color = !string.IsNullOrEmpty(vip?.Badge) && access.Has(Nodes.VipCosmetic) ? vip.Badge : rank.Color;
                var group = new UserGroup
                {
                    Name = "zcore_" + rank.Id,
                    BadgeText = rank.Tag,
                    BadgeColor = color,
                    Permissions = access.Owner ? ulong.MaxValue : rank.RemoteAdmin,
                    KickPower = access.Owner ? byte.MaxValue : rank.KickPower,
                    RequiredKickPower = access.Owner ? byte.MaxValue : rank.KickPower,
                    Cover = true,
                };
                Register(group, access);
                player.Group = group;
                player.BadgeHidden = offDuty.Contains(player);
            }
            catch (Exception e)
            {
                Log.Error("Odznaka zCore • " + e.Message);
            }
        }

        // Exiled.Permissions szuka nazwy grupy w PermissionsHandler.Groups, więc grupa z zCore musi tam trafić razem z węzłami.
        private static void Register(UserGroup group, Access access)
        {
            var handler = Server.PermissionsHandler;
            var field = handler?.GetType().GetField("Groups", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (field?.GetValue(handler) is Dictionary<string, UserGroup> groups) groups[group.Name] = group;
            var exiled = Exiled.Permissions.Extensions.Permissions.Groups;
            if (exiled == null) return;
            if (!exiled.TryGetValue(group.Name, out var entry))
                exiled[group.Name] = entry = new Exiled.Permissions.Features.Group();
            entry.Permissions = access.Nodes.Select(n => n.Node).Distinct().ToList();
            if (entry.CombinedPermissions != null)
            {
                entry.CombinedPermissions.Clear();
                entry.CombinedPermissions.AddRange(entry.Permissions);
            }
        }

        // ---- sesje paneli ----

        public bool IsLogged(Player player) => player != null && sessions.ContainsKey(player);

        /// <summary>FaceID: uprawnienia czytane raz. Zwraca null, gdy gracz nie ma dostępu do żadnego panelu ekipy.</summary>
        public Access Login(Player player)
        {
            var access = Of(player);
            if (!access.Has(Nodes.Panel) && !access.Has(Nodes.Dev)) return null;
            sessions[player] = access;
            plugin.Admin.Audit(player.Nickname, player.Nickname, "login", "Logowanie do panelu", true);
            return access;
        }

        public Access Session(Player player) => player != null && sessions.TryGetValue(player, out var a) ? a : null;

        public void End(Player player, string reason)
        {
            if (!sessions.Remove(player)) return;
            SessionEnded?.Invoke(player, reason);
            if (player.IsConnected) Overlay.Toast(player, Overlay.Red, reason, "Panel ekipy zamkniety");
        }

        public void EndAll()
        {
            foreach (var p in sessions.Keys.ToList()) End(p, "SESJA ZAKONCZONA");
        }

        // ---- tryb służby ----

        public bool OnDuty(Player player) => !offDuty.Contains(player);

        public void ToggleDuty(Player player)
        {
            if (!offDuty.Remove(player))
            {
                offDuty.Add(player);
                CloseDuty(player);
            }
            else duty[player] = DateTime.UtcNow;
            player.BadgeHidden = offDuty.Contains(player);
            plugin.Admin.Audit(player.Nickname, player.Nickname, "sluzba", OnDuty(player) ? "Na sluzbie" : "Poza sluzba", true);
        }

        private void CloseDuty(Player player)
        {
            if (!duty.TryGetValue(player, out var since)) return;
            duty.Remove(player);
            Data.DutyHours.TryGetValue(player.UserId, out double hours);
            Data.DutyHours[player.UserId] = hours + (DateTime.UtcNow - since).TotalHours;
        }

        public double DutyHours(Player player)
        {
            Data.DutyHours.TryGetValue(player.UserId, out double hours);
            return hours + (duty.TryGetValue(player, out var since) ? (DateTime.UtcNow - since).TotalHours : 0);
        }

        // ---- moduły (DEV) ----

        public static readonly (string Id, string Name)[] Modules =
        {
            ("minimap", "Minimapa"), ("gps", "GPS"), ("hacking", "Hakowanie"), ("coins", "Monety"), ("crates", "Skrzynki"),
            ("lottery", "Loteria"), ("missions", "Misje"), ("pass", "Battle pass"), ("streaks", "Kill streaki"),
            ("events", "Eventy rundy"), ("intro", "Intro menu"), ("menu", "Menu lobby"), ("classes", "Klasy specjalne"),
        };

        public string Mode(string module) => Data.Modules.TryGetValue(module, out var m) ? m : "on";

        /// <summary>Czy moduł działa dla gracza. Procent wybiera stałą część graczy po UserId, żeby nie migało między rundami.</summary>
        public bool On(string module, Player player = null)
        {
            string mode = Mode(module);
            if (mode == "on") return true;
            if (mode == "off" || player == null) return false;
            if (mode == "staff") return Of(player).Weight >= 30;
            return int.TryParse(mode, out int percent) && (StableHash(player.UserId) % 100) < percent;
        }

        public void SetMode(string module, string mode, string actor)
        {
            string before = Mode(module);
            if (mode == "on") Data.Modules.Remove(module);
            else Data.Modules[module] = mode;
            Save();
            plugin.Admin.Audit(actor, module, "modul", $"{module}: {before} -> {mode}", true);
        }

        public void Panic(string actor)
        {
            foreach (var (id, _) in Modules) Data.Modules[id] = "off";
            Save();
            plugin.Admin.Audit(actor, "*", "modul", "PANIC: wszystkie moduly wylaczone", true);
        }

        internal static int StableHash(string text)
        {
            unchecked
            {
                int hash = 23;
                foreach (char c in text ?? "") hash = hash * 31 + c;
                return hash & int.MaxValue;
            }
        }

        // ---- co sekundę z pętli świata ----

        public void Tick()
        {
            var now = DateTime.UtcNow;
            if (now < nextSweep) return;
            nextSweep = now.AddSeconds(30);
            var (expired, tomorrow) = Book.Sweep(now);
            foreach (var g in expired)
            {
                plugin.Admin.Audit("system", g.Nick, "ranga", $"Wygasla ranga {g.RankId}", true);
                var p = Player.Get(g.UserId);
                if (p != null) Overlay.Toast(p, Overlay.Red, "RANGA WYGASLA", Book.Find(g.RankId)?.Name ?? g.RankId);
                if (p != null) p.Group = null;
                Changed(g.UserId);
            }
            foreach (var g in tomorrow)
            {
                var p = Player.Get(g.UserId);
                if (p != null) Overlay.Toast(p, Overlay.Gold, "WYGASA JUTRO", $"{Book.Find(g.RankId)?.Name}. {plugin.Config.VipInfo}");
            }
            if (expired.Count + tomorrow.Count > 0) Save();
        }

        private void OnVerified(VerifiedEventArgs ev)
        {
            cache.Remove(ev.Player.UserId);
            joined[ev.Player] = DateTime.UtcNow;
            if (Data.Maintenance && Of(ev.Player).Weight < 30)
            {
                ev.Player.Kick(plugin.Config.StaffMaintenanceMessage);
                return;
            }
            Apply(ev.Player);
            // Gra nadaje grupy z configu chwilę po wejściu, więc ranga z zCore wraca na wierzch.
            var player = ev.Player;
            MEC.Timing.CallDelayed(2.5f, () => { if (player.IsConnected) Apply(player); });
            duty[ev.Player] = DateTime.UtcNow;
            plugin.Vip?.Joined(ev.Player);
        }

        private void OnLeft(LeftEventArgs ev)
        {
            sessions.Remove(ev.Player);
            CloseDuty(ev.Player);
            offDuty.Remove(ev.Player);
            joined.Remove(ev.Player);
            cache.Remove(ev.Player.UserId);
        }

        // Rezerwowany slot: VIP i ekipa wchodzą na pełny serwer.
        private void OnReservedSlot(ReservedSlotsCheckEventArgs ev)
        {
            if (Of(ev.UserId).Has(Nodes.Vip)) ev.Result = Exiled.API.Enums.ReservedSlotEventResult.AllowConnectionUnconditionally;
        }
    }
}

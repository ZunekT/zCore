using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Enums;
using Exiled.API.Features;
using Exiled.Events.EventArgs.Player;
using PlayerRoles;

namespace zCore.Staff
{
    /// <summary>
    /// Akcje z karty gracza w panelu ADMIN. Każda sprawdza zasadę wagi wobec celu i ląduje w audycie.
    /// Uprawnienie do samej akcji rozstrzyga panel: rysuje tylko przyciski z węzłów sesji.
    /// </summary>
    public sealed class Moderation
    {
        public sealed class RoundStats
        {
            public int TeamKills;
            public float AllyDamage;
        }

        private readonly Plugin plugin;
        private readonly Dictionary<string, RoundStats> round = new();
        private readonly HashSet<Player> frozen = new();

        public Moderation(Plugin plugin) => this.plugin = plugin;

        private StaffSystem Staff => plugin.Staff;

        public void Register()
        {
            Exiled.Events.Handlers.Player.Hurting += OnHurting;
            Exiled.Events.Handlers.Player.Dying += OnDying;
        }

        public void Unregister()
        {
            Exiled.Events.Handlers.Player.Hurting -= OnHurting;
            Exiled.Events.Handlers.Player.Dying -= OnDying;
        }

        public void ResetRound()
        {
            round.Clear();
            frozen.Clear();
        }

        public RoundStats Stats(Player p) => round.TryGetValue(p.UserId, out var s) ? s : new RoundStats();

        public bool IsFrozen(Player p) => frozen.Contains(p);

        private void OnHurting(HurtingEventArgs ev)
        {
            if (ev.Attacker == null || ev.Attacker == ev.Player || ev.Attacker.Role.Side != ev.Player.Role.Side || ev.Player.Role.Side == Side.None) return;
            Get(ev.Attacker).AllyDamage += ev.Amount;
        }

        private void OnDying(DyingEventArgs ev)
        {
            if (ev.Attacker == null || ev.Attacker == ev.Player || ev.Attacker.Role.Side != ev.Player.Role.Side || ev.Player.Role.Side == Side.None) return;
            Get(ev.Attacker).TeamKills++;
        }

        private RoundStats Get(Player p)
        {
            if (!round.TryGetValue(p.UserId, out var s)) round[p.UserId] = s = new RoundStats();
            return s;
        }

        // ---- historia ----

        public IEnumerable<Punishment> History(string userId) =>
            Staff.Data.Punishments.Where(p => p.UserId == userId).OrderByDescending(p => p.At);

        public bool HadBans(string userId) => Staff.Data.Punishments.Any(p => p.UserId == userId && p.Type == "ban");

        public List<Note> Notes(string userId) => Staff.Data.Notes.TryGetValue(userId, out var n) ? n : new List<Note>();

        public void AddNote(Player admin, Player target, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (!Staff.Data.Notes.TryGetValue(target.UserId, out var list)) Staff.Data.Notes[target.UserId] = list = new List<Note>();
            list.Insert(0, new Note { Admin = admin.Nickname, At = DateTime.UtcNow, Text = text.Trim() });
            Staff.Save();
            plugin.Admin.Audit(admin.Nickname, target.Nickname, "notatka", text, true);
        }

        // ---- akcje ----

        /// <summary>Zasada wagi: nie działasz na kimś z wagą równą albo wyższą (siebie możesz).</summary>
        public bool CanTarget(Player admin, Player target) =>
            admin == target || RankBook.CanTarget(Staff.Of(admin), Staff.Of(target));

        private bool Guard(Player admin, Player target, out string message)
        {
            message = null;
            if (target == null || !target.IsConnected) { message = "Gracza nie ma juz na serwerze."; return false; }
            if (CanTarget(admin, target)) return true;
            message = "Ten gracz ma range rowna albo wyzsza od Twojej.";
            plugin.Admin.Audit(admin.Nickname, target.Nickname, "odmowa", "Proba akcji na wyzszej randze", false);
            return false;
        }

        private void Punish(Player admin, Player target, string type, string reason, string length = "")
        {
            Staff.Data.Punishments.Add(new Punishment { UserId = target.UserId, Nick = target.Nickname, Type = type, Reason = reason, Admin = admin.Nickname, At = DateTime.UtcNow, Length = length });
            Staff.Save();
            plugin.Admin.Audit(admin.Nickname, target.Nickname, type, $"{reason}{(length != "" ? " / " + length : "")}", true);
        }

        public string Warn(Player admin, Player target, string reason)
        {
            if (!Guard(admin, target, out var m)) return m;
            Punish(admin, target, "warn", reason);
            int recent = Staff.Data.Punishments.Count(p => p.UserId == target.UserId && p.Type == "warn" && p.At > DateTime.UtcNow.AddDays(-1));
            Overlay.Toast(target, Overlay.Red, "OSTRZEZENIE", $"{reason}  /  {recent} z {plugin.Config.StaffWarnKick}");
            if (plugin.Config.StaffWarnKick > 0 && recent >= plugin.Config.StaffWarnKick)
            {
                Punish(admin, target, "kick", $"{recent} ostrzezenia: {reason}");
                target.Kick($"Limit ostrzezen ({recent}). Ostatnie: {reason}", admin);
                return $"Ostrzezenie {recent}. Auto-kick.";
            }
            return $"Ostrzezenie {recent} z {plugin.Config.StaffWarnKick}.";
        }

        public string Mute(Player admin, Player target, bool intercom)
        {
            if (!Guard(admin, target, out var m)) return m;
            bool now;
            if (intercom) target.IsIntercomMuted = now = !target.IsIntercomMuted;
            else target.IsMuted = now = !target.IsMuted;
            string type = intercom ? "mute interkomu" : "mute";
            if (now) Punish(admin, target, type, "z panelu");
            else plugin.Admin.Audit(admin.Nickname, target.Nickname, "un" + type, "zdjety", true);
            return now ? "Wyciszony." : "Wyciszenie zdjete.";
        }

        public string Kick(Player admin, Player target, string reason)
        {
            if (!Guard(admin, target, out var m)) return m;
            Punish(admin, target, "kick", reason);
            target.Kick(reason, admin);
            return "Wyrzucony.";
        }

        /// <summary>length null = na stałe (osobny węzeł, sprawdza panel).</summary>
        public string Ban(Player admin, Player target, TimeSpan? length, string reason)
        {
            if (!Guard(admin, target, out var m)) return m;
            var span = length ?? TimeSpan.FromDays(365 * 50);
            Punish(admin, target, "ban", reason, length == null ? "perm" : Format(span));
            target.Ban(span, reason, admin);
            return "Zbanowany.";
        }

        public string Role(Player admin, Player target, RoleTypeId role, bool inPlace)
        {
            if (!Guard(admin, target, out var m)) return m;
            var at = target.Position;
            target.Role.Set(role, inPlace ? RoleSpawnFlags.AssignInventory : RoleSpawnFlags.All);
            if (inPlace && role != RoleTypeId.Spectator) target.Position = at;
            plugin.Admin.Audit(admin.Nickname, target.Nickname, "rola", $"{role}{(inPlace ? " w miejscu" : "")}", true);
            return $"Rola: {role}.";
        }

        public string TeleportTo(Player admin, Player target)
        {
            admin.Position = target.Position;
            plugin.Admin.Audit(admin.Nickname, target.Nickname, "teleport", "do gracza", true);
            return "Teleport do gracza.";
        }

        public string Bring(Player admin, Player target)
        {
            if (!Guard(admin, target, out var m)) return m;
            target.Position = admin.Position;
            plugin.Admin.Audit(admin.Nickname, target.Nickname, "teleport", "do admina", true);
            return "Gracz przeniesiony do Ciebie.";
        }

        public string TeleportRoom(Player admin, Player target, Room room)
        {
            if (!Guard(admin, target, out var m)) return m;
            target.Teleport(room);
            plugin.Admin.Audit(admin.Nickname, target.Nickname, "teleport", room.Name, true);
            return $"Teleport: {room.Name}.";
        }

        // Akcje „cheat” są oznaczone w audycie typem cheat, żeby dało się je wyfiltrować.
        public string Heal(Player admin, Player target)
        {
            if (!Guard(admin, target, out var m)) return m;
            target.Health = target.MaxHealth;
            plugin.Admin.Audit(admin.Nickname, target.Nickname, "cheat", "heal", true);
            return "Uleczony.";
        }

        public string God(Player admin, Player target)
        {
            if (!Guard(admin, target, out var m)) return m;
            target.IsGodModeEnabled = !target.IsGodModeEnabled;
            plugin.Admin.Audit(admin.Nickname, target.Nickname, "cheat", "godmode " + (target.IsGodModeEnabled ? "wl" : "wyl"), true);
            return target.IsGodModeEnabled ? "Godmode wlaczony." : "Godmode wylaczony.";
        }

        public string Noclip(Player admin, Player target)
        {
            if (!Guard(admin, target, out var m)) return m;
            target.IsNoclipPermitted = !target.IsNoclipPermitted;
            plugin.Admin.Audit(admin.Nickname, target.Nickname, "cheat", "noclip " + (target.IsNoclipPermitted ? "wl" : "wyl"), true);
            return target.IsNoclipPermitted ? "Noclip dozwolony (klawisz noclip)." : "Noclip zabrany.";
        }

        public string Freeze(Player admin, Player target)
        {
            if (!Guard(admin, target, out var m)) return m;
            if (frozen.Remove(target)) target.DisableEffect(EffectType.Ensnared);
            else
            {
                frozen.Add(target);
                target.EnableEffect(EffectType.Ensnared, 0f);
            }
            plugin.Admin.Audit(admin.Nickname, target.Nickname, "cheat", frozen.Contains(target) ? "freeze" : "unfreeze", true);
            return frozen.Contains(target) ? "Zamrozony." : "Odmrozony.";
        }

        public string Give(Player admin, Player target, ItemType item)
        {
            if (!Guard(admin, target, out var m)) return m;
            if (target.IsInventoryFull) return "Pelny ekwipunek.";
            target.AddItem(item);
            plugin.Admin.Audit(admin.Nickname, target.Nickname, "przedmiot", item.ToString(), true);
            return $"Dano: {item}.";
        }

        /// <summary>Nakładka na zcore dodaj/usun/xp, żeby ekonomia z panelu szła tą samą drogą co komendy.</summary>
        public string Economy(Player admin, Player target, string action, long amount)
        {
            if (!Guard(admin, target, out var m)) return m;
            Commands.AdminCommand.Run(plugin, new ArraySegment<string>(new[] { action, target.UserId, amount.ToString() }), admin, admin.Nickname, out string response);
            return Ui.StripTags(response);
        }

        // ---- rangi ----

        public string GiveRank(Player admin, Player target, Rank rank, TimeSpan? length, string reason, bool trial)
        {
            var actor = Staff.Of(admin);
            if (!Guard(admin, target, out var m)) return m;
            if (!RankBook.CanAssign(actor, rank)) return "Nie mozesz nadac rangi rownej albo wyzszej od swojej.";
            Staff.Book.Give(target.UserId, target.Nickname, rank, length, admin.Nickname, reason, trial, DateTime.UtcNow);
            Staff.Changed(target.UserId);
            plugin.Admin.Audit(admin.Nickname, target.Nickname, "ranga", $"+{rank.Name} {(length == null ? "na stale" : Format(length.Value))} / {reason}", true);
            Overlay.Toast(target, Overlay.Gold, "NOWA RANGA", $"{rank.Name}{(length == null ? "" : " na " + Format(length.Value))}");
            return $"Nadano: {rank.Name}.";
        }

        public string TakeRank(Player admin, string userId, string nick, Rank rank)
        {
            var actor = Staff.Of(admin);
            if (!RankBook.CanTarget(actor, Staff.Of(userId)) && admin.UserId != userId) return "Ten gracz ma range rowna albo wyzsza od Twojej.";
            if (!RankBook.CanAssign(actor, rank)) return "Nie mozesz odebrac rangi rownej albo wyzszej od swojej.";
            if (!Staff.Book.Revoke(userId, rank.Id)) return "Gracz nie ma tej rangi.";
            var p = Player.Get(userId);
            if (p != null && Staff.Book.Active(userId, DateTime.UtcNow).All(g => g.RankId == rank.Id)) p.Group = null;
            Staff.Changed(userId);
            plugin.Admin.Audit(admin.Nickname, nick, "ranga", $"-{rank.Name}", true);
            return $"Odebrano: {rank.Name}.";
        }

        public string ExtendRank(Player admin, string userId, string nick, Rank rank, TimeSpan length)
        {
            if (!RankBook.CanAssign(Staff.Of(admin), rank)) return "Nie mozesz zmieniac tej rangi.";
            if (!Staff.Book.Extend(userId, rank.Id, length, DateTime.UtcNow)) return "Ranga jest stala albo jej nie ma.";
            Staff.Changed(userId);
            plugin.Admin.Audit(admin.Nickname, nick, "ranga", $"przedluzono {rank.Name} o {Format(length)}", true);
            return $"Przedluzono o {Format(length)}.";
        }

        public static string Format(TimeSpan span) =>
            span.TotalDays >= 365 * 10 ? "na stale" : span.TotalDays >= 1 ? $"{(int)span.TotalDays} d" : span.TotalHours >= 1 ? $"{(int)span.TotalHours} h" : $"{(int)span.TotalMinutes} min";
    }
}

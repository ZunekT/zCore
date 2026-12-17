using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Exiled.API.Enums;
using Exiled.API.Extensions;
using Exiled.API.Features;
using Exiled.Events.EventArgs.Player;
using MEC;
using PlayerRoles;
using UnityEngine;
using zCore.Features;

namespace zCore.Staff
{
    /// <summary>Klasa specjalna: wariant roli bazowej z jedną zaletą i jedną wadą. Wszystko na eventach i efektach, bez patchy.</summary>
    public sealed class SpecialClass
    {
        public string Id, Name, Pro, Con, Icon;
        public RoleTypeId[] Roles;
        public Action<Player> Apply;
    }

    /// <summary>
    /// VIP / Sponsor / Patron: klasy specjalne z limitem na rundę, kosmetyka, wygoda i głosowanie na event rundy.
    /// Zasada: fajnie, ale nie pay-to-win.
    /// </summary>
    public sealed class VipSystem
    {
        private readonly Plugin plugin;
        private readonly Dictionary<Player, SpecialClass> active = new();
        private readonly Dictionary<Player, double> noHeavyUntil = new();
        private readonly Dictionary<string, int> votes = new();
        private readonly Dictionary<string, DateTime> joinAnnounced = new();
        private readonly HashSet<Player> teslaUsed = new();
        private double nextPing, nextGradient;
        private int gradientStep;

        public static readonly string[] BadgeColors = { "yellow", "orange", "magenta", "pink", "cyan", "aqua", "lime", "mint", "red", "silver" };
        public static readonly string[] Themes = { "", "#F2B84B", "#FF6B8B", "#9D7BFF", "#5EC8FF", "#66E4C3" };

        public List<SpecialClass> Classes { get; }

        public VipSystem(Plugin plugin)
        {
            this.plugin = plugin;
            Classes = BuildClasses();
        }

        private StaffSystem Staff => plugin.Staff;

        public void Register()
        {
            Exiled.Events.Handlers.Server.RoundStarted += OnRoundStarted;
            Exiled.Events.Handlers.Player.PickingUpItem += OnPickingUp;
            Exiled.Events.Handlers.Player.TriggeringTesla += OnTesla;
            Exiled.Events.Handlers.Player.Died += OnDied;
            Exiled.Events.Handlers.Player.Escaped += OnEscaped;
        }

        public void Unregister()
        {
            Exiled.Events.Handlers.Server.RoundStarted -= OnRoundStarted;
            Exiled.Events.Handlers.Player.PickingUpItem -= OnPickingUp;
            Exiled.Events.Handlers.Player.TriggeringTesla -= OnTesla;
            Exiled.Events.Handlers.Player.Died -= OnDied;
            Exiled.Events.Handlers.Player.Escaped -= OnEscaped;
        }

        public void ResetRound()
        {
            active.Clear();
            noHeavyUntil.Clear();
            teslaUsed.Clear();
        }

        // ---- stan gracza ----

        public VipChoice Choice(Player p)
        {
            if (!Staff.Data.Vip.TryGetValue(p.UserId, out var c)) Staff.Data.Vip[p.UserId] = c = new VipChoice();
            return c;
        }

        public bool IsVip(Player p) => Staff.Of(p).Has(Nodes.Vip);

        public string Level(Player p)
        {
            var a = Staff.Of(p);
            return a.Has(Nodes.Patron) ? "PATRON" : a.Has(Nodes.Sponsor) ? "SPONSOR" : a.Has(Nodes.Vip) ? "VIP" : "";
        }

        /// <summary>Najpóźniejsze wygaśnięcie rangi z węzłem VIP. null = na stałe albo brak VIP.</summary>
        public (DateTime? Until, DateTime? Since) Expiry(Player p)
        {
            var grants = Staff.Book.Active(p.UserId, DateTime.UtcNow).Where(g => Staff.Book.Chain(Staff.Book.Find(g.RankId)).Any(n => RankBook.Matches(new[] { n.Node }, Nodes.Vip))).ToList();
            if (grants.Count == 0 || grants.Any(g => g.Until == null)) return (null, null);
            var last = grants.OrderByDescending(g => g.Until).First();
            return (last.Until, last.At);
        }

        /// <summary>Klasa tygodnia jest dla wszystkich i zmienia się co poniedziałek.</summary>
        public SpecialClass Weekly => Classes[CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(DateTime.Now, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday) % Classes.Count];

        public bool CanUse(Player p, SpecialClass c) => c == Weekly || Staff.Of(p).Has(Nodes.VipClass);

        public void Pick(Player p, SpecialClass c)
        {
            var choice = Choice(p);
            choice.Class = choice.Class == c.Id ? "" : c.Id;
            Staff.Save();
        }

        public void SetBadge(Player p, string color)
        {
            Choice(p).Badge = color;
            Staff.Save();
            Staff.Apply(p);
        }

        public void SetTheme(Player p, string theme)
        {
            Choice(p).Theme = theme;
            Staff.Save();
        }

        public void ToggleGradient(Player p)
        {
            var c = Choice(p);
            c.Gradient = !c.Gradient;
            Staff.Save();
            if (!c.Gradient) Staff.Apply(p);
        }

        /// <summary>Akcent menu: motyw VIP ma pierwszeństwo przed kolorem z ustawień gracza.</summary>
        public string Accent(Player p) =>
            Staff.Of(p).Has(Nodes.VipCosmetic) && Staff.Data.Vip.TryGetValue(p.UserId, out var c) && !string.IsNullOrEmpty(c.Theme) ? c.Theme : null;

        /// <summary>Bonus XP/zC dla VIP w procentach (mały, nie pay-to-win).</summary>
        public int XpBonus(string userId) => Staff.Of(userId).Has(Nodes.VipBonus) ? plugin.Config.VipXpPercent : 0;
        public bool SkipsIntro(Player p) => Staff.Of(p).Has(Nodes.Vip);

        // ---- głosowanie na event następnej rundy ----

        public static readonly RoundEventType[] Votable = Enum.GetValues(typeof(RoundEventType)).Cast<RoundEventType>().Where(t => t != RoundEventType.None).Take(4).ToArray();

        public RoundEventType? Voted(Player p) => votes.TryGetValue(p.UserId, out int i) ? Votable[i] : null;

        public int Tally(int option) => votes.Where(v => v.Value == option).Sum(v => Staff.Of(v.Key).Has(Nodes.VipBonus) ? 2 : 1);

        public void Vote(Player p, int option)
        {
            votes[p.UserId] = option;
            int best = Enumerable.Range(0, Votable.Length).OrderByDescending(Tally).First();
            if (Tally(best) > 0) plugin.RoundEvents.Plan(Votable[best]);
        }

        // ---- wejście, cotygodniowe i co sekundę ----

        public void Joined(Player p)
        {
            string level = Level(p);
            if (level == "" || level == "VIP") return;
            if (joinAnnounced.TryGetValue(p.UserId, out var last) && last > DateTime.UtcNow.AddMinutes(-plugin.Config.VipJoinCooldownMinutes)) return;
            joinAnnounced[p.UserId] = DateTime.UtcNow;
            Overlay.Announce(level, $"{p.Nickname} dolaczyl do gry", 5f, Overlay.Gold);
        }

        public void Tick(double now)
        {
            if (!Staff.On("classes")) return;
            foreach (var pair in active.ToList())
            {
                var p = pair.Key;
                if (!p.IsConnected || !p.IsAlive) { active.Remove(p); continue; }
                switch (pair.Value.Id)
                {
                    case "straznik":
                        if (p.Zone == ZoneType.Entrance) p.EnableEffect(EffectType.DamageReduction, 20, 1.5f);
                        break;
                    case "medyk":
                        foreach (var ally in Player.List.Where(a => a != p && a.IsAlive && a.Role.Side == p.Role.Side && (a.Position - p.Position).sqrMagnitude < 16f && a.Health < a.MaxHealth))
                            ally.Health = Mathf.Min(ally.MaxHealth, ally.Health + 1.5f);
                        break;
                }
            }
            if (now >= nextPing)
            {
                nextPing = now + 60;
                foreach (var radio in active.Where(a => a.Value.Id == "radio").Select(a => a.Key))
                {
                    var scps = Player.List.Where(s => s.IsScp && s.IsAlive && s.CurrentRoom != null).Select(s => $"{s.Role.Type}: {s.CurrentRoom.Name}").ToList();
                    if (scps.Count == 0) continue;
                    foreach (var mate in Player.List.Where(m => m.IsAlive && m.Role.Side == radio.Role.Side))
                        Overlay.Toast(mate, Overlay.Blue, "RADIO: POZYCJE SCP", string.Join("   ", scps));
                }
            }
            if (now >= nextGradient)
            {
                nextGradient = now + 2;
                gradientStep++;
                foreach (var p in Player.List.Where(p => Staff.Of(p).Has(Nodes.Sponsor) && Staff.Data.Vip.TryGetValue(p.UserId, out var c) && c.Gradient))
                    p.RankColor = BadgeColors[gradientStep % BadgeColors.Length];
            }
        }

        // ---- przydział klas na starcie rundy ----

        private void OnRoundStarted()
        {
            ResetRound();
            Timing.CallDelayed(1.5f, Assign);
        }

        /// <summary>Limit klas na rundę. Nadmiar chętnych: losowanie z wagą rangi.</summary>
        private void Assign()
        {
            if (!Staff.On("classes")) return;
            var players = Player.List.Where(p => !p.IsNPC && p.IsAlive).ToList();
            int limit = Math.Max(1, players.Count / Math.Max(1, plugin.Config.VipClassPerPlayers));
            var wanting = new List<(Player P, SpecialClass C)>();
            foreach (var p in players)
            {
                if (!Staff.Data.Vip.TryGetValue(p.UserId, out var choice) || choice.Class == "") continue;
                var c = Classes.Find(x => x.Id == choice.Class);
                if (c != null && CanUse(p, c) && c.Roles.Contains(p.Role.Type) && Staff.On("classes", p)) wanting.Add((p, c));
            }
            var random = new System.Random();
            var picked = new List<(Player P, SpecialClass C)>();
            while (picked.Count < limit && wanting.Count > 0)
            {
                int total = wanting.Sum(w => Staff.Of(w.P).Weight + 1);
                int roll = random.Next(total);
                int index = 0;
                for (; index < wanting.Count - 1; index++)
                {
                    roll -= Staff.Of(wanting[index].P).Weight + 1;
                    if (roll < 0) break;
                }
                picked.Add(wanting[index]);
                wanting.RemoveAt(index);
            }
            foreach (var (p, c) in picked)
            {
                try
                {
                    c.Apply(p);
                    active[p] = c;
                    Overlay.Toast(p, Overlay.Gold, "KLASA: " + c.Name.ToUpperInvariant(), $"+ {c.Pro}   /   - {c.Con}");
                }
                catch (Exception e) { Log.Error($"Klasa {c.Id}: {e.Message}"); }
            }
            foreach (var (p, c) in wanting)
                Overlay.Toast(p, Overlay.Blue, "KLASA", $"{c.Name}: tym razem limit klas na runde jest pelny.");
        }

        public SpecialClass Active(Player p) => active.TryGetValue(p, out var c) ? c : null;

        private void OnPickingUp(PickingUpItemEventArgs ev)
        {
            if (!noHeavyUntil.TryGetValue(ev.Player, out double until) || Mirror.NetworkTime.time > until) return;
            var type = ev.Pickup.Type;
            if (type.IsWeapon() && type is not (ItemType.GunCOM15 or ItemType.GunCOM18 or ItemType.GunCom45 or ItemType.GunRevolver))
            {
                ev.IsAllowed = false;
                Overlay.Toast(ev.Player, Overlay.Red, "ZLODZIEJ", "Ciezka bron dopiero po 2 minutach.");
            }
        }

        private void OnTesla(TriggeringTeslaEventArgs ev)
        {
            if (Active(ev.Player)?.Id != "saper" || !teslaUsed.Add(ev.Player)) return;
            ev.IsAllowed = false;
            ev.Tesla.InactiveTime = 10f;
            Overlay.Toast(ev.Player, Overlay.Gold, "SAPER", "Tesla rozbrojona na 10 s.");
        }

        private void OnDied(DiedEventArgs ev)
        {
            if (ev.Attacker == null || ev.Attacker == ev.Player || !Staff.Of(ev.Attacker).Has(Nodes.VipCosmetic)) return;
            Overlay.Advance(ev.Attacker, Overlay.Gold, "*   ELIMINACJA   *", .6f);
        }

        private void OnEscaped(EscapedEventArgs ev)
        {
            if (Staff.Of(ev.Player).Has(Nodes.VipCosmetic)) Overlay.Advance(ev.Player, Overlay.Gold, "*   UCIECZKA   *", .8f);
        }

        // ---- pierwsza partia klas ----

        private List<SpecialClass> BuildClasses() => new()
        {
            new SpecialClass
            {
                Id = "szczur", Name = "Szczur", Icon = "S", Roles = new[] { RoleTypeId.ClassD },
                Pro = "ciszej i szybciej", Con = "80 HP",
                Apply = p => { p.MaxHealth = 80; p.Health = 80; p.EnableEffect(EffectType.SilentWalk, 8, 0f); p.EnableEffect(EffectType.MovementBoost, 10, 0f); },
            },
            new SpecialClass
            {
                Id = "zlodziej", Name = "Zlodziej", Icon = "Z", Roles = new[] { RoleTypeId.ClassD },
                Pro = "karta Janitor albo moneta", Con = "bez ciezkiej broni przez 2 min",
                Apply = p => { p.AddItem(UnityEngine.Random.value < .5f ? ItemType.KeycardJanitor : ItemType.Coin); noHeavyUntil[p] = Mirror.NetworkTime.time + 120; },
            },
            new SpecialClass
            {
                Id = "kierownik", Name = "Kierownik projektu", Icon = "K", Roles = new[] { RoleTypeId.Scientist },
                Pro = "lepsza karta", Con = "wolniejszy",
                Apply = p => { p.RemoveItem(i => i.Type == ItemType.KeycardScientist, true); p.AddItem(ItemType.KeycardResearchCoordinator); p.EnableEffect(EffectType.Slowness, 10, 0f); },
            },
            new SpecialClass
            {
                Id = "saper", Name = "Saper", Icon = "X", Roles = new[] { RoleTypeId.Scientist },
                Pro = "granat i rozbrojenie tesli na 10 s", Con = "bez apteczki",
                Apply = p => { p.RemoveItem(i => i.Type == ItemType.Medkit, true); p.AddItem(ItemType.GrenadeHE); },
            },
            new SpecialClass
            {
                Id = "straznik", Name = "Straznik bramy", Icon = "B", Roles = new[] { RoleTypeId.FacilityGuard },
                Pro = "mniej obrazen w strefie wejsciowej", Con = "poza nia nic",
                Apply = _ => { },
            },
            new SpecialClass
            {
                Id = "radio", Name = "Radiooperator", Icon = "R", Roles = new[] { RoleTypeId.NtfPrivate, RoleTypeId.NtfSergeant, RoleTypeId.ChaosRifleman, RoleTypeId.ChaosConscript },
                Pro = "co 60 s pozycje SCP dla druzyny", Con = "lzejsza bron",
                Apply = p =>
                {
                    if (p.RemoveItem(i => i.Type is ItemType.GunE11SR or ItemType.GunAK or ItemType.GunCrossvec, true) > 0) p.AddItem(ItemType.GunFSP9);
                },
            },
            new SpecialClass
            {
                Id = "medyk", Name = "Medyk polowy", Icon = "M", Roles = new[] { RoleTypeId.NtfPrivate, RoleTypeId.NtfSergeant, RoleTypeId.ChaosRifleman, RoleTypeId.ChaosConscript },
                Pro = "leczy sojusznikow w poblizu", Con = "polowa amunicji",
                Apply = p =>
                {
                    foreach (var ammo in p.Ammo.ToList()) p.SetAmmo(ammo.Key.GetAmmoType(), (ushort)(ammo.Value / 2));
                },
            },
        };
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using PlayerRoles;
using UnityEngine;
using zCore.API;
using zCore.Data;
using Random = System.Random;

namespace zCore.Features
{
    public sealed class Contracts
    {
        private readonly Plugin plugin;
        private readonly Random random = new();
        private readonly Dictionary<string, Assignment> assigned = new();
        private int escaped;

        public sealed class Assignment
        {
            public string Name;
            public int Tier;
            public RoleTypeId Role;
            public Team Team;
            public bool Done, Swapped, Declined;
            public int Helped, RequiredMinutes;
            public Contract External;
            public string Status => Done ? "Wykonano" : Declined ? "Odrzucono" :
                Tier == 3 ? "Epicki" : Tier == 2 ? "Rzadki" : "Zwykły";
        }

        public Contracts(Plugin plugin) => this.plugin = plugin;
        public void Reset() { assigned.Clear(); escaped = 0; }
        public Assignment Get(string id) => id != null && assigned.TryGetValue(id, out var a) ? a : null;
        private int RollTier()
        {
            int roll = random.Next(100);
            return roll < 10 ? 3 : roll < 40 ? 2 : 1;
        }

        public static string Goal(RoleTypeId role, Team team) => Goal(role, team, out _);
        private static string Goal(RoleTypeId role, Team team, out int minutes)
        {
            minutes = 0;
            if (role == RoleTypeId.ClassD) return "Ucieknij bez eliminacji";
            if (role == RoleTypeId.Scientist) return "Pomóż w dwóch ucieczkach";
            if (role == RoleTypeId.FacilityGuard) return "Eskortuj naukowca na powierzchnię";
            if (team == Team.FoundationForces) return "Ocal ostatniego naukowca";
            if (team == Team.ChaosInsurgency) return "Pomóż uciec dwóm osobom klasy D";
            if (team == Team.SCPs) return "Nie dopuść do żadnej ucieczki";
            minutes = 4;
            return "Graj aktywnie przez 4 minuty";
        }

        public void Assign(Player player)
        {
            if (!Round.InProgress || !player.IsAlive || string.IsNullOrEmpty(player.UserId) ||
                assigned.ContainsKey(player.UserId) || plugin.Profiles.Get(player)?.IsPersistent != true) return;
            plugin.Report.Get(player.UserId).Specialty = plugin.Profiles.Get(player).Specialization;
            var a = new Assignment { Role = player.Role.Type, Team = player.Role.Team };
            a.Name = Goal(a.Role, a.Team, out a.RequiredMinutes);
            a.Tier = RollTier();
            var available = plugin.Api.Contracts.Items.Where(c => CoreApi.Safe(() => c.Available(player), false)).ToList();
            if (available.Count > 0 && random.Next(3) == 0)
            {
                a.External = available[random.Next(available.Count)];
                a.Name = a.External.Name;
            }
            assigned.Add(player.UserId, a);
            Ui.Notify(player, Overlay.Blue, "KONTRAKT • " + a.Status, Ui.Safe(a.Name) + "  /  .kontrakt");
        }

        public string Describe(string id)
        {
            var a = Get(id);
            if (a == null) return "Brak kontraktu.";
            return $"{a.Status} • {a.Name} • {plugin.Config.ContractReward * a.Tier} zCoin i {plugin.Config.ContractXp * a.Tier} bazowych XP";
        }

        public bool Change(Player player, bool decline)
        {
            var a = Get(player.UserId);
            if (!Round.InProgress || !player.IsAlive || a == null || a.Done || a.Declined) return false;
            if (decline) { a.Declined = true; return true; }
            if (a.Swapped) return false;
            a.Swapped = true;
            a.External = null;
            a.Tier = RollTier();
            a.RequiredMinutes = a.Tier + 2;
            a.Name = $"Graj aktywnie przez {a.RequiredMinutes} min";
            return true;
        }

        public void Escape(Player player, RoleTypeId oldRole)
        {
            escaped++;
            var own = Get(player.UserId);
            if (own != null && own.Role == RoleTypeId.ClassD && oldRole == RoleTypeId.ClassD &&
                plugin.Report.Get(player.UserId).Kills == 0) CompletePrimary(player, own);

            bool last = oldRole == RoleTypeId.Scientist && !Player.List.Any(x => x != player && x.IsAlive && x.Role.Type == oldRole);
            foreach (var ally in Player.List.Where(x => x != player && x.IsAlive && x.IsHuman &&
                Vector3.Distance(x.Position, player.Position) <= 25f).ToArray())
            {
                var a = Get(ally.UserId);
                if (a == null || a.Role != ally.Role.Type || a.Done || a.Declined || a.Swapped || a.External != null) continue;
                if (a.Role == RoleTypeId.Scientist || (a.Team == Team.ChaosInsurgency && oldRole == RoleTypeId.ClassD))
                {
                    if (++a.Helped >= 2) CompletePrimary(ally, a);
                }
                else if (oldRole == RoleTypeId.Scientist && (a.Role == RoleTypeId.FacilityGuard ||
                    (a.Team == Team.FoundationForces && last))) CompletePrimary(ally, a);
            }
        }

        private void CompletePrimary(Player player, Assignment a)
        {
            if (!a.Swapped && a.External == null) Complete(player, a);
        }

        public void Check(Player player, bool end = false)
        {
            var a = Get(player.UserId);
            if (a == null || a.Declined || a.Done) return;
            if (a.External != null)
            {
                if (plugin.Api.Contracts.Has(a.External))
                {
                    if (CoreApi.Safe(() => a.External.Completed(player), false)) Complete(player, a);
                    return;
                }
                a.External = null;
                a.Name = Goal(a.Role, a.Team, out a.RequiredMinutes);
            }
            if (a.RequiredMinutes > 0)
            {
                if (plugin.Report.Get(player.UserId).Minutes >= a.RequiredMinutes) Complete(player, a);
            }
            else if (end && a.Team == Team.SCPs && escaped == 0 && plugin.Activity.HasPlayed(player.UserId))
                CompletePrimary(player, a);
        }

        private void Complete(Player player, Assignment a)
        {
            var p = plugin.Profiles.Get(player);
            if (a.Declined || a.Done || p?.IsPersistent != true) return;
            var external = a.External;
            int tier = a.Tier;
            bool swapped = a.Swapped;
            if (!plugin.Api.CanComplete(p, a.Name, tier, external?.Id) || a.Declined || a.Done ||
                a != Get(p.UserId) || a.Swapped != swapped || a.Tier != tier || a.External != external ||
                (external != null && !plugin.Api.Contracts.Has(external))) return;
            a.Done = true;
            p.Career.Contracts++;
            p.IsDirty = true;
            plugin.Guilds.QueueCredit(p, plugin.Profiles.Season);
            plugin.Wallet.Change(p, plugin.Config.ContractReward * a.Tier, "Kontrakt rundy");
            plugin.Levels.GiveXp(player, plugin.Config.ContractXp * a.Tier, "kontrakt");
            plugin.Guilds.FlushCredits(p);
            if (p.IsDirty) plugin.Profiles.Save(p);
            Ui.Notify(player, Overlay.Green, "KONTRAKT WYKONANY", Ui.Safe(Describe(player.UserId)));
        }
    }
}

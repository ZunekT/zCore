using InventorySystem.Items;
using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Enums;
using Exiled.API.Features;
using Exiled.Events.EventArgs.Player;
using PlayerStatsSystem;
using UnityEngine;
using zCore.Data;
using Random = System.Random;

namespace zCore.Features
{
    /// <summary>Działanie umiejętności z drzewka w trakcie rundy. Wszystkie działają tylko na ludzi.</summary>
    public class SkillEffects
    {
        public Action<Player, Player, int> HealAlly { get; set; } = (_, target, amount) => target.Heal(amount, false);

        public Func<PlayerProfile, int> GuildBonus { get; set; } = _ => 0;

        private const float AuraRange = 6f;
        private const float TeamRange = 8f;
        private const float ShieldLimit = 75f;
        private const float SecondWindHealth = 20f;
        private static readonly TimeSpan PulseTime = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan SafeTime = TimeSpan.FromSeconds(15);

        private readonly ProfileStore profiles;
        private readonly SkillTree skills;
        private readonly SpeedBoost speed;
        private readonly Wallet wallet;
        private readonly Ultimates ultimates;
        private readonly Random random = new Random();
        private readonly Dictionary<string, DateTime> lastHurt = new Dictionary<string, DateTime>();

        // UserId ofiary i jej ostatniego zabójcy.
        private readonly Dictionary<string, string> lastKiller = new Dictionary<string, string>();

        // Gracze, którzy w tym życiu wykorzystali już Drugi oddech.
        private readonly HashSet<string> usedSecondWind = new HashSet<string>();

        private DateTime nextPulse;

        public SkillEffects(ProfileStore profiles, SkillTree skills, SpeedBoost speed, Wallet wallet, Ultimates ultimates)
        {
            this.profiles = profiles;
            this.skills = skills;
            this.speed = speed;
            this.wallet = wallet;
            this.ultimates = ultimates;
        }

        public static IEnumerable<Player> GetAllies(IEnumerable<Player> players, Player player, float range) =>
            players.Where(p => p != player && p.Role.Side == player.Role.Side && Vector3.Distance(p.Position, player.Position) <= range);

        public void ResetRound()
        {
            lastHurt.Clear();
            lastKiller.Clear();
            usedSecondWind.Clear();
        }

        public void OnHurting(HurtingEventArgs ev)
        {
            if (ev.Player == null)
                return;

            DamageType type = ev.DamageHandler?.Type ?? DamageType.Unknown;

            if (ultimates.IsProtected(ev.Player, type))
            {
                ev.IsAllowed = false;
                return;
            }

            Player attacker = ev.Attacker == ev.Player ? null : ev.Attacker;

            // Ujemne obrażenia oznaczają natychmiastową śmierć. Na sojuszników bonusy nie działają.
            if (ev.Amount <= 0 || (attacker != null && attacker.Role.Side == ev.Player.Role.Side))
                return;

            int percent = 0;

            if (attacker != null && attacker.IsHuman)
                percent += Math.Min(skills.Settings.DamageCap, GetDamageBonus(attacker, ev.Player, type, ev.DamageHandler?.Base as StandardDamageHandler));

            if (ev.Player.IsHuman)
                percent -= Math.Min(skills.Settings.ResistanceCap, GetResistance(ev.Player, attacker, type));

            if (percent != 0)
                ev.Amount *= Math.Max(0.1f, 1 + percent / 100f);
        }

        public void OnHurt(Player player)
        {
            PlayerProfile profile = GetHuman(player);

            if (profile == null)
                return;

            lastHurt[profile.UserId] = DateTime.UtcNow;
            int shield = skills.GetBonus(profile, SkillEffect.SecondWind);

            if (shield <= 0 || player.Health <= 0 || player.Health >= SecondWindHealth || !usedSecondWind.Add(profile.UserId))
                return;

            player.AddAhp(shield, ShieldLimit);
            Overlay.Toast(player, Overlay.Green, "DRUGI ODDECH", $"+{shield} AHP", 3f);
        }

        public void OnHealing(HealingEventArgs ev)
        {
            int bonus = skills.GetBonus(GetHuman(ev.Player), SkillEffect.Healing);

            if (bonus > 0 && ev.Amount > 0)
                ev.Amount *= 1 + bonus / 100f;
        }

        public void OnItemUsed(Player player, ItemType item)
        {
            if (item == ItemType.Medkit || item == ItemType.Painkillers || item == ItemType.Adrenaline || item == ItemType.SCP500)
                AddShield(player, skills.GetBonus(GetHuman(player), SkillEffect.ShieldOnMedical));
        }

        public void OnKill(Player killer, Player victim, bool rewardCoins)
        {
            // Zemsta działa, dopóki gracz nie wyrówna rachunków.
            if (killer.UserId != null && victim?.UserId != null)
            {
                if (lastKiller.TryGetValue(killer.UserId, out string enemy) && enemy == victim.UserId)
                    lastKiller.Remove(killer.UserId);

                lastKiller[victim.UserId] = killer.UserId;
            }

            PlayerProfile profile = GetHuman(killer);

            if (profile == null)
                return;

            int heal = skills.GetBonus(profile, SkillEffect.HealOnKill);
            int speedBonus = skills.GetBonus(profile, SkillEffect.SpeedOnKill);

            if (heal > 0)
                killer.Heal(heal, false);

            AddShield(killer, skills.GetBonus(profile, SkillEffect.ShieldOnKill));

            if (speedBonus > 0)
            {
                speed.AddTemporary(profile.UserId, "kill", speedBonus, 5);
                speed.Apply(killer);
            }

            if (rewardCoins && Roll(profile, SkillEffect.CoinOnKill))
            {
                wallet.Change(profile, 1, "Łowca nagród");
                Overlay.AddFeed(killer, Overlay.Gold, "+1 zCoin", "łowca nagród");
            }
        }

        /// <summary>Nowe życie: przedmioty i amunicja na start.</summary>
        public void GiveStartItems(Player player)
        {
            PlayerProfile profile = GetHuman(player);

            if (profile == null)
                return;

            int ammo = skills.GetBonus(profile, SkillEffect.StartAmmo);

            if (ammo > 0)
            {
                foreach (AmmoType type in Enum.GetValues(typeof(AmmoType)))
                {
                    int amount = type == AmmoType.None ? 0 : player.GetAmmo(type) * ammo / 100;

                    if (amount > 0)
                        player.AddAmmo(type, (ushort)amount);
                }
            }

            if (Roll(profile, SkillEffect.StartFlashlight) && !player.IsInventoryFull)
                player.AddItem(ItemType.Flashlight);

            if (Roll(profile, SkillEffect.StartPainkillers) && !player.IsInventoryFull)
                player.AddItem(ItemType.Painkillers);
        }

        public void ForgetLife(string userId)
        {
            if (userId != null)
                usedSecondWind.Remove(userId);
        }

        /// <summary>Wywoływane co 2 sekundy rundy.</summary>
        public void Tick()
        {
            List<Player> humans = Player.List.Where(p => p.IsAlive && p.IsHuman).ToList();
            DateTime now = DateTime.UtcNow;
            bool isPulse = now >= nextPulse;

            if (isPulse)
                nextPulse = now + PulseTime;

            // Aury kilku graczy się nie sumują, liczy się najmocniejsza.
            var auras = new Dictionary<Player, (Player Source, int Amount)>();

            foreach (Player player in humans)
            {
                PlayerProfile profile = profiles.Get(player);

                if (profile == null || (profile.Skills.Count == 0 && profile.Specialization == null))
                    continue;

                int team = skills.GetBonus(profile, SkillEffect.TeamSpirit);

                if (team > 0 && GetAllies(humans, player, TeamRange).Count() >= 2)
                    speed.AddTemporary(profile.UserId, "team", team, 3);

                if (!isPulse)
                    continue;

                int aura = skills.GetBonus(profile, SkillEffect.Aura);

                if (aura > 0)
                {
                    foreach (Player ally in GetAllies(humans, player, AuraRange))
                        if (!auras.TryGetValue(ally, out var other) || aura > other.Amount)
                            auras[ally] = (player, aura);
                }

                int regeneration = skills.GetBonus(profile, SkillEffect.Regeneration);
                bool isSafe = !lastHurt.TryGetValue(profile.UserId, out DateTime hurt) || now - hurt >= SafeTime;

                if (regeneration > 0 && isSafe && player.Health < player.MaxHealth)
                    player.Heal(regeneration, false);
            }

            foreach (var aura in auras)
            {
                if (aura.Key.Health < aura.Key.MaxHealth)
                    HealAlly(aura.Value.Source, aura.Key, aura.Value.Amount);
            }
        }

        private static void AddShield(Player player, int amount)
        {
            if (amount > 0)
                player.AddAhp(amount, ShieldLimit);
        }

        private int GetDamageBonus(Player attacker, Player target, DamageType type, StandardDamageHandler handler)
        {
            PlayerProfile profile = profiles.Get(attacker);

            if (profile == null)
                return 0;

            int percent = GuildBonus(profile) + skills.GetBonus(profile, SkillEffect.Damage) + ultimates.GetDamageBonus(profile);

            if (target.IsScp)
                percent += skills.GetBonus(profile, SkillEffect.ScpDamage);

            if (type is DamageType.ExplosionGrenade or DamageType.ExplosionScp018 or DamageType.ExplosionCustom)
                percent += skills.GetBonus(profile, SkillEffect.GrenadeDamage);

            if (handler != null && handler.Hitbox == HitboxType.Headshot)
                percent += skills.GetBonus(profile, SkillEffect.HeadshotDamage);

            if (target.Health >= target.MaxHealth)
                percent += skills.GetBonus(profile, SkillEffect.OpenerDamage);
            else if (target.Health < target.MaxHealth * 0.3f)
                percent += skills.GetBonus(profile, SkillEffect.ExecuteDamage);

            if (target.UserId != null && lastKiller.TryGetValue(profile.UserId, out string enemy) && enemy == target.UserId)
                percent += skills.GetBonus(profile, SkillEffect.RevengeDamage);

            return percent;
        }

        private int GetResistance(Player player, Player attacker, DamageType type)
        {
            PlayerProfile profile = profiles.Get(player);

            if (profile == null) return 0;

            int percent = 0;

            if (attacker != null)
            {
                percent += GuildBonus(profile) + skills.GetBonus(profile, SkillEffect.DamageResistance);

                if (attacker.IsScp)
                    percent += skills.GetBonus(profile, SkillEffect.ScpResistance);

                int lastStand = skills.GetBonus(profile, SkillEffect.LastStand);

                if (lastStand > 0 && Player.List.Count(p => p.IsAlive && p.Role.Side == player.Role.Side) == 1)
                    percent += lastStand;
            }

            switch (type)
            {
                case DamageType.ExplosionGrenade or DamageType.ExplosionScp018 or DamageType.ExplosionCustom: return percent + skills.GetBonus(profile, SkillEffect.ExplosionResistance);
                case DamageType.Falldown: return percent + skills.GetBonus(profile, SkillEffect.FallResistance);
                case DamageType.Tesla: return percent + skills.GetBonus(profile, SkillEffect.TeslaResistance);
                default: return percent;
            }
        }

        private PlayerProfile GetHuman(Player player) => player != null && player.IsAlive && player.IsHuman ? profiles.Get(player) : null;

        private bool Roll(PlayerProfile profile, SkillEffect effect) => random.Next(100) < skills.GetBonus(profile, effect);
    }
}

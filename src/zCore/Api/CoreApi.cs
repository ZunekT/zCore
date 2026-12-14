using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;

namespace zCore.API
{
    public sealed class ProfileView
    {
        internal ProfileView(PlayerProfile p)
        {
            Nickname = p.Nickname;
            Level = p.Level;
            Xp = p.Xp;
            Coins = p.Coins;
            Season = p.Season;
            ContractsCompleted = p.Career.Contracts;
            MasteryPoints = Mastery.Points(p, p.Specialization);
            Prestige = p.Prestige;
            Specialization = p.Specialization;
            Reputation = p.Career.Reputation;
            Guild = p.Career.GuildTag;
        }
        public string Nickname { get; }
        public int Level { get; }
        public long Xp { get; }
        public long Coins { get; }
        public int Season { get; }
        public int ContractsCompleted { get; }
        public int MasteryPoints { get; }
        public int Prestige { get; }
        public string Specialization { get; }
        public int Reputation { get; }
        public string Guild { get; }
    }

    public sealed class RewardService
    {
        private readonly ProfileStore store;
        private readonly Wallet wallet;
        private readonly int max;
        internal bool Closed;
        internal RewardService(ProfileStore store, Wallet wallet, int max)
        {
            this.store = store;
            this.wallet = wallet;
            this.max = max;
        }

        public bool TryGrant(Player player, int coins, string operationId) =>
            !Closed && player != null && player.IsConnected && Apply(store.Get(player), coins, operationId);

        internal bool Apply(PlayerProfile p, int amount, string key)
        {
            if (Closed || p == null || !p.IsPersistent || amount <= 0 || amount > max || key == null ||
                !Regex.IsMatch(key, @"^[a-zA-Z0-9._:-]{3,96}$") || p.Career.Receipts.Contains(key)) return false;
            p.Career.Receipts.Add(key);
            if (wallet.Settle(store, "API • " + key, null, null, (p, amount))) return true;
            p.Career.Receipts.Remove(key);
            return false;
        }
    }

    public sealed class CoreApi
    {
        public static CoreApi Current => Plugin.Instance?.Api;
        public int Version => 1;
        public Registry<TabletApp> Tablet { get; } = new();
        public Registry<Contract> Contracts { get; } = new();
        public Registry<RoundEvent> Events { get; } = new();
        public RewardService Rewards { get; }
        public event Action<Player, ProfileView> ProfileChanged;
        private readonly ProfileStore store;
        private readonly HashSet<string> changed = new();

        internal CoreApi(ProfileStore store, Wallet wallet, int cap)
        {
            this.store = store;
            Rewards = new RewardService(store, wallet, cap);
            store.Saved += Saved;
        }

        public ProfileView Read(Player player)
        {
            if (Rewards.Closed || player == null || !player.IsConnected) return null;
            var p = store.Get(player);
            return p?.IsPersistent == true ? new ProfileView(p) : null;
        }

        private void Saved(PlayerProfile p)
        {
            if (ProfileChanged != null && p.IsPersistent) changed.Add(p.UserId);
        }

        // Oddzielamy obcy kod od transakcji i od enumeracji kolekcji rejestru.
        internal void Dispatch()
        {
            if (changed.Count == 0) return;
            var pending = new HashSet<string>(changed);
            changed.Clear();
            if (ProfileChanged == null) return;
            var callbacks = ProfileChanged.GetInvocationList();
            foreach (var player in Player.List.Where(p => pending.Contains(p.UserId)).ToArray())
            {
                var view = Read(player);
                if (view == null) continue;
                foreach (Action<Player, ProfileView> callback in callbacks)
                    Safe(() => { callback(player, view); return true; }, false);
            }
        }

        internal static T Safe<T>(Func<T> callback, T fallback)
        {
            try { return callback(); }
            catch (Exception e) { Log.Error($"Rozszerzenie zCore: {e}"); return fallback; }
        }

        internal void Close()
        {
            store.Saved -= Saved;
            ProfileChanged = null;
            Rewards.Closed = true;
            Tablet.Close();
            Events.Close();
            Contracts.Close();
            changed.Clear();
        }
    }
}

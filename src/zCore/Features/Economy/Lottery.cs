using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Exiled.API.Features;
using YamlDotNet.Serialization;
using zCore.Data;

namespace zCore.Features
{
    /// <summary>Loteria: losy kupuje się za zCoiny, a co kilka rund jeden gracz zgarnia pulę pomniejszoną o podatek.</summary>
    public class Lottery
    {
        private readonly Config config;
        private readonly string path;
        private readonly ProfileStore profiles;
        private readonly Wallet wallet;
        private readonly Random random = new Random();
        private State state = new State();

        public Lottery(Config config, string path, ProfileStore profiles, Wallet wallet)
        {
            this.config = config;
            this.path = path;
            this.profiles = profiles;
            this.wallet = wallet;

            if (!File.Exists(path))
                return;

            try
            {
                state = new DeserializerBuilder().Build().Deserialize<State>(File.ReadAllText(path)) ?? new State();
                state.Tickets = state.Tickets ?? new List<Entry>();
            }
            catch (Exception e)
            {
                // Kopia, bo następny zakup nadpisałby plik z czyimiś losami.
                Log.Error($"Nie udało się odczytać loterii. Kopia pliku: {path}.bak. Błąd: {e.Message}");
                File.Copy(path, path + ".bak", true);
                state = new State();
            }
        }

        public event Action<long> TaxPaid;
        public long Pot => state.Pot;

        /// <summary>Pula po odjęciu podatku.</summary>
        public long Prize => state.Pot - (long)Math.Ceiling(state.Pot * Math.Max(0, Math.Min(100, config.LotteryTaxPercent)) / 100m);

        public int PlayerCount => state.Tickets.Count;

        public int RoundsLeft => Math.Max(1, config.LotteryRounds - state.RoundsPlayed);

        public int GetTickets(string userId) => state.Tickets.FirstOrDefault(t => t.UserId == userId)?.Count ?? 0;

        public double GetChance(string userId) => state.Tickets.Count == 0 ? 0 : 100.0 * GetTickets(userId) / state.Tickets.Sum(t => t.Count);

        public bool TryBuy(PlayerProfile profile, int count, out string error)
        {
            if (Plugin.Instance?.Staff?.On("lottery") == false) { error = "Loteria jest chwilowo wyłączona."; return false; }
            int owned = GetTickets(profile.UserId);
            long price = (long)count * config.LotteryTicketPrice;
            error = null;

            if (!profile.IsPersistent)
                error = "Loteria zapisuje losy na dysku, a Twój profil nie jest zapisywany (Do Not Track).";
            else if (count < 1)
                error = "Podaj liczbę losów większą od zera.";
            else if ((long)owned + count > config.LotteryMaxTickets)
                error = $"Możesz mieć najwyżej {config.LotteryMaxTickets} losów. Masz {owned}.";
            else if (profile.Coins < price)
                error = $"Nie stać Cię. Cena: {price} zCoin, masz: {profile.Coins} zCoin.";

            if (error != null)
                return false;

            Entry entry = state.Tickets.FirstOrDefault(t => t.UserId == profile.UserId);

            if (entry == null)
                state.Tickets.Add(entry = new Entry { UserId = profile.UserId });

            entry.Nickname = profile.Nickname;
            entry.Count += count;
            state.Pot += price;

            if (wallet.Settle(profiles, $"Loteria, losy: {count}", "lottery.yml", Serialize(), (profile, -price))) return true;
            entry.Count -= count;
            if (entry.Count == 0) state.Tickets.Remove(entry);
            state.Pot -= price;
            error = "Nie zapisano losów. Nie pobrano zCoinów.";
            return false;
        }

        public void OnRoundEnded()
        {
            if (!config.LotteryEnabled)
                return;

            state.RoundsPlayed++;

            // Za mało chętnych: losy i pula przechodzą dalej, a losowanie próbuje po każdej rundzie.
            if (state.RoundsPlayed < config.LotteryRounds || state.Tickets.Count < Math.Max(1, config.LotteryMinPlayers))
            {
                Save();
                return;
            }

            Entry winner = Draw(random.NextDouble(), out long prize);

            if (winner == null)
                return;

            foreach (Player player in Player.List)
                Overlay.Toast(player, Overlay.Gold, "LOTERIA", $"{Ui.Safe(winner.Nickname)} wygrywa <color={Overlay.Green}>{prize} zCoin</color>", 10f);
        }

        /// <summary>Losuje zwycięzcę dla liczby od 0 do 1 (bez 1), wypłaca pulę i zaczyna nową loterię.</summary>
        public Entry Draw(double roll, out long prize)
        {
            prize = Prize;
            double left = roll * state.Tickets.Sum(t => t.Count);
            Entry winner = null;

            foreach (Entry entry in state.Tickets)
            {
                winner = entry;
                left -= entry.Count;

                if (left < 0)
                    break;
            }

            if (winner == null)
                return null;

            bool wasLoaded = profiles.IsLoaded(winner.UserId);
            PlayerProfile profile = profiles.Get(winner.UserId, winner.Nickname, false);

            // Nieczytelny profil albo włączone po zakupie Do Not Track: pula czeka na następne losowanie bez tego gracza.
            if (!profile.IsPersistent)
            {
                state.Tickets.Remove(winner);
                Save();

                if (!wasLoaded)
                    profiles.Unload(winner.UserId);

                return null;
            }

            State previous = state;
            state = new State();

            if (!wasLoaded)
                profile.Notices.Add($"Wygrałeś w loterii! +{prize} zCoin");

            if (!wallet.Settle(profiles, "Wygrana w loterii", "lottery.yml", Serialize(), (profile, prize)))
            {
                state = previous;
                if (!wasLoaded)
                {
                    profile.Notices.RemoveAt(profile.Notices.Count - 1);
                    profiles.Unload(winner.UserId);
                }
                return null;
            }

            if (!wasLoaded)
                profiles.Unload(winner.UserId);

            TaxPaid?.Invoke(previous.Pot - prize);
            return winner;
        }

        private string Serialize() => new SerializerBuilder().Build().Serialize(state);

        private void Save()
        {
            try
            {
                profiles.Commit(Array.Empty<PlayerProfile>(), "lottery.yml", Serialize());
            }
            catch (Exception e)
            {
                Log.Error($"Nie udało się zapisać loterii: {e.Message}");
            }
        }

        public class State
        {
            public long Pot { get; set; }

            public int RoundsPlayed { get; set; }

            public List<Entry> Tickets { get; set; } = new List<Entry>();
        }

        public class Entry
        {
            public string UserId { get; set; }

            public string Nickname { get; set; }

            public int Count { get; set; }
        }
    }
}

using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Exiled.API.Features;
using YamlDotNet.Serialization;
using zCore.Data;

namespace zCore.Features
{
    public sealed class Promotion
    {
        public int Reward { get; set; }
        public int Limit { get; set; }
        public long ExpiresUtc { get; set; }
        public List<string> Used { get; set; } = new();
    }

    public sealed class Promotions
    {
        private readonly ProfileStore profiles;
        private readonly Wallet wallet;
        private readonly Config config;
        private readonly Dictionary<string, Promotion> codes;
        private readonly ISerializer writer = new SerializerBuilder().Build();

        public Promotions(Config config, ProfileStore profiles, Wallet wallet, string directory)
        {
            this.config = config;
            this.profiles = profiles;
            this.wallet = wallet;
            string path = Path.Combine(directory, "codes.yml");
            codes = File.Exists(path) ? new DeserializerBuilder().Build()
                .Deserialize<Dictionary<string, Promotion>>(File.ReadAllText(path)) : new();
            if (codes == null || codes.Values.Any(c => c?.Used == null))
                throw new InvalidDataException("Sprawdź codes.yml przed uruchomieniem zCore.");
        }

        internal IEnumerable<(string Name, string Remaining, string Description)> List() =>
            codes.Select(x => (x.Key, $"{x.Value.Used.Count}/{x.Value.Limit}",
                $"{x.Value.Reward} zCoin • do {new DateTime(x.Value.ExpiresUtc):yyyy-MM-dd HH:mm} UTC"));

        public bool Manage(string[] args, out string response)
        {
            response = "zcore kod dodaj [nazwa] [zCoin] [limit] [dni] | lista | usun [nazwa]";
            string action = args.FirstOrDefault()?.ToLowerInvariant();
            if (action == "lista")
            {
                response = codes.Count == 0 ? "Brak kodów." : string.Join("\n", codes.Select(x =>
                    $"{x.Key}  •  {x.Value.Reward} zCoin  •  {x.Value.Used.Count}/{x.Value.Limit}  •  do {new DateTime(x.Value.ExpiresUtc):yyyy-MM-dd HH:mm} UTC"));
                return true;
            }
            if (args.Length < 2 || !Regex.IsMatch(args[1], "^[A-Za-z0-9_-]{1,32}$")) return false;
            string id = args[1].ToUpperInvariant();
            var next = new Dictionary<string, Promotion>(codes);
            if (action == "usun" || action == "usuń")
            {
                if (args.Length != 2 || !next.Remove(id)) return false;
            }
            else if (action == "dodaj" && args.Length == 5 && !next.ContainsKey(id) &&
                int.TryParse(args[2], out int reward) && reward > 0 && reward <= config.PromoMaxReward &&
                int.TryParse(args[3], out int limit) && limit > 0 &&
                int.TryParse(args[4], out int days) && days > 0 && days <= 365)
                next[id] = new Promotion { Reward = reward, Limit = limit, ExpiresUtc = DateTime.UtcNow.AddDays(days).Ticks };
            else return false;
            if (!profiles.Commit(Array.Empty<PlayerProfile>(), "codes.yml", writer.Serialize(next))) return false;
            codes.Clear();
            foreach (var pair in next) codes.Add(pair.Key, pair.Value);
            response = $"Zapisano zmianę kodu {id}.";
            return true;
        }

        public bool Redeem(PlayerProfile p, string key, out string response)
        {
            response = "Kod nieaktywny, wyczerpany lub już wykorzystany.";
            if (!p.IsPersistent) { response = "Kody wymagają zapisu profilu."; return false; }
            if (!codes.TryGetValue(key.ToUpperInvariant(), out var code) || code.ExpiresUtc <= DateTime.UtcNow.Ticks ||
                code.Used.Count >= code.Limit || code.Used.Contains(p.UserId)) return false;
            code.Used.Add(p.UserId);
            if (!wallet.Settle(profiles, "Kod promocyjny", "codes.yml", writer.Serialize(codes), (p, code.Reward)))
            {
                code.Used.Remove(p.UserId);
                response = "Błąd zapisu. Kod pozostał dostępny.";
                return false;
            }
            response = $"Odebrano {code.Reward} zCoin.";
            return true;
        }
    }

    public sealed class Duels
    {
        private readonly Plugin plugin;
        private readonly List<Invite> pending = new();
        private readonly Dictionary<string, DateTime> sent = new();
        private sealed class Invite
        {
            public Player From, To;
            public long Stake;
            public DateTime Until;
        }
        public Duels(Plugin plugin) => this.plugin = plugin;
        public void Clear() { pending.Clear(); sent.Clear(); }
        public void Forget(Player p) => pending.RemoveAll(i => i.From == p || i.To == p);
        public static long Net(long amount, int percent) => 2 * amount - (long)Math.Ceiling(2m * amount * percent / 100m);

        private bool Eligible(PlayerProfile p, long stake)
        {
            if (p == null || !p.IsPersistent || p.Coins < stake || p.Coins > long.MaxValue - stake) return false;
            string today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (string.CompareOrdinal(p.DuelDay, today) < 0)
            {
                p.DuelDay = today;
                p.DuelsToday = 0;
            }
            return p.DuelsToday < plugin.Config.DuelsPerDay;
        }

        public bool Run(Player player, ArraySegment<string> args, out string response)
        {
            pending.RemoveAll(i => i.Until <= DateTime.UtcNow || !i.From.IsConnected || !i.To.IsConnected);
            string action = args.FirstOrDefault()?.ToLowerInvariant();
            var invite = pending.Find(i => i.To == player);
            response = ".pojedynek [gracz] [stawka] | przyjmij | odrzuc | anuluj";
            if (action == "anuluj" || action == "odrzuc")
            {
                Forget(player);
                response = "Zamknięto zaproszenie.";
                return true;
            }
            if (action == "przyjmij")
            {
                if (invite == null) { response = "Brak aktywnego zaproszenia."; return false; }
                Forget(player);
                var a = plugin.Profiles.Get(invite.From);
                var b = plugin.Profiles.Get(player);
                long amount = invite.Stake;
                if (!Eligible(a, amount) || !Eligible(b, amount))
                {
                    response = "Zmieniło się saldo, limit lub dostępność profilu.";
                    return false;
                }
                byte[] roll = new byte[1];
                using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(roll);
                var winner = roll[0] < 128 ? a : b;
                var loser = winner == a ? b : a;
                long pot = Net(amount, plugin.Config.DuelTaxPercent);
                a.DuelsToday++;
                b.DuelsToday++;
                if (!plugin.Wallet.Settle(plugin.Profiles, $"Pojedynek • stawka {amount}", null, null,
                    (winner, pot - amount), (loser, -amount)))
                {
                    a.DuelsToday--;
                    b.DuelsToday--;
                    response = "Nie rozliczono pojedynku.";
                    return false;
                }
                response = $"{Ui.Safe(winner.Nickname)} wygrywa pulę {pot} zCoin po podatku.";
                foreach (var participant in new[] { player, invite.From }) Ui.Notify(participant, Overlay.Gold, "POJEDYNEK", response);
                return true;
            }

            if (args.Count < 2 || !Commands.CommandHelper.TryParsePlayerAndAmount(args, null, out var target, out long stake, out response))
                return false;
            response = $"Wymagany zapis obu profili, stawka 2–{plugin.Config.DuelMaxStake} zCoin, limit {plugin.Config.DuelsPerDay}/dzień i brak innych zaproszeń.";
            if (target == player || stake < 2 || stake > plugin.Config.DuelMaxStake ||
                pending.Any(i => i.From == player || i.To == player || i.From == target || i.To == target) ||
                !Eligible(plugin.Profiles.Get(player), stake) || !Eligible(plugin.Profiles.Get(target), stake)) return false;
            if (sent.TryGetValue(player.UserId, out var last) && (DateTime.UtcNow - last).TotalSeconds < 10)
            {
                response = "Zaproszenie można wysyłać raz na 10 s.";
                return false;
            }
            sent[player.UserId] = DateTime.UtcNow;
            pending.Add(new Invite { From = player, To = target, Stake = stake, Until = DateTime.UtcNow.AddSeconds(30) });
            string rules = $"{stake} zCoin • 50/50 • pula netto {Net(stake, plugin.Config.DuelTaxPercent)} zCoin";
            Ui.Notify(target, Overlay.Gold, "POJEDYNEK", $"{Ui.Safe(player.Nickname)} • {rules}\n.pojedynek przyjmij / odrzuc • 30 s");
            response = $"Wysłano zaproszenie na 30 s. {rules}";
            return true;
        }
    }
}

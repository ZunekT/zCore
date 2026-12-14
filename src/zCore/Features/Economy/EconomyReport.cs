using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.Serialization;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    public sealed class EconomyDay
    {
        public long Issued { get; set; }
        public long Removed { get; set; }
        public long Fees { get; set; }
        public int Rounds { get; set; }
        public int Participations { get; set; }
        public HashSet<string> Active { get; set; } = new();
        public Dictionary<string, int> Products { get; set; } = new();
    }

    public sealed class EconomyReport
    {
        private readonly string path;
        private readonly Dictionary<string, EconomyDay> days;
        private bool dirty;
        private string[] cached;
        private DateTime refreshAt;
        private readonly ProfileStore profiles;

        public EconomyReport(string directory, ProfileStore profiles, Wallet wallet)
        {
            this.profiles = profiles;
            path = Path.Combine(directory, "economy-stats.yml");
            days = File.Exists(path) ? new DeserializerBuilder().Build()
                .Deserialize<Dictionary<string, EconomyDay>>(File.ReadAllText(path)) ?? new() : new();
            wallet.Flow += Flow;
            wallet.Fee += Fee;
        }

        private static string Key(DateTime date) => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        private EconomyDay Today
        {
            get
            {
                dirty = true;
                string day = Key(DateTime.Today);
                if (!days.TryGetValue(day, out var current)) days[day] = current = new();
                return current;
            }
        }

        private void Flow(long amount)
        {
            if (amount > 0) Today.Issued += amount;
            else Today.Removed -= amount;
        }

        public void Fee(long amount)
        {
            if (amount <= 0) return;
            Today.Fees += amount;
            Today.Removed += amount;
        }

        public void Purchase(PlayerProfile p, ShopProduct item)
        {
            if (!p.IsPersistent) return;
            var products = Today.Products;
            products.TryGetValue(item.Id, out int n);
            products[item.Id] = n + 1;
        }

        public void RoundEnded(IEnumerable<PlayerProfile> participants)
        {
            var day = Today;
            day.Rounds++;
            foreach (var p in participants.Where(p => p.IsPersistent))
            {
                day.Active.Add(p.UserId);
                day.Participations++;
            }
            Flush();
        }

        public void Flush()
        {
            if (!dirty) return;
            try
            {
                foreach (var k in days.Keys.Where(k => string.CompareOrdinal(k, Key(DateTime.Today.AddDays(-6))) < 0).ToArray())
                    days.Remove(k);
                AtomicFile.Write(path, new SerializerBuilder().Build().Serialize(days));
                dirty = false;
            }
            catch (Exception e) { Log.Error("Raport ekonomii • " + e.Message); }
        }

        public string[] Lines()
        {
            if (cached != null && DateTime.UtcNow < refreshAt) return cached.ToArray();
            var data = Enumerable.Range(0, 7).Select(i => Key(DateTime.Today.AddDays(-i)))
                .Where(days.ContainsKey).Select(k => days[k]).ToArray();
            var balances = profiles.GetRanking(RankingType.Coins).Select(p => p.Coins).ToList();
            int count = balances.Count;
            decimal median = count == 0 ? 0 : (balances[count / 2] + (decimal)balances[(count - 1) / 2]) / 2;
            var products = data.SelectMany(d => d.Products).GroupBy(x => x.Key)
                .Select(g => (Id: g.Key, Count: g.Sum(x => x.Value))).OrderByDescending(x => x.Count).ToList();
            int total = products.Sum(x => x.Count);
            long plus = data.Sum(d => d.Issued), minus = data.Sum(d => d.Removed);
            int plays = data.Sum(d => d.Participations);
            cached = new[] {
                $"Emisja   +{plus} zC", $"Wycofano   {minus} zC", $"W tym podatki   {data.Sum(d => d.Fees)} zC",
                $"Bilans   {plus - minus:+0;-0;0} zC", $"Mediana salda   {median:0.#} zC",
                $"Aktywni   {data.SelectMany(d => d.Active).Distinct().Count()}",
                $"Rundy   {data.Sum(d => d.Rounds)}", $"Emisja na udział w rundzie   {(plays == 0 ? 0 : (double)plus / plays):0.0} zC"
            }.Concat(products.Take(5).Select(x => $"{x.Id}   {100d * x.Count / total:0.#}%")).ToArray();
            refreshAt = DateTime.UtcNow.AddSeconds(5);
            return cached.ToArray();
        }
    }
}

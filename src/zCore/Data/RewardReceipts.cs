using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Exiled.API.Features;

namespace zCore.Data
{
    public partial class ProfileStore
    {
        private string ReceiptPath(string id) =>
            Path.Combine(Root, "receipts", Path.GetFileNameWithoutExtension(GetPath(id)) + ".txt");

        private static readonly Regex ValidReceipt = new(@"^[a-zA-Z0-9._:-]{3,96}\z");

        // Prefiks ~ jest niedozwolony w kluczach przekazywanych przez pluginy.
        private static readonly Regex ScopedReceipt = new(@"^~[A-F0-9]{64}\z");
        private static string Digest(string scope, string key)
        {
            using var hash = SHA256.Create();
            return "~" + BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(scope + "/" + key))).Replace("-", "");
        }

        // Stare klucze z YAML przenosimy przy pierwszym załadowaniu profilu. Nie kasujemy ich
        // przed zatwierdzeniem pary plików. Przywrócenie starszego profilu zachowuje nowe klucze.
        internal bool RecordReceipt(PlayerProfile p, string key = null, Features.Wallet wallet = null, int amount = 0, string scope = null) =>
            RecordReceipt(p, key, wallet, amount, scope, out _);

        internal bool RecordReceipt(PlayerProfile p, string key, Features.Wallet wallet, int amount, string scope, out bool duplicate)
        {
            duplicate = false;
            if (!p.IsPersistent || (key != null && !ValidReceipt.IsMatch(key))) return false;
            string receipt = scope == null ? key : Digest(scope, key);
            var legacy = p.Career.Receipts;
            var count = p.Career.ReceiptCount;
            string ledger;
            int nextCount;
            try
            {
                Recover();
                var path = ReceiptPath(p.UserId);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var keys = File.Exists(path) ? new HashSet<string>(File.ReadAllLines(path)) : new HashSet<string>();
                if (keys.Count < count || keys.Any(x => !ValidReceipt.IsMatch(x) && !ScopedReceipt.IsMatch(x)) ||
                    legacy.Any(x => x == null || !ValidReceipt.IsMatch(x)))
                    throw new InvalidDataException("Brakujące lub nieprawidłowe potwierdzenia API.");
                keys.UnionWith(legacy);
                if (key != null && !keys.Add(receipt))
                {
                    duplicate = true;
                    return false;
                }
                nextCount = keys.Count;
                ledger = string.Join("\n", keys) + "\n";
            }
            catch (Exception e)
            {
                Log.Error($"Wstrzymano operację API dla {p.UserId}: {e.Message}");
                return false;
            }

            var side = "receipts:" + p.UserId;
            p.Career.Receipts = new();
            p.Career.ReceiptCount = nextCount;
            bool ok = wallet == null ? Commit(new[] { p }, side, ledger)
                : wallet.Settle(this, "API • " + (scope == null ? key : scope + "/" + key), side, ledger, (p, amount));
            if (ok) return true;
            p.Career.Receipts = legacy;
            p.Career.ReceiptCount = count;
            return false;
        }
    }
}

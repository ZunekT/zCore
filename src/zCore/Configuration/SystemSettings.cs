using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Linq;
using System.Collections.Generic;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using YamlDotNet.RepresentationModel;
using zCore.Features;

namespace zCore
{
    // Pierwszy start importuje także niestandardowe wartości z konfiguracji EXILED.
    internal static class SystemSettings
    {
        private static readonly INamingConvention Naming = UnderscoredNamingConvention.Instance;
        private static readonly ISerializer Writer = new SerializerBuilder().WithNamingConvention(Naming).Build();
        private static readonly IDeserializer Reader = new DeserializerBuilder().WithNamingConvention(Naming).Build();

        private static string Group(string key)
        {
            if (key.StartsWith("Staff") || key.StartsWith("Vip") || key.StartsWith("Report")) return "staff";
            if (key.StartsWith("Incident")) return "incidents";
            if (key == "ApiRewardCap") return "api";
            if (key.StartsWith("Guild") || key.StartsWith("Honor")) return "social";
            if (key.StartsWith("Contract") || key.StartsWith("Mastery")) return "career";
            if (key.StartsWith("Market")) return "shop";
            foreach (var prefix in new[] { "Daily", "Duel", "Lottery", "Crate", "Coin", "KillStreak", "Return", "Season", "RoundEvent", "Tablet" })
                if (key.StartsWith(prefix, StringComparison.Ordinal)) return prefix.ToLowerInvariant();
            if (key.StartsWith("Weekly") || key.StartsWith("Mission")) return "missions";
            if (key.StartsWith("Skill") || key.Contains("Ultimate")) return "skills";
            if (key.StartsWith("Pass") || key.StartsWith("BattlePass")) return "pass";
            if (key.StartsWith("Hud") || key.StartsWith("Summary") || key.StartsWith("Show")) return "hud";
            if (key.StartsWith("Mine")) return "mines";
            if (key.StartsWith("Menu")) return "menu";
            if (key.Contains("Product") || key == "ShopMenu") return "shop";
            if (key.StartsWith("Hacking") || key.StartsWith("Tesla") || key.StartsWith("Elevator") || key.StartsWith("Lights")) return "hacking";
            if (key == "Specializations" || key == "Cosmetics") return key.ToLowerInvariant();
            if (key == "AchievementPaths" || key == "SecretsEnabled") return "achievements";
            if (key == "BackupDays") return "backups";
            if (key == "RewardPercent" || key.Contains("Tax") || key.Contains("Checkpoint") || key.StartsWith("Promo")) return "economy";
            if (key.EndsWith("Cap")) return "balance";
            return "progression";
        }

        public static void Load(Config c, string root)
        {
            string dir = Path.Combine(root, "systems");
            Directory.CreateDirectory(dir);
            foreach (var group in typeof(Config).GetProperties().Where(p => p.CanWrite &&
                p.Name != "Debug" && p.Name != "IsEnabled" && p.Name != "ConsoleColors").GroupBy(p => Group(p.Name)))
            {
                string path = Path.Combine(dir, group.Key + ".yml");
                var fields = group.ToDictionary(p => Naming.Apply(p.Name));
                bool write = !File.Exists(path);
                if (!write)
                {
                    string yaml = File.ReadAllText(path);
                    var stream = new YamlStream();
                    stream.Load(new StringReader(yaml));
                    var keys = ((YamlMappingNode)stream.Documents.Single().RootNode).Children.Keys.Select(k => k.ToString()).ToList();
                    if (keys.Any(k => !fields.ContainsKey(k))) throw new InvalidDataException($"Nieznany klucz w {path}");
                    var values = Reader.Deserialize<Config>(yaml);
                    foreach (string key in keys)
                        fields[key].SetValue(c, fields[key].GetValue(values) ?? throw new InvalidDataException($"{path}: brak {key}"));
                    write = fields.Count != keys.Count;
                }
                if (group.Key == "cosmetics")
                {
                    var known = new HashSet<string>(c.Cosmetics.Select(x => x.Id), StringComparer.OrdinalIgnoreCase);
                    foreach (var item in Wardrobe.Catalog().Where(x => known.Add(x.Id)))
                    {
                        c.Cosmetics.Add(item);
                        write = true;
                    }
                }
                if (group.Key == "shop")
                {
                    foreach (var item in new Config().Products)
                    {
                        if (c.DisabledProducts.Contains(item.Id, StringComparer.OrdinalIgnoreCase) ||
                            c.Products.Any(p => string.Equals(p.Id, item.Id, StringComparison.OrdinalIgnoreCase))) continue;
                        if (item.Type == ProductType.Mine || item.Type == ProductType.HackingDevice)
                        {
                            if (!c.IncludeHackingProducts || c.Products.Any(p => p.Type == item.Type)) continue;
                        }
                        else if (!c.CompleteProducts) continue;
                        c.Products.Add(item);
                        write = true;
                    }
                }
                if (write) AtomicFile.Write(path, Writer.Serialize(fields.ToDictionary(f => f.Key, f => f.Value.GetValue(c))));
            }
            Validate(c);
            c.Products.RemoveAll(p => c.DisabledProducts.Contains(p.Id, StringComparer.OrdinalIgnoreCase) ||
                (p.Type == ProductType.Mine && !c.MinesEnabled) ||
                (p.Type == ProductType.HackingDevice && !c.HackingEnabled));
        }

        /// <summary>Live config z panelu DEV: zapisuje bieżące wartości całej grupy, do której należy właściwość.</summary>
        internal static void SaveGroupOf(string root, Config c, string property)
        {
            string group = Group(property);
            var fields = typeof(Config).GetProperties().Where(p => p.CanWrite && p.Name != "Debug" && p.Name != "IsEnabled" &&
                p.Name != "ConsoleColors" && Group(p.Name) == group).ToDictionary(p => Naming.Apply(p.Name), p => p.GetValue(c));
            AtomicFile.Write(Path.Combine(root, "systems", group + ".yml"), Writer.Serialize(fields));
        }

        // Aktualizujemy tylko dozwolony klucz główny. Pozostałe wartości i komentarze zostają bez zmian.
        internal static void SaveTabletFlag(string root, string property, bool enabled)
        {
            if (property is not (nameof(Config.IncidentsEnabled) or nameof(Config.SummaryEnabled)
                or nameof(Config.ShowXpHints) or nameof(Config.ShowTopOnRoundEnd)))
                throw new InvalidDataException("Opcja niedostępna w tablecie.");

            string path = Path.Combine(root, "systems", Group(property) + ".yml");
            var yaml = File.ReadAllText(path);
            string key = Naming.Apply(property);
            var pattern = new Regex(@"^(" + Regex.Escape(key) + @":[ \t]*)(?:true|false)(?=[ \t]*(?:#.*)?\r?$)",
                RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant);
            if (pattern.Matches(yaml).Count != 1)
                throw new InvalidDataException("Sprawdź klucz " + key + " w " + Path.GetFileName(path));
            string next = pattern.Replace(yaml, m => m.Groups[1].Value + (enabled ? "true" : "false"));
            var data = Reader.Deserialize<Config>(next);
            if (data == null || (bool)typeof(Config).GetProperty(property).GetValue(data) != enabled)
                throw new InvalidDataException("Nie udało się potwierdzić wartości " + key);
            AtomicFile.Write(path, next);
        }

        private static void Validate(Config c)
        {
            void Unique(IEnumerable<string> ids, string file)
            {
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (ids.Any(id => string.IsNullOrWhiteSpace(id) || !seen.Add(id)))
                    throw new InvalidDataException($"Puste lub powtórzone ID w {file}.yml");
            }
            Unique(c.Products.Select(p => p.Id), "shop");
            Unique(c.Missions.Concat(c.WeeklyMissions).Select(p => p.Id), "missions");
            Unique(c.Cosmetics.Select(p => p.Id), "cosmetics");
            Unique(c.Specializations.Select(p => p.Id), "specializations");
            if (c.IncidentDelay < 0 || c.IncidentInterval < 30 ||
                c.Incidents.Any(x => x.Key == Incident.None || !Enum.IsDefined(typeof(Incident), x.Key) || x.Value == null ||
                    string.IsNullOrWhiteSpace(x.Value.Name) || x.Value.Duration < 5 || x.Value.Duration > 900 || x.Value.Players < 1))
                throw new InvalidDataException("Sprawdź incidents.yml.");
            if (c.GuildPrice < 0 || c.GuildSize < 2 || c.GuildCombatCap < 0 || c.GuildCombatCap > 10 ||
                c.MasteryPerLevel < 1 || c.MasteryPerLevel > 10000 || c.ContractReward < 0 || c.ContractXp < 0 ||
                c.ContractReward > int.MaxValue / 3 || c.ContractXp > int.MaxValue / 3 ||
                c.GuildWeeklyGoal < 1 || c.HonorCooldownHours < 1 || c.HonorCooldownHours > 8760 ||
                c.MarketDiscount < 0 || c.MarketDiscount > 90 || c.ApiRewardCap < 0)
                throw new InvalidDataException("Sprawdź API, gildię, mistrzostwo i rynek.");
            if (c.Specializations.Any(s => s.Amount < 0 || s.Amount > 100) ||
                c.Missions.Concat(c.WeeklyMissions).Any(m => m.Goal < 1 || m.Xp < 0 || m.Coins < 0) ||
                c.DailyReward < 0 || c.DailyStreakBonus < 0 || c.WeeklyCount < 0 || c.MissionsPerDay < 0 ||
                c.MaxLevel < 1 || c.BaseXp < 1 || !(c.XpGrowth > 0 && c.XpGrowth <= 5) ||
                c.Cosmetics.Any(x => (x.Slot == StyleSlot.Kolor || x.Slot == StyleSlot.Tablet ||
                    x.Slot == StyleSlot.Hud || x.Slot == StyleSlot.Animacja) && !System.Text.RegularExpressions.Regex.IsMatch(x.Color ?? "", "^#[0-9a-fA-F]{6}$")))
                throw new InvalidDataException("Sprawdź rozwój, misje, specjalizacje i kolory w zCore/systems.");
            if (!(c.TabletDistance >= .4f && c.TabletDistance <= 1.5f) || c.Products.Any(p => p.Price < 0 || p.PriceIncrease < 0 || p.Limit < 0) ||
                c.Cosmetics.Any(p => p.Price < 0) || c.LotteryTicketPrice < 1 || c.PassPremiumPrice < 0 ||
                c.CratePrice < 0 || c.SkillResetPrice < 0 || c.DuelTaxPercent < 0 || c.DuelTaxPercent > 50 ||
                c.DuelMaxStake < 0 || c.DuelsPerDay < 0 || c.RewardPercent < 0 || c.RewardPercent > 200 ||
                c.GameplayXpPercent < 1 || c.GameplayXpPercent > 200 || c.RepeatKillPercent < 0 || c.RepeatKillPercent > 100 ||
                c.StaminaCap < 0 || c.StaminaCap > 100 || c.HealthCap < 0 || c.SpeedCap < 0 || c.TotalSpeedCap < c.SpeedCap ||
                c.DamageCap < 0 || c.ResistanceCap < 0 || c.CheckpointCap < 0 || c.ActiveUltimateCooldown < 0 ||
                c.BackupDays < 0 || c.BackupDays > 365 || c.ReturnAfterDays < 1 || c.ReturnCooldownDays < 1 ||
                c.SummarySeconds < 1 || c.SummarySeconds > 60 || c.ReturnBonusRounds < 0)
                throw new InvalidDataException("Sprawdź ceny, limity, procenty i czasy w zCore/systems.");
        }
    }

    internal static class AtomicFile
    {
        public static void Write(string path, string content)
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, content);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}

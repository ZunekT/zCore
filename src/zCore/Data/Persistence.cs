using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using Exiled.API.Features;

namespace zCore.Data
{
    public partial class ProfileStore
    {
        private string Root => Path.GetDirectoryName(directory);
        private string Journal => Path.Combine(Root, "pending.yml");

        internal static string GuildFile(string tag)
        {
            if (string.IsNullOrEmpty(tag) || tag.Length < 2 || tag.Length > 5 ||
                tag.Any(c => !(c >= 'A' && c <= 'Z' || c >= '0' && c <= '9')))
                throw new InvalidDataException("Nieprawidłowy tag gildii.");
            return "guild-" + tag + ".yml";
        }

        // Operacje obejmujące kilka plików. Powtórzenie tych samych obrazów po restarcie jest bezpieczne.
        internal void Recover()
        {
            if (!File.Exists(Journal)) return;
            var files = deserializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Journal));
            foreach (var file in files)
            {
                string path;
                if (file.Key is "guilds.yml" or "codes.yml" or "lottery.yml" or "season.yml")
                    path = Path.Combine(Root, file.Key);
                else if (file.Key.StartsWith("guild:", StringComparison.Ordinal))
                {
                    path = Path.Combine(Root, "guilds", GuildFile(file.Key.Substring(6)));
                    if (file.Value == string.Empty)
                    {
                        File.Delete(path);
                        continue;
                    }
                }
                else if (file.Key.StartsWith("receipts:", StringComparison.Ordinal))
                {
                    path = ReceiptPath(file.Key.Substring("receipts:".Length));
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                }
                else if (file.Key.StartsWith("player:", StringComparison.Ordinal))
                    path = GetPath(file.Key.Substring("player:".Length));
                else throw new InvalidDataException("Nieznany wpis w pending.yml.");
                AtomicFile.Write(path, file.Value);
            }
            File.Delete(Journal);
        }

        internal bool Commit(PlayerProfile[] players, string stateName = null, string state = null)
        {
            if (players.Any(p => !p.IsPersistent)) return false;
            foreach (var p in players) FinishWrite(p.UserId);
            try
            {
                Recover();
                var files = players.ToDictionary(p => "player:" + p.UserId, p => serializer.Serialize(p));
                if (stateName != null) files.Add(stateName, state);
                AtomicFile.Write(Journal, serializer.Serialize(files));
            }
            catch (Exception e)
            {
                Log.Error($"Nie udało się zatwierdzić operacji: {e}");
                return false;
            }
            foreach (var p in players)
            {
                p.IsDirty = false;
                ranking[p.UserId] = new RankingEntry(p, config);
                Saved?.Invoke(p);
            }
            try { Recover(); }
            catch (Exception e) { Log.Error($"Operacja zapisana w dzienniku. Ponowię zapis plików: {e}"); }
            return true;
        }

        private string Backups => Path.Combine(Root, "backups");
        private DateTime lastBackup;

        public void Backup(int days, DateTime today)
        {
            if (days <= 0 || lastBackup == today.Date) return;
            FinishWrite();
            try
            {
                Recover();
                string path = Path.Combine(Backups, today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                if (!Directory.Exists(path))
                {
                    string temp = path + ".tmp";
                    Directory.CreateDirectory(temp);
                    foreach (var file in Directory.GetFiles(directory, "*.yml"))
                        File.Copy(file, Path.Combine(temp, Path.GetFileName(file)), true);
                    Directory.Move(temp, path);
                }
                foreach (string folder in Directory.GetDirectories(Backups))
                {
                    if (DateTime.TryParseExact(Path.GetFileName(folder), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var date) && date <= today.Date.AddDays(-days))
                    {
                        foreach (var file in Directory.GetFiles(folder, "*.yml")) File.Delete(file);
                        if (!Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder);
                    }
                }
                lastBackup = today.Date;
            }
            catch (Exception e) { Log.Error($"Błąd kopii profili: {e.Message}"); }
        }

        /// <summary>Backup z panelu DEV: osobny folder z godziną, nie kasowany przez rotację dni.</summary>
        internal string BackupNow()
        {
            FinishWrite();
            try
            {
                Recover();
                string path = Path.Combine(Backups, DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture));
                Directory.CreateDirectory(path);
                foreach (var file in Directory.GetFiles(directory, "*.yml"))
                    File.Copy(file, Path.Combine(path, Path.GetFileName(file)), true);
                return path;
            }
            catch (Exception e)
            {
                Log.Error($"Backup z panelu: {e.Message}");
                return null;
            }
        }

        internal IEnumerable<string> BackupFolders() => Directory.Exists(Backups)
            ? Directory.GetDirectories(Backups).Select(Path.GetFileName).OrderByDescending(x => x).Take(10)
            : Enumerable.Empty<string>();

        public bool Restore(string[] args, out string response)
        {
            response = "zcore przywroc RRRR-MM-DD UserId tak • tylko offline. Obecny profil zostanie zachowany jako .bak.";
            if (args.Length != 3 || args[2] != "tak" || !DateTime.TryParseExact(args[0], "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) return false;
            string id = args[1];
            if (IsLoaded(id) || deferred.ContainsKey(id) || Player.List.Any(p => p.UserId == id)) return false;
            try
            {
                Recover();
                string target = GetPath(id);
                string source = Path.Combine(Backups, args[0], Path.GetFileName(target));
                var p = Read(source);
                if (p.UserId != id) return false;
                if (File.Exists(target)) File.Copy(target, target + "." + DateTime.UtcNow.Ticks + ".bak");
                AtomicFile.Write(target, File.ReadAllText(source));
                ranking[id] = new RankingEntry(p, config);
                IndexAwards(id, p.Achievements);
                response = $"Przywrócono profil {id} z {args[0]}.";
                Log.Info(response);
                return true;
            }
            catch (Exception e) { response = "Nie przywrócono profilu. " + e.Message; return false; }
        }
    }
}

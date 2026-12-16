using InventorySystem.Items;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Exiled.API.Features;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace zCore.Data
{
    /// <summary>Profile graczy: jeden plik YAML na gracza, a profile graczy online trzymane w pamięci.</summary>
    public partial class ProfileStore
    {
        private readonly string directory;
        private readonly Config config;
        private readonly Dictionary<string, PlayerProfile> loaded = new Dictionary<string, PlayerProfile>();
        // Stan poprzedniej sesji, którego nie wolno połączyć z aktywnym profilem DNT.
        private readonly Dictionary<string, PlayerProfile> deferred = new();
        private readonly Dictionary<string, RankingEntry> ranking = new Dictionary<string, RankingEntry>();

        private readonly ISerializer serializer = new SerializerBuilder()
            .WithNamingConvention(UnderscoredNamingConvention.Instance)
            .Build();

        private readonly IDeserializer deserializer = new DeserializerBuilder()
            .WithNamingConvention(UnderscoredNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();

        public ProfileStore(string directory, Config config = null)
        {
            this.directory = directory;
            this.config = config;
            Directory.CreateDirectory(directory);
            Recover();
            LoadRanking();
            Saved += p => IndexAwards(p.UserId, p.Achievements);
        }

        internal API.CoreApi Extensions { get; set; }
        internal event Action<PlayerProfile> Saved;
        /// <summary>Wywoływane raz po wczytaniu profilu do pamięci.</summary>
        public event Action<PlayerProfile> Loaded;

        /// <summary>Numer trwającego sezonu. Ranking sezonu pomija profile z wcześniejszych.</summary>
        public int Season { get; set; }

        public List<PlayerProfile> LoadedProfiles => loaded.Values.ToList();

        internal PlayerProfile Cached(string id) => loaded.TryGetValue(id, out var p) ? p : null;

        public bool IsLoaded(string userId) => loaded.ContainsKey(userId);

        public int GetHighestSeason() => ranking.Values.Select(e => e.Season).DefaultIfEmpty(0).Max();

        /// <summary>Zwraca profil gracza albo null dla hosta, NPC i graczy bez UserId.</summary>
        public PlayerProfile Get(Player player)
        {
            if (player == null || player.IsHost || player.IsNPC || string.IsNullOrEmpty(player.UserId))
                return null;

            return Get(player.UserId, player.Nickname, player.DoNotTrack);
        }

        public PlayerProfile Get(string userId, string nickname, bool doNotTrack)
        {
            loaded.TryGetValue(userId, out PlayerProfile profile);
            if (doNotTrack && profile?.IsPersistent == true)
            {
                FinishWrite(userId);
                if (profile.IsDirty) deferred[userId] = profile;
                profile = null;
            }
            if (profile == null)
            {
                // Danych graczy z włączonym Do Not Track nie wolno trwale zapisywać.
                if (doNotTrack) profile = new PlayerProfile { IsPersistent = false };
                else if (deferred.TryGetValue(userId, out profile)) deferred.Remove(userId);
                else profile = Load(userId);
                profile.UserId = userId;
                profile.Nickname = nickname;
                loaded[userId] = profile;

                if (doNotTrack)
                {
                    ranking.Remove(userId);
                    IndexAwards(userId, null);
                }
                else if (profile.IsPersistent && string.IsNullOrEmpty(profile.Career.CardNumber))
                {
                    profile.Career.CardNumber = Guid.NewGuid().ToString("N").Substring(0, 10).ToUpperInvariant();
                    profile.IsDirty = true;
                }

                if (profile.IsPersistent && profile.Career.Receipts.Count > 0) RecordReceipt(profile);
                Loaded?.Invoke(profile);
            }

            profile.Nickname = nickname;
            return profile;
        }

        public void Save(PlayerProfile profile)
        {
            if (!profile.IsPersistent)
            {
                profile.IsDirty = false;
                return;
            }

            FinishWrite(profile.UserId);

            try
            {
                Recover();
                AtomicFile.Write(GetPath(profile.UserId), serializer.Serialize(profile));
                profile.IsDirty = false;
                if (deferred.TryGetValue(profile.UserId, out var previous) && previous == profile)
                {
                    deferred.Remove(profile.UserId);
                    return;
                }
                ranking[profile.UserId] = new RankingEntry(profile, config);
                Saved?.Invoke(profile);
            }
            catch (Exception e)
            {
                profile.IsDirty = true;
                Log.Error($"Nie udało się zapisać profilu {profile.UserId}: {e}");
            }
        }

        public void SaveAll()
        {
            StopQueue();
            RetryDeferred();
            foreach (PlayerProfile profile in loaded.Values.Where(p => p.IsDirty).ToList())
                Save(profile);
        }

        /// <summary>Zapisuje i usuwa profil z pamięci. Jeśli zapis się nie uda, profil zostaje do kolejnej próby.</summary>
        public void Unload(string userId, bool leaving = false)
        {
            if (userId == null || !loaded.TryGetValue(userId, out PlayerProfile profile))
                return;

            FinishWrite(userId);
            if (leaving && profile.IsPersistent)
            {
                profile.LastSeenUtc = DateTime.UtcNow.Ticks;
                profile.IsDirty = true;
            }
            if (profile.IsDirty)
                Save(profile);

            if (!profile.IsDirty)
                loaded.Remove(userId);
        }

        private void RetryDeferred()
        {
            foreach (var old in deferred.Values.ToArray()) Save(old);
        }

        public void UnloadAll()
        {
            StopQueue();
            RetryDeferred();
            foreach (string userId in loaded.Keys.ToList())
                Unload(userId);
        }

        /// <summary>Wszyscy zapisani gracze, także offline, posortowani malejąco.</summary>
        public List<RankingEntry> GetRanking(RankingType type)
        {
            foreach (PlayerProfile profile in loaded.Values.Where(p => p.IsPersistent))
                ranking[profile.UserId] = new RankingEntry(profile, config);

            switch (type)
            {
                case RankingType.Coins:
                    return ranking.Values.OrderByDescending(e => e.Coins).ToList();
                case RankingType.Kills:
                    return ranking.Values.OrderByDescending(e => e.Kills).ToList();
                case RankingType.Season:
                    return ranking.Values.Where(e => e.Season == Season && e.SeasonXp > 0).OrderByDescending(e => e.SeasonXp).ToList();
                default:
                    return ranking.Values.OrderByDescending(e => e.Prestige).ThenByDescending(e => e.Level).ThenByDescending(e => e.Xp).ToList();
            }
        }

        private void LoadRanking()
        {
            foreach (string path in Directory.GetFiles(directory, "*.yml"))
            {
                try
                {
                    PlayerProfile profile = Read(path);

                    if (!string.IsNullOrEmpty(profile.UserId))
                    {
                        ranking[profile.UserId] = new RankingEntry(profile, config);
                        IndexAwards(profile.UserId, profile.Achievements);
                    }
                }
                catch (Exception e)
                {
                    Log.Warn($"Pomijam w rankingu nieczytelny profil {path}: {e.Message}");
                }
            }
        }

        private PlayerProfile Load(string userId)
        {
            string path = GetPath(userId);

            try
            {
                Recover();
                return File.Exists(path) ? Read(path) : new PlayerProfile();
            }
            catch (Exception e)
            {
                // Nie nadpisujemy pliku, którego nie umiemy odczytać - dane gracza da się wtedy odzyskać ręcznie.
                Log.Error($"Nie udało się odczytać {path}. Gracz dostaje tymczasowy profil, plik zostaje nietknięty: {e}");
                return new PlayerProfile { IsPersistent = false };
            }
        }

        private PlayerProfile Read(string path)
        {
            PlayerProfile profile = deserializer.Deserialize<PlayerProfile>(File.ReadAllText(path));

            if (profile == null)
                throw new InvalidDataException("Plik jest pusty.");

            profile.Career ??= new Career();
            profile.Career.Normalize();
            profile.Level = Math.Max(1, profile.Level);
            profile.PermanentPurchases = profile.PermanentPurchases ?? new Dictionary<string, int>();
            profile.MinimapOptions ??= new Dictionary<string, bool>();
            profile.StartItems = profile.StartItems ?? new List<ItemType>();
            profile.Achievements = profile.Achievements ?? new List<string>();
            profile.History = profile.History ?? new List<string>();
            profile.Collection ??= new List<string>();
            profile.Secrets ??= new List<string>();
            profile.Weekly ??= new List<MissionProgress>();
            profile.Missions = profile.Missions ?? new List<MissionProgress>();
            profile.Skills = profile.Skills ?? new Dictionary<string, int>();
            profile.SkillSets = profile.SkillSets ?? new List<SkillSet>();
            profile.ClaimedRewards = profile.ClaimedRewards ?? new List<string>();
            profile.Notices = profile.Notices ?? new List<string>();
            return profile;
        }

        private string GetPath(string userId)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string name = new string(userId.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
            return Path.Combine(directory, name + ".yml");
        }
    }
}

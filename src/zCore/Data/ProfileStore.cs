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
        }

        internal event Action<PlayerProfile> Saved;
        /// <summary>Wywoływane raz po wczytaniu profilu do pamięci.</summary>
        public event Action<PlayerProfile> Loaded;

        /// <summary>Numer trwającego sezonu. Ranking sezonu pomija profile z wcześniejszych.</summary>
        public int Season { get; set; }

        public List<PlayerProfile> LoadedProfiles => loaded.Values.ToList();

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
            if (!loaded.TryGetValue(userId, out PlayerProfile profile))
            {
                // Danych graczy z włączonym Do Not Track nie wolno trwale zapisywać.
                profile = doNotTrack ? new PlayerProfile { IsPersistent = false } : Load(userId);
                profile.UserId = userId;
                profile.Nickname = nickname;
                loaded[userId] = profile;

                if (doNotTrack)
                    ranking.Remove(userId);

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

            string path = GetPath(profile.UserId);
            string temp = path + ".tmp";

            try
            {
                Recover();
                // Zapis przez plik tymczasowy, żeby crash w trakcie nie uszkodził profilu.
                File.WriteAllText(temp, serializer.Serialize(profile));

                if (File.Exists(path))
                    File.Replace(temp, path, null);
                else
                    File.Move(temp, path);

                profile.IsDirty = false;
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
            foreach (PlayerProfile profile in loaded.Values.Where(p => p.IsDirty).ToList())
                Save(profile);
        }

        /// <summary>Zapisuje i usuwa profil z pamięci. Jeśli zapis się nie uda, profil zostaje do kolejnej próby.</summary>
        public void Unload(string userId, bool leaving = false)
        {
            if (userId == null || !loaded.TryGetValue(userId, out PlayerProfile profile))
                return;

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

        public void UnloadAll()
        {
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
                        ranking[profile.UserId] = new RankingEntry(profile, config);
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

            if (!File.Exists(path))
                return new PlayerProfile();

            try
            {
                return Read(path);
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

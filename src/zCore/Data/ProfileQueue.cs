using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Exiled.API.Features;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace zCore.Data
{
    public partial class ProfileStore
    {
        private readonly Queue<string> waiting = new();
        private readonly HashSet<string> queued = new();
        private readonly ISerializer background = new SerializerBuilder()
            .WithNamingConvention(UnderscoredNamingConvention.Instance).Build();
        private Task<PlayerProfile> writing;
        private PlayerProfile current;
        internal int PendingSaves => queued.Count + (writing == null ? 0 : 1);
        /// <summary>Dla panelu DEV: kiedy ostatni zapis w tle się udał i ile się nie udało.</summary>
        internal DateTime LastSave { get; private set; }
        internal int SaveErrors { get; private set; }

        // Kolejka zawiera wyłącznie ID. Kopię tworzymy dopiero przy rozpoczęciu zapisu.
        internal void ScheduleSaves()
        {
            RetryDeferred();
            foreach (var p in loaded.Values)
                if (p.IsDirty && p.IsPersistent && queued.Add(p.UserId)) waiting.Enqueue(p.UserId);
        }

        // Główny wątek obsługuje maksymalnie jeden nowy profil na przebieg.
        internal void Pump()
        {
            if (writing != null && !writing.IsCompleted) return;
            FinishWrite();
            while (waiting.Count > 0)
            {
                string id = waiting.Dequeue();
                queued.Remove(id);
                var p = Cached(id);
                if (p == null || !p.IsPersistent || !p.IsDirty) continue;
                Recover();
                var snapshot = p.Snapshot();
                var path = GetPath(id);
                writing = Task.Run(() =>
                {
                    AtomicFile.Write(path, background.Serialize(snapshot));
                    return snapshot;
                });
                current = p;
                p.IsDirty = false;
                break;
            }
        }

        // Na tej samej ścieżce nie mogą jednocześnie pisać zadanie w tle i dziennik transakcji.
        private void FinishWrite(string id = null)
        {
            if (writing == null || (id != null && current.UserId != id)) return;
            var p = current;
            PlayerProfile written;
            try
            {
                written = writing.GetAwaiter().GetResult();
            }
            catch (Exception e)
            {
                p.IsDirty = true;
                SaveErrors++;
                Log.Error($"Zapis w tle nie powiódł się. Ponowię zapis profilu {p.UserId}: {e.Message}");
                return;
            }
            finally
            {
                writing = null;
                current = null;
            }
            LastSave = DateTime.Now;
            if (!p.IsDirty)
            {
                ranking[p.UserId] = new RankingEntry(written, config);
                Saved?.Invoke(written);
            }
        }

        private void StopQueue()
        {
            FinishWrite();
            waiting.Clear();
            queued.Clear();
        }
    }

    public partial class PlayerProfile
    {
        // Wątek YAML dostaje własne kolekcje, łącznie z elementami zagnieżdżonymi.
        internal PlayerProfile Snapshot()
        {
            var p = (PlayerProfile)MemberwiseClone();
            p.Career = Career.Snapshot();
            p.Collection = new(Collection);
            p.Secrets = new(Secrets);
            p.Weekly = Weekly.Select(CloneMission).ToList();
            p.StartItems = new(StartItems);
            p.PermanentPurchases = new(PermanentPurchases);
            p.MinimapOptions = new(MinimapOptions);
            p.Achievements = new(Achievements);
            p.Missions = Missions.Select(CloneMission).ToList();
            p.Skills = new(Skills);
            p.SkillSets = SkillSets.Select(s => new SkillSet
            {
                Name = s.Name, Slot = s.Slot, Skills = new(s.Skills), Ultimate = s.Ultimate
            }).ToList();
            p.ClaimedRewards = new(ClaimedRewards);
            p.Notices = new(Notices);
            p.History = new(History);
            return p;
        }

        private static MissionProgress CloneMission(MissionProgress m) =>
            new() { Id = m.Id, IsDone = m.IsDone, Progress = m.Progress };
    }

    public sealed partial class Career
    {
        internal Career Snapshot()
        {
            var c = (Career)MemberwiseClone();
            c.Showcase = new(Showcase);
            c.AppOrder = new(AppOrder);
            c.HudHidden = new(HudHidden);
            c.Mail = new(Mail);
            c.Roles = Roles.ToDictionary(x => x.Key, x => x.Value.Copy());
            c.SpecialtyRounds = new(SpecialtyRounds);
            c.Training = new(Training);
            c.Alternative = new(Alternative);
            c.ExtensionBalances = new(ExtensionBalances);
            c.ExtensionProducts = new(ExtensionProducts);
            c.ExtensionAchievements = new(ExtensionAchievements);
            c.Receipts = new(Receipts);
            c.Favorites = new(Favorites);
            c.Rounds = new(Rounds);
            c.Honor = new(Honor);
            c.Endorsed = new(Endorsed);
            c.Styles = new(Styles);
            c.Shared = new(Shared);
            c.GuildCredits = GuildCredits.Select(x => new GuildCredit
            {
                LocalTicks = x.LocalTicks, Season = x.Season, Tag = x.Tag
            }).ToList();
            return c;
        }
    }
}

using zCore;
using zCore.API;
using zCore.Data;
using zCore.Features;

internal static class PersistenceChecks
{
    internal static void Run(string root, Action<bool, string> check)
    {
        CardChecks(Path.Combine(root, "cards"), check);
        ResetChecks(Path.Combine(root, "reset"), check);
        var stats = new Administration.Samples();
        for (int i = 1; i <= 600; i++) stats.Add(i);
        check(stats.Describe(0).Contains("P95 570") && stats.Describe(0).Contains("P99 594"), "profiling percentiles");
        stats.Add(999);
        check(stats.Describe(long.MaxValue / 2).Contains("max 999"), "profile samples roll over");
        ReceiptChecks(Path.Combine(root, "receipts"), check);
        QueueChecks(Path.Combine(root, "queue"), check);
        GuildChecks(Path.Combine(root, "guild"), check);
        SeasonChecks(Path.Combine(root, "season"), check);
        var config = new Config();
        var dir = Path.Combine(root, "players");
        var store = new ProfileStore(dir, config);
        var wallet = new Wallet(Path.Combine(root, "logs"));
        var api = new CoreApi(store, wallet, 100);

        foreach (var id in new[] { "normal", "failed" })
        {
            var old = store.Get(id, "Before", false);
            old.Coins = 10;
            store.Save(old);
            string file = Path.Combine(dir, id + ".yml");
            if (id == "failed")
            {
                old.Coins = 13;
                Directory.CreateDirectory(file + ".tmp");
            }
            store.Unload(id, true);
            var anon = store.Get(id, "PrivateNick", true);
            check(!anon.IsPersistent && anon != old && !api.Rewards.Apply(anon, 2, "audit:test"),
                id + " exit followed by DNT isolates profile and blocks rewards");
            check(store.Get(id, "PrivateNick", true) == anon && !store.GetRanking(RankingType.Coins).Any(x => x.UserId == id),
                id + " DNT cache and ranking");
            if (id == "failed") Directory.Delete(file + ".tmp");
            anon.Coins = 999;
            anon.IsDirty = true;
            store.SaveAll();
            check(!File.ReadAllText(file).Contains("PrivateNick") &&
                new ProfileStore(dir).Get(id, "read", false).Coins == (id == "failed" ? 13 : 10) &&
                !store.GetRanking(RankingType.Coins).Any(x => x.UserId == id), id + " retry writes only pre-DNT changes");
            store.Unload(id, true);
        }
    }

    private static void SeasonChecks(string root, Action<bool, string> check)
    {
        var config = new Config { PassEnabled = false, RewardPercent = 100 };
        var dir = Path.Combine(root, "players");
        var path = Path.Combine(root, "season.yml");
        var store = new ProfileStore(dir, config);
        var wallet = new Wallet(Path.Combine(root, "logs"));
        Seasons Open() => new Seasons(config, path, store, wallet, new BattlePass(config, store, null, wallet, null));
        var seasons = Open();
        var winner = store.Get("first", "First", false);
        var other = store.Get("second", "Second", false);
        winner.SeasonXp = 30;
        other.SeasonXp = 20;
        store.SaveAll();
        Directory.CreateDirectory(path + ".tmp");
        check(!seasons.TryEnd() && seasons.Number == 1 && winner.Coins == 0 && other.SeasonXp == 20,
            "failure to persist season does not switch ranking or pay");
        Directory.Delete(path + ".tmp");
        string block = Path.Combine(dir, "first.yml.tmp");
        Directory.CreateDirectory(block);
        check(seasons.TryEnd() && seasons.Number == 2 && seasons.PendingCount == 1 &&
            winner.Coins == 300 && other.Coins == 0 && !seasons.TryEnd(), "interrupted payout preserves queue");
        Directory.Delete(block);
        config.SeasonRewards.Clear();
        for (int i = 0; i < 2; i++)
        {
            store = new ProfileStore(dir, config);
            seasons = Open();
            winner = store.Get("first", "First", false);
            other = store.Get("second", "Second", false);
            check(seasons.Number == 2 && seasons.PendingCount == 0 && winner.Coins == 300 && other.Coins == 200 &&
                winner.Notices.Count == 1 && other.Notices.Count == 1 && other.SeasonXp == 0,
                $"recovery pays original amounts exactly once, restart {i+1}");
        }
    }

    private static void QueueChecks(string root, Action<bool, string> check)
    {
        var dir = Path.Combine(root, "players");
        var store = new ProfileStore(dir);
        var wallet = new Wallet(Path.Combine(root, "logs"));
        var p = store.Get("account", "Player", false);
        var dnt = store.Get("private", "Hidden", true);
        p.Coins = 30;
        p.SkillSets.Add(new SkillSet { Skills = new() { ["demo"] = 1 } });
        p.Missions.Add(new MissionProgress { Progress = 3 });
        p.Career.Training["test"] = 8;
        dnt.IsDirty = p.IsDirty = true;
        store.ScheduleSaves();
        store.ScheduleSaves();
        check(store.PendingSaves == 1, "coalesce scheduled profiles and omit DNT");
        store.Pump();
        p.SkillSets[0].Skills["demo"]++;
        p.Missions[0].Progress++;
        p.Career.Training["test"]++;
        p.IsDirty = true;
        void Drain()
        {
            if (!SpinWait.SpinUntil(() => { store.Pump(); return store.PendingSaves == 0; }, 5000))
                throw new TimeoutException("Profile queue");
        }
        Drain();
        PlayerProfile Read() => new ProfileStore(dir).Get("account", "Player", false);
        var old = Read();
        check(old.SkillSets[0].Skills["demo"] == 1 && old.Missions[0].Progress == 3 &&
            old.Career.Training["test"] == 8 && p.IsDirty, "snapshot isolates nested mutations and preserves newer dirty state");
        store.ScheduleSaves();
        store.Pump();
        check(wallet.Settle(store, "test", null, null, (p, 5)) && Read().Coins == 35 && store.PendingSaves == 0,
            "synchronous transaction supersedes background save");
        var block = Path.Combine(dir, "account.yml.tmp");
        Directory.CreateDirectory(block);
        p.Coins = 55;
        p.IsDirty = true;
        store.ScheduleSaves();
        store.Pump();
        Drain();
        check(p.IsDirty && Read().Coins == 35, "failed background save preserves old file and dirty flag");
        Directory.Delete(block);
        store.ScheduleSaves();
        store.Pump();
        store.UnloadAll();
        check(Read().Coins == 55 && store.PendingSaves == 0 && !File.Exists(Path.Combine(dir, "private.yml")),
            "shutdown drains queue and leaves DNT offline");
    }

    private static void GuildChecks(string root, Action<bool, string> check)
    {
        var cfg = new Config();
        var dir = Path.Combine(root, "players");
        var store = new ProfileStore(dir);
        var wallet = new Wallet(Path.Combine(root, "logs"));
        var legacy = Path.Combine(root, "guilds.yml");
        string initial = new YamlDotNet.Serialization.SerializerBuilder().Build().Serialize(new[]
        {
            new Guild { Tag = "AB", Name = "One", Owner = "a", Members = new() { "a" } },
            new Guild { Tag = "CD", Name = "Two", Owner = "b", Members = new() { "b" } }
        });
        File.WriteAllText(legacy, initial);
        var guilds = new Guilds(cfg, store, wallet, root);
        var p = store.Get("a", "Player", false);
        var untouched = Path.Combine(root, "guilds", "guild-CD.yml");
        var date = File.GetLastWriteTimeUtc(untouched);
        check(guilds.Of(p)?.Tag == "AB" && File.Exists(untouched) && File.ReadAllText(legacy) == initial,
            "legacy guilds imported with source intact");
        string block = Path.Combine(root, "pending.yml.tmp");
        Directory.CreateDirectory(block);
        guilds.Advance(p, 1);
        check(guilds.Of(p).Xp == 0 && p.Career.GuildCredits.Count == 1 && !guilds.Leave(p),
            "failed guild transaction retains pending credit and membership");
        Directory.Delete(block);
        for (int i = 0; i < 2; i++)
        {
            store = new ProfileStore(dir);
            guilds = new Guilds(cfg, store, wallet, root);
            p = store.Get("a", "Player", false);
            check(guilds.Of(p).Xp == 10 && p.Career.GuildCredits.Count == 0 &&
                File.GetLastWriteTimeUtc(untouched) == date, "guild credit recovered once without rewriting other guilds");
        }
        check(guilds.Leave(p), "last player leaves migrated guild");
        store = new ProfileStore(dir);
        guilds = new Guilds(cfg, store, wallet, root);
        check(guilds.Of(store.Get("a", "Player", false)) == null &&
            guilds.Of(store.Get("b", "Other", false)).Tag == "CD", "dissolved guild is not reimported");
    }

    private static void ReceiptChecks(string root, Action<bool, string> check)
    {
        var dir = Path.Combine(root, "players");
        var store = new ProfileStore(dir);
        var wallet = new Wallet(Path.Combine(root, "logs"));
        var p = store.Get("sample", "Player", false);
        p.Career.Receipts = Enumerable.Range(1, 2000).Select(i => "demo:" + i).ToList();
        store.Save(p);
        store = new ProfileStore(dir);
        var api = new CoreApi(store, wallet, 100);
        p = store.Get("sample", "Player", false);
        check(!api.Rewards.Apply(p, 5, "demo:1") && !api.Rewards.Apply(p, 5, "demo:2000") &&
            p.Career.Receipts.Count == 0 && p.Career.ReceiptCount == 2000 &&
            !File.ReadAllText(Path.Combine(dir, "sample.yml")).Contains("demo:1"), "migrate 2000 receipts outside regular saves");
        var block = Path.Combine(root, "pending.yml.tmp");
        Directory.CreateDirectory(block);
        check(!api.Rewards.Apply(p, 10, "new:1") && p.Coins == 0 && p.Career.ReceiptCount == 2000, "API failed commit rolls back key and balance");
        Directory.Delete(block);
        check(api.Rewards.Apply(p, 10, "new:1") && p.Coins == 10 && !api.Rewards.Apply(p, 10, "new:1"), "API grant retries once");
        File.Delete(Path.Combine(root, "receipts", "sample.txt"));
        check(!api.Rewards.Apply(p, 10, "new:1") && p.Coins == 10, "missing receipt ledger fails closed");
    }

    private static void ResetChecks(string root, Action<bool, string> check)
    {
        var config = new Config { SkillResetPrice = 50 };
        var dir = Path.Combine(root, "players");
        var store = new ProfileStore(dir);
        var wallet = new Wallet(Path.Combine(root, "logs"));
        var tree = new SkillTree(config, store, null, wallet);
        var p = store.Get("sample", "Player", false);
        var key = config.SkillTree.First().Id;
        p.Season = 1;
        p.Coins = 50;
        p.Skills[key] = 1;
        check(tree.ResetPrice(p) == 0 && tree.TryReset(p, out _) && p.Coins == 50 && tree.ResetPrice(p) == 50,
            "first seasonal reset is free");
        store = new ProfileStore(dir);
        p = store.Get("sample", "Player", false);
        tree = new SkillTree(config, store, null, wallet);
        p.Skills[key] = 1;
        string block = Path.Combine(root, "pending.yml.tmp");
        Directory.CreateDirectory(block);
        check(!tree.TryReset(p, out _) && p.Coins == 50 && p.Skills.Count == 1, "reset rolls back after failed write");
        Directory.Delete(block);
        check(tree.TryReset(p, out _) && p.Coins == 0 && p.Skills.Count == 0, "paid reset after restart");
        p.Season++;
        p.Skills[key] = 1;
        check(tree.TryReset(p, out _) && p.Coins == 0, "next season renews free reset");
    }

    private static void CardChecks(string root, Action<bool, string> check)
    {
        var c = new Config();
        var dir = Path.Combine(root, "players");
        var store = new ProfileStore(dir);
        var p = store.Get("owner", "Player", false);
        var q = store.Get("second", "Second", false);
        var dnt = store.Get("private", "Private", true);
        string number = p.Career.CardNumber;
        check(number.Length == 10 && q.Career.CardNumber != number && dnt.Career.CardNumber == null &&
            !Career.Visible(dnt), "unique card numbers and DNT exclusion");
        p.Career.HideCard = true;
        check(!Career.Visible(p), "hidden player card");
        p.Career.HideCard = false;
        for (int i = 0; i < 36; i++) p.Career.RecordRound(i.ToString(), c.Specializations[i % 3 == 0 ? 1 : 0].Id);
        p.Career.Role("ClassD").Minutes = 23;
        check(p.Career.Rounds.Count == 30 && p.Career.Rounds.First() == "35" && p.Career.Rounds.Last() == "6" &&
            p.Career.Favorite(c) == c.Specializations[0].Name, "30 latest rounds and most played specialty");
        var badges = Enumerable.Range(1, 6).Select(i => new Cosmetic { Id = "demo" + i, Name = "Badge" + i,
            Slot = StyleSlot.Odznaka }).ToArray();
        c.Cosmetics.AddRange(badges);
        check(badges.Take(5).All(x => p.Career.ToggleBadge(p, x)) && !p.Career.ToggleBadge(p, badges[5]),
            "showcase limit");
        check(p.Career.ToggleBadge(p, badges[0]) && p.Career.ToggleBadge(p, badges[5]) &&
            !p.Career.ToggleBadge(p, new Cosmetic { Id = "not-a-badge" }), "showcase removal and type validation");
        badges[5].Price = 100;
        check(!p.Career.Badges(c, p).Contains("Badge6") && p.Career.ToggleBadge(p, badges[5]) &&
            !p.Career.ToggleBadge(p, badges[5]), "unowned badges remain hidden");
        var keys = c.AchievementPaths.SelectMany(a => a.Tiers.Select(t => (Key: a.GetKey(t), t.Name))).Take(2).ToArray();
        p.Achievements.AddRange(keys.Select(k => k.Key));
        q.Achievements.Add(keys[0].Key);
        store.SaveAll();
        store = new ProfileStore(dir);
        p = store.Get("owner", "Player", false);
        check(Career.Visible(p) && p.Career.CardNumber == number && p.Career.Roles["ClassD"].Minutes == 23 &&
            p.Career.Showcase.Count == 4 && p.Career.Rounds.Count == 30, "card data persists");
        check(store.Rarest(p, c).First() == (keys[1].Name, 1) && store.Rarest(p, c).Last().Owners == 2,
            "rarity based on owners including offline users");
        store.Get("second", "Anonymous", true);
        check(store.Rarest(p, c).All(x => x.Owners == 1), "DNT profile removed from achievement counts");
        p.IsDirty = true;
        store.ScheduleSaves();
        store.Pump();
        p.Career.Role("ClassD").Minutes++;
        p.IsDirty = true;
        store.SaveAll();
        check(new ProfileStore(dir).Get("owner", "Player", false).Career.Roles["ClassD"].Minutes == 24,
            "newer role statistics survive queue drain");
    }
}

using zCore;
using zCore.API;
using zCore.Features;
using zCore.Data;
using PlayerRoles;

internal static class Version2Checks
{
    internal static void Run(string root, Config c, Action<bool, string> check)
    {
        string path = Path.Combine(root, "players");
        var profiles = new ProfileStore(path, c) { Season = 1 };
        var wallet = new Wallet(Path.Combine(root, "logs"));
        var report = new EconomyReport(root, profiles, wallet);
        var guilds = new Guilds(c, profiles, wallet, root);
        var api = new CoreApi(profiles, wallet, c.ApiRewardCap);
        var p = profiles.Get("alpha", "Alfa", false);
        var q = profiles.Get("beta", "Beta", false);
        var r = profiles.Get("gamma", "Gamma", false);
        var dnt = profiles.Get("dnt", "DNT", true);

        var app = new TabletApp("demo.stats", "Statystyki", _ => "Test");
        var handle = api.Tablet.Register(app);
        bool duplicate = false;
        try { api.Tablet.Register(app); } catch (ArgumentException) { duplicate = true; }
        check(api.Version == 1 && duplicate && api.Tablet.Items.Count == 1, "unique API registration");
        handle.Dispose();
        using var next = api.Tablet.Register(app);
        handle.Dispose();
        check(api.Tablet.Has(app), "stale handle cannot remove newer app");
        using var scenario = api.Events.Register(new RoundEvent("demo.event", "Event", () => {}, () => {}, 800));
        using var contract = api.Contracts.Register(new Contract("demo.test", "Cel", _ => true, _ => false));
        check(api.Events.Items.Single().Seconds == 600 && api.Contracts.Items.Count == 1, "extension limits");
        check(!api.Rewards.Apply(dnt, 5, "demo:1") && !api.Rewards.Apply(p, 101, "demo:1") &&
            !api.Rewards.Apply(p, 0, "demo:1") && !api.Rewards.Apply(p, 5, "bad key"), "API grant validation");
        check(api.Rewards.Apply(p, 10, "demo:1") && !api.Rewards.Apply(p, 10, "demo:1") &&
            api.Rewards.Apply(q, 10, "demo:1") && p.Coins == 10, "API grant once per profile");
        var snapshot = new ProfileView(p);
        check(snapshot.Coins == 10 && snapshot.MasteryPoints == 0 && snapshot.Level == p.Level, "profile snapshot");
        bool reserved = false;
        try { new RoundEvent("blackout", "my event", () => {}, () => {}); }
        catch (ArgumentException) { reserved = true; }
        check(reserved, "API event ID cannot shadow a built-in scenario");
        api.Close();
        check(!api.Rewards.Apply(p, 1, "demo:2") && api.Tablet.Items.Count + api.Events.Items.Count +
            api.Contracts.Items.Count == 0, "API teardown");

        var settings = Path.Combine(root, "systems");
        Directory.CreateDirectory(settings);
        var cosmetics = Path.Combine(settings, "cosmetics.yml");
        File.WriteAllText(cosmetics, "cosmetics:\n- id: noc\n  name: Moja noc\n  price: 37\n");
        var migrated = new Config();
        SystemSettings.Load(migrated, root);
        migrated = new Config();
        SystemSettings.Load(migrated, root);
        check(migrated.Cosmetics.Count == 151 && migrated.Cosmetics.Single(x => x.Id == "noc").Price == 37,
            "custom collection preserved during repeated upgrades");
        File.WriteAllText(Path.Combine(settings, "social.yml"), "guild_combat_cap: 22\n");
        bool rejected = false;
        try { SystemSettings.Load(new Config(), root); } catch (InvalidDataException) { rejected = true; }
        check(rejected, "invalid guild combat config rejected");
        var invalid = new Career { HudAnchor = -1, Training = null, Styles = null };
        invalid.Normalize();
        check(invalid.HudAnchor == 0 && invalid.Styles.Count == 0 && invalid.Training.Count == 0, "safe career defaults");
        var rendered = Tablet.Layout(0, 0, 2, 20, new[] {new ShopProduct { Name = "<b>abc</b>\nDEF" }}, _ => "5 zC", "Enter");
        check(rendered.Contains("abc DEF") && !rendered.Contains("<b>abc"), "tablet row sanitization");
        var catalog = Wardrobe.Catalog().ToList();
        check(c.Cosmetics.Select(x => x.Id).Distinct().Count() == 171 && catalog.Count == 150 &&
            Enum.GetValues<StyleSlot>().Select(slot => catalog.Count(i => i.Slot == slot))
                .SequenceEqual(new[] {50,30,20,15,15,10,10}), "cosmetic types and YAML merge");
        var monday = new DateTime(2026,1,5);
        var rotating = catalog.First(x => x.Rotating);
        check(Wardrobe.Week(monday) == Wardrobe.Week(monday.AddDays(6)) &&
            Enumerable.Range(0, 3).Count(i => Wardrobe.OnSale(rotating, monday.AddDays(i * 7), 1)) == 1, "weekly offer cycle");
        var seasonal = catalog.First(x => x.SeasonCycle == 2);
        check(!Wardrobe.OnSale(seasonal, monday, 1) && Wardrobe.OnSale(seasonal, monday, 2), "seasonal offer cycle");
        var score = new RoundReport.Score { Minutes = 25, Escapes = 1, Hacks = 8, Purchases = 10, Missions = 3 };
        foreach (var spec in c.Specializations)
            if (Mastery.Train(c, r, spec.Id, score) is < 1 or > 30) throw new Exception(spec.Id);
        check(r.Career.Training.Count == 25 && Mastery.Train(c, dnt, "straznik", score) == 0, "25 mastery tracks + DNT");
        var selected = c.Specializations.Single(x => x.Id == "straznik");
        p.Career.Training[selected.Id] = 19 * c.MasteryPerLevel;
        check(Mastery.Bonus(c, p, selected, selected.Effect) == 6, "mastery enhanced passive");
        p.Career.Alternative.Add(selected.Id);
        check(Mastery.Bonus(c, p, selected, selected.Effect) == 5 &&
            Mastery.Bonus(c, p, selected, SkillEffect.MissionXp) == 8, "alternate passive");
        p.Career.Training[selected.Id] = 49 * c.MasteryPerLevel - 1;
        check(Mastery.Train(c, p, selected.Id, score) == 1 && Mastery.Level(c, p, selected.Id) == 50 &&
            p.Collection.Count == 5 && p.Collection.Contains("mistrz_straznik") && !p.Collection.Contains("mistrz_agent"),
            "mastery cap and unlock isolation");
        check(c.Incidents.Count == 8 && c.Incidents.Values.All(x => x.Duration > 0 && x.Players > 0), "eight incident defaults");
        check(Contracts.Goal(RoleTypeId.ClassD, Team.ClassD) != Contracts.Goal(RoleTypeId.Scientist, Team.Scientists),
            "role objectives");

        var honor = new Honor(c, profiles);
        var participants = new[] {p, q, r, dnt};
        honor.OpenBallot(participants, monday);
        check(!honor.Vote(p, p, 0, monday) && !honor.Vote(p, q, 5, monday) &&
            !honor.Vote(dnt, q, 0, monday) && !honor.Vote(q, r, 1, monday.AddMinutes(10)), "honor validation and expiry");
        check(honor.Vote(p, q, 1, monday) && !honor.Vote(p, r, 1, monday) &&
            !honor.Vote(q, p, 2, monday) && q.Career.Reputation == 1, "one vote and reciprocal block");
        honor.OpenBallot(participants, monday.AddDays(1));
        check(!honor.Vote(q, p, 0, monday.AddDays(1)), "reciprocal block across rounds");
        honor.OpenBallot(participants, monday.AddDays(3));
        check(honor.Vote(q, p, 0, monday.AddDays(3)), "honor cooldown expires");

        check(!guilds.Create(p, "TEST", "Demo") && !guilds.Create(dnt,"NO","Demo"), "guild creation requirements");
        wallet.Change(p, 200, "test");
        check(!guilds.Create(p,"<tag>","Demo") && guilds.Create(p, "test", "Demo") && p.Coins == 60 &&
            guilds.Of(p).Tag == "TEST" && guilds.Combat(p) == 1, "guild fee and basic bonus");
        check(!guilds.Join(q) && !guilds.Invite(p, dnt) && guilds.Invite(p, q) && guilds.Join(q) &&
            !guilds.Invite(q, r) && !guilds.Decorate(q,"#dddddd","★") && guilds.Decorate(p,"#112233","★"), "guild permissions");
        for (int i = 0; i < c.GuildWeeklyGoal; i++) guilds.Advance(p, 1);
        var guild = guilds.Of(q);
        var shared = c.Cosmetics.Single(x => x.Id == "guild_sign");
        check(guild.Xp == 250 && guild.Score == 250 && guild.Weekly(DateTime.Now.AddDays(7)) == 0 &&
            shared.Owned(q) && !shared.Owned(r), "weekly goal, rollover and shared cosmetics");
        guild.Xp = 12000;
        guilds.Advance(q, 2);
        check(guilds.Combat(q) == 3 && guilds.Top(2).Single().Score == 10 && !guilds.Top(1).Any(), "guild combat cap and season");
        check(guilds.Leave(p) && guilds.Of(q).Owner == q.UserId && !shared.Owned(p), "guild succession and cosmetic revocation");

        check(wallet.Settle(profiles, "transfer", null, null, (p, -10), (q, 9)), "test transfer");
        report.Purchase(p, c.Products[0]);
        report.RoundEnded(participants);
        var restored = new ProfileStore(path, c);
        var restoredGuilds = new Guilds(c, restored, wallet, root);
        var restoredApi = new CoreApi(restored, wallet, 100);
        var a = restored.Get("alpha", "Alfa", false);
        var b = restored.Get("beta", "Beta", false);
        check(!restoredApi.Rewards.Apply(a, 10, "demo:1") && a.Coins == 50 && a.Career.Reputation == 1 &&
            Mastery.Level(c, a, "straznik") == 50, "API receipts and career after restart");
        check(restoredGuilds.Of(b).Owner == b.UserId && shared.Owned(b) && restoredGuilds.Leave(b) &&
            !restoredGuilds.Top(2).Any(), "guild reload and dissolution");
        check(snapshot.Coins == 10 && p.Coins == 50, "wallet changes do not mutate API snapshot");
        var lines = new EconomyReport(root, restored, wallet).Lines();
        check(lines[0].Contains("+220 zC") && lines[1].Contains("151 zC") && lines[2].Contains(" 1 zC") &&
            lines[5].EndsWith(" 3") && lines.Last().Contains("100%"), "economy persistence, tax, DNT and product share");
    }
}

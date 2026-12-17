using zCore;
using zCore.Features;
using zCore.Data;
using YamlDotNet.Serialization;

int passed = 0;
void Check(bool valid, string name)
{
    if (!valid) throw new Exception(name);
    Console.WriteLine("OK  " + name);
    passed++;
}

string root = Directory.CreateTempSubdirectory("zcore-tests").FullName;
try
{
    var c = new Config();
    var settings = typeof(Config).Assembly.GetType("zCore.SystemSettings").GetMethod("Load");
    void Load() => settings.Invoke(null, new object[] { c, root });
    c.Products[0].Price = 77;
    c.Products.RemoveAt(1);
    Load();
    c = new Config();
    Load();
    Check(c.Products.Count == new Config().Products.Count && c.Products[0].Price == 77, "custom price + missing product");
    Check(c.Specializations.Count == 25 && c.Specializations.Select(x => x.Effect).Distinct().Count() == 25, "25 unique effects");
    Check(c.Cosmetics[0].Owned(new PlayerProfile { Collection = new() { "noc" } }), "cosmetic after YAML reload");
    Check(!c.Cosmetics.Single(x => x.Id == "echo").Owned(new PlayerProfile()), "hidden title locked");
    var panel = Tablet.Layout(0, 5, 42, 100, c.Products, x => x.Price + " zC", "Potwierdź zakup");
    Check(panel.Contains("LVL 42") && panel.Contains("100 zC") && panel.Contains("6 / ") &&
        panel.Contains("Potwierdź zakup") && !panel.Contains(c.Products[0].Name), "tablet pagination + quote");
    Check(Tablet.Layout(0, 0, 1, 0, Array.Empty<ShopProduct>(), _ => "", null).Contains("Brak produktów"),
        "empty tablet page");
    float yaw = 0;
    Check(Math.Abs(LobbyMenu.CursorAxis(ref yaw, 0, 50) - .5f) < 1e-4f && Math.Abs(LobbyMenu.CursorAxis(ref yaw, 25, 50) - 1) < 1e-4f &&
        yaw == 0, "menu cursor center and edge");
    Check(LobbyMenu.CursorAxis(ref yaw, 40, 50) == 1 && Math.Abs(yaw - 15) < 1e-3f &&
        Math.Abs(LobbyMenu.CursorAxis(ref yaw, 30, 50) - .8f) < 1e-4f, "menu cursor follows past edge, returns at once");
    yaw = 170;
    Check(Math.Abs(LobbyMenu.CursorAxis(ref yaw, -170, 50) - .9f) < 1e-4f, "menu cursor wraps at 180");
    Check(Directory.GetFiles(Path.Combine(root, "systems"), "*.yml").Length == 30, "30 config files (staff included)");
    string economy = Path.Combine(root, "systems", "economy.yml");
    File.WriteAllText(economy, "reward_percent: 36\n");
    Load();
    Check(c.Reward(100) == 36 && File.ReadAllText(economy).Contains("checkpoint_cap"), "section override + new keys");
    c.RewardPercent = 50;
    var path = Path.Combine(root, "players");
    var profiles = new ProfileStore(path);
    var wallet = new Wallet(Path.Combine(root, "logs"));
    var levels = new LevelSystem(c, profiles, wallet, new XpEvent(Path.Combine(root, "xp.yml")));
    var skills = new SkillTree(c, profiles, levels, wallet);
    var p = profiles.Get("p@steam", "P", false);
    var q = profiles.Get("q@steam", "Q", false);
    var temp = profiles.Get("private", "N", true);
    p.Specialization = "straznik";
    Check(skills.Health(p) == 5, "specialty with an empty skill tree");
    p.PermanentHealth = 20;
    p.PermanentSpeed = 9;
    p.PermanentStamina = 30;
    Check(skills.Health(p) == 15 && skills.Speed(p) == 7 && skills.Stamina(p) == 25, "caps on legacy upgrades");
    Check(levels.ApplyBonuses(p, 100) == 75 && levels.GetCheckpointReward(100) == 35, "slow economy");
    Check(RoundReport.KillReward(25, 0, 40) == 25 && RoundReport.KillReward(25, 1, 40) == 10 &&
        RoundReport.KillReward(25, 2, 40) == 0, "repeat kills");
    Check(RoundReport.Discover(new RoundReport.Score { Escapes = 1, Hacks = 3 }).SequenceEqual(new[] { "echo", "klucz" }), "secret predicates");
    Check(Hud.Interpolate(0, 20, .2) > 0 && Hud.Interpolate(0, 20, .2) < 20 && Hud.Interpolate(0, 20, 2) == 20, "XP animation");
    Check(zCore.Display.PlainText.Clean("<size=20>Zażółć gęślą jaźń • ×3</size> <color=#fff>Łódź</color>") == "Zazolc gesla jazn / x3 <color=#fff>Lodz</color>" &&
        zCore.Display.PlainText.Number(1248) == "1 248" && zCore.Display.PlainText.Roman(2) == "II", "DisplayKit text without Polish letters");
    var now = new DateTime(2026, 1, 4, 17, 0, 0, DateTimeKind.Utc);
    RoundReport.CheckReturn(p, c, now);
    Check(p.ReturnRounds == 0, "no return on first visit");
    RoundReport.CheckReturn(p, c, now.AddDays(14));
    Check(p.ReturnRounds == 3, "14 days");
    p.ReturnRounds = 0;
    RoundReport.CheckReturn(p, c, now.AddDays(29));
    Check(p.ReturnRounds == 0, "30-day cooldown");
    var missions = new Missions(c, profiles, levels, wallet, skills);
    var weekly = missions.GetToday(p, now, true);
    Check(p.MissionWeek == "2025-12-29" && weekly.Count == 3 && missions.GetToday(temp, now, true).Count == 0, "weekly boundaries + DNT");
    foreach (var m in weekly) missions.Advance(p, m.Key.Stat, m.Key.Goal, now, out _, true);
    long coins = p.Coins;
    foreach (var m in weekly) missions.Advance(p, m.Key.Stat, m.Key.Goal, now, out _, true);
    Check(coins == p.Coins && coins == weekly.Sum(x => c.Reward(x.Key.Coins)) + c.Reward(c.WeeklyBonus), "weekly rewards exactly once");
    Check(missions.GetToday(p, now.AddDays(1), true).All(x => x.Value.Progress == 0), "reset Monday");
    Check(Duels.Net(21, 5) == 39, "duel pot after tax");
    var codes = new Promotions(c, profiles, wallet, root);
    Check(codes.Manage(new[] { "dodaj", "test1", "25", "1", "3" }, out _), "create promo");
    Check(!codes.Redeem(temp, "TEST1", out _) && codes.Redeem(p, "test1", out _), "promo + DNT");
    codes = new Promotions(c, profiles, wallet, root);
    Check(!codes.Redeem(p, "test1", out _) && !codes.Redeem(q, "test1", out _), "promo limit across restart");
    var transfers = new Transfers(c, profiles, wallet, skills);
    Check(!transfers.TryTransfer(p, temp, 10, out _, out _) && transfers.TryTransfer(p, q, 10, out long net, out _) && net == 9, "transfer tax + DNT");
    var reloaded = new ProfileStore(path);
    Check(reloaded.Get(p.UserId, p.Nickname, false).Coins == coins + 15 &&
        reloaded.Get(q.UserId, q.Nickname, false).Coins == 9, "both accounts persisted");
    var lottery = new Lottery(c, Path.Combine(root, "lottery.yml"), profiles, wallet);
    Check(lottery.TryBuy(p, 1, out _) && !lottery.TryBuy(p, int.MaxValue, out _), "lottery limit");
    Check(lottery.Draw(0, out var prize).UserId == p.UserId && prize == 4 && lottery.Pot == 0, "lottery payout");
    profiles.Backup(7, now);
    Check(File.Exists(Path.Combine(root, "backups", "2026-01-04", "p@steam.yml")), "backup snapshot");
    profiles.Backup(7, now.AddDays(7));
    Check(!Directory.Exists(Path.Combine(root, "backups", "2026-01-04")), "backup retention");
    File.WriteAllText(Path.Combine(path, "old.yml"), "user_id: old\nlevel: 31\ncoins: 98\n");
    var old = profiles.Get("old", "Old", false);
    Check(old.Level == 31 && old.Coins == 98 && old.Weekly.Count == 0 && old.Collection.Count == 0, "legacy profile import");
    Check(codes.Manage(new[] { "dodaj", "test2", "7", "5", "1" }, out _) &&
        codes.Redeem(p, "TEST2", out _) && !codes.Redeem(p, "TEST2", out _) &&
        codes.Manage(new[] { "usun", "test2" }, out _) && !codes.Redeem(q, "TEST2", out _), "one redemption per player + deletion");
    var file = Path.Combine(path, "p@steam.yml");
    var pending = Path.Combine(root, "pending.yml");
    File.WriteAllText(pending, new SerializerBuilder().Build().Serialize(new Dictionary<string, string> { ["player:p@steam"] = File.ReadAllText(file) }));
    File.Delete(file);
    reloaded = new ProfileStore(path);
    Check(!File.Exists(pending) && reloaded.Get("p@steam", "P", false).Coins == p.Coins, "journal replay after partial write");
    Check(!File.Exists(Path.Combine(path, "private.yml")), "no persistent DNT profile");
    Version2Checks.Run(Path.Combine(root, "v2"), c, Check);
    PersistenceChecks.Run(Path.Combine(root, "persistence"), Check);
    TabletChecks.Run(Path.Combine(root, "tablet"), Check);
    ApiChecks.Run(Path.Combine(root, "api"), Check);
    {
    // Rangi: zakaz wygrywa z wildcardem, dziedziczenie bez pętli, zasady wagi i wygasanie.
    Check(zCore.Staff.RankBook.Matches(new[] { "zcore.admin.*" }, "zcore.admin.ban") && zCore.Staff.RankBook.Matches(new[] { "zcore.admin.*" }, "zcore.admin") &&
        !zCore.Staff.RankBook.Matches(new[] { "zcore.admin.*" }, "zcore.administrator") && !zCore.Staff.RankBook.Matches(new[] { "*", "-zcore.dev.*" }, "zcore.dev.tools") &&
        zCore.Staff.RankBook.Matches(new[] { "*", "-zcore.dev.*" }, "zcore.vip.class"), "rank node wildcard and negation");
    var book = new zCore.Staff.RankBook { Ranks = zCore.Staff.RankBook.Defaults() };
    book.Find("vip").Inherits = "patron";
    var day = new DateTime(2026, 1, 1);
    book.Give("76561@steam", "Mod", book.Find("moderator"), TimeSpan.FromDays(2), "test", "", false, day);
    book.Give("76562@steam", "Vip", book.Find("sponsor"), null, "test", "", false, day);
    var mod = book.Resolve("76561@steam", day, Array.Empty<string>());
    var vip = book.Resolve("76562@steam", day, Array.Empty<string>());
    Check(mod.Weight == 40 && mod.Has(zCore.Staff.Nodes.Kick) && mod.Has(zCore.Staff.Nodes.Warn) && mod.Has(zCore.Staff.Nodes.VipClass) &&
        !mod.Has(zCore.Staff.Nodes.BanPerm) && vip.Has(zCore.Staff.Nodes.Sponsor) && vip.Has(zCore.Staff.Nodes.VipCosmetic), "rank inheritance survives a loop");
    Check(zCore.Staff.RankBook.CanTarget(mod, vip) && !zCore.Staff.RankBook.CanTarget(vip, mod) && !zCore.Staff.RankBook.CanAssign(mod, book.Find("moderator")) &&
        zCore.Staff.RankBook.CanAssign(mod, book.Find("pomocnik")) && !book.CanGiveNode(mod, zCore.Staff.Nodes.BanPerm) &&
        book.Resolve("owner@steam", day, new[] { "owner@steam" }).Has(zCore.Staff.Nodes.DevTools), "rank weight rules");
    var (_, soon) = book.Sweep(day.AddDays(1.5));
    var (gone, _) = book.Sweep(day.AddDays(3));
    Check(soon.Count == 1 && soon[0].UserId == "76561@steam" && gone.Count == 1 && book.Resolve("76561@steam", day.AddDays(3), null).Weight == 0 &&
        book.Grants.Count == 1, "timed rank warns then expires");
}
Console.WriteLine($"{passed} checks passed");
}
finally { Directory.Delete(root, true); }

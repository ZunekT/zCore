using UnityEngine;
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
    Check(Minimap.LocalOffset(0) == 0 && Minimap.LocalOffset(.5f) == .2f && Minimap.LocalOffset(-.5f) == -.2f, "room center and edges");
    Check(Minimap.LocalOffset(3f) < .32f && Minimap.LocalOffset(-3f) > -.32f, "room fallback stays on tile");
    Check(Minimap.EdgePoint(new Vector2(30, -20), 140, 70) == new Vector2(30, -20), "GPS nearby marker");
    Check(Minimap.EdgePoint(new Vector2(-210, 210), 140, 70) == new Vector2(-70, 70), "GPS preserves diagonal bearing");
    Check(Minimap.EdgePoint(Vector2.zero, 140, 70) == Vector2.zero, "GPS arrival");
    var fit = Minimap.Fit(13, 9, 1190, 689, 44, 104);
    Check(fit.X >= 43.99 && fit.Y >= 43.99 && Math.Abs(fit.X * 2 + 13 * fit.Cell - 1190) < .01, "zone fits viewport");
    var cadence = new PointerCadence();
    float Move(float dx, bool direct = false) => cadence.Advance(new Vector2(dx, 0), direct).x;
    Check(Move(12) == 12 && Move(10) == 10, "full rate pointer stays direct");
    Check(Move(0) == 0 && Move(12) == 6 && Move(0) == 6, "bridge a missed pointer frame");
    Check(Move(40) == 32 && Move(0, true) == 8 && Move(0) == 0, "bounded remainder flushed on click");
    Check(Move(10) == 10 && Move(0) == 0 && Move(-8) == -8, "pointer reversal stays direct");
    Check(Move(0) == 0 && Move(0) == 0 && Move(-8) == -8, "idle restart is immediate");
    cadence = default;
    float sum = 0;
    int steady = 0;
    for (int i = 0; i < 120; i++)
    {
        float dx = Move(i % 2 == 0 ? 12 : 0);
        sum += dx;
        if (dx == 6) steady++;
    }
    Check(sum == 720 && steady == 118, "30 Hz input on 60 Hz server preserves travel and fills gaps");
    Check(Move(12) == 6 && Move(5, true) == 11 && Move(0, true) == 0, "direct mode flushes pending movement once");
    foreach (int width in new[] { 1280, 1920, 2560, 3440 })
    {
        float actual(float x) => width * .5f + PointerCadence.Offset(x) * width * PointerCadence.ReferencePercent / 10000f;
        Check(actual(0) == 0 && actual(.5f) == width / 2 && actual(1) == width, $"cursor edges at {width}");
    }
    var look = new CameraLock();
    bool snap;
    Check(look.Step(10, 0, 0, out snap) == Vector2.zero && !snap && look.AnchorYaw == 10, "camera lock anchors on first read");
    Check(look.Step(12, 0, .1, out snap).x == 2 && !snap, "camera lock passes small moves");
    Check(look.Step(16, 0, .2, out snap).x == 4 && !snap, "no correction while sweeping");
    Check(look.Step(16, 0, .4, out snap) == Vector2.zero && !snap, "no camera correction on idle");
    look.Reset();
    look.Step(359, 15, 1, out snap);
    Check(!snap && look.OriginalPitch == 15 && look.Step(1, 16, 1.03, out snap).x == 2, "yaw wraps without reversing cursor");
    Check(look.Step(1, 78, 1.04, out snap).y == 62 && snap, "recenter near pitch limit");
    Check(look.Step(2, 80, 1.06, out snap) == new Vector2(1, 2) && !snap, "no repeated pitch reset");
    Check(look.Step(5, 0, 1.12, out snap) == new Vector2(3, 0) && !snap, "pitch correction preserves yaw");
    Check(look.Step(6, -2, 1.14, out snap) == new Vector2(1, -2), "immediate input after correction");
    look.Reset();
    look.Step(0, -80, 2, out snap);
    Check(snap && look.Step(0, -78, 2.6, out snap).y == 2 && snap, "retry lost pitch correction");
    var hud = new Career { HudSize = 7, HudColor = null, HudHidden = null };
    hud.Normalize();
    Check(hud.HudSize == 1 && hud.HudColor == "" && hud.HudHidden.Count == 0, "safe HUD settings");
    Check(Directory.GetFiles(Path.Combine(root, "systems"), "*.yml").Length == 29, "29 config files (staff, no tablet)");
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

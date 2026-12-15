using zCore;
using zCore.API;
using zCore.Data;
using zCore.Features;

internal static class ApiChecks
{
    internal static void Run(string root, Action<bool, string> check)
    {
        var config = new Config();
        var dir = Path.Combine(root, "players");
        var store = new ProfileStore(dir, config) { Season = 3 };
        var wallet = new Wallet(Path.Combine(root, "logs"));
        var api = new CoreApi(store, wallet, 100);
        var p = store.Get("sample", "Anna", false);
        var dnt = store.Get("dnt", "DNT", true);
        p.Season = 3;
        bool Invalid(Action create)
        {
            try { create(); return false; }
            catch (ArgumentException) { return true; }
        }

        check(api.Version == 2 && typeof(CoreApi).GetProperty("Rewards") == null, "one API 2 interface");
        check(Invalid(() => new Currency("bad\n", "bad")) && Invalid(() => new Currency("zcoin", "bad")) &&
            Invalid(() => new StoreProduct("bad", "bad", 0)) && Invalid(() => new PassPrize("bad", "bad", 0, 5)),
            "extension validation and reserved currency");

        bool ready = true;
        int runs = 0;
        var item = new CustomItem("demo.item", "Item", _ => ready, _ => (++runs).ToString());
        var handle = api.Items.Register(item);
        var snapshot = api.Items.Items;
        check(snapshot == api.Items.Items && CoreApi.Available(api.Items, item, null), "cached catalog and available item");
        ready = false;
        CoreApi.Run(api.Items, item, null);
        ready = true;
        check(runs == 0 && CoreApi.Run(api.Items, item, null) == "1", "availability rechecked on activation");
        handle.Dispose();
        var other = new CustomItem(item.Id, item.Name, _ => true, _ => (++runs).ToString());
        api.Items.Register(other);
        CoreApi.Run(api.Items, item, null);
        check(snapshot.Single() == item && api.Items.Items.Single() == other && other.InstanceKey != item.InstanceKey &&
            runs == 1, "stale action and registration snapshot");
        api.Subclasses.Register(new Subclass("demo.sub", "Demo", _ => true, _ => "sub"));
        api.Relics.Register(new Relic("demo.relic", "Demo", _ => true, _ => "equip"));
        api.Minigames.Register(new Minigame("demo.game", "Demo", _ => true, _ => "start"));
        api.AdminTabs.Register(new AdminTab("demo.admin", "Demo", _ => "status"));
        check(CoreApi.Run(api.Subclasses, api.Subclasses.Items.Single(), null) == "sub" &&
            CoreApi.Run(api.Relics, api.Relics.Items.Single(), null) == "equip" &&
            CoreApi.Run(api.Minigames, api.Minigames.Items.Single(), null) == "start", "typed tablet actions");
        api.Hud.Register(new HudElement("demo.fail", "Failure", _ => throw new Exception("HUD test")));
        for (int i = 0; i < 4; i++)
            api.Hud.Register(new HudElement("demo." + i, "HUD", _ => "<b>\n" + new string('x', 64)));
        var lines = new List<string>();
        api.AppendHud(null, lines);
        check(lines.Count == 3 && lines.All(x => x.Length == 32 && !x.Contains('<') && !x.Contains('\n')),
            "HUD limits, sanitization and callback isolation");

        var currency = new Currency("demo.star", "Stars");
        var currencyHandle = api.Currencies.Register(currency);
        var product = new StoreProduct("demo.blue", "Blue", 7, currency.Id);
        var basic = new StoreProduct("demo.green", "Green", 5);
        api.Products.Register(product);
        api.Products.Register(basic);
        check(!api.Credit(dnt, currency, 1, "test") && !api.Credit(p, currency, 101, "test") &&
            !api.Credit(p, currency, 5, "invalid key") && !api.Purchase(p, product) &&
            !api.Purchase(dnt, basic) && !p.Career.ExtensionBalances.Any(), "currency limits, DNT and insufficient funds");
        check(api.Credit(p, currency, 20, "test") && !api.Credit(p, currency, 20, "test") &&
            api.GrantCoins(p, 40, "test") && p.Career.ExtensionBalances[currency.Id] == 20,
            "currency and coin receipts have separate scopes");
        var before = p.Snapshot();
        bool metadata = false;
        void Veto(PurchaseEvent e)
        {
            metadata = e.Profile.Coins == 40 && e.Price == 7 && e.ProductId == product.Id &&
                e.UserId == p.UserId && e.CurrencyId == currency.Id && e.IsExtension;
            e.Cancel();
        }
        api.BuyingProduct += Veto;
        check(!api.Purchase(p, product) && metadata && p.Career.ExtensionBalances[currency.Id] == 20 &&
            !p.Career.ExtensionProducts.Any(), "product veto before delivery and charge");
        api.BuyingProduct -= Veto;
        void Remove(PurchaseEvent e) => currencyHandle.Dispose();
        api.BuyingProduct += Remove;
        check(!api.Purchase(p, product) && !api.Credit(p, currency, 1, "more"), "currency removed during purchase");
        api.BuyingProduct -= Remove;
        api.Currencies.Register(currency);
        void Fail(PurchaseEvent e) => throw new Exception("purchase test");
        api.BuyingProduct += Fail;
        check(!api.Purchase(p, basic) && p.Coins == 40, "event exception cancels payment");
        api.BuyingProduct -= Fail;

        var block = Path.Combine(root, "pending.yml.tmp");
        Directory.CreateDirectory(block);
        check(!api.Purchase(p, basic) && !api.Purchase(p, product) && !api.Credit(p, currency, 5, "retry") &&
            p.Career.ExtensionBalances[currency.Id] == 20 && p.Coins == 40 && !p.Career.ExtensionProducts.Any() &&
            p.Career.ReceiptCount == 2, "persistence failure rolls back credits, purchases and ownership");
        Directory.Delete(block);
        bool reentered = true;
        void Repeat(PurchaseEvent e) => reentered = api.Purchase(p, basic);
        api.BuyingProduct += Repeat;
        check(api.Purchase(p, basic) && !reentered && !api.Purchase(p, basic) && p.Coins == 35, "no recursive purchases");
        api.BuyingProduct -= Repeat;
        check(api.Credit(p, currency, 5, "retry") && api.Purchase(p, product) && !api.Purchase(p, product) &&
            p.Career.ExtensionBalances[currency.Id] == 18, "currency retry and permanent entitlement");

        int awarded = 0;
        var goal = new ExtensionAchievement("demo.goal", "Cel", _ => ++awarded > 0, 4);
        api.Achievements.Register(goal);
        check(!api.UnlockAchievement(dnt, null, goal) && api.UnlockAchievement(p, null, goal) &&
            !api.UnlockAchievement(p, null, goal) && awarded == 1 && p.Coins == 39, "achievement rewarded once");
        check(before.Career.ExtensionBalances[currency.Id] == 20 && !before.Career.ExtensionProducts.Any() &&
            !before.Career.ExtensionAchievements.Any(), "background snapshot isolates all extension collections");

        var levels = new LevelSystem(config, store, wallet, null);
        var pass = new BattlePass(config, store, levels, wallet, null);
        var prize = new PassPrize(goal.Id, "Bonus", 2, 6, true);
        api.PassPrizes.Register(prize);
        p.SeasonXp = 2L * config.PassXpPerTier;
        check(!api.Claim(p, prize, 2, 3) && pass.GetAvailable(p).All(x => x.Extension == null), "premium prize requires premium");
        p.HasPremiumPass = true;
        check(pass.GetAvailable(p).Any(r => r.Extension == prize) && !api.Claim(p, prize, 1, 3) &&
            !api.Claim(p, prize, 2, 2) && api.Claim(p, prize, 2, 3) && !api.Claim(p, prize, 2, 3) &&
            p.Coins == 45 && pass.GetAvailable(p).All(x => x.Extension == null), "pass tier, season and one-time claim");
        p.ClaimedRewards.Clear();
        check(!api.Claim(p, prize, 2, 3) && pass.GetAvailable(p).All(x => x.Extension == null) && p.Coins == 45,
            "receipt restores claimed marker without a second payout");
        p.ClaimedRewards.Clear();
        p.Season++;
        check(api.Claim(p, prize, 2, 4) && p.Coins == 51, "reward can be claimed in next season");

        var extra = new PassPrize("demo.extra", "Bonus", 1, 2);
        api.PassPrizes.Register(extra);
        config.BattlePassRewards = new() { new PassReward { Tier = 3, Coins = 1 } };
        check(pass.Claim(null, p, out var error).Single().Extension == extra && error == null &&
            pass.Claim(null, p, out _).Count == 0 && p.Coins == 53, "integrated pass claim handles custom prizes exactly once");
        int xpEvents = 0;
        void DenyXp(XpEventArgs e) { xpEvents++; e.Cancel(); }
        api.GrantingXp += DenyXp;
        levels.ApplyXp(p, 0);
        levels.ApplyXp(p, 9);
        levels.ApplyXp(dnt, 9);
        check(xpEvents == 1 && p.Xp == 0 && dnt.Xp == 9, "XP veto skips DNT and level recalculation");
        var leftover = store.Get("leftover", "Jan", false);
        leftover.Season = 4;
        leftover.SeasonXp = config.PassXpPerTier;
        config.BattlePassRewards = new() { new PassReward { Tier = 1, Xp = 10 } };
        pass.GiveLeftovers(leftover);
        check(leftover.Coins == 2 && leftover.Xp == 0 && leftover.Notices.Single().Contains("0 XP") &&
            xpEvents == 2, "season rollover pays API coins and reports XP veto");
        api.GrantingXp -= DenyXp;
        levels.ApplyXp(p, 9);
        check(p.Xp == 9, "XP granted after handler removal");
        api.CompletingContract += e => { if (e.Tier == 2 && e.ExtensionId == "demo.goal") e.Cancel(); };
        check(!api.CanComplete(p, "Cel", 2, goal.Id) && api.CanComplete(p, "Cel", 1, null), "selective contract cancellation");

        var guilds = new Guilds(config, store, wallet, root);
        var owner = store.Get("owner", "Owner", false);
        wallet.Change(owner, 500, "setup");
        void DenyJoin(GuildJoinEvent e) { if (e.Tag == "DEMO") e.Cancel(); }
        api.JoiningGuild += DenyJoin;
        check(guilds.Create(owner, "DEMO", "Demo") && guilds.Invite(owner, p) && !guilds.Join(p) &&
            guilds.Of(p) == null && guilds.Invitation(p) == "DEMO", "veto preserves guild invite and membership");
        api.JoiningGuild -= DenyJoin;
        check(guilds.Join(p), "guild invite usable after veto");
        api.Close();
        bool disposed = false;
        try { api.Products.Register(product); } catch (ObjectDisposedException) { disposed = true; }
        check(disposed && store.Extensions == null && !api.Credit(p, currency, 1, "closed") &&
            api.AdminTabs.Items.Count + api.Hud.Items.Count + api.Items.Items.Count + api.Achievements.Items.Count == 0,
            "API shutdown removes callbacks and closes registries");
        var reopened = new ProfileStore(dir, config);
        var next = new CoreApi(reopened, wallet, 100);
        var loaded = reopened.Get(p.UserId, p.Nickname, false);
        next.Currencies.Register(currency);
        next.Products.Register(product);
        next.Achievements.Register(goal);
        check(!next.Credit(loaded, currency, 20, "test") && !next.Purchase(loaded, product) &&
            !next.UnlockAchievement(loaded, null, goal) && loaded.Career.ExtensionBalances[currency.Id] == 18 &&
            loaded.Coins == 53 && loaded.Career.ExtensionProducts.Count == 2, "extension state survives reload");
        next.Close();
    }
}

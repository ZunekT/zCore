using zCore;
using zCore.Data;
using zCore.Features;
using static zCore.Features.TabletAction;

internal static class TabletChecks
{
    internal static void Run(string root, Action<bool, string> check)
    {
        static bool Near(float a, float b) => Math.Abs(a - b) < .0001f;
        check(TabletScreen.Project(0, 0, -.7f, 0, 0, 1, out var u, out var v, out var d) &&
            Near(u, .5f) && Near(v, .5f) && Near(d, .7f), "screen center and ray distance");
        check(TabletScreen.Project(-.1575f, .0925f, -.7f, 0, 0, 1, out u, out v, out _) &&
            Near(u, .25f) && Near(v, .25f), "panel origin is top left");
        check(TabletScreen.Project(.1f, 0, -.5f, -.2f, 0, 1, out u, out _, out _) && Near(u, .5f),
            "camera offset and angled ray");
        check(!TabletScreen.Project(0, 0, 1, 0, 0, -1, out _, out _, out _) &&
            !TabletScreen.Project(0, 0, -1, 0, 0, 0, out _, out _, out _) &&
            !TabletScreen.Project(.32f, 0, -1, 0, 0, 1, out _, out _, out _) &&
            !TabletScreen.Project(0, 0, -4, 0, 0, 1, out _, out _, out _), "reject behind, parallel, outside and far rays");
        bool held = false;
        check(TabletScreen.Press(ref held, true) && !TabletScreen.Press(ref held, true) &&
            !TabletScreen.Press(ref held, false) && TabletScreen.Press(ref held, true), "only rising edge generates clicks");
        var products = Enumerable.Range(0, 13).Select(i => new ShopProduct { Name = "Produkt " + i,
            Id = "id" + i, Price = i * 5 }).ToList();
        var screen = Tablet.ProductScreen(1, 6, 12, 100, products, x => x.Price.ToString(), "abc");
        TabletScreen.Cell At(float x, float y) => screen.Cells[screen.Hit(x,y)];
        check(At(.5f,.31f).Action == Row && At(.5f,.31f).Index == 5 && At(.85f,.81f).Index == 9,
            "click visible row and price, page two");
        check(At(.1f,.31f).Action == Tab && At(.1f,.31f).Index == 0 &&
            At(.98f,.15f).Action == PreviousPage && At(.98f,.93f).Action == NextPage &&
            At(.98f,.6f).Action == Scroll, "sidebar, arrows and scrollbar");
        check(screen.Hit(-.01f,0) == -1 && screen.Hit(1,0) == -1 && screen.Hit(.4f,1) == -1 &&
            screen.Hit(float.NaN, .5f) == -1 && screen.Hit(.27f,.4f) == -1, "reject panel edges, NaN and gap");
        check(screen.Highlight(screen.Hit(.5f,.31f)).Contains("<mark=") && !screen.Highlight(-1).Contains("<mark="),
            "hover only changes selected label");
        check(TabletScreen.Page(7, 13, 1) == 10 && TabletScreen.Page(11, 13, -1) == 5 &&
            TabletScreen.ScrollTarget(13, .25f) == 0 && TabletScreen.ScrollTarget(13, .875f) == 12 &&
            TabletScreen.ScrollTarget(0, .4f) == 0, "bounded paging and scrolling");
        var quote = At(.5f, .31f).Key;
        products[5].Price++;
        var changed = Tablet.ProductScreen(1, 6, 12, 100, products, x => x.Price.ToString(), "abc");
        var updated = changed.Cells[changed.Hit(.5f,.31f)].Key;
        check(TabletScreen.Matches(quote, quote, true) && !TabletScreen.Matches(quote, updated, true) &&
            !TabletScreen.Matches(quote, quote, false) && !TabletScreen.Matches(null, null, true), "reject stale confirmation");
        var modal = Tablet.Confirmation("Zakup","20 zC",true,false,"#123456","Test");
        check(modal.Cells.All(x => x.Action is Close or Confirm or Cart or Cancel) &&
            modal.Cells[modal.Hit(.2f,.68f)].Action == Confirm && modal.Cells[modal.Hit(.8f,.68f)].Action == Cancel &&
            modal.Hit(.2f,.44f) == -1, "modal blocks underlying list");
        check(!Tablet.Confirmation("Admin","",false,false,"#123456","Test").Cells.Any(x=>x.Action == Cart),
            "no basket on administrative actions");
        var keyboard = new TabletKeyboard("");
        for (int i = 40; i < 49; i++) keyboard.Edit(Character, i);
        keyboard.Edit(Space,0);
        keyboard.Edit(Shift,0);
        keyboard.Edit(Character,40);
        keyboard.Edit(Character,0);
        keyboard.Edit(Delete,0);
        check(keyboard.Draft == "ąćęłńóśźż Ą", "Polish keyboard case, space and delete");
        var keys = keyboard.Draw("Szukaj", "#111111", null);
        check(keys.Cells.Count(x => x.Action == Character) == 50 && keys.Text.Contains("Ż"), "fully rendered keyboard");
        foreach (var view in new[] {screen, modal, keys})
        {
            check(view.Text.Split('\n').Length == 8 && view.Cells.Select((cell, index) =>
                view.Hit((cell.Left + cell.Right) / 200f, (cell.Line + .5f) / 8) == index).All(x => x),
                "all visible controls hit their own centers");
        }
        keyboard.Edit(Clear,0);
        for (int i = 0; i < 90; i++) keyboard.Edit(Character,1);
        check(keyboard.Draft == new string('2',80), "keyboard limit");
        keyboard = new TabletKeyboard("OK😀");
        keyboard.Edit(Delete,0);
        check(keyboard.Draft == "OK", "Unicode delete");
        check(TabletKeyboard.Valid("POL Zażółć 123",null) && !TabletKeyboard.Valid("x\ny", null) &&
            !TabletKeyboard.Valid("<size=0>",null) && !TabletKeyboard.Valid("A BcD",new[]{"bc"}) &&
            !TabletKeyboard.Valid(new string('e',81),null), "shared input validation");
        check(Basket.Matches(products[2], "PRODUKT 2") && Basket.Matches(products[2],"ID2") &&
            !Basket.Matches(products[2], "brak"), "shop search by name or ID");
        var cart = new List<string>();
        foreach (var item in products) Basket.Toggle(cart,item.Id);
        check(cart.Count == Basket.Limit, "cart limit");
        Basket.Toggle(cart, "id2");
        check(cart.Count == Basket.Limit-1 && !cart.Contains("id2"), "cart removal");
        var lines = new[]{("a",10L),("b",20L)};
        cart = new() { "a", "b" };
        check(Basket.Quote(lines) != Basket.Quote(new[]{("a",11L),("b",19L)}), "individual prices are part of quote");
        int count = 0;
        check(Basket.Buy(cart, lines, id => id == "a" ? 10 : 21, _ => { count++; return true; }) == 0 &&
            cart.Count == 2 && count == 0, "checkout preflight stops stale price before any purchase");
        check(Basket.Buy(cart, lines, id => id == "a" ? 10 : (count == 0 ? 20 : 21), _ => { count++; return true; }) == 1 &&
            cart.SequenceEqual(new[]{"b"}) && count == 1, "price change mid-checkout leaves unpaid item");
        check(Basket.Buy(cart, new[]{("b",20L)}, _ => 20, _ => false) == 0 && cart.Count == 1 &&
            Basket.Buy(cart, new[]{("b",20L)}, _ => 20, _ => true) == 1 && cart.Count == 0, "failed delivery retains item for retry");
        var pcm = Tablet.ClickSamples();
        check(pcm.Length == 1440 && pcm.Max(x => Math.Abs(x)) is > .1f and < 1f && Math.Abs(pcm.Last()) < .002,
            "short click fits three Opus frames without clipping");

        var order = Tablet.Order(new[] { "Admin", "Sklep", "Kody", "Sklep", "Statystyki", "Pulpit" });
        check(order[0] == "Pulpit" && order[1] == "Sklep" && order[2] == "Statystyki" &&
            order.Last() == "Admin" && order.Length == order.Distinct().Count() && !order.Contains("Kody"),
            "order preserves fixed apps and filters duplicate and unknown names");
        check(!order.Take(Tablet.VisibleCount(false)).Contains("Admin") &&
            order.Take(Tablet.VisibleCount(true)).Last() == "Admin", "revoking admin hides tab even after custom ordering");
        var locked = Tablet.LockScreen("User <pos=40%>", "★", "DEMO", new DateTime(2026,1,1,19,30,0), "#FFFFFF", 2, 4);
        check(locked.Text.Contains("19:30") && locked.Text.Contains("DEMO") && !locked.Text.Contains("User <pos=") &&
            locked.Cells.Count == 2 && locked.Cells[locked.Hit(.5f,.81f)].Action == Unlock,
            "lock screen time, guild, escaping and unlock hitbox");
        var cfg = new Config();
        SystemSettings.Load(cfg, root);
        string file = Path.Combine(root, "systems", "hud.yml");
        string initial = "# keep this comment\n" + File.ReadAllText(file);
        File.WriteAllText(file, initial);
        SystemSettings.SaveTabletFlag(root, nameof(Config.SummaryEnabled), false);
        check(File.ReadAllText(file) == initial.Replace("summary_enabled: true", "summary_enabled: false"),
            "persistent tablet toggle preserves other settings and comments");
        SystemSettings.Load(cfg, root);
        check(!cfg.SummaryEnabled, "persistent toggle survives reload");
        bool blocked = false;
        try { SystemSettings.SaveTabletFlag(root, nameof(Config.Debug), true); }
        catch (InvalidDataException) { blocked = true; }
        check(blocked, "YAML switch allowlist rejects unrelated properties");
        File.WriteAllText(file, "summary_enabled: true\nsummary_enabled: false\n");
        blocked = false;
        try { SystemSettings.SaveTabletFlag(root, nameof(Config.SummaryEnabled), true); }
        catch (InvalidDataException) { blocked = true; }
        check(blocked && File.ReadAllLines(file).Length == 2, "duplicate YAML key rejected without rewrite");

        var dir = Path.Combine(root,"players");
        var store = new ProfileStore(dir);
        var target = store.Get("one","First",false);
        var anon = store.Get("private","Private",true);
        var now = DateTime.Now;
        check(!Tablet.DeliverMail(store,anon,"Test",now) && !Tablet.DeliverMail(store,target,"<b>",now),
            "DNT mailbox and invalid mail rejected");
        target.Career.AppOrder = order.ToList();
        target.Career.SkipLockScreen = true;
        for (int i=0;i<22;i++)
            if (!Tablet.DeliverMail(store,target,"msg"+i,now)) throw new Exception("mail delivery");
        var snapshot = target.Snapshot();
        var block = Path.Combine(root,"pending.yml.tmp");
        Directory.CreateDirectory(block);
        check(!Tablet.DeliverMail(store,target,"failed",now) && target.Career.Mail.SequenceEqual(snapshot.Career.Mail),
            "failed message write restores prior inbox");
        Directory.Delete(block);
        var updatedStore = new ProfileStore(dir);
        var saved = updatedStore.Get("one","First",false);
        check(saved.Career.Mail.Count == 20 && saved.Career.Mail.First().EndsWith("msg21") &&
            saved.Career.Mail.Last().EndsWith("msg2") && saved.Career.AppOrder.SequenceEqual(order) &&
            saved.Career.SkipLockScreen, "mail cap and personal settings retained on disk");
        check(!Tablet.DeliverMail(updatedStore,target,"stale",now), "mail rejects stale session");
        target.Career.Mail.Clear();
        target.Career.AppOrder.Clear();
        check(snapshot.Career.Mail.Count == 20 && snapshot.Career.AppOrder.Count == order.Length,
            "background snapshot isolates mail and ordering");
    }
}

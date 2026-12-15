using System;
using System.Collections.Generic;
using zCore.API;

// Własny plugin EXILED wywołuje Connect po uruchomieniu zCore i Dispose w OnDisabled.
public sealed class StarClub : IDisposable
{
    private readonly List<IDisposable> handles = new List<IDisposable>();
    private CoreApi api;

    public bool Connect()
    {
        Dispose();
        api = CoreApi.Current;
        if (api == null || api.Version != 2) return false;
        try
        {
            var stars = new Currency("club.star", "Gwiazdki");
            var badge = new StoreProduct("club.badge", "Gwiazda klubu", 5, stars.Id);
            handles.Add(api.Currencies.Register(stars));
            handles.Add(api.Products.Register(badge));
            handles.Add(api.Tablet.Register(new TabletApp("club.welcome", "Klub",
                player => $"Masz {api.Balance(player, stars)} gwiazdek. Odbierz powitanie.",
                player => api.TryCredit(player, stars, 5, "club:welcome")
                    ? "Przyznano 5 gwiazdek." : "Powitanie niedostępne.")));
            handles.Add(api.Hud.Register(new HudElement("club.symbol", "Symbol",
                player => api.Owns(player, badge) ? "★ Klub" : null)));
            handles.Add(api.Achievements.Register(new ExtensionAchievement("club.member",
                "Witaj w klubie", player => api.Owns(player, badge), 3)));
            handles.Add(api.PassPrizes.Register(new PassPrize("club.bonus", "Premia klubu", 3, 5)));
            api.BuyingProduct += CheckLevel;
            return true;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private static void CheckLevel(PurchaseEvent e)
    {
        if (e.IsExtension && e.ProductId == "club.badge" && e.Profile.Level < 2)
            e.Cancel();
    }

    public void Dispose()
    {
        if (api != null) api.BuyingProduct -= CheckLevel;
        for (int i = handles.Count - 1; i >= 0; --i) handles[i].Dispose();
        handles.Clear();
        api = null;
    }
}

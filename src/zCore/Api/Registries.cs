using System.Collections.Generic;
using Exiled.API.Features;

namespace zCore.API
{
    public sealed partial class CoreApi
    {
        public Registry<CustomItem> Items { get; } = new();
        public Registry<Subclass> Subclasses { get; } = new();
        public Registry<Relic> Relics { get; } = new();
        public Registry<Currency> Currencies { get; } = new();
        public Registry<StoreProduct> Products { get; } = new();
        public Registry<PassPrize> PassPrizes { get; } = new();
        public Registry<HudElement> Hud { get; } = new();
        public Registry<AdminTab> AdminTabs { get; } = new();
        public Registry<ExtensionAchievement> Achievements { get; } = new();
        public Registry<Minigame> Minigames { get; } = new();

        internal static bool Available<T>(Registry<T> registry, T action, Player player) where T : PlayerAction =>
            registry.Has(action) && Safe(() => action.Available(player), false) && registry.Has(action);

        internal static string Run<T>(Registry<T> registry, T action, Player player) where T : PlayerAction =>
            Available(registry, action, player)
                ? Safe(() => action.Activate(player), "Błąd rozszerzenia.") : "Akcja jest już niedostępna.";

        internal void AppendHud(Player player, List<string> details)
        {
            var elements = Hud.Items;
            int shown = 0;
            for (int i = 0; i < elements.Count && shown < 3; i++)
            {
                var item = elements[i];
                if (!Hud.Has(item)) continue;
                var text = Safe(() => item.Render(player), null);
                if (string.IsNullOrWhiteSpace(text) || !Hud.Has(item)) continue;
                if (text.Length > 32) text = text.Substring(0, char.IsHighSurrogate(text[31]) ? 31 : 32);
                details.Add(Ui.Safe(text.Replace('\n', ' ').Replace('\r', ' ')));
                shown++;
            }
        }

        private void CloseExtensions()
        {
            BuyingProduct = null;
            GrantingXp = null;
            JoiningGuild = null;
            CompletingContract = null;
            Items.Close();
            Subclasses.Close();
            Relics.Close();
            Currencies.Close();
            Products.Close();
            PassPrizes.Close();
            Hud.Close();
            AdminTabs.Close();
            Achievements.Close();
            Minigames.Close();
        }
    }
}

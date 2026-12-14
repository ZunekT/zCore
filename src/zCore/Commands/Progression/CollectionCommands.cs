using System;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class SpecialtyCommand : PlayerCommand
    {
        public override string Command => "spec";
        public override string[] Aliases => new[] { "specjalizacja" };
        public override string Description => "Wybierz specjalizację w lobby lub jako obserwator.";
        protected override bool Run(Plugin plugin, Player player, PlayerProfile p, ArraySegment<string> args, out string response)
        {
            var list = plugin.Config.Specializations;
            if (args.Count == 0)
            {
                response = Ui.Title("SPECJALIZACJE") + "\n.spec [id] lub .spec brak\n" + string.Join("\n", list.Select(x =>
                    Ui.Command(".spec " + x.Id, $"{x.Name}  +{x.Amount} {x.Detail}" + (p.Specialization == x.Id ? "   ✓" : ""))));
                return true;
            }
            if (Round.InProgress && player.IsAlive)
            {
                response = "Zmień specjalizację w lobby albo jako obserwator.";
                return false;
            }
            string id = args.First().ToLowerInvariant();
            var spec = list.Find(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
            if (spec == null && id != "brak") { response = "Sprawdź dostępne specjalizacje przez .spec"; return false; }
            p.Specialization = spec?.Id;
            plugin.Profiles.Save(p);
            response = $"Specjalizacja • {spec?.Name ?? "brak"}";
            return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class StyleCommand : PlayerCommand
    {
        public override string Command => "styl";
        public override string[] Aliases => new[] { "kosmetyki" };
        public override string Description => "Tytuły, odznaki i kolory profilu.";
        protected override bool Run(Plugin plugin, Player player, PlayerProfile p, ArraySegment<string> args, out string response)
        {
            var items = plugin.Config.Cosmetics.Where(x => x.Secret == null || p.Secrets.Contains(x.Secret));
            string action = args.FirstOrDefault()?.ToLowerInvariant();
            if (action == null)
            {
                response = Ui.Title("KOLEKCJA") + "\n.styl [id]   •   .styl kup [id]   •   .styl reset\n" +
                    string.Join("\n", items.OrderBy(x => x.Slot).Select(x => Ui.Command(x.Id,
                        $"{x.Slot} • {x.Name}  " + (x.Owned(p) ? "✓" : p.Prestige < x.Prestige ? $"Prestiż {x.Prestige}" : $"{x.Price} zCoin"))));
                return true;
            }
            if (!p.IsPersistent) { response = "Kolekcja wymaga zapisu profilu."; return false; }
            if (action == "reset") p.TitleId = p.BadgeId = p.ColorId = null;
            else
            {
                var item = items.FirstOrDefault(x => x.Id == args.Last().ToLowerInvariant());
                if (item == null || p.Prestige < item.Prestige) { response = "Niedostępny element. Zobacz .styl"; return false; }
                if (!item.Owned(p))
                {
                    if (action != "kup" || args.Count != 2 || p.Coins < item.Price)
                    {
                        response = $".styl kup {item.Id} wymaga {item.Price} zCoin.";
                        return false;
                    }
                    plugin.Wallet.Change(p, -item.Price, "Styl • " + item.Name);
                    p.Collection.Add(item.Id);
                }
                if (item.Slot == StyleSlot.Tytul) p.TitleId = item.Id;
                if (item.Slot == StyleSlot.Kolor) p.ColorId = item.Id;
                if (item.Slot == StyleSlot.Odznaka) p.BadgeId = item.Id;
            }
            plugin.Profiles.Save(p);
            response = Cosmetic.Signature(plugin.Config, p);
            return true;
        }
    }
}

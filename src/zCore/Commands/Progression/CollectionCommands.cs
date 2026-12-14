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
        public override string Description => "Kolekcja, motywy, tytuły i animacje.";
        protected override bool Run(Plugin plugin, Player player, PlayerProfile p, ArraySegment<string> args, out string response)
        {
            var items = plugin.Config.Cosmetics.Where(x => x.Secret == null || p.Secrets.Contains(x.Secret));
            string action = args.FirstOrDefault()?.ToLowerInvariant();
            if (action == null || int.TryParse(action, out _))
            {
                int page = int.TryParse(action, out int pageNumber) ? Math.Max(1, pageNumber) : 1;
                var all = items.OrderBy(x => x.Slot).ToList();
                page = Math.Min(page, Math.Max(1, (all.Count + 11) / 12));
                response = Ui.Title($"KOLEKCJA  {page}/{(all.Count + 11) / 12}") +
                    "\n.styl [strona] • .styl [id] • .styl kup [id] • .styl reset\n" +
                    string.Join("\n", all.Skip((page - 1) * 12).Take(12).Select(x => Ui.Command(x.Id,
                        $"{x.Slot} • {x.Name} • {x.Rarity} • {Wardrobe.Requirement(x, p, plugin.Config, DateTime.Today)}")));
                return true;
            }
            if (action == "reset")
            {
                p.TitleId = p.BadgeId = p.ColorId = null;
                p.Career.Styles.Clear();
                plugin.Profiles.Save(p);
                response = "Przywrócono wygląd domyślny.";
                return true;
            }
            var item = items.FirstOrDefault(x => x.Id == args.Last().ToLowerInvariant());
            response = "Nie znaleziono elementu.";
            return item != null && Wardrobe.Equip(plugin, p, item, action == "kup" && args.Count == 2, out response);
        }
    }
}

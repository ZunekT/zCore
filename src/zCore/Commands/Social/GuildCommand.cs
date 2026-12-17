using System;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class GuildCommand : PlayerCommand
    {
        public override string Command => "gildia";
        public override string[] Aliases => new[] { "guild" };
        public override string Description => "Organizacja, zaproszenia, historia i ranking sezonu.";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile p, ArraySegment<string> args, out string response)
        {
            var service = plugin.Guilds;
            var g = service.Of(p);
            var words = args.ToArray();
            response = "Wymagany trwały profil.";
            if (!p.IsPersistent) return false;
            switch (words.FirstOrDefault()?.ToLowerInvariant())
            {
                case "top":
                    response = Ui.Title("LIGA GILDII") + "\n" + string.Join("\n", service.Top(p.Season).Take(15)
                        .Select((x, i) => $"{i + 1}. {x.Label} • {x.Score} pkt"));
                    return true;
                case "historia":
                    response = g == null ? "Brak gildii." : string.Join("\n", g.Activity);
                    return g != null;
                case "utworz":
                    response = $".gildia utworz TAG Nazwa tak • koszt {plugin.Config.GuildPrice} zCoin. Tag 2–5 znaków, nazwa 2–24.";
                    if (words.Length < 4 || words.Last() != "tak" ||
                        !service.Create(p, words[1], string.Join(" ", words.Skip(2).Take(words.Length - 3)))) return false;
                    response = "Utworzono gildię.";
                    return true;
                case "herb":
                    response = ".gildia herb #RRGGBB ◆  •  wybierz ◆ ★ Δ ◎ ♛ ♥";
                    if (words.Length != 3 || !service.Decorate(p, words[1], words[2])) return false;
                    response = service.Of(p).Label;
                    return true;
                case "zapros":
                    if (!CommandHelper.TryFindPlayer(words.Skip(1), null, out var target, out response)) return false;
                    response = "Sprawdź uprawnienia właściciela, członkostwo i limit.";
                    if (!service.Invite(p, plugin.Profiles.Get(target))) return false;
                    Ui.Notify(target, Overlay.Green, "GILDIA", $"{g.Label} • .gildia dolacz w ciągu 60 s");
                    response = "Wysłano zaproszenie.";
                    return true;
                case "dolacz":
                    response = "Nie udało się dołączyć do gildii. Sprawdź zaproszenie i wolne miejsca.";
                    if (!service.Join(p)) return false;
                    response = "Dołączono do gildii.";
                    return true;
                case "opusc":
                    response = ".gildia opusc tak • następca przejmie gildię, pusta gildia zniknie.";
                    if (words.Last() != "tak" || !service.Leave(p)) return false;
                    response = "Opuszczono gildię.";
                    return true;
                default:
                    response = g == null ? $"Załóż gildię za {plugin.Config.GuildPrice} zCoin." :
                        $"{g.Label} • LVL {g.Level} • {g.Members.Count}/{plugin.Config.GuildSize} • bonus {service.Combat(p)}%\n" +
                        $"Kontrakty tygodnia {g.Weekly(DateTime.Today)}/{plugin.Config.GuildWeeklyGoal} • kolekcja {g.Collection.Count}/4";
                    response += "\n.gildia utworz TAG Nazwa tak | zapros [ID] | dolacz | opusc tak | herb | historia | top";
                    return true;
            }
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class HonorCommand : PlayerCommand
    {
        public override string Command => "honor";
        public override string[] Aliases => new[] { "rep" };
        public override string Description => "Wyróżnij jedną osobę po wspólnej rundzie.";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile p, ArraySegment<string> args, out string response)
        {
            response = $"Reputacja • {p.Career.Reputation}\n.honor [ID] [numer]\n" +
                string.Join("\n", Honor.Categories.Select((name, i) => $"{i + 1}. {name} • {(p.Career.Honor.TryGetValue(name, out int n) ? n : 0)}"));
            if (args.Count == 0) return true;
            if (args.Count < 2 || !int.TryParse(args.Last(), out int choice) ||
                !CommandHelper.TryFindPlayer(args.Take(args.Count - 1), null, out var target, out response)) return false;
            response = "Głos niedostępny. Jeden głos po wspólnej rundzie, limit dla pary graczy.";
            if (!plugin.Honor.Vote(p, plugin.Profiles.Get(target), choice - 1, DateTime.UtcNow)) return false;
            Ui.Notify(target, Overlay.Green, "WYRÓŻNIENIE", Honor.Categories[choice - 1]);
            response = "Przyznano punkt reputacji.";
            return true;
        }
    }
}

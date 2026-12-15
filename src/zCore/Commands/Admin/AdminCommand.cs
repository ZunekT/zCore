using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using CommandSystem;
using Exiled.API.Features;
using Exiled.Permissions.Extensions;
using zCore.Data;
using zCore.Features;
using zCore.Features.Coin;

namespace zCore.Commands
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    [CommandHandler(typeof(GameConsoleCommandHandler))]
    public class AdminCommand : ICommand
    {
        internal const string Permission = "zcore.admin";

        public string Command => "zcore";

        public string[] Aliases => new string[0];

        public string Description => "Zarządzanie zCoinami, XP i eventami zCore.";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (!sender.CheckPermission(Permission))
            {
                response = $"Brak uprawnienia: {Permission}";
                return false;
            }

            if (Plugin.Instance == null)
            {
                response = "zCore jest wyłączony.";
                return false;
            }

            // Z konsoli serwera nie ma "siebie", a kolorowe tagi byłyby w niej widoczne jako tekst.
            Player self = Player.Get(sender);

            if (Plugin.Instance.Profiles.Get(self) == null)
                self = null;

            bool success = Run(Plugin.Instance, arguments, self, self?.Nickname ?? sender.LogName, out response);

            if (self == null || !Plugin.Instance.Config.ConsoleColors)
                response = Ui.StripTags(response);

            return success;
        }

        internal static bool Run(Plugin plugin, ArraySegment<string> arguments, Player self, string adminName, out string response)
        {
            bool result = ExecuteAction(plugin, arguments, self, adminName, out response);
            string operation = string.Equals(arguments.FirstOrDefault(), "kod", StringComparison.OrdinalIgnoreCase) ? "kod" : string.Join(" ", arguments);
            if (arguments.Count > 0) plugin.Admin.Audit(self?.DoNotTrack == true ? "DNT" : adminName, operation, result);
            return result;
        }

        private static bool ExecuteAction(Plugin plugin, ArraySegment<string> arguments, Player self, string adminName, out string response)
        {
            string action = arguments.FirstOrDefault()?.ToLowerInvariant();

            if (action == null)
            {
                response = GetUsage();
                return true;
            }

            ArraySegment<string> rest = new ArraySegment<string>(arguments.Array, arguments.Offset + 1, arguments.Count - 1);

            switch (action)
            {
                case "ekonomia":
                    response = Ui.Title("EKONOMIA • 7 DNI") + "\n" + string.Join("\n", plugin.Economy.Lines());
                    return true;
                case "incydent":
                    string id = rest.FirstOrDefault();
                    if (id == "stop") { plugin.Incidents.Stop(); response = "Zakończono."; return true; }
                    if (id != null && plugin.Incidents.Start(id)) { response = plugin.Incidents.Status; return true; }
                    response = "zcore incydent [id/stop] " + string.Join(", ", plugin.Config.Incidents.Keys.Select(k => k.ToString()).Concat(plugin.Api.Events.Items.Select(e => e.Id)));
                    return id == null;
                case "audyt":
                    response = string.Join("\n", plugin.Admin.Recent);
                    return true;
                case "kod":
                    return plugin.Promotions.Manage(rest.ToArray(), out response);
                case "przywroc":
                    return plugin.Profiles.Restore(rest.ToArray(), out response);
                case "dodaj":
                case "add":
                case "usun":
                case "usuń":
                case "remove":
                case "ustaw":
                case "set":
                    return ChangeCoins(plugin, action, rest, self, adminName, out response);

                case "xp":
                    return GiveXp(plugin, rest, self, out response);

                case "historia":
                case "history":
                    if (!CommandHelper.TryFindPlayer(rest, self, out Player target, out response))
                        return false;

                    response = HistoryCommand.Format(plugin.Profiles.Get(target));
                    return true;

                case "event":
                    return ManageEvent(plugin, rest, out response);

                case "admin":
                    response = GetUsage();
                    return true;

                case "runda":
                    return ManageRound(plugin, rest, out response);

                case "sezon":
                    return ManageSeason(plugin, rest, out response);

                case "moneta":
                    return TestCoin(plugin, rest, self, out response);

                default:
                    response = GetUsage();
                    return false;
            }
        }

        /// <summary>Uruchamia wybrany efekt monetki na wpisującym, żeby dało się je sprawdzić bez losowania.</summary>
        private static bool TestCoin(Plugin plugin, ArraySegment<string> arguments, Player self, out string response)
        {
            if (arguments.Count == 0)
            {
                response = Ui.Title("EFEKTY MONETKI") + "\n" + string.Join("\n", plugin.Coins.All.Select((e, i) => Ui.Command($"{i + 1}. {e.Id}", e.Name)));
                return true;
            }

            string query = arguments.First();
            CoinEffect effect = plugin.Coins.All.FirstOrDefault(e => string.Equals(e.Id, query, StringComparison.OrdinalIgnoreCase));

            if (effect == null && int.TryParse(query, out int number) && number >= 1 && number <= plugin.Coins.All.Count)
                effect = plugin.Coins.All[number - 1];

            if (effect == null)
            {
                response = "Nie ma takiego efektu. Listę pokazuje: zcore moneta";
                return false;
            }

            if (self == null || !self.IsAlive || !self.IsHuman)
            {
                response = "Efekt można przetestować tylko na sobie, jako żywy człowiek.";
                return false;
            }

            if (!plugin.Coins.Run(self, effect, "Test administratora"))
            {
                response = $"Efektu {effect.Id} nie da się teraz użyć (np. nie masz karty albo masz pełne HP).";
                return false;
            }

            response = $"Uruchomiono efekt: {effect.Name}";
            return true;
        }

        private static bool ManageRound(Plugin plugin, ArraySegment<string> arguments, out string response)
        {
            RoundEventType[] all = Enum.GetValues(typeof(RoundEventType)).Cast<RoundEventType>().Where(t => t != RoundEventType.None).ToArray();
            string query = arguments.FirstOrDefault();

            if (query == null)
            {
                response = string.Join("\n",
                    Ui.Title("EVENTY RUNDY"),
                    Ui.Row("Teraz", RoundEvents.GetName(plugin.RoundEvents.Current)),
                    string.Join("\n", all.Select((t, i) => Ui.Command($"{i + 1}. {RoundEvents.GetName(t)}", plugin.RoundEvents.GetDescription(t)))));
                return true;
            }

            if (string.Equals(query, "stop", StringComparison.OrdinalIgnoreCase))
            {
                plugin.RoundEvents.Stop();
                response = "Event rundy zakończony.";
                return true;
            }

            if (!int.TryParse(query, out int number) || number < 1 || number > all.Length)
            {
                response = $"Użycie: zcore runda [1-{all.Length}] albo zcore runda stop";
                return false;
            }

            RoundEventType type = all[number - 1];

            if (Round.IsStarted && !Round.IsEnded)
            {
                plugin.RoundEvents.Start(type);
                response = $"Włączono: {RoundEvents.GetName(type)}";
            }
            else
            {
                plugin.RoundEvents.Plan(type);
                response = $"W następnej rundzie będzie: {RoundEvents.GetName(type)}";
            }

            return true;
        }

        private static bool ManageSeason(Plugin plugin, ArraySegment<string> arguments, out string response)
        {
            bool isEnding = string.Equals(arguments.FirstOrDefault(), "zakoncz", StringComparison.OrdinalIgnoreCase);

            if (!isEnding)
            {
                response = $"Trwa sezon {plugin.Seasons.Number}, {plugin.Seasons.TimeLeftText}. Wcześniejszy koniec: zcore sezon zakoncz";
                return true;
            }

            if (arguments.Count < 2 || !string.Equals(arguments.Last(), "tak", StringComparison.OrdinalIgnoreCase))
            {
                response = "Ranking sezonu i battle pass wszystkich graczy ruszą od zera, a najlepsi dostaną nagrody. Tego nie da się cofnąć. Potwierdzenie: zcore sezon zakoncz tak";
                return true;
            }

            if (!plugin.Seasons.TryEnd())
            {
                response = $"Nie zmieniono sezonu. Oczekujące wypłaty: {plugin.Seasons.PendingCount}. Sprawdź log serwera.";
                return false;
            }
            response = $"Zaczął się sezon {plugin.Seasons.Number}. Oczekujące wypłaty: {plugin.Seasons.PendingCount}.";
            return true;
        }

        private static string GetUsage() => string.Join("\n",
            Ui.Title("ADMIN"),
            Ui.Command("zcore ekonomia / audyt / incydent", "raport 7 dni, operacje i wydarzenia"),
            Ui.Command("zcore kod dodaj [nazwa] [kwota] [limit] [dni] | lista | usun [nazwa]", "kody"),
            Ui.Command("zcore przywroc RRRR-MM-DD UserId tak", "przywraca profil offline"),
            Ui.Command("zcore dodaj [gracz] [kwota]", "dodaje zCoiny"),
            Ui.Command("zcore usun [gracz] [kwota]", "usuwa zCoiny"),
            Ui.Command("zcore ustaw [gracz] [kwota]", "ustawia stan zCoinów"),
            Ui.Command("zcore xp [gracz] [ilość]", "dodaje XP"),
            Ui.Command("zcore historia [gracz]", "ostatnie transakcje gracza"),
            Ui.Command("zcore event [mnożnik] [czas]", "włącza event XP, np. zcore event 2 48h (m, h albo d)"),
            Ui.Command("zcore event stop", "kończy event XP"),
            Ui.Command("zcore runda [numer]", "włącza event rundy (bez numeru: lista, stop: kończy)"),
            Ui.Command("zcore sezon", "trwający sezon, a zcore sezon zakoncz zaczyna nowy"),
            Ui.Command("zcore moneta [numer/id]", "testuje efekt monetki na Tobie (bez numeru: lista)"),
            "  " + Ui.Muted("[gracz] to nick albo ID. Bez gracza komenda dotyczy Ciebie, np. zcore dodaj 100"));

        private static bool ChangeCoins(Plugin plugin, string action, ArraySegment<string> arguments, Player self, string adminName, out string response)
        {
            if (!CommandHelper.TryParsePlayerAndAmount(arguments, self, out Player target, out long amount, out response))
                return false;

            PlayerProfile profile = plugin.Profiles.Get(target);
            long delta;

            switch (action)
            {
                case "dodaj":
                case "add":
                    delta = amount;
                    break;
                case "ustaw":
                case "set":
                    delta = amount - profile.Coins;
                    break;
                default:
                    delta = -amount;
                    break;
            }

            long change = plugin.Wallet.Change(profile, delta, $"Administrator: {adminName}");
            plugin.Profiles.Save(profile);

            response = $"{Ui.Safe(target.Nickname)}: {(change < 0 ? Ui.Bad($"{change}") : Ui.Good($"+{change}"))} zCoin. Stan: {Ui.Coins(profile.Coins)}.";
            return true;
        }

        private static bool GiveXp(Plugin plugin, ArraySegment<string> arguments, Player self, out string response)
        {
            if (!CommandHelper.TryParsePlayerAndAmount(arguments, self, out Player target, out long amount, out response))
                return false;

            PlayerProfile profile = plugin.Profiles.Get(target);

            if (plugin.Levels.IsMaxLevel(profile))
            {
                response = $"{Ui.Safe(target.Nickname)} ma już maksymalny LVL.";
                return false;
            }

            if (!plugin.Levels.GiveXp(target, (int)amount, "od administracji", false))
            {
                response = "Przyznanie XP zostało anulowane.";
                return false;
            }
            plugin.Achievements.Check(target);
            plugin.Profiles.Save(profile);

            response = $"{Ui.Safe(target.Nickname)}: {Ui.Good($"+{amount} XP")}. Ma teraz {profile.Level} LVL i {Ui.Coins(profile.Coins)}.";
            return true;
        }

        private static bool ManageEvent(Plugin plugin, ArraySegment<string> arguments, out string response)
        {
            if (arguments.Count == 0)
            {
                response = plugin.XpEvent.IsActive ? $"Trwa event: {plugin.XpEvent.Description}" : "Żaden event XP nie trwa.";
                return true;
            }

            if (string.Equals(arguments.First(), "stop", StringComparison.OrdinalIgnoreCase))
            {
                if (!plugin.XpEvent.IsActive)
                {
                    response = "Żaden event XP nie trwa.";
                    return false;
                }

                plugin.XpEvent.Stop();
                Map.Broadcast(8, "<color=#ffd700><b>Event XP został zakończony.</b></color>");
                response = "Event XP zakończony.";
                return true;
            }

            if (arguments.Count != 2 || !TryParseMultiplier(arguments.First(), out double multiplier) || !TryParseDuration(arguments.Last(), out TimeSpan duration))
            {
                response = "Użycie: zcore event [mnożnik od 1.1 do 10] [czas do 30 dni, np. 30m, 48h, 2d]";
                return false;
            }

            plugin.XpEvent.Start(multiplier, duration);
            Map.Broadcast(10, $"<color=#ffd700><b>Event XP!</b></color> {plugin.XpEvent.Description}");
            response = $"Event włączony: {plugin.XpEvent.Description}";
            return true;
        }

        public static bool TryParseMultiplier(string text, out double multiplier) =>
            double.TryParse(text.TrimStart('x', 'X').Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out multiplier)
            && multiplier >= 1.1 && multiplier <= 10;

        public static bool TryParseDuration(string text, out TimeSpan duration)
        {
            duration = TimeSpan.Zero;
            Match match = Regex.Match(text.ToLowerInvariant(), "^([0-9]{1,5})([mhd])$");

            if (!match.Success)
                return false;

            int value = int.Parse(match.Groups[1].Value);
            string unit = match.Groups[2].Value;

            duration = unit == "m" ? TimeSpan.FromMinutes(value) : unit == "h" ? TimeSpan.FromHours(value) : TimeSpan.FromDays(value);
            return duration > TimeSpan.Zero && duration <= TimeSpan.FromDays(30);
        }
    }
}

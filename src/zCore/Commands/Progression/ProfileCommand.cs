using System;
using System.Collections.Generic;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class ProfileCommand : PlayerCommand
    {
        public override string Command => "profil";

        public override string[] Aliases => new[] { "profile" };

        public override string Description => "Pokazuje Twój profil zCore.";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            Config config = plugin.Config;
            if (arguments.Count > 0)
            {
                response = "Karta niedostępna. Użycie .profil [ID gracza online]";
                if (arguments.Count != 1 || !int.TryParse(arguments.First(), out int id)) return false;
                var target = Player.List.FirstOrDefault(x => x.Id == id && x.IsConnected && !x.IsHost &&
                    !x.IsNPC && !x.DoNotTrack && !string.IsNullOrEmpty(x.UserId));
                if (target == null) return false;
                var other = plugin.Profiles.Cached(target.UserId);
                if (!Career.Visible(other)) return false;
                var card = new List<string>
                {
                    Ui.Title("KARTA " + other.Career.CardNumber),
                    Cosmetic.Signature(config, other),
                    Ui.Row("LVL", other.Level.ToString()),
                    Ui.Row("Ulubiona specjalizacja", other.Career.Favorite(config)),
                    Ui.Row("Gablotka", other.Career.Badges(config, other)),
                    Ui.Row("Reputacja", other.Career.Reputation.ToString())
                };
                foreach (var award in plugin.Profiles.Rarest(other, config))
                    card.Add(Ui.Row(award.Name, $"{award.Owners} os."));
                response = string.Join("\n", card);
                return true;
            }
            List<string> lines = new List<string>
            {
                Ui.Title("PROFIL"),
                Ui.Row("Karta", profile.Career.CardNumber ?? "sesja prywatna"),
                Ui.Row("Gablotka", profile.Career.Badges(config, profile)),
                Ui.Row("Ulubiona specjalizacja", profile.Career.Favorite(config)),
                Ui.Row("Nick", $"<b>{Cosmetic.Signature(config, profile)}</b> {Ui.Muted($"(ID {player.Id})")}"),
                Ui.Row("Honor", profile.Career.Reputation.ToString()),
                Ui.Row("Gildia", plugin.Guilds.Of(profile)?.Label ?? "Brak • .gildia"),
                Ui.Row("Kontrakty", profile.Career.Contracts.ToString()),
                Ui.Row("Specjalizacja", config.Specializations.Find(s => s.Id == profile.Specialization)?.Name ?? "Brak  •  .spec"),
                Ui.Row("Bonus powrotu", profile.ReturnRounds > 0 ? $"×2 XP • rundy: {profile.ReturnRounds}" : "—"),
                Ui.Row("zCoiny", $"<b>{Ui.Coins(profile.Coins)}</b>"),
                Ui.Section("Poziom"),
            };

            string prestige = profile.Prestige > 0
                ? $"  {Ui.Accent($"Prestiż {profile.Prestige} (+{profile.Prestige * config.PrestigeXpBonusPercent}% XP)")}"
                : string.Empty;

            lines.Add(Ui.Row("LVL", $"<b>{profile.Level}</b>{prestige}"));

            if (plugin.Levels.IsMaxLevel(profile))
            {
                lines.Add(Ui.Row("XP", $"{Ui.Bar(1)} MAX"));
            }
            else
            {
                long required = plugin.Levels.GetRequiredXp(profile.Level);
                lines.Add(Ui.Row("XP", $"{Ui.Bar((double)profile.Xp / required)} {profile.Xp}/{required}"));
            }

            int interval = config.CheckpointInterval;
            int next = interval > 0 ? (profile.Level / interval + 1) * interval : 0;

            if (next > 0 && next <= config.MaxLevel)
                lines.Add(Ui.Row("Checkpoint", $"{next} LVL {Ui.Good($"(+{plugin.Levels.GetCheckpointReward(next)} zCoin)")}"));

            if (plugin.XpEvent.IsActive)
                lines.Add(Ui.Row("Event", Ui.Good(plugin.XpEvent.Description)));

            lines.Add(Ui.Section("Statystyki"));
            lines.Add(Ui.Row("Zabójstwa / śmierci", $"{profile.Kills} / {profile.Deaths} {Ui.Muted($"(K/D {(double)profile.Kills / Math.Max(1, profile.Deaths):0.00})")}"));
            lines.Add(Ui.Row("Zabite SCP", profile.ScpKills.ToString()));
            lines.Add(Ui.Row("Ucieczki", profile.Escapes.ToString()));
            lines.Add(Ui.Row("Wygrane rundy", profile.Wins.ToString()));
            lines.Add(Ui.Row("Czas gry", $"{profile.PlayMinutes / 60} h {profile.PlayMinutes % 60} min"));
            lines.Add(Ui.Row("Osiągnięcia", $"{plugin.Achievements.GetUnlockedTiers(profile)}/{plugin.Achievements.TotalTiers}"));

            lines.Add(Ui.Row("Hakowania / rzuty monetą", $"{profile.Hacks} / {profile.CoinFlips}"));
            lines.Add(Ui.Row("Najlepsza seria", profile.BestStreak.ToString()));

            int roundSpeed = plugin.Speed.GetRoundSpeed(profile.UserId, player.IsScp);

            lines.Add(Ui.Section("Ulepszenia"));
            lines.Add(Ui.Row("Szybkość", $"+{plugin.Skills.Speed(profile)}%" + (roundSpeed > 0 ? Ui.Good($" (+{roundSpeed}% w tej rundzie)") : string.Empty)));
            lines.Add(Ui.Row("HP", $"+{plugin.Skills.Health(profile)}"));
            lines.Add(Ui.Row("Stamina", $"zużycie -{plugin.Skills.Stamina(profile)}%"));

            if (plugin.Daily.CanClaim(profile, DateTime.Now))
                lines.Add($"\n{Ui.Good("Nagroda dzienna czeka:")} {Ui.Highlight(".daily")}");

            if (!profile.IsPersistent)
                lines.Add("\n" + Ui.Bad("Ten profil nie jest zapisywany (Do Not Track albo błąd odczytu danych)."));

            response = string.Join("\n", lines);
            return true;
        }
    }
}

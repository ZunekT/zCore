using InventorySystem.Items;
using System;
using Stopwatch = System.Diagnostics.Stopwatch;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Enums;
using Exiled.API.Extensions;
using Exiled.API.Features;
using Exiled.Events.EventArgs.Player;
using Exiled.Events.EventArgs.Scp914;
using Exiled.Events.EventArgs.Server;
using MEC;
using PlayerRoles;
using zCore.Data;
using zCore.Features;
using zCore.Features.Coin;
using zCore.Features.Hacking;
using PlayerEvents = Exiled.Events.Handlers.Player;
using Scp914Events = Exiled.Events.Handlers.Scp914;
using ServerEvents = Exiled.Events.Handlers.Server;
using LabPlayers = LabApi.Events.Handlers.PlayerEvents;
using Scp079Events = Exiled.Events.Handlers.Scp079;
using Exiled.Events.EventArgs.Scp079;

namespace zCore
{
    public class EventHandlers
    {
        private const int TickSeconds = 2;

        private readonly Plugin plugin;
        private CoroutineHandle tickCoroutine;
        private CoroutineHandle worldCoroutine;

        // Ile razy w tej rundzie gracz dostał XP za hakowanie.
        private readonly Dictionary<string, int> rewardedHacks = new Dictionary<string, int>();

        public EventHandlers(Plugin plugin)
        {
            this.plugin = plugin;
        }

        public void Register()
        {
            PlayerEvents.Transmitting += plugin.Incidents.Transmit;
            PlayerEvents.Verified += OnVerified;
            PlayerEvents.Left += OnLeft;
            PlayerEvents.Spawned += OnSpawned;
            PlayerEvents.Died += OnDied;
            PlayerEvents.Escaping += plugin.Support.Escaping;
            PlayerEvents.InteractingElevator += OnElevator;
            PlayerEvents.TriggeringTesla += OnTesla;
            Scp079Events.InteractingTesla += OnScpTesla;
            PlayerEvents.ThrowingRequest += plugin.Hacking.Mines.OnThrow;
            LabPlayers.InteractedToy += plugin.Hacking.Mines.OnInteract;
            PlayerEvents.Escaped += OnEscaped;
            PlayerEvents.FlippingCoin += OnFlippingCoin;
            PlayerEvents.InteractingDoor += OnInteractingDoor;
            PlayerEvents.ActivatingWarheadPanel += OnActivatingWarheadPanel;
            PlayerEvents.ChangedItem += OnChangedItem;
            PlayerEvents.Hurting += OnHurting;
            PlayerEvents.Hurt += OnHurt;
            PlayerEvents.Healing += OnHealing;
            PlayerEvents.UsedItem += OnUsedItem;
            PlayerEvents.Dying += OnDying;
            Scp914Events.UpgradingInventoryItem += OnUpgradingInventoryItem;
            Scp914Events.UpgradingPickup += OnUpgradingPickup;
            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
            ServerEvents.RoundStarted += OnRoundStarted;
            ServerEvents.RoundEnded += OnRoundEnded;
            ServerEvents.RestartingRound += OnRestartingRound;
            plugin.Hacking.Hacked += OnHacked;
            plugin.Coins.Flipped += OnCoinFlipped;

            StartTicking();
        }

        public void Unregister()
        {
            PlayerEvents.Transmitting -= plugin.Incidents.Transmit;
            PlayerEvents.Verified -= OnVerified;
            PlayerEvents.Left -= OnLeft;
            PlayerEvents.Spawned -= OnSpawned;
            PlayerEvents.Died -= OnDied;
            PlayerEvents.Escaping -= plugin.Support.Escaping;
            PlayerEvents.InteractingElevator -= OnElevator;
            PlayerEvents.TriggeringTesla -= OnTesla;
            Scp079Events.InteractingTesla -= OnScpTesla;
            PlayerEvents.ThrowingRequest -= plugin.Hacking.Mines.OnThrow;
            LabPlayers.InteractedToy -= plugin.Hacking.Mines.OnInteract;
            PlayerEvents.Escaped -= OnEscaped;
            PlayerEvents.FlippingCoin -= OnFlippingCoin;
            PlayerEvents.InteractingDoor -= OnInteractingDoor;
            PlayerEvents.ActivatingWarheadPanel -= OnActivatingWarheadPanel;
            PlayerEvents.ChangedItem -= OnChangedItem;
            PlayerEvents.Hurting -= OnHurting;
            PlayerEvents.Hurt -= OnHurt;
            PlayerEvents.Healing -= OnHealing;
            PlayerEvents.UsedItem -= OnUsedItem;
            PlayerEvents.Dying -= OnDying;
            Scp914Events.UpgradingInventoryItem -= OnUpgradingInventoryItem;
            Scp914Events.UpgradingPickup -= OnUpgradingPickup;
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundStarted -= OnRoundStarted;
            ServerEvents.RoundEnded -= OnRoundEnded;
            ServerEvents.RestartingRound -= OnRestartingRound;
            plugin.Hacking.Hacked -= OnHacked;
            plugin.Coins.Flipped -= OnCoinFlipped;

            Timing.KillCoroutines(tickCoroutine);
            Timing.KillCoroutines(worldCoroutine);
        }

        private double nextStaffSecond;

        private static bool IsRoundInProgress => Round.IsStarted && !Round.IsEnded;

        private void OnVerified(VerifiedEventArgs ev)
        {
            Player player = ev.Player;
            PlayerProfile profile = plugin.Profiles.Get(player);

            if (profile == null)
                return;

            RoundReport.CheckReturn(profile, plugin.Config, DateTime.UtcNow);
            if (profile.ReturnRounds > 0)
                Ui.Notify(player, Overlay.Green, "WITAJ PONOWNIE", $"Podwójne XP • pozostałe rundy: {profile.ReturnRounds}");
            Ui.Print(player, $"Witaj, <b>{Ui.Safe(player.Nickname)}</b>! Listę komend pokazuje {Ui.Highlight(".zcore")}");

            if (player.DoNotTrack)
                Ui.Print(player, Ui.Bad("Masz włączone Do Not Track, więc Twój LVL i zCoiny nie będą zapisywane po wyjściu z serwera."));

            if (plugin.XpEvent.IsActive)
                Ui.Print(player, Ui.Good($"Trwa event: {plugin.XpEvent.Description}"));

            if (plugin.Daily.CanClaim(profile, DateTime.Now))
                Ui.Notify(player, Overlay.Green, "NAGRODA DZIENNA", "Odbierz ją w konsoli: .daily");

            if (plugin.Missions.GetToday(profile, DateTime.Now).Any(m => !m.Value.IsDone) ||
                plugin.Missions.GetToday(profile, DateTime.Now, true).Any(m => !m.Value.IsDone))
                Ui.Print(player, $"Masz aktywne misje • {Ui.Highlight(".misje")}");

            // Skasowane są tylko umiejętności spoza obecnego drzewka, a ich punkty wracają.
            if (plugin.Skills.RemoveUnknown(profile))
                Ui.Notify(player, Overlay.Purple, "NOWE DRZEWKO", $"Punkty wróciły ({plugin.Skills.GetFree(profile)}). Wydaj je: .umiejetnosci");

            // Po obniżeniu wymagań w configu zebrane XP może wystarczać na wyższy LVL.
            if (profile.Xp >= plugin.Levels.GetRequiredXp(profile.Level) && !plugin.Levels.IsMaxLevel(profile))
            {
                plugin.Levels.ApplyXp(profile, 0);
                plugin.Profiles.Save(profile);
                Ui.Notify(player, Overlay.Gold, "AWANS", $"Nowe wymagania XP. Masz teraz {profile.Level} LVL");
            }

            foreach (string notice in profile.Notices)
                Ui.Notify(player, Overlay.Gold, "GDY CIĘ NIE BYŁO", notice);

            if (profile.Notices.Count > 0)
            {
                profile.Notices.Clear();
                plugin.Profiles.Save(profile);
            }

            plugin.Achievements.Check(player);

            // Ranga z konfiguracji serwera jest nadawana chwilę po wejściu, a prestiż nie może jej zastąpić.
            Timing.CallDelayed(2f, () =>
            {
                if (Plugin.Instance == plugin && player.IsConnected)
                    plugin.Levels.UpdateBadge(player);
            });
        }

        private void OnLeft(LeftEventArgs ev)
        {
            plugin.Incidents.Remove(ev.Player?.UserId);
            plugin.ForgetSettings(ev.Player);
            plugin.Duels.Forget(ev.Player);
            plugin.Menu.Forget(ev.Player);
            Minimap.Forget(ev.Player);
            plugin.Support.Forget(ev.Player);
            plugin.Hacking.Mines.Forget(ev.Player);
            plugin.Hacking.ForgetDoors(ev.Player?.UserId);
            plugin.Streaks.End(ev.Player?.UserId);
            plugin.Hud.Forget(ev.Player);
            Overlay.Forget(ev.Player);
            plugin.Profiles.Unload(ev.Player?.UserId, true);
        }

        private void OnSpawned(SpawnedEventArgs ev)
        {
            Player player = ev.Player;
            if (player.IsAlive) plugin.Support.ForgetLife(player);
            plugin.Hacking.Mines.Hide(player);

            if (plugin.Profiles.Get(player) == null)
                return;

            plugin.Coins.Actions.RestoreSize(player);

            if (!player.IsAlive)
                return;

            RoleTypeId role = player.Role.Type;

            // Bez ucieczki i zmiany roli przez admina, żeby nie dało się mnożyć przedmiotów.
            bool isNewLife = ev.Reason == SpawnReason.RoundStart || ev.Reason == SpawnReason.LateJoin
                || ev.Reason == SpawnReason.Respawn || ev.Reason == SpawnReason.RespawnMiniwave;

            // Gra ustawia HP i ekwipunek roli dopiero po tym evencie.
            Timing.CallDelayed(0.5f, () =>
            {
                if (Plugin.Instance != plugin || !player.IsConnected || player.Role.Type != role)
                    return;

                plugin.Upgrades.Apply(player);
                plugin.Speed.Apply(player);

                if (!isNewLife)
                    return;

                plugin.Upgrades.GiveStartItems(player);
                plugin.Effects.GiveStartItems(player);

                if (plugin.RoundEvents.Current == RoundEventType.CoinForAll && player.IsHuman && !player.IsInventoryFull)
                    player.AddItem(ItemType.Coin);
            });
        }

        private void OnFlippingCoin(FlippingCoinEventArgs ev)
        {
            if (ev.IsAllowed && plugin.Staff.On("coins", ev.Player))
                plugin.Coins.OnFlip(ev.Player, ev.Item);
        }

        private void OnElevator(InteractingElevatorEventArgs ev)
        {
            if (ev.IsAllowed && plugin.Staff.On("hacking", ev.Player) && plugin.Hacking.OnElevator(ev.Player, ev.Lift))
                ev.IsAllowed = false;
        }

        private void OnTesla(TriggeringTeslaEventArgs ev)
        {
            if (plugin.Hacking.IsDisabled(ev.Tesla))
                ev.IsAllowed = false;
        }

        private void OnScpTesla(InteractingTeslaEventArgs ev)
        {
            if (plugin.Hacking.IsDisabled(ev.Tesla))
                ev.IsAllowed = false;
        }

        private void OnInteractingDoor(InteractingDoorEventArgs ev)
        {
            if (!ev.CanInteract || !plugin.Staff.On("hacking", ev.Player))
                return;

            HackResult result = plugin.Hacking.OnDoor(ev.Player, ev.Door);

            // CanInteract = false pomija interakcję po cichu, bez dźwięku odmowy.
            if (result == HackResult.Block)
                ev.CanInteract = false;
            else if (result == HackResult.Allow)
                ev.IsAllowed = true;
        }

        private void OnActivatingWarheadPanel(ActivatingWarheadPanelEventArgs ev)
        {
            if (plugin.Staff.On("hacking", ev.Player) && plugin.Hacking.OnWarheadPanel(ev.Player) == HackResult.Block)
                ev.IsAllowed = false;
        }

        private void OnChangedItem(ChangedItemEventArgs ev)
        {
            plugin.Hacking.OnItemChanged(ev.Player, ev.Item);
            plugin.Hacking.Mines.OnItemChanged(ev.Player, ev.Item);
            plugin.Coins.OnItemChanged(ev.Player, ev.Item);
        }

        private void OnUpgradingInventoryItem(UpgradingInventoryItemEventArgs ev)
        {
            if (!ev.IsAllowed || ev.Item == null || !plugin.Coins.OnUpgrade(ev.Item.Type, ev.KnobSetting))
                return;

            // Moneta zostaje ta sama, bo po numerze seryjnym plugin poznaje, że daje efekty.
            ev.IsAllowed = false;

            if (plugin.Coins.Charge(ev.Item.Serial))
                Overlay.Toast(ev.Player, Overlay.Gold, "MONETA ULEPSZONA", "Teraz rzut daje losowy efekt");
        }

        private void OnUpgradingPickup(UpgradingPickupEventArgs ev)
        {
            if (!ev.IsAllowed || ev.Pickup == null || !plugin.Coins.OnUpgrade(ev.Pickup.Type, ev.KnobSetting))
                return;

            // Zablokowane ulepszanie nie przenosi przedmiotu do wyjścia, więc robi to plugin.
            ev.IsAllowed = false;
            plugin.Coins.Charge(ev.Pickup.Serial);
            ev.Pickup.Position = ev.OutputPosition;
        }

        private void OnHurting(HurtingEventArgs ev) => plugin.Effects.OnHurting(ev);

        private void OnHurt(HurtEventArgs ev)
        {
            plugin.Support.Hurt(ev);
            plugin.Effects.OnHurt(ev.Player);
        }

        private void OnHealing(HealingEventArgs ev) => plugin.Effects.OnHealing(ev);

        private void OnUsedItem(UsedItemEventArgs ev)
        {
            var type = ev.Item?.Type ?? ItemType.None;
            plugin.Effects.OnItemUsed(ev.Player, type);
            if (IsRoundInProgress && (type == ItemType.Medkit || type == ItemType.Painkillers || type == ItemType.SCP500))
                plugin.Report.Get(ev.Player.UserId).Medicines++;
        }

        private void OnDying(DyingEventArgs ev)
        {
            if (ev.IsAllowed && plugin.Ultimates.TrySurvive(ev.Player, ev.DamageHandler?.Type ?? DamageType.Unknown))
                ev.IsAllowed = false;
        }

        private void OnHacked(Player player)
        {
            PlayerProfile profile = plugin.Profiles.Get(player);

            if (profile == null || !IsRoundInProgress)
                return;

            profile.Hacks++;
            plugin.Report.Get(profile.UserId).Hacks++;
            profile.IsDirty = true;

            int rewarded = rewardedHacks.TryGetValue(profile.UserId, out int count) ? count : 0;

            if (rewarded < plugin.Config.XpHackLimit)
            {
                rewardedHacks[profile.UserId] = rewarded + 1;
                plugin.Levels.GiveXp(player, plugin.Config.XpPerHack + plugin.Skills.GetBonus(profile, SkillEffect.HackXp), "hakowanie");
            }

            plugin.Missions.Add(player, MissionStat.Hacks);
            plugin.Achievements.Check(player);
        }

        private void OnCoinFlipped(Player player, CoinEffect effect)
        {
            PlayerProfile profile = plugin.Profiles.Get(player);

            if (profile == null)
                return;

            profile.CoinFlips++;
            if (IsRoundInProgress) plugin.Report.Get(profile.UserId).Flips++;
            profile.MythicCoins += effect.Rarity == CoinRarity.Mythic ? 1 : 0;
            profile.IsDirty = true;

            plugin.Missions.Add(player, MissionStat.CoinFlips);
            plugin.Achievements.Check(player);
        }

        private void OnDied(DiedEventArgs ev)
        {
            plugin.Incidents.Remove(ev.Player?.UserId);
            plugin.Support.Died(ev);
            plugin.Hacking.Mines.Hide(ev.Player);
            plugin.Hacking.ForgetDoors(ev.Player?.UserId);
            plugin.Ultimates.ForgetLife(ev.Player?.UserId);
            plugin.Effects.ForgetLife(ev.Player?.UserId);
            int victimStreak = plugin.Streaks.End(ev.Player?.UserId);

            if (!IsRoundInProgress)
                return;

            PlayerProfile victim = plugin.Profiles.Get(ev.Player);

            if (victim != null)
            {
                victim.Deaths++;
                victim.Career.Role(ev.TargetOldRole.ToString()).Deaths++;
                plugin.Report.Get(victim.UserId).Deaths++;
                victim.IsDirty = true;
                plugin.Achievements.Check(ev.Player);
            }

            // Bez nagrody za samobójstwo i zabicie sojusznika.
            if (ev.Attacker == null || ev.Attacker == ev.Player || ev.Attacker.Role.Side == ev.TargetOldRole.GetSide())
                return;

            PlayerProfile killer = plugin.Profiles.Get(ev.Attacker);

            if (killer == null)
                return;

            bool isScp = RoleExtensions.GetTeam(ev.TargetOldRole) == Team.SCPs && ev.TargetOldRole != RoleTypeId.Scp0492;

            killer.Kills++;
            killer.Career.Role(ev.Attacker.Role.Type.ToString()).Kills++;
            killer.IsDirty = true;

            if (isScp) killer.ScpKills++;
            int baseXp = isScp ? plugin.Config.XpPerScpKill : plugin.Config.XpPerKill;
            int xp = plugin.Report.Kill(killer, victim?.UserId, baseXp);
            plugin.Levels.GiveXp(ev.Attacker, xp, isScp ? "zabicie SCP" : "zabójstwo");
            if (xp > 0 && plugin.Staff.On("streaks", ev.Attacker))
                plugin.Streaks.OnKill(ev.Attacker, killer, ev.Player, victimStreak);
            var score = plugin.Report.Get(killer.UserId);
            score.Best = Math.Max(score.Best, plugin.Streaks.Get(killer.UserId));
            plugin.Missions.Add(ev.Attacker, MissionStat.Kills);

            if (isScp)
                plugin.Missions.Add(ev.Attacker, MissionStat.ScpKills);

            plugin.Effects.OnKill(ev.Attacker, ev.Player, xp > 0);
            plugin.Ultimates.OnKill(ev.Attacker, killer);
            plugin.Achievements.Check(ev.Attacker);
        }

        private void OnEscaped(EscapedEventArgs ev)
        {
            plugin.Support.Escaped(ev);
            plugin.Contracts.Escape(ev.Player, ev.OldRole.Type);
            PlayerProfile profile = plugin.Profiles.Get(ev.Player);

            if (profile == null)
                return;

            profile.Escapes++;
            profile.Career.Role(ev.OldRole.Type.ToString()).Escapes++;
            plugin.Report.Get(profile.UserId).Escapes++;
            profile.IsDirty = true;
            plugin.Levels.GiveXp(ev.Player, plugin.Skills.AddPercent(profile, SkillEffect.EscapeXp, plugin.Config.XpPerEscape), "ucieczka");
            plugin.Missions.Add(ev.Player, MissionStat.Escapes);
            plugin.Achievements.Check(ev.Player);
        }

        private void OnRoundStarted()
        {
            plugin.Report.Start();
            plugin.Contracts.Reset();
            plugin.Incidents.BeginRound();
            plugin.RoundEvents.OnRoundStarted();
        }

        private void OnRoundEnded(RoundEndedEventArgs ev)
        {
            plugin.Dev.RoundEnded();
            long roundStamp = Stopwatch.GetTimestamp();
            ResetWorld();
            foreach (Player player in Player.List.Where(p => plugin.Activity.HasPlayed(p.UserId)).ToList())
            {
                PlayerProfile profile = plugin.Profiles.Get(player);

                if (profile == null)
                    continue;

                profile.RoundsPlayed++;
                plugin.Report.Get(profile.UserId);
                profile.IsDirty = true;
                plugin.Achievements.Check(player);
            }

            if (ev.LeadingTeam != LeadingTeam.Draw)
            {
                foreach (Player player in Player.List.Where(p => p.IsAlive && p.LeadingTeam == ev.LeadingTeam).ToList())
                {
                    PlayerProfile profile = plugin.Profiles.Get(player);

                    if (profile == null)
                        continue;

                    profile.Wins++;
                    plugin.Report.Get(profile.UserId).Won = true;
                    profile.IsDirty = true;
                    plugin.Levels.GiveXp(player, plugin.Skills.AddPercent(profile, SkillEffect.WinXp, plugin.Config.XpPerWin), "wygrana runda");
                    plugin.Missions.Add(player, MissionStat.Wins);
                    plugin.Achievements.Check(player);
                }
            }

            foreach (var player in Player.List.ToArray()) plugin.Contracts.Check(player, true);
            plugin.Lottery.OnRoundEnded();
            plugin.Report.Finish();
            plugin.Profiles.SaveAll();

            if (plugin.Config.ShowTopOnRoundEnd)
                AnnounceTop();
            plugin.Admin.Sample("Koniec rundy", roundStamp);
        }

        private void AnnounceTop()
        {
            List<string> top = plugin.Profiles.GetRanking(RankingType.Level)
                .Take(3)
                .Select((entry, i) => $"{i + 1}. {Ui.Safe(entry.Nickname)} ({entry.Level} LVL{(entry.Prestige > 0 ? $", P{entry.Prestige}" : string.Empty)})")
                .ToList();

            if (top.Count > 0)
                Overlay.Announce("TOP GRACZY", string.Join("     ", top), 10f);
        }

        private void ResetWorld()
        {
            plugin.Incidents.Stop();
            plugin.Duels.Clear();
            plugin.Hacking.ResetRound();
            plugin.Support.ResetRound();
        }

        private void OnRestartingRound()
        {
            ResetWorld();
            plugin.Profiles.SaveAll();
        }

        private void OnWaitingForPlayers()
        {
            // Ekran "Oczekiwanie na graczy" to dziecko obiektu StartRound. Skala 0 leci do klienta przy spawnie obiektu, więc menu lobby go zastępuje.
            var start = UnityEngine.GameObject.Find("StartRound") ?? GameCore.RoundStart.singleton?.gameObject;
            if (start != null) start.transform.localScale = UnityEngine.Vector3.zero;
            plugin.Profiles.UnloadAll();
            plugin.Profiles.Backup(plugin.Config.BackupDays, DateTime.Today);
            plugin.Report.Reset();
            plugin.Contracts.Reset();
            plugin.Seasons.CheckEnd();
            rewardedHacks.Clear();
            plugin.Shop.ResetRound();
            plugin.Crates.ResetRound();
            plugin.Speed.ResetRound();
            plugin.Effects.ResetRound();
            plugin.Ultimates.ResetRound();
            plugin.Activity.ResetRound();
            plugin.Coins.ResetRound();
            ResetWorld();
            plugin.Streaks.ResetRound();
            plugin.RoundEvents.ResetRound();
            plugin.Hud.ResetRound();
            plugin.Menu.CloseAll();
            Minimap.Reset();
            Overlay.ResetRound();
            plugin.Moderation.ResetRound();
            plugin.Vip.ResetRound();
            plugin.Staff.EndAll();
            StartTicking();
        }

        private void StartTicking()
        {
            Timing.KillCoroutines(tickCoroutine);
            Timing.KillCoroutines(worldCoroutine);
            tickCoroutine = Timing.RunCoroutine(Tick());
            worldCoroutine = Timing.RunCoroutine(WorldTick());
        }

        private IEnumerator<float> WorldTick()
        {
            double nextWarning = 0;
            while (true)
            {
                yield return Timing.WaitForSeconds(0.06f);
                try
                {
                    long stamp = Stopwatch.GetTimestamp();
                    double now = Mirror.NetworkTime.time;
                    if (IsRoundInProgress)
                    {
                        plugin.Hacking.UpdateFacility(now);
                        plugin.Hacking.Mines.Tick(now);
                    }
                    long hudStamp = Stopwatch.GetTimestamp();
                    plugin.Hud.Tick(now);
                    plugin.Admin.Sample("HUD", hudStamp);
                    long overlayStamp = Stopwatch.GetTimestamp();
                    Overlay.Tick(now);
                    plugin.Admin.Sample("DisplayKit", overlayStamp);
                    plugin.Staff.Tick();
                    plugin.Dev.Tick(now);
                    if (now >= nextStaffSecond) { nextStaffSecond = now + 1; plugin.Vip.Tick(now); }
                    long saveStamp = Stopwatch.GetTimestamp();
                    plugin.Profiles.Pump();
                    plugin.Admin.Sample("Kolejka", saveStamp);
                    plugin.Admin.Sample(stamp);
                }
                catch (Exception e)
                {
                    if (Mirror.NetworkTime.time >= nextWarning)
                    {
                        nextWarning = Mirror.NetworkTime.time + 10;
                        Log.Error($"Błąd obsługi obiektów rundy: {e}");
                    }
                }
            }
        }

        private IEnumerator<float> Tick()
        {
            int seconds = 0;

            while (true)
            {
                yield return Timing.WaitForSeconds(TickSeconds);
                long stamp = Stopwatch.GetTimestamp();

                try
                {
                    plugin.Api.Dispatch();
                    if (plugin.XpEvent.CheckExpired())
                        Overlay.Announce("EVENT XP", "Event XP dobiegł końca!", 8f);

                    if (!IsRoundInProgress)
                        continue;

                    plugin.Incidents.Tick(Mirror.NetworkTime.time);
                    plugin.Effects.Tick();

                    foreach (Player player in Player.List.ToList())
                    {
                        plugin.Contracts.Assign(player);
                        plugin.Contracts.Check(player);
                        plugin.Speed.Apply(player);

                        if (plugin.Activity.Update(player, TickSeconds))
                            GiveMinuteReward(player);
                    }

                    seconds += TickSeconds;

                    if (seconds < 60)
                        continue;

                    seconds = 0;
                    long flushStamp = Stopwatch.GetTimestamp();
                    foreach (var profile in plugin.Profiles.LoadedProfiles)
                        if (profile.Career.GuildCredits.Count > 0) plugin.Guilds.FlushCredits(profile);
                    plugin.Seasons.Resume();
                    plugin.Economy.Flush();
                    plugin.Profiles.ScheduleSaves();
                    plugin.Admin.Sample("Zapis okresowy", flushStamp);
                }
                catch (Exception e)
                {
                    Log.Error($"Błąd w pętli zCore: {e}");
                }
                finally
                {
                    plugin.Admin.Sample("Logika", stamp);
                }
            }
        }

        /// <summary>Nagroda za minutę aktywnej gry.</summary>
        private void GiveMinuteReward(Player player)
        {
            PlayerProfile profile = plugin.Profiles.Get(player);

            if (profile == null)
                return;

            plugin.Report.Get(profile.UserId).Minutes++;
            profile.PlayMinutes++;
            profile.Career.Role(player.Role.Type.ToString()).Minutes++;
            profile.IsDirty = true;
            plugin.Levels.GiveXp(player, plugin.Config.XpPerMinute, "czas gry");
            plugin.Missions.Add(player, MissionStat.PlayMinutes);
            plugin.Achievements.Check(player);
        }
    }
}

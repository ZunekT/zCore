using InventorySystem.Items;
using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Enums;
using Exiled.API.Features;
using Exiled.API.Features.Doors;
using Exiled.API.Features.Items;
using MEC;
using Mirror;
using UnityEngine;
using zCore.Data;
using Random = System.Random;

namespace zCore.Features.Hacking
{
    public enum HackingMode
    {
        /// <summary>Drzwi trzeba hakować przy każdym otwarciu.</summary>
        EveryTime,

        /// <summary>Raz zhakowane drzwi działają na kartę Chaosu do końca rundy albo śmierci hakera.</summary>
        Once,
    }

    public enum HackResult
    {
        /// <summary>Interakcja przebiega zwyczajnie.</summary>
        Ignore,

        /// <summary>Interakcja jest wstrzymana, bo trwa hakowanie.</summary>
        Block,

        /// <summary>Drzwi są już zhakowane, więc karta Chaosu działa bez względu na swoje uprawnienia.</summary>
        Allow,
    }

    /// <summary>
    /// Rebelia Chaosu nie otwiera drzwi swoją kartą od razu, tylko je hakuje.
    /// Pozostali ludzie mogą to zrobić jednorazowym urządzeniem hakerskim.
    /// Ruch, schowanie karty, śmierć albo zmiana roli przerywa hakowanie.
    /// </summary>
    public partial class HackSystem
    {
        // Jak często sprawdzać ruch gracza i przejścia między fazami. Płynność znacznika od tego nie zależy.
        private const float RefreshTime = 0.05f;

        // Jak długo hint żyje bez odświeżenia i co ile jest odświeżany.
        private const float HintTime = 2.5f;
        private const double HintRefresh = 1.5;

        // Bez animacji znacznik porusza się tylko przy odświeżeniu.
        private const double StaticRefresh = 0.1;

        // Gra gracza pokazuje animacje z takim opóźnieniem względem ostatnich danych z serwera.
        private const double ClientBuffer = 0.035;
        private const float MaxMove = 0.3f;

        // Gracz naciska E jeszcze w biegu, więc dostaje chwilę na zatrzymanie się.
        private const float StopTime = 0.5f;

        // Ten sam klawisz może kończyć minigrę i wysłać zwykłą interakcję z drzwiami.
        private const double CloseGuardTime = 1.0;
        private const double OpeningTimeout = 4.0;

        private static readonly Dictionary<DoorType, string> Names = new Dictionary<DoorType, string>
        {
            [DoorType.GateA] = "BRAMA A",
            [DoorType.GateB] = "BRAMA B",
            [DoorType.SurfaceGate] = "BRAMA NA POWIERZCHNI",
            [DoorType.Scp914Gate] = "SCP-914",
            [DoorType.Scp049Gate] = "SCP-049",
            [DoorType.Scp173Gate] = "SCP-173",
            [DoorType.Scp173NewGate] = "SCP-173",
            [DoorType.GR18Gate] = "GR-18",
            [DoorType.HIDChamber] = "MICRO H.I.D.",
            [DoorType.HIDLab] = "LABORATORIUM H.I.D.",
            [DoorType.NukeSurface] = "WEJŚCIE DO GŁOWICY",
        };

        private readonly Config config;
        private readonly ProfileStore profiles;
        private readonly SkillTree skills;
        private readonly Random random = new Random();
        private readonly Dictionary<Player, Session> sessions = new Dictionary<Player, Session>();
        public int Remaining(string id) => blockedUntil.TryGetValue(id, out double until)
            ? (int)Math.Max(0, Math.Ceiling(until - NetworkTime.time)) : 0;

        private readonly Dictionary<string, double> blockedUntil = new Dictionary<string, double>();

        // Przejścia, na których gracz już losował umiejętność Skrót. Dzięki temu przerywanie hakowania nie daje nowego losu.
        private readonly Dictionary<KeyValuePair<string, object>, bool> shortcuts = new Dictionary<KeyValuePair<string, object>, bool>();

        // Numery seryjne urządzeń hakerskich.
        private readonly HashSet<ushort> devices = new HashSet<ushort>();

        // Zhakowane drzwi i UserId gracza, który je zhakował.
        private readonly Dictionary<object, string> unlocked = new Dictionary<object, string>();

        private readonly Dictionary<object, (string UserId, double Until)> justOpened = new();

        // Tylko potwierdzenie w minigrze dowodzi, że gracz przypisał ten klawisz.
        private readonly HashSet<string> hasConfirmKey = new HashSet<string>();

        public HackSystem(Config config, ProfileStore profiles, SkillTree skills)
        {
            this.config = config;
            this.profiles = profiles;
            this.skills = skills;
            Mines = new MineSystem(config, this);
        }

        public MineSystem Mines { get; }

        public static string DoorName(DoorType type) => Names.TryGetValue(type, out string name) ? name : type.ToString();

        /// <summary>Wywoływane po każdym udanym hakowaniu.</summary>
        public event Action<Player> Hacked;

        /// <summary>Daje jednorazowe urządzenie hakerskie. Wymaga wolnego miejsca w ekwipunku.</summary>
        public bool TryGiveDevice(Player player)
        {
            Item item = config.HackingEnabled ? player.AddItem(config.HackingDeviceItem) : null;

            if (item == null)
                return false;

            devices.Add(item.Serial);
            return true;
        }

        /// <summary>Urządzenie wygląda jak zwykła karta, więc po wyjęciu gracz widzi, co trzyma.</summary>
        public void OnItemChanged(Player player, Item item)
        {
            if (item != null && devices.Contains(item.Serial) && !sessions.ContainsKey(player))
                Hints.Hack(player, HackScreen.FormatResult(Hints.Blue, "URZĄDZENIE HAKERSKIE", "Jedno użycie   •   Instrukcja w konsoli .hakuj"), 3f);
        }

        public HackResult OnDoor(Player player, Door door)
        {
            if (player == null || door == null)
                return HackResult.Ignore;

            // Sprawdź przed Once i przed kontrolą karty, bo urządzenie mogło już zostać zużyte.
            if (sessions.TryGetValue(player, out Session current) && current.Opening && ReferenceEquals(current.Target.Key, door.Base))
                return HackResult.Block;

            if (justOpened.TryGetValue(door.Base, out var guard) && guard.UserId == player.UserId && NetworkTime.time < guard.Until)
                return HackResult.Block;

            // Drzwi bez czytnika i drzwi zablokowane (079, głowica, dekontaminacja) działają normalnie.
            if (!CanHack(player) || door.IsLocked || !door.IsKeycardDoor
                || !config.HackingDoors.TryGetValue(door.Type, out int locks) || locks <= 0)
                return HackResult.Ignore;

            if (config.HackingMode == HackingMode.Once && unlocked.ContainsKey(door.Base))
                return HackResult.Allow;

            // Zamykanie nie wymaga hakowania.
            if (door.IsOpen)
                return HackResult.Ignore;

            StartOrContinue(player, new Target
            {
                Key = door.Base,
                Door = door,
                Difficulty = DoorDifficulty(door.Type),
                Name = DoorName(door.Type),
                Locks = locks,
                GetProblem = () => door.IsOpen ? "Ktoś już otworzył to przejście" : door.IsLocked ? "Drzwi zostały zablokowane" : null,
                Open = () => door.IsOpen = true,
                PlayMiss = () => door.PlaySound(DoorBeepType.PermissionDenied),
            });

            return HackResult.Block;
        }

        /// <summary>Panel startu głowicy. Po odblokowaniu gra zostawia go otwartego do końca rundy.</summary>
        public HackResult OnWarheadPanel(Player player)
        {
            if (!CanHack(player) || config.HackingWarheadPanel <= 0 || Warhead.IsKeycardActivated)
                return HackResult.Ignore;

            StartOrContinue(player, new Target
            {
                Key = "warhead",
                Difficulty = DifficultyFor(HackTarget.Warhead),
                Name = "PANEL GŁOWICY",
                Locks = config.HackingWarheadPanel,
                GetProblem = () => Warhead.IsKeycardActivated ? "Panel jest już odblokowany" : null,
                Open = () => Warhead.IsKeycardActivated = true,

                // Panel nie ma dźwięku, który dałoby się odtworzyć osobno.
                PlayMiss = () => { },
            });

            return HackResult.Block;
        }

        /// <summary>Rozpoczęcie nigdy nie trafia do obsługi paska, nawet podczas aktywnej próby.</summary>
        public void OnHackKeyPressed(Player player)
        {
            if (!sessions.ContainsKey(player))
                TryStartNearby(player);
        }

        /// <summary>Potwierdzenie działa wyłącznie w bieżącej minigrze.</summary>
        public void OnConfirmKeyPressed(Player player)
        {
            if (!sessions.TryGetValue(player, out Session session) || session.Game.IsFinished)
                return;

            hasConfirmKey.Add(player.UserId);
            int misses = session.Game.Misses;

            // Ping to droga w jedną stronę: hint leci do gracza, a naciśnięcie wraca.
            double delay = Math.Min(0.35, player.Ping * 2 / 1000.0 + ClientBuffer);
            double now = NetworkTime.time;
            session.Game.Press(now, delay);

            if (session.Game.Misses > misses)
                session.Target.PlayMiss?.Invoke();

            // Wynik od razu, bez czekania na następne odświeżenie.
            TryStep(session, now);
        }

        /// <summary>Kończy trwające hakowanie sukcesem. Zwraca false, gdy gracz nic nie hakuje albo właśnie to przerwał.</summary>
        public bool TryFinish(Player player)
        {
            if (!sessions.TryGetValue(player, out Session session) || session.Game.IsFinished || GetProblem(session) != null)
                return false;

            session.Game.Finish(NetworkTime.time);
            TryStep(session, NetworkTime.time);
            return true;
        }

        /// <summary>Śmierć albo wyjście hakera: drzwi, które zhakował, znów trzeba hakować. Drzwi innych graczy zostają.</summary>
        public void ForgetDoors(string userId)
        {
            if (!config.HackingResetOnDeath || userId == null)
                return;

            foreach (object door in unlocked.Where(d => d.Value == userId).Select(d => d.Key).ToList())
                unlocked.Remove(door);
        }

        public void ResetRound()
        {
            foreach (Session session in sessions.Values)
                Timing.KillCoroutines(session.Coroutine);

            sessions.Clear();
            blockedUntil.Clear();
            unlocked.Clear();
            justOpened.Clear();
            ResetFacility();
            Mines.ResetRound();
            devices.Clear();
            shortcuts.Clear();
        }

        private bool CanHack(Player player) => config.HackingEnabled && player != null && !player.IsBypassModeEnabled && HoldsTool(player);

        private bool HoldsTool(Player player)
        {
            Item item = player.CurrentItem;

            return item != null && player.IsHuman
                && (devices.Contains(item.Serial) || (player.IsCHI && item.Type == ItemType.KeycardChaosInsurgency));
        }

        private bool HasShortcut(Player player, PlayerProfile profile, object target)
        {
            KeyValuePair<string, object> key = new KeyValuePair<string, object>(player.UserId, target);

            if (!shortcuts.TryGetValue(key, out bool result))
                shortcuts[key] = result = random.Next(100) < skills.GetBonus(profile, SkillEffect.HackSkipLock);

            return result;
        }

        private HackGame CreateGame(Player player, Target target, double now)
        {
            PlayerProfile profile = profiles.Get(player);
            int zone = (profile?.PermanentHackZone ?? 0) + skills.GetBonus(profile, SkillEffect.HackZone);
            int locks = target.Locks > 1 && HasShortcut(player, profile, target.Key) ? target.Locks - 1 : target.Locks;

            HackRules rules = HackRules.Get(target.Difficulty, config.HackingSpeed).With(
                zone,
                skills.GetBonus(profile, SkillEffect.HackSpeed),
                skills.GetBonus(profile, SkillEffect.HackConnect),
                skills.GetBonus(profile, SkillEffect.HackTime));

            int misses = rules.MissLimit(config.HackingMaxMisses, skills.GetBonus(profile, SkillEffect.HackMisses));
            return new HackGame(locks, misses, rules, !hasConfirmKey.Contains(player.UserId), random, now);
        }

        private void StartOrContinue(Player player, Target target)
        {
            if (sessions.ContainsKey(player) || player.IsCuffed || !player.IsAlive)
                return;

            double now = NetworkTime.time;

            if (blockedUntil.TryGetValue(player.UserId, out double until) && until > now)
            {
                Hints.Hack(player, HackScreen.FormatResult(Hints.Red, "ZAMEK ZABLOKOWANY", $"Spróbuj ponownie za {Math.Ceiling(until - now)} s"), 2f);
                return;
            }

            Session session = new Session
            {
                Player = player,
                Target = target,
                Card = player.CurrentItem.Serial,
                Position = player.Position,
                StartTime = now,
                MaxMove = MaxMove + skills.GetBonus(profiles.Get(player), SkillEffect.HackMove) / 100f,
                Game = CreateGame(player, target, now),
            };

            sessions[player] = session;
            session.Coroutine = Timing.RunCoroutine(Run(session));
        }

        private IEnumerator<float> Run(Session session)
        {
            while (Plugin.Instance?.Hacking == this && sessions.TryGetValue(session.Player, out Session current) && current == session)
            {
                TryStep(session, NetworkTime.time);
                yield return Timing.WaitForSeconds(RefreshTime);
            }
        }

        private void TryStep(Session session, double now)
        {
            try
            {
                Step(session, now);
            }
            catch (Exception e)
            {
                Log.Error($"Hakowanie przerwane przez błąd: {e}");
                sessions.Remove(session.Player);
            }
        }

        private void Step(Session session, double now)
        {
            Player player = session.Player;

            if (!player.IsConnected || !player.IsAlive)
            {
                sessions.Remove(player);
                return;
            }

            // Po ostatnim trafieniu można już ruszyć. Własne otwarcie nie jest przerwaniem przez innego gracza.
            if (session.Opening)
            {
                CheckOpening(session, now);
                return;
            }

            if (now - session.StartTime < StopTime)
                session.Position = player.Position;

            string problem = GetProblem(session);

            if (problem != null)
            {
                Finish(session, Hints.Red, "HAKOWANIE PRZERWANE", problem);
                return;
            }

            session.Game.Update(now);

            switch (session.Game.Phase)
            {
                case HackPhase.Success:
                    session.Opening = session.Target.Door != null;
                    session.Target.Open();
                    if (session.Opening)
                        Hints.Hack(player, HackScreen.FormatResult(Hints.Blue, "OTWIERANIE", session.Target.Name), (float)OpeningTimeout);
                    else
                        Complete(session);
                    break;

                case HackPhase.Failure:
                    double cooldown = config.HackingCooldown * (1 - Math.Min(100, skills.GetBonus(profiles.Get(player), SkillEffect.HackCooldown)) / 100.0);
                    blockedUntil[player.UserId] = now + cooldown;
                    Finish(session, Hints.Red, "HAKOWANIE NIEUDANE", $"Zamek zablokował się na {cooldown:0} s");
                    session.Target.OnFailure?.Invoke();
                    break;

                default:
                    ShowGame(session, now);
                    break;
            }
        }

        private void CheckOpening(Session session, double now)
        {
            Door door = session.Target.Door;
            if (door.IsLocked)
            {
                Finish(session, Hints.Red, "HAKOWANIE PRZERWANE", "Drzwi zostały zablokowane");
                return;
            }

            // IsOpen to tylko stan docelowy. IsConsideredOpen sprawdza położenie drzwi w grze.
            if (door.IsOpen && door.IsConsideredOpen)
            {
                justOpened[session.Target.Key] = (session.Player.UserId, now + CloseGuardTime);
                Complete(session);
                return;
            }

            double elapsed = now - session.Game.PhaseStart;
            if (elapsed >= OpeningTimeout)
            {
                Log.Warn($"Nie udało się otworzyć {door.Type} po hakowaniu (cel: {door.IsOpen}, położenie: {door.ExactState:0.00}).");
                Finish(session, Hints.Red, "BŁĄD OTWIERANIA", "Drzwi nie zareagowały. Spróbuj ponownie");
                return;
            }

            // Gra mogła cofnąć zmianę w tej samej klatce. Ponów raz, bez przełączania otwartych drzwi.
            if (!door.IsOpen && !session.Retried)
            {
                session.Retried = true;
                session.Target.Open();
            }
        }

        private void Complete(Session session)
        {
            Player player = session.Player;
            if (config.HackingMode == HackingMode.Once && session.Target.Door != null)
                unlocked[session.Target.Key] = player.UserId;

            Finish(session, Hints.Green, "DOSTĘP PRZYZNANY", session.Target.Result ?? session.Target.Name);
            shortcuts.Remove(new KeyValuePair<string, object>(player.UserId, session.Target.Key));
            UseDevice(player, session.Card);
            Hacked?.Invoke(player);
        }

        private void UseDevice(Player player, ushort serial)
        {
            if (!devices.Contains(serial))
                return;

            if (random.Next(100) < skills.GetBonus(profiles.Get(player), SkillEffect.DeviceSaver))
            {
                Hints.Toast(player, Hints.Green, "OSZCZĘDNY SPRZĘT", "Urządzenie hakerskie się nie zużyło", 4f);
                return;
            }

            devices.Remove(serial);
            player.RemoveItem(serial, true);
        }

        /// <summary>Nowy hint tylko przy zmianie fazy, bo ruch znacznika animuje gra gracza. Co jakiś czas ten sam jest przedłużany.</summary>
        private static void ShowGame(Session session, double now)
        {
            if (session.Screen == null || session.ScreenPhaseStart != session.Game.PhaseStart)
            {
                session.Screen = HackScreen.Format(session.Game, session.Target.Name);
                session.ScreenPhaseStart = session.Game.PhaseStart;
            }
            else if (now < session.NextHint)
            {
                return;
            }

            session.NextHint = now + (Hints.AnimationsWork ? HintRefresh : StaticRefresh);
            Hints.Hack(session.Player, session.Screen, HintTime);
        }

        private string GetProblem(Session session)
        {
            Player player = session.Player;

            if (player.IsCuffed)
                return "Nie możesz teraz hakować";

            if (player.CurrentItem?.Serial != session.Card || !HoldsTool(player))
                return "Karta albo urządzenie musi być cały czas w ręce";

            if (Vector3.Distance(player.Position, session.Position) > session.MaxMove)
                return "Podczas hakowania nie wolno się ruszać";

            return session.Target.GetProblem();
        }

        private void Finish(Session session, string color, string title, string text)
        {
            sessions.Remove(session.Player);
            Hints.Hack(session.Player, HackScreen.FormatResult(color, title, text), 3f);
        }

        private class Target
        {
            public object Key { get; set; }

            public Door Door { get; set; }

            public HackingDifficulty Difficulty { get; set; }
            public string Result { get; set; }
            public Action OnFailure { get; set; }

            public string Name { get; set; }

            public int Locks { get; set; }

            /// <summary>Powód, dla którego nie ma już czego hakować, albo null.</summary>
            public Func<string> GetProblem { get; set; }

            public Action Open { get; set; }

            public Action PlayMiss { get; set; }
        }

        private class Session
        {
            public Player Player { get; set; }

            public Target Target { get; set; }

            public ushort Card { get; set; }

            public Vector3 Position { get; set; }

            public float MaxMove { get; set; }

            public double StartTime { get; set; }

            public HackGame Game { get; set; }

            public bool Opening { get; set; }

            public bool Retried { get; set; }

            /// <summary>Ostatnio wysłany hint i faza, której dotyczy.</summary>
            public HintContent Screen { get; set; }

            public double ScreenPhaseStart { get; set; }

            public double NextHint { get; set; }

            public CoroutineHandle Coroutine { get; set; }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.Events.EventArgs.Player;
using InventorySystem.Items;
using MEC;
using Mirror;
using PlayerRoles;
using PlayerRoles.RoleAssign;
using zCore.Data;
using Player = Exiled.API.Features.Player;
using Round = Exiled.API.Features.Round;

namespace zCore.Features
{
    /// <summary>
    /// Menu lobby zCore na DisplayKit. Canvas leci do gracza w Joined (postfix Exiled na ReferenceHub.Start), czyli w tej samej
    /// chwili, w której DisplayKit wysyła swoje globalne canvasy, zaraz po załadowaniu mapy u klienta. Wcześniej klient nie ma
    /// jeszcze obiektu gracza. Postać z Micro-HID (kliknięcia) i kamerą (kursor) dostaje w Verified, gdy ma już UserId.
    /// </summary>
    public sealed class LobbyMenu
    {
        private const byte Primary = 1, Secondary = 2;
        private readonly Plugin plugin;
        private readonly Dictionary<Player, MenuView> views = new();
        // Menu z rundy po zamknięciu zostaje u klienta schowane, żeby ponowne otwarcie nie wysyłało setek elementów.
        private readonly Dictionary<Player, MenuView> parked = new(), radars = new();
        private double sweepAt;
        private readonly HashSet<Player> tutorials = new();
        private readonly Dictionary<RankingType, (double Until, List<RankingEntry> List)> rankings = new();
        internal readonly HashSet<Player> Ready = new();
        private CoroutineHandle loop;
        private short longestWait;

        public LobbyMenu(Plugin plugin) => this.plugin = plugin;

        public void Register()
        {
            StaticUnityMethods.OnUpdate += UpdatePointers;
            RoleAssigner.OnBeforePlayersSpawned += Release;
            Exiled.Events.Handlers.Player.TogglingNoClip += OnNoClip;
            Exiled.Events.Handlers.Player.Verified += OnVerified;
            Exiled.Events.Handlers.Player.DroppingItem += OnDropping;
        }

        public void Unregister()
        {
            StaticUnityMethods.OnUpdate -= UpdatePointers;
            RoleAssigner.OnBeforePlayersSpawned -= Release;
            Exiled.Events.Handlers.Player.TogglingNoClip -= OnNoClip;
            Exiled.Events.Handlers.Player.Verified -= OnVerified;
            Exiled.Events.Handlers.Player.DroppingItem -= OnDropping;
            CloseAll();
        }

        private readonly List<KeyValuePair<Player, MenuView>> pointerFrame = new();

        private void UpdatePointers()
        {
            if (views.Count == 0) return;
            long stamp = System.Diagnostics.Stopwatch.GetTimestamp();
            foreach (var pair in views) pointerFrame.Add(pair);
            foreach (var pair in pointerFrame)
            {
                if (!views.TryGetValue(pair.Key, out var view) || view != pair.Value) continue;
                try
                {
                    if (!view.UpdatePointer() && view.InRound) Close(pair.Key);
                }
                catch (Exception ex)
                {
                    Forget(pair.Key);
                    Exiled.API.Features.Log.Error($"Kursor menu: {ex}");
                }
            }
            pointerFrame.Clear();
            plugin.Admin.Sample("Kursor", stamp);
        }

        internal void SetPointerMode(Player player, bool smooth)
        {
            if (views.TryGetValue(player, out var view)) view.SmoothPointer = smooth;
            if (parked.TryGetValue(player, out var cached)) cached.SmoothPointer = smooth;
        }

        public bool IsOpen(Player player) => player != null && views.ContainsKey(player);

        /// <summary>Tylko menu lobby zabiera wejście Micro-HID; w rundzie broń gracza działa normalnie.</summary>
        public bool CapturesMicroHid(ReferenceHub hub) =>
            Player.TryGet(hub, out var player) && views.TryGetValue(player, out var view) && !view.InRound;

        /// <summary>.menu: otwiera albo chowa menu w lobby, a w trakcie rundy menu z minimapą.</summary>
        public bool Toggle(Player player, out string response)
        {
            if (Plugin.Instance?.Staff?.On("menu", player) == false) { response = "Menu jest chwilowo wyłączone."; return false; }
            if (!Round.IsLobby) return ToggleGame(player, out response);
            if (IsOpen(player))
            {
                Close(player);
                response = "Menu schowane. Wpisz .menu, żeby wrócić.";
                return true;
            }
            bool opened = Show(player) && Equip(player);
            response = opened ? "Menu otwarte." : "Menu działa tylko w lobby, przed startem rundy.";
            return opened;
        }

        /// <summary>Klawisz menu w rundzie (minimapa, profil, misje, ranking).</summary>
        public bool ToggleGame(Player player, out string response)
        {
            if (Plugin.Instance?.Staff?.On("menu", player) == false) { response = "Menu jest chwilowo wyłączone."; return false; }
            if (Round.IsLobby) return Toggle(player, out response);
            if (IsOpen(player))
            {
                Close(player);
                response = "Menu schowane.";
                return true;
            }
            if (!plugin.Config.MenuEnabled || !plugin.Config.MenuInRoundEnabled || !Round.IsStarted || player == null ||
                !player.IsVerified || player.IsHost || player.IsNPC)
            {
                response = "Menu w trakcie rundy jest wyłączone.";
                return false;
            }
            try
            {
                if (parked.TryGetValue(player, out var view))
                {
                    parked.Remove(player);
                    view.Reveal();
                }
                else view = new MenuView(plugin, this, player, true);
                views[player] = view;
                plugin.Hud.Update(player);
            }
            catch (Exception e)
            {
                Exiled.API.Features.Log.Error($"Menu w rundzie: {e}");
                response = "Nie udało się otworzyć menu.";
                return false;
            }
            if (!loop.IsRunning) loop = Timing.RunCoroutine(Loop());
            response = "Menu otwarte.";
            return true;
        }

        public void Close(Player player)
        {
            if (player == null || !views.TryGetValue(player, out var view)) return;
            views.Remove(player);
            plugin.Hud.Update(player);
            if (view.InRound)
            {
                view.Hide();
                parked[player] = view;
                if (Minimap.Waypoint(player) != null && !radars.ContainsKey(player)) radars[player] = new MenuView(plugin, player);
                return;
            }
            view.Destroy();
            if (Round.IsLobby && player.IsConnected && player.IsAlive)
                player.RemoveItem(item => item.Type == ItemType.MicroHID, true);
        }

        public void CloseAll()
        {
            foreach (var player in views.Keys.ToList()) Close(player);
            foreach (var view in parked.Values) view.Destroy();
            parked.Clear();
            foreach (var radar in radars.Values) radar.Destroy();
            radars.Clear();
            Ready.Clear();
            rankings.Clear();
            longestWait = 0;
        }

        public void ClearRankings() => rankings.Clear();

        public void Forget(Player player)
        {
            if (player == null) return;
            if (views.TryGetValue(player, out var view)) view.Destroy();
            if (parked.TryGetValue(player, out view)) view.Destroy();
            views.Remove(player);
            parked.Remove(player);
            if (radars.TryGetValue(player, out var radar)) { radar.Destroy(); radars.Remove(player); }
            tutorials.Remove(player);
            Ready.Remove(player);
        }

        /// <summary>Strzałki i Enter z ustawień serwera (te same co w tablecie). Zwraca false, gdy menu jest zamknięte.</summary>
        public bool Input(Player player, string action)
        {
            if (player == null || !views.TryGetValue(player, out var view)) return false;
            switch (action)
            {
                case "lewo": case "gora": view.Move(-1); break;
                case "prawo": case "dol": view.Move(1); break;
                case "kup": case "wybierz": view.Activate(); break;
                case "wstecz": view.Back(); break;
                default: return false;
            }
            return true;
        }

        /// <summary>Klawisz znacznika: działa w otwartym menu, na pokoju pod kursorem.</summary>
        public void Marker(Player player)
        {
            if (player != null && views.TryGetValue(player, out var view)) view.ToggleMarker();
        }

        /// <summary>Znacznik z komendy: przez widok gracza, żeby od razu powstał mały GPS w rogu.</summary>
        public bool MarkRoom(Player player, MapGeneration.RoomIdentifier room)
        {
            if (player == null || room == null) return false;
            if (views.TryGetValue(player, out var view)) view.Mark(room);
            else
            {
                Minimap.SetWaypoint(player, room);
                if (!radars.ContainsKey(player)) radars[player] = new MenuView(plugin, player);
            }
            if (!loop.IsRunning) loop = Timing.RunCoroutine(Loop());
            return true;
        }

        /// <summary>Bajt z <see cref="MicroHidInputPatch"/>. Klikiem jest tylko moment wciśnięcia.</summary>
        internal void Buttons(ReferenceHub hub, byte state)
        {
            if (!Player.TryGet(hub, out var player) || !views.TryGetValue(player, out var view)) return;
            byte pressed = (byte)(state & ~view.Buttons);
            view.Buttons = state;
            if ((pressed & Primary) != 0) view.QueueClick();
            else if ((pressed & Secondary) != 0) view.Back();
        }

        internal void ToggleReady(Player player)
        {
            if (!Ready.Remove(player)) Ready.Add(player);
        }

        /// <summary>Wypełnienie paska odliczania. Gra nie podaje długości odliczania, więc liczymy od najdłuższego widzianego.</summary>
        internal float Progress(short wait)
        {
            if (wait > longestWait) longestWait = wait;
            return longestWait <= 0 ? 0 : (float)wait / longestWait;
        }

        /// <summary>Ranking sortuje wszystkie zapisane profile, więc jest liczony raz na 5 s dla wszystkich graczy.</summary>
        internal List<RankingEntry> Ranking(RankingType type)
        {
            double now = NetworkTime.time;
            if (rankings.TryGetValue(type, out var cached) && now < cached.Until) return cached.List;
            var list = plugin.Profiles.GetRanking(type);
            rankings[type] = (now + 5, list);
            return list;
        }

        internal static IEnumerable<Player> Lobby() =>
            Player.List.Where(p => p.IsConnected && !p.IsHost && !p.IsNPC);

        // Menu powstaje w Verified: wcześniej gracz nie ma UserId, a od niego zależą rangi, kolor i zakładki.
        private void OnVerified(VerifiedEventArgs ev)
        {
            if (Show(ev.Player)) Equip(ev.Player);
        }

        /// <summary>
        /// Klawisz noclip (lewy Alt) zamiast zakładki serwera, której nie ma w public becie. Otwarte menu: klik w przycisk pod kursorem,
        /// poza przyciskami zamyka. Minigra hakowania: potwierdzenie. Gracz z prawem noclipa i zamkniętym menu lata normalnie.
        /// </summary>
        private void OnNoClip(TogglingNoClipEventArgs ev)
        {
            var player = ev.Player;
            if (player == null) return;
            if (views.TryGetValue(player, out var view))
            {
                ev.IsAllowed = false;
                view.QueueClick();
                return;
            }
            if (ev.IsAllowed) return;
            if (plugin.Hacking.InMinigame(player)) { plugin.Hacking.OnConfirmKeyPressed(player); return; }
            if (Round.IsLobby) Toggle(player, out _);
            else ToggleGame(player, out _);
        }

        private void OnDropping(DroppingItemEventArgs ev)
        {
            if (ev.Item?.Type == ItemType.MicroHID && IsOpen(ev.Player)) ev.IsAllowed = false;
        }

        private bool Show(Player player)
        {
            if (!plugin.Config.MenuEnabled || !Round.IsLobby || player == null || player.IsHost || player.IsNPC ||
                player.ReferenceHub.connectionToClient == null) return false;
            if (views.ContainsKey(player)) return true;
            try
            {
                views[player] = new MenuView(plugin, this, player);
                plugin.Hud.Update(player);
            }
            catch (Exception e)
            {
                Exiled.API.Features.Log.Error($"Menu lobby: {e}");
                return false;
            }
            if (!loop.IsRunning) loop = Timing.RunCoroutine(Loop());
            return true;
        }

        /// <summary>Tutorial bez ekwipunku startowego (bez AssignInventory gra nie rusza ekwipunku), więc Micro-HID trafia do ręki od razu.</summary>
        private bool Equip(Player player)
        {
            if (!views.ContainsKey(player) || !player.IsVerified) return false;
            if (!player.IsAlive)
            {
                player.Role.Set(RoleTypeId.Tutorial, RoleSpawnFlags.UseSpawnpoint);
                tutorials.Add(player);
            }
            if (player.CurrentItem?.Type != ItemType.MicroHID)
            {
                player.ClearInventory(true);
                player.CurrentItem = player.AddItem(ItemType.MicroHID);
            }
            return true;
        }

        /// <summary>
        /// Gra przy starcie rundy pomija żywych graczy (RoleAssigner.CheckPlayer), więc Tutoriale z lobby wracają do widzów,
        /// zanim zostaną policzeni. Ten event odpala się w RoleAssigner.OnRoundStarted przed liczeniem.
        /// </summary>
        private void Release()
        {
            CloseAll();
            foreach (var player in tutorials)
                if (player.IsConnected && player.Role.Type == RoleTypeId.Tutorial)
                {
                    player.ClearInventory(true);
                    player.Role.Set(RoleTypeId.Spectator, RoleSpawnFlags.None);
                }
            tutorials.Clear();
        }

        /// <summary>Co klatkę serwera: kursor i animacje. Dane z profili dwa razy na sekundę. DisplayKit wysyła zmiany w LateUpdate tej samej klatki.</summary>
        private readonly List<KeyValuePair<Player, MenuView>> buffer = new();

        private IEnumerator<float> Loop()
        {
            // Po zamknięciu menu w rundzie pętla zostaje, dopóki ktoś ma znacznik: mała minimapa GPS w rogu ekranu.
            while (views.Count > 0 || parked.Count > 0 || radars.Count > 0)
            {
                double now = NetworkTime.time;
                long stamp = System.Diagnostics.Stopwatch.GetTimestamp();
                buffer.Clear();
                foreach (var entry in views) buffer.Add(entry);
                foreach (var pair in buffer)
                {
                    try
                    {
                        pair.Value.Frame(Timing.DeltaTime, pair.Value.RefreshDue(now));
                    }
                    catch (Exception e)
                    {
                        Exiled.API.Features.Log.Error($"Menu lobby: {e}");
                        Forget(pair.Key);
                    }
                }
                if (buffer.Count > 0) plugin.Admin.Sample("Menu", stamp);
                stamp = System.Diagnostics.Stopwatch.GetTimestamp();
                buffer.Clear();
                if (parked.Count > 0 && now >= sweepAt)
                {
                    sweepAt = now + 1;
                    foreach (var entry in parked)
                        if (now - entry.Value.ParkedAt >= 8) buffer.Add(entry);
                    foreach (var entry in buffer)
                    {
                        parked.Remove(entry.Key);
                        entry.Value.Destroy();
                    }
                    buffer.Clear();
                }
                foreach (var entry in radars) buffer.Add(entry);
                foreach (var pair in buffer)
                {
                    try
                    {
                        if (Minimap.Waypoint(pair.Key) == null)
                        {
                            radars.Remove(pair.Key);
                            pair.Value.Destroy();
                            continue;
                        }
                        pair.Value.HudFrame(Timing.DeltaTime, pair.Value.RefreshDue(now), !views.ContainsKey(pair.Key));
                    }
                    catch (Exception e)
                    {
                        Exiled.API.Features.Log.Error($"Minimapa GPS: {e}");
                        Forget(pair.Key);
                    }
                }
                if (buffer.Count > 0) plugin.Admin.Sample("GPS", stamp);
                buffer.Clear();
                yield return Timing.WaitForOneFrame;
            }
        }
    }
}

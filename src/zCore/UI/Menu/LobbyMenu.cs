using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.Events.EventArgs.Player;
using InventorySystem.Items.MicroHID.Modules;
using MEC;
using Mirror;
using PlayerRoles;
using Player = Exiled.API.Features.Player;
using Round = Exiled.API.Features.Round;

namespace zCore.Features
{
    /// <summary>
    /// Menu lobby zCore na DisplayKit. Gracz trzyma Micro-HID: LPM wybiera, PPM wraca, a kursor chodzi za kamerą.
    /// Strzały są blokowane, więc Micro-HID służy tylko do łapania kliknięć.
    /// </summary>
    public sealed class LobbyMenu
    {
        private readonly Plugin plugin;
        private readonly Dictionary<Player, MenuView> views = new();
        private readonly Dictionary<Player, double> lastClick = new();
        internal readonly HashSet<Player> Ready = new();
        private CoroutineHandle loop;

        public LobbyMenu(Plugin plugin) => this.plugin = plugin;

        public bool IsOpen(Player player) => player != null && views.ContainsKey(player);

        public bool Open(Player player)
        {
            if (!plugin.Config.MenuEnabled || !Round.IsLobby || player == null || !player.IsConnected || player.IsNPC ||
                views.ContainsKey(player) || plugin.Profiles.Get(player) == null) return false;
            if (!player.IsAlive) player.Role.Set(RoleTypeId.Tutorial, RoleSpawnFlags.UseSpawnpoint);
            views[player] = new MenuView(plugin, this, player);
            // Zmiana roli czyści ekwipunek dopiero w kolejnej klatce, więc Micro-HID trafia do ręki chwilę później.
            Timing.CallDelayed(.5f, () =>
            {
                if (!views.ContainsKey(player) || !player.IsAlive) return;
                player.ClearInventory(true);
                player.CurrentItem = player.AddItem(ItemType.MicroHID);
            });
            if (!loop.IsRunning) loop = Timing.RunCoroutine(Loop());
            return true;
        }

        public void Close(Player player)
        {
            if (player == null || !views.TryGetValue(player, out var view)) return;
            views.Remove(player);
            view.Destroy();
            if (Round.IsLobby && player.IsConnected && player.IsAlive)
                player.RemoveItem(item => item.Type == ItemType.MicroHID, true);
        }

        public void CloseAll()
        {
            foreach (var player in views.Keys.ToList()) Close(player);
            Ready.Clear();
        }

        public void Forget(Player player)
        {
            if (player == null) return;
            if (views.TryGetValue(player, out var view)) view.Destroy();
            views.Remove(player);
            lastClick.Remove(player);
            Ready.Remove(player);
        }

        /// <summary>Klawisze z ustawień serwera (te same co w tablecie). Zwraca false, gdy menu jest zamknięte.</summary>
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

        public void OnMicroHid(ChangingMicroHIDStateEventArgs ev)
        {
            if (ev.Player == null || !views.TryGetValue(ev.Player, out var view)) return;
            ev.IsAllowed = false;
            if (ev.NewPhase != MicroHidPhase.WindingUp) return;
            // Zablokowany Micro-HID ponawia próbę, dopóki przycisk jest wciśnięty.
            double now = NetworkTime.time;
            if (lastClick.TryGetValue(ev.Player, out double last) && now - last < .35) return;
            lastClick[ev.Player] = now;
            if (ev.MicroHID.IsPrimary) view.Click();
            else view.Back();
        }

        public void OnDropping(DroppingItemEventArgs ev)
        {
            if (ev.Item?.Type == ItemType.MicroHID && IsOpen(ev.Player)) ev.IsAllowed = false;
        }

        internal void ToggleReady(Player player)
        {
            if (!Ready.Remove(player)) Ready.Add(player);
        }

        internal static IEnumerable<Player> Lobby() =>
            Player.List.Where(p => p.IsConnected && !p.IsHost && !p.IsNPC);

        private IEnumerator<float> Loop()
        {
            double nextFull = 0;
            while (views.Count > 0)
            {
                double now = NetworkTime.time;
                bool full = now >= nextFull;
                if (full) nextFull = now + 1;
                foreach (var pair in views.ToList())
                {
                    try
                    {
                        pair.Value.Frame(full);
                    }
                    catch (Exception e)
                    {
                        Exiled.API.Features.Log.Error($"Menu lobby: {e}");
                        Forget(pair.Key);
                    }
                }
                yield return Timing.WaitForSeconds(.05f);
            }
        }
    }
}

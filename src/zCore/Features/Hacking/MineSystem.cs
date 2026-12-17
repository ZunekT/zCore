using InventorySystem.Items;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdminToys;
using Exiled.API.Enums;
using Exiled.API.Features;
using Exiled.API.Features.Doors;
using Exiled.API.Features.Items;
using Exiled.API.Features.Roles;
using Exiled.API.Features.Toys;
using Exiled.Events.EventArgs.Player;
using InventorySystem.Items.ThrowableProjectiles;
using Mirror;
using UnityEngine;
using ToyEvent = LabApi.Events.Arguments.PlayerEvents.PlayerInteractedToyEventArgs;

namespace zCore.Features.Hacking
{
    /// <summary>Przedmiot rozpoznawany po numerze seryjnym, również po upuszczeniu lub wymianie.</summary>
    public sealed class MineSystem
    {
        private readonly Config config;
        private readonly HackSystem hacking;
        private readonly HashSet<ushort> items = new();
        private readonly Dictionary<Player, Primitive> previews = new();
        private readonly List<Mine> placed = new();
        private readonly List<Mine> pending = new();
        private static readonly Color Green = new(0.12f, 1f, 0.6f, 0.55f);
        private static readonly Color Red = new(1f, 0.12f, 0.16f, 0.55f);
        private static readonly Color Dark = new(0.09f, 0.11f, 0.13f);
        private static readonly Vector3 Size = new(0.43f, 0.04f, 0.43f);
        private static readonly Vector3 Up = Vector3.up * 0.05f;
        private const float ViewDistance = 4f;
        private const int World = (int)(LayerMasks.Default | LayerMasks.Glass | LayerMasks.Door | LayerMasks.Fence | LayerMasks.InvisibleCollider);
        private float Radius => Mathf.Clamp(config.MineRadius, 0.2f, 4f);
        private float Reach => Mathf.Max(4f, Radius + 2f);

        public MineSystem(Config config, HackSystem hacking)
        {
            this.config = config;
            this.hacking = hacking;
        }

        public string TryGive(Player player)
        {
            if (!config.MinesEnabled || config.MineLimit <= 0)
                return "Miny są wyłączone.";
            if (!player.IsHuman || AtLimit(player))
                return $"Możesz mieć najwyżej {config.MineLimit} aktywne miny.";
            Item item = player.AddItem(ItemType.GrenadeHE);
            if (item == null)
                return "Nie udało się dodać miny do ekwipunku.";
            items.Add(item.Serial);
            return null;
        }

        private bool AtLimit(Player player) => placed.Count(m => m.Owner == player) >= config.MineLimit;
        private bool Equipped(Player p) => p.IsConnected && p.IsAlive && p.IsHuman && !p.IsCuffed &&
            p.CurrentItem is Item item && item.Type == ItemType.GrenadeHE && items.Contains(item.Serial);

        public void OnItemChanged(Player player, Item item)
        {
            Hide(player);
            if (!Round.InProgress || item == null || item.Type != ItemType.GrenadeHE || !items.Contains(item.Serial))
                return;

            Overlay.HackResult(player, Overlay.Blue, "MINA   •   LPM", "Zielone pole pozwala położyć minę   •   Czerwone blokuje", 5f);
            var position = Placement(player, out bool ok);
            Primitive ghost = Primitive.Create(null, position, Quaternion.identity, Size, PrimitiveToyType.Cylinder, PrimitiveFlags.Visible, ok ? Green : Red, false);
            try
            {
                // Przed spawnem blokujemy rozesłanie do całej rundy, również do osób dołączających później.
                var identity = ghost.Base.netIdentity;
                identity.visible = Visibility.ForceHidden;
                ghost.MovementSmoothing = 35;
                ghost.Spawn();
                Observe(identity, player.Connection);
                previews[player] = ghost;
            }
            catch
            {
                ghost.Destroy();
                throw;
            }
        }

        // Mirror nie wystawia AddObserver publicznie. Nie pokazujemy podglądu globalnie, nawet gdy API zawiedzie.
        private static readonly MethodInfo AddObserver = typeof(NetworkIdentity).GetMethod("AddObserver",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, new[] { typeof(NetworkConnectionToClient) }, null);

        private static void Observe(NetworkIdentity identity, NetworkConnection connection)
        {
            if (AddObserver == null || !(connection is NetworkConnectionToClient))
                throw new InvalidOperationException("Brak obserwatora dla prywatnego podglądu miny.");
            AddObserver.Invoke(identity, new object[] { connection });
        }

        public void Hide(Player player)
        {
            if (player == null || !previews.TryGetValue(player, out var preview)) return;
            previews.Remove(player);
            if (preview.Base != null) preview.Destroy();
        }

        private Vector3 Placement(Player player, out bool valid)
        {
            Transform camera = player.CameraTransform;
            Vector3 from = camera.position;
            Vector3 direction = camera.forward;
            valid = false;
            if (!Physics.Raycast(from, direction, out RaycastHit hit, ViewDistance, World, QueryTriggerInteraction.Ignore))
            {
                Vector3 end = from + direction * ViewDistance;
                return Physics.Raycast(end, Vector3.down, out var floor, 6, World, QueryTriggerInteraction.Ignore)
                    ? floor.point + Up : end;
            }

            Vector3 point = hit.point + Up;
            if (hit.normal.y < 0.88f || AtLimit(player) || player.Lift != null || Lift.Get(point) != null ||
                hit.collider.GetComponentInParent<ReferenceHub>() != null ||
                hit.collider.GetComponentInParent<Interactables.Interobjects.DoorUtils.DoorVariant>() != null)
                return point;

            // Nie sortuj wszystkich drzwi na mapie przy każdej klatce podglądu.
            foreach (Door door in Door.List)
            {
                if (door.Base == null) continue;
                float distance = (door.Position - point).sqrMagnitude;
                if (distance < 1.15f * 1.15f || (distance < 2.4f * 2.4f && door.IsGate)) return point;
            }

            // Płaski, wolny fragment podłogi; bez nakładania modeli i przenikania przez ściany.
            valid = !Physics.CheckSphere(point + Vector3.up * 0.2f, 0.19f, World, QueryTriggerInteraction.Ignore)
                && !placed.Any(m => (m.Point - point).sqrMagnitude < 0.36f);
            return point;
        }

        public void OnThrow(ThrowingRequestEventArgs ev)
        {
            if (ev.Item == null || ev.Item.Type != ItemType.GrenadeHE || !items.Contains(ev.Item.Serial))
                return;

            var action = ev.RequestType;
            ev.RequestType = ThrowRequest.CancelThrow;
            if (action != ThrowRequest.FullForceThrow && action != ThrowRequest.WeakThrow) return;
            Player player = ev.Player;
            ushort serial = ev.Item.Serial;
            // Cofnij przewidywany przez klienta rzut, także po kliknięciu w niedozwolonym miejscu.
            player.Connection.Send(new ThrowableNetworkHandler.ThrowableItemCancellationMessage(serial));
            if (action != ThrowRequest.FullForceThrow || !Round.InProgress) return;
            if (!Equipped(player) || player.CurrentItem.Serial != serial) return;

            var point = Placement(player, out bool valid);
            if (!valid)
            {
                Overlay.HackResult(player, Overlay.Red, "MINA", AtLimit(player)
                    ? "Osiągnięto limit aktywnych min" : "Wybierz wolną podłogę z dala od drzwi i wind", 2.5f);
                return;
            }

            var mine = new Mine { Point = point, Owner = player, Side = player.Role.Side,
                ReadyAt = NetworkTime.time + Math.Max(0, config.MineArmSeconds) };
            try
            {
                mine.Body = Primitive.Create(null, point, Quaternion.identity, Size, PrimitiveToyType.Cylinder, PrimitiveFlags.Visible, Dark, true);
                mine.Lamp = Primitive.Create(null, point + Up, Quaternion.identity,
                    new Vector3(0.16f, 0.012f, 0.16f), PrimitiveToyType.Cylinder, PrimitiveFlags.Visible, Color.yellow, true);
                mine.Button = InteractableToy.Create(position: point + Up, scale: new Vector3(.52f, .20f, .52f),
                    shape: InvisibleInteractableToy.ColliderShape.Box, interactionDuration: 0f);
                if (!player.RemoveItem(serial, true)) return;
                items.Remove(serial);
                placed.Add(mine);
            }
            finally
            {
                if (!placed.Contains(mine)) mine.Destroy();
            }

            Hide(player);
            Overlay.HackResult(player, Overlay.Green, "MINA POŁOŻONA",
                $"Aktywacja za {Math.Max(0, config.MineArmSeconds):0.#} s   •   Zasięg {Radius:0.#} m", 3f);
        }

        public void OnInteract(ToyEvent ev)
        {
            Mine mine = placed.FirstOrDefault(m => m.Button.Base == ev.Interactable.Base);
            if (mine != null && Player.TryGet(ev.Player.ReferenceHub, out Player player))
                Start(player, mine);
        }

        // Klawisz hakowania pozwala wybrać minę również poza zasięgiem interakcji E.
        public bool TrySelect(Player player)
        {
            if (placed.Count == 0 || config.MineLocks <= 0) return false;
            Transform camera = player.CameraTransform;
            var mine = placed.Where(m => InSight(camera, m.Point)).OrderBy(m => (m.Point - camera.position).sqrMagnitude).FirstOrDefault();
            if (mine == null) return false;
            Start(player, mine);
            return true;
        }

        private bool InSight(Transform camera, Vector3 point)
        {
            Vector3 delta = point + Up - camera.position;
            return delta.sqrMagnitude <= Reach * Reach && Vector3.Dot(delta.normalized, camera.forward) > 0.98f
                && Clear(camera.position, point + Up);
        }

        private static bool Clear(Vector3 a, Vector3 b) =>
            !Physics.Linecast(a, b, World, QueryTriggerInteraction.Ignore);

        private void Start(Player player, Mine mine)
        {
            int version = mine.Version;
            string Problem()
            {
                if (!placed.Contains(mine) || mine.Version != version) return "Mina zniknęła lub została przejęta";
                if (NetworkTime.time < mine.ReadyAt) return "Mina nie jest jeszcze aktywna";
                if (mine.Owner == player || mine.Side == player.Role.Side) return "Ta mina jest po Twojej stronie";
                if (AtLimit(player)) return "Osiągnięto limit aktywnych min";
                var from = player.CameraTransform.position;
                if ((from - mine.Point).sqrMagnitude > Reach * Reach || !Clear(from, mine.Point + Up))
                    return "Podejdź bliżej i upewnij się, że widzisz minę";
                return null;
            }

            hacking.TryMine(player, mine, Problem, () =>
            {
                Player previous = mine.Owner;
                mine.Owner = player;
                mine.Side = player.Role.Side;
                mine.Version++;
                if (previous.IsConnected)
                    Overlay.Toast(previous, Overlay.Red, "MINA PRZEJĘTA", "Przeciwnik przejął Twoją minę", 4f);
            }, () => Explode(mine));
        }

        public void Tick(double now)
        {
            if (previews.Count > 0)
            {
                foreach (var pair in previews.ToArray())
                {
                    if (!Equipped(pair.Key) || pair.Value.Base == null) { Hide(pair.Key); continue; }
                    var point = Placement(pair.Key, out bool valid);
                    pair.Value.Position = point;
                    pair.Value.Color = valid ? Green : Red;
                }
            }

            if (placed.Count == 0) return;
            pending.Clear();
            float radius = Radius;
            foreach (Mine mine in placed)
            {
                if (!mine.Exists)
                {
                    pending.Add(mine);
                    continue;
                }
                if (now < mine.ReadyAt) continue;
                bool lit = (int)((now - mine.ReadyAt) * 3) % 2 == 0;
                if (mine.Lit != lit)
                {
                    mine.Lit = lit;
                    mine.Lamp.Color = lit ? Color.red : new Color(.26f, .02f, .02f);
                }

                foreach (Player player in Player.List)
                {
                    if (!player.IsAlive || !(player.Role is FpcRole) || player == mine.Owner || player.Role.Side == mine.Side)
                        continue;

                    Vector3 feet = player.Position - Vector3.up * .85f;
                    if ((mine.Point - feet).sqrMagnitude <= radius * radius && Clear(mine.Point + Up, player.Position))
                    {
                        pending.Add(mine);
                        break;
                    }
                }
            }

            if (pending.Count > 0)
            {
                foreach (Mine mine in pending.ToArray())
                {
                    if (mine.Exists)
                        Explode(mine);
                    else if (placed.Remove(mine))
                        mine.Destroy();
                }
                pending.Clear();
            }
        }

        private void Explode(Mine mine)
        {
            if (!placed.Remove(mine)) return;
            mine.Destroy();
            Map.Explode(mine.Point + Up, ProjectileType.FragGrenade, mine.Owner.IsConnected ? mine.Owner : null);
        }

        public void Forget(Player player)
        {
            Hide(player);
            foreach (var mine in placed.Where(m => m.Owner == player).ToArray())
            {
                placed.Remove(mine);
                mine.Destroy();
            }
        }

        public void ResetRound()
        {
            foreach (var player in previews.Keys.ToArray()) Hide(player);
            foreach (var mine in placed) mine.Destroy();
            placed.Clear();
            pending.Clear();
            items.Clear();
        }

        private sealed class Mine
        {
            public Player Owner;
            public Side Side;
            public Vector3 Point;
            public double ReadyAt;
            public bool Lit;
            public int Version;
            public Primitive Body;
            public Primitive Lamp;
            public InteractableToy Button;

            public bool Exists => Body.Base != null && Lamp.Base != null && Button.Base != null;

            public void Destroy()
            {
                if (Button?.Base != null) Button.Destroy();
                if (Lamp?.Base != null) Lamp.Destroy();
                if (Body?.Base != null) Body.Destroy();
            }
        }
    }
}

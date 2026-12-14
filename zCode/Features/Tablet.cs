using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using AdminToys;
using Exiled.API.Features;
using Exiled.API.Features.Toys;
using Mirror;
using UnityEngine;
using TextToy = Exiled.API.Features.Toys.Text;

namespace zCore.Features
{
    public sealed class Tablet
    {
        private const string Accent = "#55E4C1";
        private const string Muted = "#95AABC";
        private static readonly string[] Categories = { "Ekwipunek", "Efekty", "Ulepszenia", "SCP" };
        private static readonly MethodInfo Observe = typeof(NetworkIdentity).GetMethod("AddObserver",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, new[] { typeof(NetworkConnectionToClient) }, null);

        private readonly Plugin plugin;
        private readonly Dictionary<Player, Panel> panels = new();
        private readonly Dictionary<Player, double> nextOpen = new();

        public Tablet(Plugin plugin) => this.plugin = plugin;

        private sealed class Panel
        {
            public readonly List<(AdminToy Toy, Vector3 Offset)> Parts = new();
            public TextToy Text;
            public int Tab, Row;
            public ShopProduct Pending;
            public long Price;
            public double ConfirmUntil, NextRender, NextInput;
            public string Message;
            public double MessageUntil;

            public void Attach(Player player, AdminToy toy, Vector3 offset)
            {
                Parts.Add((toy, offset));
                var identity = toy.AdminToyBase.netIdentity;
                identity.visible = Visibility.ForceHidden;
                toy.IsStatic = false;
                toy.MovementSmoothing = 35;
                Move(toy, player.CameraTransform, offset);
                toy.Spawn();
                Observe.Invoke(identity, new object[] { player.Connection });
            }

            public static void Move(AdminToy toy, Transform eye, Vector3 offset)
            {
                toy.Transform.SetPositionAndRotation(eye.position + eye.rotation * offset, eye.rotation);
            }
        }

        public void Close(Player player)
        {
            if (player == null || !panels.TryGetValue(player, out var panel)) return;
            panels.Remove(player);
            foreach (var part in panel.Parts)
            {
                try { if (part.Toy.AdminToyBase != null) part.Toy.Destroy(); }
                catch (Exception e) { Log.Error($"Tablet: {e.Message}"); }
            }
        }

        public void Forget(Player player)
        {
            Close(player);
            if (player != null) nextOpen.Remove(player);
        }

        public void Reset()
        {
            foreach (var p in panels.Keys.ToArray()) Close(p);
            nextOpen.Clear();
        }

        private void Open(Player player)
        {
            var panel = panels[player] = new Panel();
            float z = plugin.Config.TabletDistance;
            void Box(float x, float y, float depth, float w, float h, float thickness, string html)
            {
                ColorUtility.TryParseHtmlString(html, out var color);
                var cube = Primitive.Create(PrimitiveType.Cube, PrimitiveFlags.Visible, player.CameraTransform.position,
                    Vector3.zero, new Vector3(w, h, thickness), false, color);
                panel.Attach(player, cube, new Vector3(x, y - .105f, z + depth));
            }

            Box(0, 0, 0, .684f, .418f, .022f, "#26363F");
            Box(0, 0, -.012f, .662f, .396f, .004f, "#0E141C");
            Box(-.251f, -.001f, -.015f, .158f, .272f, .003f, "#17232D");
            Box(0, .14f, -.015f, .66f, .002f, .003f, "#368D80");
            Box(-.279f, .207f, -.012f, .065f, .003f, .003f, "#55E4C1");
            // Text opakowuje AdminToys.TextToy. Ustawiamy widoczność przed Spawn.
            panel.Text = TextToy.Create(player.CameraTransform.position, Quaternion.identity, Vector3.one * .01f,
                "", new Vector2(63f, 37f), null, false);
            panel.Attach(player, panel.Text, new Vector3(0, -.105f, z - .023f));
            Render(player, panel);
        }

        private static int Category(ShopProduct p) => p.IsPermanent() ? 2 : p.Audience == Audience.Scp ? 3 :
            p.Type == ProductType.Item || p.Type == ProductType.HackingDevice || p.Type == ProductType.Mine ? 0 : 1;

        private List<ShopProduct> Items(Panel panel) => plugin.Shop.Products.Where(p => Category(p) == panel.Tab).ToList();

        public bool Input(Player player, string action, out string response)
        {
            double now = NetworkTime.time;
            response = ".tablet  •  lewo / prawo  •  gora / dol  •  kup (dwukrotnie)";
            if (!panels.TryGetValue(player, out var panel))
            {
                if (action != null) return false;
                if (!plugin.Config.TabletEnabled || !Round.InProgress || !player.IsAlive || player.CameraTransform == null ||
                    Observe == null || !(player.Connection is NetworkConnectionToClient))
                {
                    response = "Tablet jest niedostępny. Użyj .sklep podczas gry.";
                    return false;
                }
                if (nextOpen.TryGetValue(player, out double until) && now < until) return false;
                nextOpen[player] = now + 1;
                try { Open(player); return true; }
                catch (Exception e)
                {
                    Close(player);
                    Log.Error($"Nie udało się otworzyć tabletu: {e}");
                    response = "Nie udało się otworzyć tabletu. Użyj .sklep.";
                    return false;
                }
            }
            if (action == null)
            {
                Close(player);
                response = "Tablet schowany.";
                return true;
            }
            if (!player.IsAlive || !Round.InProgress || now < panel.NextInput) return false;
            panel.NextInput = now + .18;
            var items = Items(panel);
            switch (action)
            {
                case "lewo": case "prawo":
                    panel.Tab = (panel.Tab + Categories.Length + (action == "lewo" ? -1 : 1)) % Categories.Length;
                    panel.Row = 0;
                    break;
                case "gora": case "dol":
                    if (items.Count == 0) return false;
                    panel.Row = (panel.Row + items.Count + (action == "gora" ? -1 : 1)) % items.Count;
                    break;
                case "kup":
                    if (items.Count == 0) return false;
                    var item = items[panel.Row];
                    var profile = plugin.Profiles.Get(player);
                    long price = plugin.Shop.GetPrice(profile, item);
                    if (panel.Pending != item || panel.Price != price || now >= panel.ConfirmUntil)
                    {
                        panel.Pending = item;
                        panel.Price = price;
                        panel.ConfirmUntil = now + 5;
                        panel.Message = response = $"Potwierdź zakup za {price} zCoin przyciskiem Kup";
                        panel.MessageUntil = panel.ConfirmUntil;
                        Render(player, panel);
                        return true;
                    }
                    panel.Pending = null;
                    bool bought = plugin.Shop.TryBuy(player, item, out response);
                    if (bought) plugin.Achievements.Check(player);
                    panel.Message = bought ? $"Kupiono {item.Name}" : Ui.StripTags(response);
                    panel.MessageUntil = now + 4;
                    Render(player, panel);
                    return bought;
                default: return false;
            }
            panel.Pending = null;
            panel.MessageUntil = 0;
            Render(player, panel);
            return true;
        }

        private static string Clip(string s, int chars)
        {
            s = Ui.Safe(s).Replace('\n', ' ').Replace('\r', ' ');
            return s.Length <= chars ? s : s.Substring(0, chars - 1) + "…";
        }

        private void Render(Player player, Panel panel)
        {
            panel.NextRender = NetworkTime.time + .5;
            var p = plugin.Profiles.Get(player);
            var items = Items(panel);
            string Value(ShopProduct item)
            {
                if (item.Limit > 0 && plugin.Shop.GetPurchaseCount(p, item) >= item.Limit) return "MAX";
                if (!plugin.Levels.MeetsLevel(p, item.RequiredLevel)) return "L" + item.RequiredLevel;
                int wait = Math.Max(0, item.AvailableAfter - (int)Round.ElapsedTime.TotalSeconds);
                if (wait > 0 && !item.IsPermanent()) return $"{wait / 60}:{wait % 60:00}";
                return plugin.Shop.GetPrice(p, item) + " zC";
            }
            string message = panel.MessageUntil > NetworkTime.time ? panel.Message : null;
            string output = Layout(panel.Tab, panel.Row, p.Level, p.Coins, items, Value, message);
            if (panel.Text.TextFormat != output) panel.Text.TextFormat = output;
        }

        public static string Layout(int tab, int row, int level, long balance, IReadOnlyList<ShopProduct> items,
            Func<ShopProduct, string> value, string message)
        {
            int start = row / 5 * 5;
            var text = new StringBuilder("<align=left><size=18><line-height=2.3em>")
                .AppendLine($"<color={Accent}><b>zCORE</b></color>    /    SKLEP<pos=61%>LVL {level}<pos=78%><color={Accent}>{balance} zC</color>")
                .AppendLine($"<size=14><color={Muted}>KATEGORIE<pos=27%>PRODUKT<pos=86%>{(items.Count == 0 ? 0 : row + 1)} / {items.Count}</color></size>");
            for (int i = 0; i < 5; i++)
            {
                if (i < Categories.Length)
                    text.Append(Ui.Color(Categories[i], i == tab ? Accent : Muted));
                if (start + i < items.Count)
                {
                    var item = items[start + i];
                    bool selected = start + i == row;
                    text.Append($"<pos=27%><color={(selected ? Accent : "#EBF1FA")}>{(selected ? "› " : "  ")}{Clip(item.Name, 25)}<pos=86%>{value(item)}</color>");
                }
                else if (items.Count == 0 && i == 0) text.Append("<pos=27%>Brak produktów");
                text.AppendLine();
            }
            string footer = message ?? "← →  Kategoria     ↑ ↓  Wybór     Kup ×2     /     .tablet  Schowaj";
            text.Append($"<size=14><color={Accent}>{Clip(footer, 70)}</color></size></line-height></size></align>");
            return text.ToString();
        }

        public void Tick(double now)
        {
            if (panels.Count == 0) return;
            foreach (var pair in panels.ToArray())
            {
                var player = pair.Key;
                try
                {
                    if (!player.IsConnected || !player.IsAlive || player.CameraTransform == null)
                    {
                        Close(player);
                        continue;
                    }
                    foreach (var part in pair.Value.Parts)
                        Panel.Move(part.Toy, player.CameraTransform, part.Offset);
                    if (now >= pair.Value.NextRender) Render(player, pair.Value);
                }
                catch (Exception e)
                {
                    Close(player);
                    Log.Error($"Tablet: {e.Message}");
                }
            }
        }
    }
}

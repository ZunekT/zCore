using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    public static class Wardrobe
    {
        private static readonly string[] Colors = {
            "#77E8B4","#58DACC","#7FC3FF","#F491AA","#F6BD60","#90CAF9","#BCA4FF","#F2EDB2","#F89B71","#96E6FF",
            "#98D891","#F9D96C","#C7DFEE","#D589D3","#EF8275","#EEB1D5","#8BB6DB","#B8B8FF","#AFD8B5","#D4AD87"
        };
        private static readonly string[] Shades = {
            "Jadeit","Laguna","Kobalt","Malina","Miód","Błękit","Ametyst","Piasek","Mandarynka","Szron",
            "Szałwia","Słońce","Stal","Orchidea","Papryka","Magnolia","Sztorm","Lawenda","Porost","Miedź"
        };
        private static readonly string[] Borders = { "‹|›","«|»","[ | ]","• | •","◇ | ◇","✦ | ✦","// | //","⌜ | ⌟","= | =","★ | ★" };
        private static readonly string[] Pulses = { "◆","›","★","●","△","◇","✦","○","•","+" };

        public static IEnumerable<Cosmetic> Catalog()
        {
            int index = 0;
            foreach (var s in Specialty.Defaults())
            {
                int i = ++index;
                yield return new Cosmetic { Id = "szlak_" + s.Id, Name = $"[{i:00}◆]", Slot = StyleSlot.Odznaka,
                    Specialty = s.Id, MasteryLevel = 5, Rarity = "Rzadka" };
                yield return new Cosmetic { Id = "fach_" + s.Id, Name = s.Name + " dyżurny", Specialty = s.Id, MasteryLevel = 15, Rarity = "Epicka" };
                yield return new Cosmetic { Id = "mistrz_" + s.Id, Name = "Legenda • " + s.Name, Specialty = s.Id, MasteryLevel = 50, Rarity = "Legendarna" };
            }
            string[] badges = { "[✚]", "[♢]", "[☀]", "[∞]", "[✧]" };
            for (int i = 0; i < badges.Length; i++)
                yield return new Cosmetic { Id = i == 0 ? "guild_sign" : $"honor{i}", Slot = StyleSlot.Odznaka, Name = badges[i],
                    Guild = i == 0, Honor = i * 5, Rarity = "Rzadka" };

            foreach (var slot in new[] { StyleSlot.Kolor, StyleSlot.Tablet, StyleSlot.Hud, StyleSlot.Animacja, StyleSlot.Ramka })
            {
                int count = slot == StyleSlot.Kolor ? 20 : slot == StyleSlot.Tablet || slot == StyleSlot.Hud ? 15 : 10;
                for (int i = 0; i < count; i++)
                {
                    var item = new Cosmetic
                    {
                        Id = slot.ToString().ToLowerInvariant() + "_" + i, Name = Shades[i], Slot = slot,
                        Variant = i, Color = Colors[i], Price = 20 + i * 4, Rarity = i < 5 ? "Zwykła" : i < 10 ? "Rzadka" : "Epicka"
                    };
                    if (i == 0 && (slot == StyleSlot.Tablet || slot == StyleSlot.Kolor || slot == StyleSlot.Ramka))
                    {
                        item.Guild = true;
                        item.Id = slot == StyleSlot.Tablet ? "guild_tablet" : slot == StyleSlot.Kolor ? "guild_color" : "guild_frame";
                    }
                    else if (i == 0) item.MasteryLevel = slot == StyleSlot.Hud ? 30 : 40;
                    else if (i == 1) item.Honor = 3;
                    else if (i == count - 1) item.SeasonCycle = 1;
                    else if (i == count - 2) item.SeasonCycle = 2;
                    else if (i > 3) item.Rotating = true;
                    if (item.Guild || item.Honor > 0 || item.MasteryLevel > 0) item.Price = 0;
                    yield return item;
                }
            }
        }

        public static Cosmetic Equipped(Config c, PlayerProfile p, StyleSlot slot)
        {
            if (!p.Career.Styles.TryGetValue(slot.ToString(), out var id)) return null;
            return c.Cosmetics.Find(x => x.Slot == slot && x.Id == id && x.Owned(p));
        }

        public static string Frame(Config c, PlayerProfile p, string text)
        {
            var frame = Equipped(c, p, StyleSlot.Ramka);
            return frame == null ? text : Borders[Math.Abs(frame.Variant % Borders.Length)].Replace("|", text);
        }

        internal static string Preview(Cosmetic item, string nick, int step)
        {
            string label = item.Slot switch
            {
                StyleSlot.Ramka => Borders[Math.Abs(item.Variant % Borders.Length)].Replace("|", nick),
                StyleSlot.Animacja => Pulse(item.Variant, step) + "  " + nick + "  " + Pulse(item.Variant, step),
                StyleSlot.Tytul => nick + "  •  " + Ui.Safe(item.Name),
                StyleSlot.Odznaka => Ui.Safe(item.Name) + "  " + nick,
                StyleSlot.Hud => "LVL 24   ▰▰▰▰▰▱▱   72%",
                StyleSlot.Tablet => "zCORE  /  TABLET   ◇   " + nick,
                _ => nick
            };
            return "Podgląd    " + Ui.Color(label, item.Color ?? "#E8F0F6");
        }

        public static string Pulse(int variant, int step)
        {
            var mark = Pulses[Math.Abs(variant % Pulses.Length)];
            return new string(mark[0], Math.Min(4, step + 1));
        }

        public static void Animate(Config c, PlayerProfile p, Player player, string title)
        {
            var item = Equipped(c, p, StyleSlot.Animacja);
            if (item == null) return;
            var instance = Plugin.Instance;
            for (int i = 0; i < 4; i++)
            {
                int step = i;
                MEC.Timing.CallDelayed(i * .22f, () =>
                {
                    if (instance != Plugin.Instance || !player.IsConnected) return;
                    string stars = Pulse(item.Variant, step);
                    Hints.Advance(player, $"<size=27><color={item.Color}>{stars}   {Ui.Safe(title)}   {stars}</color></size>", step == 3 ? 2f : .4f);
                });
            }
        }

        public static int Week(DateTime day) => (int)(Missions.Monday(day) - new DateTime(2020, 1, 6)).TotalDays / 7;
        public static bool OnSale(Cosmetic item, DateTime date, int season) =>
            (!item.Rotating || (item.Variant + Week(date)) % 3 == 0) &&
            (item.SeasonCycle == 0 || item.SeasonCycle == 1 + (season - 1) % 2);

        public static int Price(Cosmetic item, Config c, DateTime date) =>
            item.Price <= 0 ? 0 : (item.Variant + Week(date)) % 4 != 0 ? item.Price :
            (int)Math.Max(1, (long)item.Price * (100 - c.MarketDiscount) / 100);

        public static string Requirement(Cosmetic item, PlayerProfile p, Config c, DateTime date)
        {
            if (item.Owned(p)) return "✓";
            if (item.Guild) return "gildia";
            if (item.MasteryLevel > 0) return $"{item.Specialty ?? "dowolna"} M{item.MasteryLevel}";
            if (item.Honor > 0) return $"honor {item.Honor}";
            if (item.Prestige > p.Prestige) return $"P{item.Prestige}";
            if (!OnSale(item, date, p.Season)) return item.SeasonCycle > 0 ? "inny sezon" : "poza ofertą";
            return $"{Price(item, c, date)} zC";
        }

        public static bool Equip(Plugin plugin, PlayerProfile p, Cosmetic item, bool buy, out string response)
        {
            var today = DateTime.Today;
            response = "Wymagania • " + Requirement(item, p, plugin.Config, today);
            if (!p.IsPersistent || (item.Secret != null && !p.Secrets.Contains(item.Secret))) return false;
            if (!item.Owned(p))
            {
                int cost = Price(item, plugin.Config, today);
                if (!buy || cost <= 0 || p.Coins < cost || p.Prestige < item.Prestige || item.Guild ||
                    item.Honor > p.Career.Reputation || item.MasteryLevel > 0 || !OnSale(item, today, p.Season)) return false;
                p.Collection.Add(item.Id);
                if (!plugin.Wallet.Settle(plugin.Profiles, "Styl • " + item.Name, null, null, (p, -cost)))
                {
                    p.Collection.Remove(item.Id);
                    response = "Błąd zapisu zakupu.";
                    return false;
                }
            }
            switch (item.Slot)
            {
                case StyleSlot.Tytul: p.TitleId = item.Id; break;
                case StyleSlot.Kolor: p.ColorId = item.Id; break;
                case StyleSlot.Odznaka: p.BadgeId = item.Id; break;
                default: p.Career.Styles[item.Slot.ToString()] = item.Id; break;
            }
            plugin.Profiles.Save(p);
            response = "Wybrano • " + item.Name;
            return true;
        }
    }
}

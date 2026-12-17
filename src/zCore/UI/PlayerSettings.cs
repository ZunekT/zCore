using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using UserSettings.ServerSpecific;

namespace zCore
{
    /// <summary>
    /// Ustawienia gracza. Wygląd HUD i menu jest w profilu (zakładka USTAWIENIA w menu), bo public beta nie ma zakładki serwera (SSS).
    /// Klawisze SSS zostają jako dodatek: gdy gra je pokaże, działają obok sterowania klawiszem noclip.
    /// </summary>
    public class PlayerSettings
    {
        private const int HeaderId = 741300;
        // Zachowaj poprzedni identyfikator, żeby gracze nie stracili przypisania do minigry.
        public const int ConfirmKeyId = 741301;
        private const int UltimateKeyId = 741303;
        public const int HackKeyId = 741304;
        public const string ConfirmLabel = "NOCLIP / ALT";
        public const string HackLabel = "Hackowanie";

        private const int MenuKeyId = 741309, MarkerKeyId = 741310, ArrowsFirst = 741320, ProductId = 741330, BuyId = 741331;
        private static readonly string[] Actions = { "lewo", "prawo", "gora", "dol", "kup", "wstecz" };
        /// <summary>Kolory HUD i menu do wyboru w USTAWIENIACH. Pierwszy jest domyślny.</summary>
        public static readonly (string Name, string Hex)[] Palette =
        {
            ("MIETA", "#66E4C3"), ("BLEKIT", "#8EC9FF"), ("BURSZTYN", "#F8C96B"), ("IRYS", "#D1ABFF"), ("KORAL", "#FF9685"),
            ("LIMONKA", "#B6F36B"), ("ROZ", "#FF8FD0"), ("BIEL", "#E9EEF2"),
        };
        private static readonly Dictionary<Player, string> Texts = new();
        private readonly Dictionary<Player, (int Index, long Price, double Until)> quotes = new();

        /// <summary>Akcent HUD i menu z profilu.</summary>
        public static string Accent(Player p)
        {
            string color = Plugin.Instance?.Profiles.Get(p)?.Career.HudColor;
            return string.IsNullOrEmpty(color) ? Palette[0].Hex : color;
        }

        /// <summary>Tekst z komendy .tekst (własny powód, notatka, ogłoszenie, nazwa rangi w panelu ekipy).</summary>
        public static string PanelText(Player p) => p != null && Texts.TryGetValue(p, out var text) ? text : "";

        public static void SetPanelText(Player p, string text) => Texts[p] = text ?? "";

        public void Forget(Player p)
        {
            if (p == null) return;
            quotes.Remove(p);
            Texts.Remove(p);
        }

        private readonly Action<Player> confirmKeyPressed;
        private readonly Action<Player> hackKeyPressed;
        private readonly Action<Player> ultimateKeyPressed;
        private readonly ServerSpecificSettingBase[] settings;

        public PlayerSettings(Config config, Action<Player> confirmKeyPressed, Action<Player> hackKeyPressed, Action<Player> ultimateKeyPressed)
        {
            this.confirmKeyPressed = confirmKeyPressed;
            this.hackKeyPressed = hackKeyPressed;
            this.ultimateKeyPressed = ultimateKeyPressed;
            var list = new List<ServerSpecificSettingBase>();

            if (config.HackingEnabled)
            {
                list.Add(new SSKeybindSetting(ConfirmKeyId, "Minigra: Potwierdz", config.HackingSuggestedKey, true, false,
                    "Naciśnij, gdy znacznik znajdzie się w zielonym polu minigry. Działa też klawisz noclip."));
                list.Add(new SSKeybindSetting(HackKeyId, HackLabel, config.HackingStartSuggestedKey, true, false,
                    "Rozpocznij hakowanie z kartą CI lub urządzeniem. Kucnij, żeby wyłączyć światła."));
            }
            if (config.SkillPointInterval > 0)
                list.Add(new SSKeybindSetting(UltimateKeyId, "Umiejętność ostateczna", config.UltimateSuggestedKey, true, false, "Uruchamia umiejętność wybraną komendą .ulti."));
            if (config.MenuEnabled)
            {
                list.Add(new SSKeybindSetting(MenuKeyId, "Menu (profil, misje, minimapa)", config.MenuSuggestedKey, true, false,
                    "Otwiera i chowa menu. Bez tej zakładki: klawisz noclip (lewy Alt) albo .menu."));
                list.Add(new SSKeybindSetting(MarkerKeyId, "Minimapa: znacznik", config.MinimapMarkerKey, true, false,
                    "W menu najedź kursorem na pokój i naciśnij: stawia znacznik z trasą GPS."));
                var keys = new[] { UnityEngine.KeyCode.LeftArrow, UnityEngine.KeyCode.RightArrow, UnityEngine.KeyCode.UpArrow,
                    UnityEngine.KeyCode.DownArrow, UnityEngine.KeyCode.Return, UnityEngine.KeyCode.Backspace };
                string[] labels = { "Menu: lewo", "Menu: prawo", "Menu: wyżej", "Menu: niżej", "Menu: wybierz", "Menu: wróć" };
                for (int i = 0; i < keys.Length; i++)
                    list.Add(new SSKeybindSetting(ArrowsFirst + i, labels[i], keys[i], true, false, "Sterowanie menu (.menu)"));
            }
            if (config.ShopMenu && config.Products.Count > 0)
            {
                list.Add(new SSGroupHeader(741329, "Sklep  /  ceny bazowe"));
                list.Add(new SSDropdownSetting(ProductId, "Produkt", config.Products.Select(x => $"{x.Name}  •  {x.Price} zC").ToArray(), 0));
                list.Add(new SSButton(BuyId, "Najpierw sprawdź cenę", "Wyceń / potwierdź", .4f, "Naciśnij ponownie w 8 s, aby kupić."));
            }
            if (list.Count > 0)
                list.Insert(0, new SSGroupHeader(HeaderId, "zCore"));
            settings = list.ToArray();
        }

        public void Register()
        {
            ServerSpecificSettingsSync.DefinedSettings = GetOtherSettings().Concat(settings).ToArray();
            ServerSpecificSettingsSync.ServerOnSettingValueReceived += OnValueReceived;
            ServerSpecificSettingsSync.SendToAll();
        }

        public void Unregister()
        {
            ServerSpecificSettingsSync.ServerOnSettingValueReceived -= OnValueReceived;
            ServerSpecificSettingsSync.DefinedSettings = GetOtherSettings();
            ServerSpecificSettingsSync.SendToAll();
        }

        private ServerSpecificSettingBase[] GetOtherSettings() =>
            (ServerSpecificSettingsSync.DefinedSettings ?? new ServerSpecificSettingBase[0]).Except(settings).ToArray();

        private void Buy(Player player)
        {
            var plugin = Plugin.Instance;
            int index = ServerSpecificSettingsSync.TryGetSettingOfUser(player.ReferenceHub, ProductId, out SSDropdownSetting value) ? value.SyncSelectionIndexValidated : 0;
            var profile = plugin.Profiles.Get(player);
            if (profile == null || !plugin.Config.ShopMenu || index < 0 || index >= plugin.Shop.Products.Count) return;
            var product = plugin.Shop.Products[index];
            long price = plugin.Shop.GetPrice(profile, product);
            double now = Mirror.NetworkTime.time;
            if (!quotes.TryGetValue(player, out var quote) || quote.Index != index || quote.Price != price || now >= quote.Until)
            {
                quotes[player] = (index, price, now + 8);
                Ui.Notify(player, Overlay.Blue, "POTWIERDŹ W 8 S", $"{product.Name}  •  {price} zCoin");
                return;
            }
            quotes.Remove(player);
            bool bought = plugin.Shop.TryBuy(player, product, out string message);
            if (bought) plugin.Achievements.Check(player);
            Ui.Notify(player, bought ? Overlay.Green : Overlay.Red, "SKLEP", message);
        }

        private void OnValueReceived(ReferenceHub hub, ServerSpecificSettingBase setting)
        {
            if (!Player.TryGet(hub, out Player player) || Plugin.Instance == null) return;
            if (setting is SSButton && setting.SettingId == BuyId) Buy(player);
            if (!(setting is SSKeybindSetting key) || !key.SyncIsPressed) return;
            int index = key.SettingId - ArrowsFirst;
            if (index >= 0 && index < Actions.Length) Plugin.Instance.Menu.Input(player, Actions[index]);
            else if (key.SettingId == MenuKeyId) Plugin.Instance.Menu.ToggleGame(player, out _);
            else if (key.SettingId == MarkerKeyId) Plugin.Instance.Menu.Marker(player);
            else if (key.SettingId == ConfirmKeyId) confirmKeyPressed(player);
            else if (key.SettingId == HackKeyId) hackKeyPressed(player);
            else if (key.SettingId == UltimateKeyId) ultimateKeyPressed(player);
        }
    }
}

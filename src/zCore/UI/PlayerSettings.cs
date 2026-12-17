using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using UserSettings.ServerSpecific;

namespace zCore
{
    /// <summary>
    /// Ustawienia zCore w menu gry, w zakładce serwera (ServerSpecificSettings): klawisze hakowania i umiejętności ostatecznej oraz włącznik HUD.
    /// Gra zapamiętuje je u gracza. Sugerowanego klawisza nie przypisuje sama i nie mówi serwerowi, czy gracz to zrobił.
    /// </summary>
    public class PlayerSettings
    {
        private const int HeaderId = 741300;
        // Zachowaj poprzedni identyfikator, żeby gracze nie stracili przypisania do minigry.
        public const int ConfirmKeyId = 741301;
        private const int HudId = 741302;
        private const int UltimateKeyId = 741303;
        public const int HackKeyId = 741304;
        public const string ConfirmLabel = "Minigra: Potwierdz";
        public const string HackLabel = "Hackowanie";

        private const int ModeId = 741305, PositionId = 741306, ColorId = 741307, PartsId = 741308;
        private const int MenuKeyId = 741309, MarkerKeyId = 741310;
        private const int ClickId = 741327, TextId = 741328, PanelTextId = 741333;
        private const int TabletFirst = 741320, ProductId = 741330, BuyId = 741331;
        private static readonly string[] Actions = { "lewo", "prawo", "gora", "dol", "kup", "wstecz", "ulubione" };
        private static readonly string[] Palette = { "#66E4C3", "#8EC9FF", "#F8C96B", "#D1ABFF", "#FF9685" };
        private readonly Dictionary<Player, (int Index, long Price, double Until)> quotes = new();

        public static bool Show(Player p, int index) => !ServerSpecificSettingsSync.TryGetSettingOfUser(p.ReferenceHub,
            PartsId + index, out SSTwoButtonsSetting part) || !part.SyncIsB;

        private static int Choice(Player p, int id) => ServerSpecificSettingsSync.TryGetSettingOfUser(p.ReferenceHub,
            id, out SSDropdownSetting value) ? value.SyncSelectionIndexValidated : 0;
        public static bool Compact(Player p) => Choice(p, ModeId) == 1;
        public static float Position(Player p, float fallback) => Choice(p, PositionId) switch
        {
            1 => 100, 2 => 205, 3 => 955, _ => fallback
        };
        /// <summary>Tekst z pola Panel ekipy (wlasny powod, notatka, ogloszenie, nazwa rangi).</summary>
        public static string PanelText(Player p) => ServerSpecificSettingsSync.TryGetSettingOfUser(p.ReferenceHub, PanelTextId, out SSPlaintextSetting text) ? text.SyncInputText ?? "" : "";
        public static string Accent(Player p) => Palette[Math.Max(0, Math.Min(Palette.Length - 1, Choice(p, ColorId)))];

        public void Forget(Player p)
        {
            if (p != null) quotes.Remove(p);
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
            List<ServerSpecificSettingBase> list = new List<ServerSpecificSettingBase>();

            if (config.HackingEnabled)
            {
                list.Add(new SSKeybindSetting(ConfirmKeyId, ConfirmLabel, config.HackingSuggestedKey, true, false,
                    "Naciśnij, gdy znacznik znajdzie się w zielonym polu minigry."));
                list.Add(new SSKeybindSetting(HackKeyId, HackLabel, config.HackingStartSuggestedKey, true, false,
                    "Rozpocznij hakowanie z kartą CI lub urządzeniem. Kucnij, żeby wyłączyć światła."));
            }

            if (config.SkillPointInterval > 0)
                list.Add(new SSKeybindSetting(UltimateKeyId, "Umiejętność ostateczna", config.UltimateSuggestedKey, true, false, "Uruchamia umiejętność wybraną komendą .ulti."));

            if (config.HudEnabled)
            {
                list.Add(new SSTwoButtonsSetting(HudId, "HUD", "Pokaż", "Ukryj", false));
                list.Add(new SSDropdownSetting(ModeId, "Układ", new[] { "Rozszerzony", "Minimalistyczny" }, 0));
                list.Add(new SSDropdownSetting(PositionId, "Pozycja", new[] { "Domyślna", "Dół", "Nad paskiem", "Góra" }, 0));
                list.Add(new SSDropdownSetting(ColorId, "Akcent", new[] { "Mięta", "Błękit", "Bursztyn", "Irys", "Koral" }, 0));
                string[] parts = { "Pasek XP", "zCoiny", "Misje", "Battle pass", "Seria", "Odnowienie", "Animacja XP" };
                for (int i = 0; i < parts.Length; i++)
                    list.Add(new SSTwoButtonsSetting(PartsId + i, parts[i], "Włącz", "Wyłącz", false));
            }
            if (config.MenuEnabled && config.MenuInRoundEnabled)
                list.Add(new SSKeybindSetting(MenuKeyId, "Menu (profil, misje, minimapa)", config.MenuSuggestedKey, true, false,
                    "Otwiera i chowa menu w trakcie rundy. Strzałki i Enter z ustawień tabletu sterują menu."));
            if (config.MenuEnabled && config.MenuInRoundEnabled)
                list.Add(new SSKeybindSetting(MarkerKeyId, "Minimapa: znacznik", config.MinimapMarkerKey, true, false,
                    "W menu najedź kursorem na pokój i naciśnij: stawia znacznik z trasą GPS, ponownie na tym samym pokoju go zdejmuje."));
            if (config.TabletEnabled || config.MenuEnabled)
            {
                list.Add(new SSGroupHeader(741319, "Tablet 3.0  /  .tablet  •  menu lobby  /  .menu"));
                var keys = new[] { UnityEngine.KeyCode.LeftArrow, UnityEngine.KeyCode.RightArrow, UnityEngine.KeyCode.UpArrow,
                    UnityEngine.KeyCode.DownArrow, UnityEngine.KeyCode.Return, UnityEngine.KeyCode.Backspace, UnityEngine.KeyCode.F6 };
                string[] labels = { "Poprzednia kategoria", "Następna kategoria", "Wyżej", "Niżej", "Wybierz / potwierdź", "Wróć", "Ulubione" };
                for (int i = 0; i < keys.Length; i++)
                    list.Add(new SSKeybindSetting(TabletFirst + i, labels[i], keys[i], true, false, "Tablet (.tablet) i menu lobby (.menu)"));
            }
            if (config.TabletEnabled)
            {
                if (config.TabletPointerEnabled)
                    list.Add(new SSKeybindSetting(ClickId, "Tablet • Kliknij", UnityEngine.KeyCode.F7, true, false,
                        "Wskaż celownikiem przycisk na otwartym tablecie. Wybierz wolny klawisz."));
                list.Add(new SSPlaintextSetting(TextId, "Tablet • Tekst", "Najpierw wybierz Wpisz w tablecie",
                    Features.TabletKeyboard.Limit, hint: "Zatwierdź tekst w otwartym edytorze tabletu."));
            }
            if (config.MenuEnabled)
                list.Add(new SSPlaintextSetting(PanelTextId, "Panel ekipy: tekst", "Powod, notatka, ogloszenie", 120,
                    hint: "Dla ekipy: wpisz tutaj wlasny powod kary, notatke, ogloszenie albo nazwe rangi, potem kliknij akcje w panelu."));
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

        /// <summary>HUD jest widoczny, dopóki gracz sam go nie ukryje.</summary>
        public static bool IsHudVisible(Player player) =>
            !ServerSpecificSettingsSync.TryGetSettingOfUser(player.ReferenceHub, HudId, out SSTwoButtonsSetting setting) || !setting.SyncIsB;

        private ServerSpecificSettingBase[] GetOtherSettings() =>
            (ServerSpecificSettingsSync.DefinedSettings ?? new ServerSpecificSettingBase[0]).Except(settings).ToArray();

        private void Buy(Player player)
        {
            var plugin = Plugin.Instance;
            int index = Choice(player, ProductId);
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
            if (setting is SSPlaintextSetting field && setting.SettingId == TextId)
            {
                if (ServerSpecificSettingsSync.IsTabOpenForUser(hub))
                    Plugin.Instance.Tablet.SettingsText(player, field.SyncInputText);
                return;
            }
            if (setting is SSKeybindSetting click && click.SettingId == ClickId)
            {
                Plugin.Instance.Tablet.PointerKey(player, click.SyncIsPressed);
                return;
            }
            if (setting is SSButton && setting.SettingId == BuyId) Buy(player);
            if (!(setting is SSKeybindSetting key) || !key.SyncIsPressed) return;
            int index = key.SettingId - TabletFirst;
            if (index >= 0 && index < Actions.Length && !Plugin.Instance.Menu.Input(player, Actions[index]))
                Plugin.Instance.Tablet.Input(player, Actions[index], out _);

            if (key.SettingId == MenuKeyId)
                Plugin.Instance.Menu.ToggleGame(player, out _);
            else if (key.SettingId == MarkerKeyId)
                Plugin.Instance.Menu.Marker(player);
            else if (key.SettingId == ConfirmKeyId)
                confirmKeyPressed(player);
            else if (key.SettingId == HackKeyId)
                hackKeyPressed(player);
            else if (key.SettingId == UltimateKeyId)
                ultimateKeyPressed(player);
        }
    }
}

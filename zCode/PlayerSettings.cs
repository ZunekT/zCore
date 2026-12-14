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
                list.Add(new SSTwoButtonsSetting(HudId, "HUD na dole ekranu", "Pokaż", "Ukryj", false, "LVL, XP, zCoiny, misje i battle pass."));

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

        private void OnValueReceived(ReferenceHub hub, ServerSpecificSettingBase setting)
        {
            // Gra zgłasza też puszczenie klawisza, a liczy się tylko naciśnięcie.
            if (!(setting is SSKeybindSetting key) || !key.SyncIsPressed || !Player.TryGet(hub, out Player player))
                return;

            if (key.SettingId == ConfirmKeyId)
                confirmKeyPressed(player);
            else if (key.SettingId == HackKeyId)
                hackKeyPressed(player);
            else if (key.SettingId == UltimateKeyId)
                ultimateKeyPressed(player);
        }
    }
}

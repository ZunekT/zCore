using HarmonyLib;
using InventorySystem.Items.MicroHID.Modules;
using Mirror;

namespace zCore.Features
{
    /// <summary>
    /// Klient wysyła stan LPM/PPM trzymanego Micro-HID jednym bajtem, tylko gdy się zmieni (wciśnięcie lub puszczenie).
    /// Ani Exiled, ani LabAPI nie mają eventu na to wejście. Exiled widzi dopiero rozkręcanie broni, które ponawia się
    /// co klatkę i nie odróżnia puszczenia. Dlatego tutaj, gdy menu jest otwarte, bajt trafia do menu,
    /// a broń nie dostaje żadnego wejścia: nie rozkręca się, nie buczy i nie strzela.
    /// </summary>
    [HarmonyPatch(typeof(InputSyncModule), nameof(InputSyncModule.ServerProcessCmd))]
    internal static class MicroHidInputPatch
    {
        private static bool Prefix(InputSyncModule __instance, NetworkReader reader)
        {
            var menu = Plugin.Instance?.Menu;
            var owner = __instance.Item != null ? __instance.Item.Owner : null;
            if (menu == null || owner == null || !menu.CapturesMicroHid(owner)) return true;
            menu.Buttons(owner, reader.ReadByte());
            return false;
        }
    }
}

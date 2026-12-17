using System;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;

namespace zCore.Commands
{
    /// <summary>.znacznik [pokój|usun]: znacznik GPS bez klawisza z ustawień serwera. Bez nazwy działa jak klik w pokój na otwartej minimapie.</summary>
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class MarkerCommand : PlayerCommand
    {
        public override string Command => "znacznik";

        public override string[] Aliases => new[] { "gps", "marker" };

        public override string Description => "Znacznik GPS: .znacznik [nazwa pokoju|usun]";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            if (!plugin.Staff.On("gps", player) || !player.IsAlive)
            {
                response = "GPS działa tylko w trakcie gry.";
                return false;
            }
            string query = string.Join(" ", arguments).Trim();
            if (query.Length == 0)
            {
                plugin.Menu.Marker(player);
                var current = Minimap.Waypoint(player);
                response = current == null ? "Otwórz minimapę (.menu), najedź na pokój i kliknij ALT albo podaj nazwę: .znacznik [pokój]" : $"Znacznik: {Minimap.Title(current)}";
                return true;
            }
            if (query.Equals("usun", StringComparison.OrdinalIgnoreCase) || query.Equals("usuń", StringComparison.OrdinalIgnoreCase))
            {
                Minimap.SetWaypoint(player, null);
                response = "Znacznik usunięty.";
                return true;
            }
            var zone = player.CurrentRoom?.Identifier.Zone;
            var room = Room.List.Select(r => r.Identifier)
                .Where(r => r != null && Minimap.Title(r).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(r => r.Zone == zone ? 0 : 1)
                .ThenBy(r => (r.transform.position - player.Position).sqrMagnitude)
                .FirstOrDefault();
            if (room == null)
            {
                response = $"Nie ma pokoju \"{Ui.Safe(query)}\". Przykład: .znacznik zbrojownia";
                return false;
            }
            bool gps = plugin.Menu.MarkRoom(player, room);
            response = $"Znacznik: {Minimap.Title(room)}." + (gps ? " Trasa GPS jest w rogu ekranu." : " Trasa GPS pojawi się po pierwszym otwarciu menu w rundzie.");
            return true;
        }
    }
}

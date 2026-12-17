using DisplayKit.Elements;
using Exiled.API.Features;

namespace zCore.Display
{
    /// <summary>
    /// Ekran jednego gracza: własna kanwa DisplayKit wysłana tylko do niego.
    /// Kolejność dzieci to kolejność rysowania: HUD na spodzie, powiadomienia na wierzchu, także nad raportem rundy.
    /// </summary>
    internal sealed class PlayerScreen
    {
        private readonly DisplayCanvas canvas;
        private ReportView report;

        public PlayerScreen(Player player)
        {
            Player = player;
            canvas = Dk.Canvas();
            Hud = new HudView(canvas);
            Feed = new FeedStack(canvas);
            Center = new CenterView(canvas);
            Banner = new BannerView(canvas);
            ReportLayer = canvas.AddElement();
            Dk.Fill(ReportLayer);
            Toasts = new ToastStack(canvas);
            canvas.Spawn(player.ReferenceHub);
        }

        public Player Player { get; }

        public HudView Hud { get; }

        public FeedStack Feed { get; }

        public CenterView Center { get; }

        public BannerView Banner { get; }

        public ToastStack Toasts { get; }

        /// <summary>Raport ma dużo elementów, więc budujemy go przy pierwszym końcu rundy, w zarezerwowanej warstwie.</summary>
        public ReportView Report => report ??= new ReportView(ReportLayer);

        private DisplayElement ReportLayer { get; }

        public void Tick(double now)
        {
            Hud.Tick(now);
            Feed.Tick(now);
            Center.Tick(now);
            Banner.Tick(now);
            report?.Tick(now);
            Toasts.Tick(now);
        }

        /// <summary>Chowa wszystko, co należy do rundy. HUD zostaje, bo odświeża go pętla HUD.</summary>
        public void Clear()
        {
            Feed.Clear();
            Center.Clear();
            Banner.Clear();
            report?.Clear();
            Toasts.Clear();
        }

        public void Destroy() => canvas.Destroy();
    }
}

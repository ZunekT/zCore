using System;
using System.Collections.Generic;
using DisplayKit.Elements;
using Exiled.API.Features;

namespace zCore.Display
{
    // Private canvases must contain the initial state before Spawn. Until the client
    // acknowledges construction, DisplayKit skips incremental changes for that client.
    internal sealed class PlayerScreen
    {
        private sealed class Surface<T> where T : class
        {
            private readonly Player player;
            private readonly int order;
            private readonly Func<DisplayElement, T> build;
            private DisplayCanvas canvas;
            private T view;
            private Queue<Action<T>> pending;
            private bool ready;
            private double lastUse;

            public Surface(Player player, int order, Func<DisplayElement, T> build)
            {
                this.player = player;
                this.order = order;
                this.build = build;
            }

            public void Apply(Action<T> action)
            {
                lastUse = Mirror.NetworkTime.time;
                if (canvas != null)
                {
                    if (ready && !(pending?.Count > 0)) action(view);
                    else
                    {
                        pending ??= new Queue<Action<T>>();
                        if (pending.Count >= 16) pending.Dequeue();
                        pending.Enqueue(action);
                    }
                    return;
                }
                canvas = Dk.Canvas();
                try
                {
                    global::zCore.Display.Dk.SetLayer(canvas, order);
                    view = build(canvas);
                    action(view);
                    canvas.OnPlayerCanvasConstructed += _ => ready = true;
                    canvas.Spawn(player.ReferenceHub);
                }
                catch { Destroy(); throw; }
            }

            public void IfCreated(Action<T> action)
            {
                if (canvas != null) Apply(action);
            }

            public bool Idle(double now) => now - lastUse > 30;

            public T Active(double now, double idle = 30)
            {
                if (canvas == null) return null;
                if (now - lastUse > idle) { Destroy(); return null; }
                if (!ready) return null;
                while (pending?.Count > 0) pending.Dequeue()(view);
                return view;
            }

            public void Destroy()
            {
                canvas?.Destroy();
                canvas = null;
                view = null;
                pending?.Clear();
                ready = false;
            }
        }

        private readonly Surface<HudView> hud;
        private readonly Surface<ToastStack> toasts;
        private readonly Surface<FeedStack> feed;
        private readonly Surface<CenterView> center;
        private readonly Surface<BannerView> banner;
        private readonly Surface<ReportView> report;

        public PlayerScreen(Player player)
        {
            hud = new(player, 40, c => new HudView(c));
            feed = new(player, 41, c => new FeedStack(c));
            center = new(player, 42, c => new CenterView(c));
            banner = new(player, 43, c => new BannerView(c));
            report = new(player, 44, c => new ReportView(c));
            toasts = new(player, 45, c => new ToastStack(c));
        }

        public void Hud(Action<HudView> action) => hud.Apply(action);
        public void HideHud() => hud.IfCreated(h => h.Hide());
        public void Toasts(Action<ToastStack> action) => toasts.Apply(action);
        public void Feed(Action<FeedStack> action) => feed.Apply(action);
        public void Center(Action<CenterView> action) => center.Apply(action);
        public void Banner(Action<BannerView> action) => banner.Apply(action);
        public void Report(Action<ReportView> action) => report.Apply(action);

        public void Tick(double now)
        {
            hud.Active(now)?.Tick(now);
            feed.Active(now)?.Tick(now);
            var terminal = center.Active(now, double.PositiveInfinity);
            terminal?.Tick(now);
            if (terminal != null && !terminal.Visible && center.Idle(now)) center.Destroy();
            banner.Active(now)?.Tick(now);
            var summary = report.Active(now, double.PositiveInfinity);
            summary?.Tick(now);
            if (summary != null && !summary.Visible) report.Destroy();
            var notifications = toasts.Active(now, double.PositiveInfinity);
            notifications?.Tick(now);
            if (notifications != null && !notifications.Visible && toasts.Idle(now)) toasts.Destroy();
        }

        public void Clear()
        {
            feed.Destroy();
            center.Destroy();
            banner.Destroy();
            report.Destroy();
            toasts.Destroy();
        }

        public void Destroy()
        {
            Clear();
            hud.Destroy();
        }
    }
}

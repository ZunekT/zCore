using System;
using System.Collections.Generic;
using System.Linq;
using DisplayKit.Elements;
using DisplayKit.Enums;
using UnityEngine;
using UnityEngine.UIElements;
using zCore.Data;
using Player = Exiled.API.Features.Player;
using Round = Exiled.API.Features.Round;
using Server = Exiled.API.Features.Server;
using UiRotate = UnityEngine.UIElements.Rotate;
using UiScale = UnityEngine.UIElements.Scale;

namespace zCore.Features
{
    /// <summary>
    /// Canvas DisplayKit jednego gracza (1920×1080). Wszystko powstaje raz, przed wysłaniem do klienta; później zmieniają się
    /// tylko teksty, kolory, szerokości i transformacje. Każda wartość jest porównywana z poprzednią, bo DisplayKit wysyła
    /// każde przypisanie. Tło canvasa jest w pełni kryjące: przez menu nie widać świata ani siebie z Micro-HID.
    /// Podgląd 1:1 tego pliku: docs/menu-preview.html.
    /// </summary>
    internal sealed partial class MenuView
    {
        /// <summary>Ile stopni obrotu myszy przesuwa kursor przez cały ekran.</summary>
        public const float SpanX = 100f / 1.2f, SpanY = SpanX * 9f / 16f;
        private const int Home = -1, Play = 0, Profile = 1, MissionTab = 2, Queue = 3, Ranking = 4, Map = 5, Settings = 6, AdminTab = 7, DevTab = 8, VipTab = 9, HudTab = 10, PassTab = 11, SkillTab = 12;
        private const float LogoSize = 150f, SlashStep = 30f, SlashWidth = 17f, LogoGap = 30f;
        private static readonly string[] TabNames = { "GRAJ", "PROFIL", "MISJE", "KOLEJKA", "RANKING", "MINIMAPA", "USTAWIENIA", "ADMIN", "DEV", "VIP", "HUD", "BATTLE PASS", "UMIEJETNOSCI" };
        private static readonly string[] TabHints = { "LOBBY  ·  GOTOWOŚĆ  ·  START", "STATYSTYKI", "DZIENNE / TYGODNIOWE", "KTO CZEKA", "NAJLEPSI", "", "TIERY  ·  MINIMAPA", "PANEL EKIPY", "SERWER", "KLASY  ·  WYGLAD", "KOLORY  ·  ELEMENTY", "NAGRODY SEZONU", "DRZEWKO  ·  PUNKTY" };
        private static readonly string[][] Options =
        {
            Array.Empty<string>(), Array.Empty<string>(), new[] { "DZIENNE", "TYGODNIOWE" }, Array.Empty<string>(),
            new[] { "POZIOM", "ZCOINY", "ZABÓJSTWA", "SEZON" }, Array.Empty<string>(), Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()
        };

        private static readonly Color Background = Hex("#060b10"), Panel = Hex("#0f1b24", .94f), PanelLine = Hex("#203240"),
            Hover = Hex("#172a36"), Line = Hex("#1b2a35"), Track = Hex("#22323e"), Muted = Hex("#7f909e"), Soft = Hex("#cdd7de"),
            White = Hex("#f1f5f8"), Gold = Hex("#f2b84b"), Dark = Hex("#05100f"), Clear = new(0, 0, 0, 0);

        private enum Kind { Flat, Normal, Card, Primary }

        private sealed class Btn
        {
            public Rect Area;
            public Kind Kind;
            public DisplayElement Box;
            public DisplayText Label, Sub, Index, Arrow;
            public Action Run;
            public int State = -1;
            public int Target = int.MinValue;
            /// <summary>Kolor akcentu przycisku (panele mają własne). Przezroczysty = akcent menu.</summary>
            public Color Accent;
            /// <summary>Schowany przycisk nie łapie kursora ani strzałek.</summary>
            public bool Hidden;
        }

        private sealed class Rows
        {
            public DisplayElement Box;
            public DisplayText Title, Note;
            public readonly List<(DisplayElement Row, DisplayText Left, DisplayText Right)> Items = new();
        }

        private sealed class Stat
        {
            public DisplayElement Bar;
            public DisplayText Label, Value;
            public DisplayElement[] Parts;
        }

        private sealed class Tween
        {
            public object Key;
            public float Start, Length;
            public Action<float> Apply;
            public bool Cubic;
        }

        private readonly Plugin plugin;
        private readonly LobbyMenu menu;
        public readonly Player Player;
        private readonly DisplayCanvas canvas;
        private Color accent;

        private readonly Dictionary<object, string> texts = new();
        private readonly Dictionary<object, Color> colors = new();
        // Klucz (element, pole) jako krotka bez opakowania w object: zero alokacji na wywołanie w pętli co klatkę.
        private readonly Dictionary<(object, string), float> numbers = new();
        private readonly List<Tween> tweens = new();

        private readonly DisplayElement bg, logo, slashGroup, chrome, homeGroup, tabGroup, cursor, chipXp;
        private DisplayElement content, playGroup, progress;
        private readonly DisplayElement[] slashes = new DisplayElement[3];
        private readonly float slashOffset;
        private readonly DisplayText word, crumb, chipName, chipMeta, badge, page, homeStatus, homeSub;
        private DisplayText title, name, meta, caption, big, sub;
        private readonly Stat[] homeCards;
        private Stat[] cards, bars;
        private (DisplayText Left, DisplayText Right)[][] stats;
        private Rows list;
        private readonly Btn back, menuButton;
        private Btn ready, hide;
        private readonly List<Btn> homeButtons = new(), tabs = new(), options = new();
        private readonly List<Btn> active = new();

        private int screen = Home, option;
        private Btn focus;
        private bool constructed;
        private float clock, cursorX = .5f, cursorY = .5f;
        private bool pendingClick;
        private long previousMovement;
        private PointerCadence cadence;
        internal bool SmoothPointer { get; set; }
        private readonly CameraLock look = new();
        public byte Buttons;
        /// <summary>Menu w trakcie rundy: bez ekranu głównego i intro logo, zakładki z minimapą, sterowanie klawiszami.</summary>
        public readonly bool InRound;
        private readonly int[] screens;
        private DisplayElement cardGroup, sideGroup;
        private PlayerRoles.RoleTypeId role;

        public MenuView(Plugin plugin, LobbyMenu menu, Player player, bool inRound = false)
        {
            this.plugin = plugin;
            this.menu = menu;
            Player = player;
            InRound = inRound;
            SmoothPointer = plugin.Profiles.Get(player)?.Career?.SmoothPointer == true;
            var staffAccess = plugin.Staff.Of(player);
            var panels = new List<int>();
            if (staffAccess.Has(zCore.Staff.Nodes.Panel)) panels.Add(AdminTab);
            if (staffAccess.Has(zCore.Staff.Nodes.Dev)) panels.Add(DevTab);
            panels.Add(VipTab);
            bool Enabled(int s) => s != Home && (s != PassTab || plugin.Config.PassEnabled && plugin.Staff.On("pass", player)) &&
                (s != SkillTab || plugin.Config.SkillPointInterval > 0) && (s != HudTab || plugin.Config.HudEnabled);
            var game = inRound ? new[] { plugin.Staff.On("minimap", player) ? Map : Home, Profile, MissionTab, PassTab, SkillTab, Ranking }
                : new[] { Play, Profile, MissionTab, PassTab, SkillTab, Queue, Ranking };
            screens = game.Concat(new[] { HudTab, Settings }).Where(Enabled).Concat(panels).ToArray();
            screen = inRound ? screens[0] : Home;
            accent = ColorUtility.TryParseHtmlString(plugin.Vip.Accent(player) ?? PlayerSettings.Accent(player), out var c) ? c : new Color(.4f, .89f, .76f);
            string brandTitle = plugin.Config.MenuTitle;

            canvas = DisplayCanvas.Create();
            global::zCore.Display.Dk.SetLayer(canvas, 500);
            canvas.Flex.Grow = 1f;
            // W rundzie tło lekko prześwituje, żeby było widać, że coś się dzieje; w lobby jest kryjące (Micro-HID w ręce).
            canvas.Background.Color = inRound ? new Color(Background.r, Background.g, Background.b, .94f) : Background;
            canvas.Text.Color = White;
            canvas.Text.Font = FontType.RobotoRegular;
            var root = Abs(canvas, 0, 0, 100, 100);

            // ---- tło: poświata, ukośne pasy jak na filmiku, winieta ----
            bg = Abs(root, 0, 0, 100, 100);
            Display(bg, 0);
            foreach (var (x, w, a) in new[] { (14f, 9f, .036f), (40f, 12f, .048f), (68f, 8f, .03f) })
                Turn(Fill(Abs(bg, x, -30, w, 160), Tint(a)), 24);
            foreach (float x in new[] { 29.5f, 58f })
                Turn(Fill(Abs(bg, x, -30, 0, 160), Tint(.13f)), 24).Size.Width = 2f;

            // ---- logo: trzy ukośniki rosną od dołu, zjeżdżają w lewo, potem wchodzi napis ----
            float wordWidth = brandTitle.Length * LogoSize * .6f, slashesWidth = 2 * SlashStep + SlashWidth + 40;
            float left = 960 - (slashesWidth + LogoGap + wordWidth) / 2;
            logo = Abs(root, 0, 20, 100, 18);
            slashGroup = Px(logo, left, 0, slashesWidth, 194);
            slashOffset = 960 - slashesWidth / 2 - left;
            for (int i = 0; i < 3; i++)
            {
                slashes[i] = Fill(Px(slashGroup, 20 + i * SlashStep, 52, SlashWidth, 112), accent);
                slashes[i].Transform.TransformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100));
                Turn(slashes[i], 20);
                ScaleY(slashes[i], 0);
            }
            word = Txt(Row(Px(logo, left + slashesWidth + LogoGap, 0, 1000, 194)), brandTitle, LogoSize, White, FontType.RobotoBold);
            Display(word, 0);

            // ---- stałe: nagłówek, profil, stopka ----
            chrome = Abs(root, 0, 0, 100, 100);
            Display(chrome, 0);
            var path = Row(Abs(chrome, 4, 4.6f, 40, 3.4f));
            pathBox = path;
            Txt(path, "///", 20, accent, FontType.RobotoMonoBold).Spacing.MarginRight = 16f;
            Txt(path, brandTitle, 17, Soft, FontType.RobotoMonoMedium, 1);
            var slash = Txt(path, "/", 17, Muted, FontType.RobotoMonoRegular);
            slash.Spacing.MarginLeft = 16f;
            slash.Spacing.MarginRight = 16f;
            crumb = Txt(path, "MENU GŁÓWNE", 17, Muted, FontType.RobotoMonoMedium, 1.5f);

            var chip = Row(Abs(chrome, 66, 3.4f, 30, 6.2f), Justify.FlexEnd);
            var who = chip.AddElement();
            who.Align.AlignItems = Align.FlexEnd;
            who.Spacing.MarginRight = 18f;
            chipName = Txt(who, "", 22, White, FontType.RobotoBold);
            chipMeta = Txt(who, "", 14, Muted, FontType.RobotoMonoMedium, 1);
            var xpTrack = Fill(who.AddElement(), Track);
            xpTrack.Size.Width = 230f;
            xpTrack.Size.Height = 3f;
            xpTrack.Spacing.MarginTop = 7f;
            chipXp = Fill(xpTrack.AddElement(), accent);
            chipXp.Size.Height = Length.Percent(100);
            var badgeBox = Center(Fill(chip.AddElement(), Panel, 2, accent, 6));
            badgeBox.Size.Width = 58f;
            badgeBox.Size.Height = 58f;
            badge = Txt(badgeBox, "", 28, accent, FontType.RobotoBold);
            Rule(chrome, 4, 10.6f, 92);

            Rule(chrome, 4, 89.6f, 92);
            var footer = Row(Abs(chrome, 4, 91.2f, 60, 3.4f));
            var keys = inRound
                ? new[] { ("MYSZ", "Kursor"), ("ALT", "Klik"), ("KLIK OBOK", "Zamknij"), (".menu", "Menu"),
                    ("KLIK W POKOJ", "Znacznik") }
                : new[] { ("MYSZ", "Kursor"), ("LPM / ALT", "Klik"), ("PPM", "Wstecz"), (".menu", "Schowaj") };
            foreach (var (key, label) in keys)
            {
                Txt(footer, key, 17, accent, FontType.RobotoMonoBold).Spacing.MarginRight = 12f;
                Txt(footer, label, 17, Muted, FontType.RobotoRegular).Spacing.MarginRight = 40f;
            }
            page = Txt(Row(Abs(chrome, 66, 91.2f, 30, 3.4f), Justify.FlexEnd), "", 16, Muted, FontType.RobotoMonoMedium, 1.5f);

            // ---- ekran główny ----
            homeGroup = Abs(root, 0, 0, 100, 100);
            Display(homeGroup, 0);
            if (!inRound)
            {
                homeStatus = Caption(Abs(homeGroup, 0, 39.6f, 100, 3.4f));
                homeSub = Txt(Center(Abs(homeGroup, 0, 43.6f, 100, 3)), "", 16, Muted, FontType.RobotoMonoMedium, 2);
                homeButtons.Add(Button(homeGroup, 8, 51, 20, 17, TabNames[0], TabHints[0], () => Open(Play), 56, Kind.Primary, "01"));
                var homeTabs = new[] { Profile, MissionTab, screens.Contains(PassTab) ? PassTab : Queue, screens.Contains(SkillTab) ? SkillTab : Ranking, screens.Contains(HudTab) ? HudTab : Settings };
                for (int i = 0; i < homeTabs.Length; i++)
                {
                    int tab = homeTabs[i];
                    homeButtons.Add(Button(homeGroup, 28.8f + i * 12.8f, 51, 12, 17, TabNames[tab], TabHints[tab], () => Open(tab), 23, Kind.Card, $"0{i + 2}"));
                }
                homeCards = new[] { ("DOŚWIADCZENIE", accent), ("ZCOINY", Gold), ("MISJE DZIENNE", accent), ("MISJE TYGODNIOWE", accent) }
                    .Select((s, i) => StatCard(Abs(homeGroup, 8 + i * 21.2f, 71, 20.4f, 11.6f), s.Item1, s.Item2, i >= 2)).ToArray();
            }

            // ---- zakładki: lewa kolumna jak raport rundy, prawa z treścią ----
            tabGroup = Abs(root, 0, 0, 100, 100);
            menuButton = Button(tabGroup, 4, 3.6f, 8.4f, 5.2f, "MENU", null, ToggleDrawer, 17, Kind.Normal);
            back = Button(tabGroup, 13.2f, 4.2f, 6.4f, 4f, inRound ? "◂ ZAMKNIJ" : "◂ MENU", null, () => Back(true), 15, Kind.Flat);
            if (screens.Contains(Map)) BuildMap();
            BuildStaff();
            InitDrawer();

            // Kursor: warstwa na cały ekran, przesuwana transformacją, więc klient nie przelicza układu przy każdym ruchu.
            cursor = Abs(NewLayer(530, out var cursorLayer), 50, 50, PointerCadence.ReferencePercent, PointerCadence.ReferencePercent);
            Fill(Px(cursor, -7, -7, 14, 14), White, 2, Background, 7);
            Fill(Px(cursor, -3, -3, 6, 6), Dark, 0, Clear, 3);
            Display(cursor, 1);
            cursorLayer.OnPlayerCanvasConstructed += _ =>
            {
                // Movement can arrive after the base canvas but before this layer is ready.
                PlacePointer();
            };

            ShowScreen();
            UpdateActive();
            Refresh();

            if (InRound) FadeIn();
            canvas.OnPlayerCanvasConstructed += _ => Intro();
            canvas.Spawn(player.ReferenceHub);
            SpawnLayers(false);
        }

        private void BuildOverview()
        {
            content = NewLayer(503);
            cardGroup = Abs(content, 0, 0, 100, 100);
            sideGroup = Abs(content, 0, 0, 100, 100);
            title = Txt(Abs(cardGroup, 4, 13, 46, 13), "", 98, White, FontType.RobotoBold, -1);
            var nameRow = Row(Abs(cardGroup, 4, 27, 46, 4));
            name = Txt(nameRow, "", 30, accent, FontType.RobotoBold);
            name.Spacing.MarginRight = 26f;
            meta = Txt(nameRow, "", 18, Muted, FontType.RobotoMonoRegular, 1);
            cards = new[] { ("DOŚWIADCZENIE", accent), ("ZCOINY", Gold), (InRound ? "CZAS RUNDY" : "RUNDA ZA", White) }
                .Select((s, i) => StatCard(Abs(cardGroup, 4 + i * 15.2f, 33, 14.4f, 10.6f), s.Item1, s.Item2, false)).ToArray();
            stats = new[] { 4f, 27.4f }.Select(x =>
            {
                var col = Abs(cardGroup, x, 46.6f, 21.6f, 22);
                return Enumerable.Range(0, 4).Select(_ =>
                {
                    var row = Row(col.AddElement(), Justify.SpaceBetween);
                    row.Flex.Grow = 1f;
                    row.Border.BottomWidth = 1f;
                    row.Border.BottomColor = Line;
                    return (Txt(row, "", 21, Soft, FontType.RobotoRegular), Txt(row, "", 21, White, FontType.RobotoMonoBold));
                }).ToArray();
            }).ToArray();
            bars = new[] { 4f, 27.4f }.Select(x => Segments(Abs(cardGroup, x, 72, 21.6f, 7), 21, null)).ToArray();

            caption = Caption(Abs(sideGroup, 54, 13.7f, 41, 3.2f));
            big = Txt(Center(Abs(sideGroup, 53, 16.6f, 43, 7.4f)), "", 46, White, FontType.RobotoBold);
            big.Text.Overflow = TextOverflow.Ellipsis;
            sub = Txt(Center(Abs(sideGroup, 53, 24.2f, 43, 3)), "", 19, Gold, FontType.RobotoBold);
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                options.Add(Button(sideGroup, 53 + i * 10.95f, 30, 10.15f, 4.8f, "", null, () => SetOption(index), 15, Kind.Normal));
            }
            list = RowPanel(sideGroup, 53, 36.8f, 43, 50, 12);
            playGroup = Abs(content, 0, 0, 100, 100);
            var track = Fill(Abs(playGroup, 53, 30.4f, 43, 0), Track);
            track.Size.Height = 4f;
            progress = Fill(Abs(track, 0, 0, 100, 100), accent);
            ready = Button(playGroup, 53, 78.4f, 21.1f, 8.8f, "GOTOWY", null, () => menu.ToggleReady(Player), 28, Kind.Primary);
            hide = Button(playGroup, 74.9f, 78.4f, 21.1f, 8.8f, "UKRYJ MENU", null, () => menu.Close(Player), 22, Kind.Card);
        }

        public void Destroy()
        {
            DetachStaff();
            if (canvas != null) RestoreLook();
            canvas?.Destroy();
            DestroyLayers();
            gps?.Destroy();
        }

        // Spread the slow refreshes across frames after a simultaneous join.
        private double nextData;
        public bool RefreshDue(double now)
        {
            if (now < nextData) return false;
            nextData = now + (nextData == 0 ? .25 + (Player.Id % 13) * .02 : .5);
            return true;
        }

        private void FlushLayers()
        {
            if (unspawned.Count > 0)
            {
                long stamp = System.Diagnostics.Stopwatch.GetTimestamp();
                SpawnLayers(true);
                plugin.Admin.Sample("DK Spawn", stamp);
            }
        }

        public void Frame(float delta, bool slow)
        {
            if (!constructed) { FlushLayers(); return; }
            if (resyncPending) Resync();
            WarmNavigation();
            FlushLayers();
            Tick(delta);
            if (screen == Map && !drawerOpen && !slow) MapFrame();
            StaffFrame();
            if (slow && !drawerOpen)
            {
                long stamp = System.Diagnostics.Stopwatch.GetTimestamp();
                Refresh();
                plugin.Admin.Sample("Menu dane", stamp);
            }
        }

        private void Tick(float delta)
        {
            clock += delta;
            for (int i = tweens.Count - 1; i >= 0; i--)
            {
                var t = tweens[i];
                if (clock < t.Start) continue;
                float k = Mathf.Clamp01((clock - t.Start) / t.Length), inv = 1 - k;
                t.Apply(t.Cubic ? 1 - inv * inv * inv : 1 - inv * inv);
                if (k >= 1) tweens.Remove(t);
            }
        }

        /// <summary>Klik: uruchamia przycisk pod kursorem. False, gdy kursor jest poza przyciskami.</summary>
        internal void QueueClick() => pendingClick = constructed && !hidden;

        internal bool UpdatePointer()
        {
            bool click = pendingClick;
            pendingClick = false;
            MoveCursor(click);
            if (!click || hidden) return true;
            bool handled = Click();
            if (!hidden && canvas != null) FlushLayers();
            return handled;
        }

        private bool Click()
        {
            if (!constructed) return true;
            interactionVersion++;
            var b = Hit();
            if (b == null && drawerOpen) { ToggleDrawer(); return true; }
            // Klik w pokój na mapie stawia albo zdejmuje znacznik GPS (zamiast osobnego klawisza z ustawień serwera).
            if (b == null && screen == Map && hovered != null) { ToggleMarker(); return true; }
            b?.Run();
            return b != null;
        }

        public void Activate()
        {
            if (constructed) focus?.Run();
        }

        public void Move(int direction)
        {
            if (!constructed || active.Count == 0) return;
            var usable = active.Where(b => !b.Hidden).ToList();
            if (usable.Count == 0) return;
            int index = focus == null ? 0 : (usable.IndexOf(focus) + direction + usable.Count) % usable.Count;
            focus = usable[index];
            Paint();
        }

        /// <summary>Wstecz: z zakładki do ekranu głównego (w rundzie do pierwszej zakładki), stamtąd zamyka menu.</summary>
        public void Back(bool close = false)
        {
            pendingClick = false;
            if (!constructed) return;
            if (drawerOpen) { ToggleDrawer(); return; }
            int top = InRound ? screens[0] : Home;
            if (close || screen == top) menu.Close(Player);
            else Open(top);
        }

        /// <summary>Menu w rundzie zostaje u klienta po zamknięciu, więc ponowne otwarcie to jedna zmiana, bez wysyłania całości.</summary>
        public void Hide()
        {
            RestoreLook();
            Show(canvas, false);
            ShowLayers(false);
            tweens.Clear();
            hidden = true;
            ParkedAt = Mirror.NetworkTime.time;
        }

        public void Reveal()
        {
            hidden = false;
            Show(canvas, true);
            ShowLayers(true);
            look.Reset(); cadence = default;
            followZone = true;
            Refresh();
            if (constructed) { ShowScreen(); UpdateActive(); FadeIn(); }
        }

        private void FadeIn()
        {
            foreach (var e in new[] { bg, chrome, tabGroup })
            {
                var element = e;
                Display(element, 1);
            }
        }

        // Kolejność jak na filmiku: ukośniki rosną jeden po drugim, zjeżdżają w lewo, napis ściąga rozstrzelone litery,
        // potem tło, nagłówek, przyciski i na końcu kursor.
        private void Intro()
        {
            constructed = true;
            clock = 0;
            if (InRound || !plugin.Staff.On("intro", Player))
            {
                if (!InRound) { foreach (var s in slashes) ScaleY(s, 1); Slide(1); Word(1); Display(homeGroup, 1); }
                FadeIn();
                return;
            }
            Slide(0);
            Word(0);
            for (int i = 0; i < 3; i++)
            {
                var s = slashes[i];
                Animate(s, .15f + i * .13f, .26f, k => ScaleY(s, k), true);
            }
            Animate(slashGroup, .38f, .24f, Slide, true);
            Animate(word, .46f, .32f, Word, true);
            Animate(bg, 0f, .35f, k => Display(bg, k));
            Animate(chrome, .3f, .25f, k => Display(chrome, k));
            Animate(homeGroup, .64f, .28f, k => { Display(homeGroup, k); Shift(homeGroup, 0, 26 * (1 - k)); }, true);
            Display(cursor, 1);
        }

        private void Slide(float k) => Shift(slashGroup, slashOffset * (1 - k), 0);

        private void Word(float k)
        {
            Display(word, k);
            Shift(word, 24 * (1 - k), 0);
        }

        private void RestoreLook()
        {
            if (look.Active && Player.IsConnected && Player.Role.Type == role && Player.Role is Exiled.API.Features.Roles.FpcRole)
                Player.Rotation = Quaternion.Euler(look.OriginalPitch, look.AnchorYaw, 0);
            previousMovement = 0;
            pendingClick = false;
            look.Reset(); cadence = default;
        }

        internal void MoveCursor(bool click = false)
        {
            if (!constructed || hidden) return;
            if (Player.Role.Type != role) { role = Player.Role.Type; look.Reset(); cadence = default; }
            var fpc = Player.ReferenceHub.roleManager.CurrentRole as PlayerRoles.FirstPersonControl.IFpcRole;
            float yaw, pitch;
            if (fpc != null)
            {
                var module = fpc.FpcModule;
                if (!module.ModuleReady) return;
                yaw = module.MouseLook.CurrentHorizontal;
                pitch = -module.MouseLook.CurrentVertical;
            }
            else
            {
                var eye = Player.CameraTransform;
                if (eye == null) return;
                Vector3 f = eye.forward;
                yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
                pitch = -Mathf.Asin(Mathf.Clamp(f.y, -1, 1)) * Mathf.Rad2Deg;
            }

            var delta = look.Step(yaw, pitch, Mirror.NetworkTime.time, out bool snap);
            if (snap && fpc != null) fpc.FpcModule.ServerOverrideRotation(new Vector2(0, yaw));
            bool moved = delta != Vector2.zero;
            if (moved)
            {
                long stamp = System.Diagnostics.Stopwatch.GetTimestamp();
                if (previousMovement != 0 && stamp - previousMovement < System.Diagnostics.Stopwatch.Frequency / 5)
                    plugin.Admin.Sample("Odstep ruchu", previousMovement);
                previousMovement = stamp;
            }
            var step = new Vector2(delta.x * (1920 / SpanX), delta.y * (1080 / SpanY));
            var target = new Vector2(cursorX * 1920f, cursorY * 1080f) + cadence.Pending + step;
            bool edge = target.x <= 0 || target.y <= 0 || target.x >= 1920 || target.y >= 1080;
            var motion = cadence.Advance(step, !SmoothPointer || click || snap || edge || Time.unscaledDeltaTime > .024f || Mirror.NetworkServer.sendRate < 50);
            float x = Mathf.Clamp01(cursorX + motion.x / 1920f);
            float y = Mathf.Clamp01(cursorY + motion.y / 1080f);
            if (x != cursorX || y != cursorY)
            {
                cursorX = x;
                cursorY = y;
                PlacePointer();
            }
            else if (!click) return;
            var hit = Hit();
            if (hit != focus)
            {
                var previous = focus;
                focus = hit;
                if (previous != null) Paint(previous);
                if (hit != null) Paint(hit);
            }
            if (screen == Map && !drawerOpen) MapHover(x * 1920, y * 1080);
        }

        private void PlacePointer()
        {
            // Translate is relative to a transparent container anchored at screen centre.
            // One transform update keeps both axes together without invalidating layout.
            cursor.Transform.Translate = new Translate(
                Length.Percent(PointerCadence.Offset(cursorX)),
                Length.Percent(PointerCadence.Offset(cursorY)));
        }

        private Btn Hit()
        {
            var point = new Vector2(cursorX * 100, cursorY * 100);
            foreach (var b in active)
                if (!b.Hidden && b.Area.Contains(point)) return b;
            return null;
        }

        private void Open(int target)
        {
            if (drawerOpen) ToggleDrawer();
            if (target == screen) return;
            interactionVersion++;
            screen = target;
            option = 0;
            ShowScreen();
            UpdateActive();
            Refresh();
        }

        private Color SectionColor(int tab) => tab switch
        {
            AdminTab => AdminRed, DevTab => DevViolet, VipTab or Ranking => Gold,
            MissionTab => Hex("#69E4BD"), SkillTab => Hex("#83B7FF"), PassTab => Hex("#CEACFF"),
            Profile => Hex("#83DDFF"), Queue => Hex("#FFC18B"), _ => accent,
        };

        private void ShowScreen()
        {
            ShowGroups();
            Ink(crumb, SectionColor(screen));
            Set(crumb, screen == Home ? "MENU GŁÓWNE" : TabNames[screen]);
            if (!OverviewActive) return;
            Ink(title, White);
            Set(title, TabNames[screen]);
            bool hasOptions = Options[screen].Length > 0;
            Place(list.Box, hasOptions ? 36.8f : screen == Play ? 34.6f : 30.4f, hasOptions ? 50 : screen == Play ? 41.6f : 56.4f);
        }

        /// <summary>Sama widoczność grup, bez animacji wejścia: używana też przy ponownym wysłaniu stanu.</summary>
        private bool OverviewActive => screen is Play or Profile or MissionTab or Queue or Ranking;

        private void ShowGroups()
        {
            Show(homeGroup, screen == Home);
            Show(logo, screen == Home);
            Show(tabGroup, true);
            Show(back.Box, screen != Home);
            if (OverviewActive && content == null) BuildOverview();
            if (content != null)
            {
                Show(content, OverviewActive);
                Show(playGroup, screen == Play);
            }
            if (mapGroup != null) Show(mapGroup, screen == Map);
            if (screen == Settings && settingsGroup == null) BuildSettings();
            if (settingsGroup != null) Show(settingsGroup, screen == Settings);
            ShowStaff();
            ShowExtra();
            Shift(pathBox, screen == Home ? 190 : 310, 0);
        }

        private void SetOption(int index)
        {
            option = index;
            Paint();
            Refresh();
        }

        private void UpdateActive()
        {
            active.Clear();
            if (drawerOpen)
            {
                active.Add(menuButton);
                active.AddRange(tabs);
            }
            else if (screen == Home) { active.AddRange(homeButtons); active.Add(menuButton); }
            else
            {
                active.Add(menuButton);
                active.Add(back);
                for (int i = 0; i < options.Count; i++)
                {
                    bool used = i < Options[screen].Length;
                    Show(options[i].Box, used);
                    if (!used) continue;
                    Set(options[i].Label, Options[screen][i]);
                    active.Add(options[i]);
                }
                if (screen == Play) { active.Add(ready); active.Add(hide); }
                if (screen == Map) active.AddRange(zoneButtons.Where((_, i) => ZoneOpen(i)));
                if (screen == Settings) AddToggles();
                AddStaffButtons();
                AddExtraButtons();
            }
            focus = active.Contains(focus) ? focus : screen == Home ? homeButtons[0] : null;
            Paint();
        }

        // Stan: 0 zwykły, 1 aktualna zakładka / opcja, 2 pod kursorem. Pod kursorem przycisk zalewa się akcentem od lewej.
        private void Paint()
        {
            foreach (var b in active) Paint(b);
        }

        private void Paint(Btn b)
        {
            var ac = b.Accent.a > 0 ? b.Accent : accent;
            int state = b == focus ? 2 : b.Target == screen || (screen >= 0 && Options[screen].Length > 0 && b == options[option]) || IsShownZone(b) || IsToggleOn(b) || IsStaffOn(b) || IsExtraOn(b) ? 1 : 0;
            if (b.State == state) return;
            b.State = state;
            bool flat = b.Kind == Kind.Flat, primary = b.Kind == Kind.Primary, on = state == 2;
            Tone(b.Box, on || state == 1 ? Hover : flat ? Clear : Panel);
            Edge(b.Box, on ? (flat ? Clear : ac) : state == 1 || primary ? ac : flat ? Clear : PanelLine);
            Ink(b.Label, state == 1 || primary ? ac : flat && !on ? Muted : White);
            if (b.Sub != null) Ink(b.Sub, Muted);
            if (b.Index != null) Ink(b.Index, Muted);
            if (b.Arrow != null) Ink(b.Arrow, primary ? ac : Muted);
        }

        private void Refresh()
        {
            var profile = plugin.Profiles.Get(Player);
            var lobby = InRound ? null : LobbyMenu.Lobby().ToList();
            var elapsed = Round.ElapsedTime;
            Set(page, (InRound ? $"RUNDA {(int)elapsed.TotalMinutes:00}:{elapsed.Seconds:00}" : $"LOBBY {lobby.Count} / {Server.MaxPlayerCount}") +
                $"     {plugin.Config.MenuTitle}  /  {Array.IndexOf(screens, screen) + 2:00}");
            if (profile == null)
            {
                if (screen == Map) RefreshMap();
                return;
            }

            bool max = plugin.Levels.IsMaxLevel(profile);
            long need = max ? 0 : plugin.Levels.GetRequiredXp(profile.Level);
            float xp = max || need <= 0 ? 100 : Mathf.Clamp01((float)profile.Xp / need) * 100;
            string level = $"{(profile.Prestige > 0 ? $"P{profile.Prestige}  ·  " : "")}LVL {profile.Level}";

            Set(chipName, Player.Nickname);
            Set(chipMeta, $"{level}  ·  {profile.Coins:N0} zC");
            Set(badge, Player.Nickname.Length > 0 ? Player.Nickname.Substring(0, 1).ToUpperInvariant() : "?");
            Width(chipXp, xp);

            if (screen == Map)
            {
                RefreshMap();
                return;
            }
            if (screen == Settings)
            {
                RefreshSettings(profile);
                return;
            }
            if (IsExtra(screen))
            {
                if (screen == HudTab && hudGroup != null) RefreshHud(profile);
                else if (screen == PassTab && passGroup != null) RefreshPass(profile);
                else if (skillGroup != null) RefreshSkills(profile);
                return;
            }
            if (screen is AdminTab or DevTab or VipTab)
            {
                RefreshStaff(profile);
                return;
            }
            lobby ??= LobbyMenu.Lobby().ToList();
            short wait = Round.LobbyWaitingTime;
            bool counting = wait >= 0 && !Round.IsLobbyLocked;
            int readyCount = lobby.Count(menu.Ready.Contains);
            float countdown = menu.Progress(wait) * 100;
            string status = counting ? $"START ZA {wait} S" : Round.IsLobbyLocked ? "LOBBY ZABLOKOWANE" : "CZEKAMY NA GRACZY";
            var now = DateTime.Now;
            var midnight = now.Date.AddDays(1) - now;
            var daily = plugin.Missions.GetToday(profile, now, false);
            var weekly = plugin.Missions.GetToday(profile, now, true);
            if (screen == Home)
            {
                Set(homeStatus, $"NASTĘPNA RUNDA  ·  {status}");
                Set(homeSub, $"{lobby.Count} GRACZY ONLINE   ·   {readyCount} GOTOWYCH   ·   RESET MISJI {midnight.Hours}H {midnight.Minutes:00}M");
                Set(homeCards[0].Value, $"{profile.Xp:N0} XP");
                Width(homeCards[0].Bar, xp);
                Set(homeCards[1].Value, $"{profile.Coins:N0} zC");
                Segment(homeCards[2], daily.Count(m => m.Value.IsDone), daily.Count, null);
                Segment(homeCards[3], weekly.Count(m => m.Value.IsDone), weekly.Count, null);
                return;
            }

            string guild = plugin.Guilds.Of(profile)?.Name;
            string spec = plugin.Config.Specializations.Find(s => s.Id == profile.Specialization)?.Name ?? "Bez specjalizacji";
            Set(name, Player.Nickname);
            Set(meta, $"{(profile.Prestige > 0 ? $"P{profile.Prestige}  /  " : "")}LVL {profile.Level}   ·   {guild ?? spec}");
            Set(cards[0].Value, $"{profile.Xp:N0} XP");
            Width(cards[0].Bar, xp);
            Set(cards[1].Value, $"{profile.Coins:N0} zC");
            Set(cards[2].Value, InRound ? $"{(int)elapsed.TotalMinutes}:{elapsed.Seconds:00}" : counting ? $"{wait} s" : "--");
            Width(cards[2].Bar, InRound ? 100 : counting ? countdown : 0);
            var rows = new[]
            {
                new[] { ("Zabójstwa", profile.Kills.ToString()), ("Honor", profile.Career.Reputation.ToString()),
                    ("Kontrakty", profile.Career.Contracts.ToString()), ("Karta", profile.Career.CardNumber ?? "prywatna") },
                new[] { (InRound ? "Gracze na serwerze" : "Gracze w lobby", $"{lobby.Count} / {Server.MaxPlayerCount}"),
                    InRound ? ("Żywi gracze", lobby.Count(p => p.IsAlive).ToString()) : ("Gotowi do gry", readyCount.ToString()),
                    ("XP sezonu", $"{profile.SeasonXp:N0}"), ("Bonus powrotu", profile.ReturnRounds > 0 ? $"x2  /  {profile.ReturnRounds}" : "-") },
            };
            for (int c = 0; c < 2; c++)
                for (int i = 0; i < 4; i++)
                {
                    Set(stats[c][i].Left, rows[c][i].Item1);
                    Set(stats[c][i].Right, rows[c][i].Item2);
                }
            Segment(bars[0], daily.Count(m => m.Value.IsDone), daily.Count, "Misje dzienne");
            Segment(bars[1], weekly.Count(m => m.Value.IsDone), weekly.Count, "Misje tygodniowe");

            if (screen == Play)
            {
                Side("NASTĘPNA RUNDA", status, $"Gotowych {readyCount} / {lobby.Count}   /   kliknij GOTOWY, gdy chcesz grać");
                Width(progress, counting ? countdown : 0);
                Set(ready.Label, menu.Ready.Contains(Player) ? "ANULUJ GOTOWOŚĆ" : "GOTOWY");
                Fill(list, "LOBBY", $"{lobby.Count} / {Server.MaxPlayerCount}", lobby.Take(10).Select(p =>
                    ($"LVL {plugin.Profiles.Get(p)?.Level ?? 1}   {p.Nickname}", menu.Ready.Contains(p) ? "GOTOWY" : "")));
            }
            else if (screen == Profile)
            {
                Side("TWÓJ PROFIL", Player.Nickname.ToUpperInvariant(),
                    $"Poziom {profile.Level}{(profile.Prestige > 0 ? $"   /   Prestiż {profile.Prestige}" : "")}   /   {profile.Xp:N0} XP");
                Fill(list, "STATYSTYKI", $"{guild ?? "Bez gildii"}  /  {spec}", new[]
                {
                    ("zCoiny", $"{profile.Coins:N0}"),
                    ("Zabójstwa", profile.Kills.ToString()),
                    ("Honor", profile.Career.Reputation.ToString()),
                    ("Kontrakty", profile.Career.Contracts.ToString()),
                    ("Karta", profile.Career.CardNumber ?? "sesja prywatna"),
                    ("XP sezonu", $"{profile.SeasonXp:N0}"),
                    ("Bonus powrotu", profile.ReturnRounds > 0 ? $"x2 XP, rundy: {profile.ReturnRounds}" : "-"),
                });
            }
            else if (screen == MissionTab)
            {
                bool week = option == 1;
                var reset = week ? Features.Missions.Monday(DateTime.Now).AddDays(7) - DateTime.Now : midnight;
                string left = reset.TotalHours >= 24 ? $"{reset.Days}d {reset.Hours}h" : $"{reset.Hours}h {reset.Minutes:00}m";
                Side("MISJE", week ? "MISJE TYGODNIOWE" : "MISJE DZIENNE", $"Reset za {left}   /   nagroda wpada sama");
                Fill(list, week ? "TYGODNIOWE" : "DZIENNE", "", (week ? weekly : daily).Select(m =>
                    (m.Key.Name, m.Value.IsDone ? "UKOŃCZONA" : $"{Math.Min(m.Value.Progress, m.Key.Goal)} / {m.Key.Goal}   {m.Key.Xp} XP")));
            }
            else if (screen == Queue)
            {
                Side("KOLEJKA", $"{lobby.Count} / {Server.MaxPlayerCount} GRACZY", $"Gotowych {readyCount}   /   w menu {lobby.Count(menu.IsOpen)}");
                Fill(list, "KOLEJNOŚĆ", "", lobby.Select((p, i) => ($"#{i + 1}   LVL {plugin.Profiles.Get(p)?.Level ?? 1}   {p.Nickname}",
                    menu.Ready.Contains(p) ? "GOTOWY" : menu.IsOpen(p) ? "W MENU" : "W LOBBY")));
            }
            else if (screen == Ranking)
            {
                var type = (RankingType)option;
                var top = menu.Ranking(type);
                int place = top.FindIndex(e => e.UserId == Player.UserId);
                Side("RANKING", "TOP 10  ·  " + Options[Ranking][option],
                    place >= 0 ? $"Twoje miejsce: #{place + 1} z {top.Count}" : "Nie ma Cię jeszcze w tym rankingu");
                Fill(list, "NAJLEPSI", "odświeżane co 5 s", top.Take(10).Select((e, i) => ($"#{i + 1}   {e.Nickname}", type switch
                {
                    RankingType.Coins => $"{e.Coins:N0} zC",
                    RankingType.Kills => $"{e.Kills} zab.",
                    RankingType.Season => $"{e.SeasonXp:N0} XP",
                    _ => e.Prestige > 0 ? $"P{e.Prestige}  LVL {e.Level}" : $"LVL {e.Level}",
                })));
            }
        }

        private void Side(string head, string main, string note)
        {
            Set(caption, head);
            Set(big, main);
            Set(sub, note);
        }

        private void Segment(Stat stat, int done, int total, string label)
        {
            if (label != null) Set(stat.Label, label);
            Set(stat.Value, $"{done} / {total}");
            for (int i = 0; i < stat.Parts.Length; i++)
            {
                Show(stat.Parts[i], i < total);
                Tone(stat.Parts[i], i < done ? accent : Track);
            }
        }

        private void Fill(Rows rows, string head, string note, IEnumerable<(string Left, string Right)> items)
        {
            Set(rows.Title, head);
            Set(rows.Note, note);
            int i = 0;
            foreach (var (l, r) in items)
            {
                if (i >= rows.Items.Count) break;
                var row = rows.Items[i++];
                Show(row.Row, true);
                Set(row.Left, l);
                Set(row.Right, r);
            }
            for (; i < rows.Items.Count; i++) Show(rows.Items[i].Row, false);
        }

        // ---- budowanie ----

        private DisplayText Caption(DisplayElement box, float dash = 140f)
        {
            Row(box, Justify.Center);
            void Diamond()
            {
                var d = Fill(box.AddElement(), accent);
                d.Size.Width = 8f;
                d.Size.Height = 8f;
                Turn(d, 45);
            }
            void Dash()
            {
                var l = Fill(box.AddElement(), PanelLine);
                l.Size.Width = dash;
                l.Size.Height = 1f;
                l.Spacing.MarginLeft = 18f;
                l.Spacing.MarginRight = 18f;
            }
            Diamond();
            Dash();
            var text = Txt(box, "", 16, accent, FontType.RobotoMonoBold, 4);
            Dash();
            Diamond();
            return text;
        }

        private Stat StatCard(DisplayElement box, string label, Color color, bool segments)
        {
            Fill(box, Panel, 1, PanelLine, 6);
            box.Spacing.PaddingLeft = 22f;
            box.Spacing.PaddingRight = 22f;
            box.Spacing.PaddingTop = 14f;
            var bar = Fill(Abs(box, 0, 0, 34, 0), color == White ? Muted : color);
            bar.Size.Height = 3f;
            if (segments)
            {
                var s = Segments(box.AddElement(), 14, label);
                s.Bar = bar;
                return s;
            }
            Txt(box, label, 14, Muted, FontType.RobotoMonoMedium, 1.5f);
            var value = Txt(box, "", 34, color, FontType.RobotoBold);
            value.Spacing.MarginTop = 8f;
            return new Stat { Bar = bar, Value = value };
        }

        private Stat Segments(DisplayElement col, float size, string fixedLabel)
        {
            var head = Row(col.AddElement(), Justify.SpaceBetween);
            var stat = new Stat
            {
                Label = fixedLabel != null ? Txt(head, fixedLabel, size, Muted, FontType.RobotoMonoMedium, 1.5f) : Txt(head, "", size, White, FontType.RobotoBold),
                Value = Txt(head, "", fixedLabel != null ? 30 : 19, accent, fixedLabel != null ? FontType.RobotoBold : FontType.RobotoMonoBold, fixedLabel != null ? 0 : 2),
                Parts = new DisplayElement[8],
            };
            var strip = Row(col.AddElement());
            strip.Size.Height = 7f;
            strip.Spacing.MarginTop = fixedLabel != null ? 20f : 16f;
            for (int i = 0; i < 8; i++)
            {
                var part = stat.Parts[i] = strip.AddElement();
                part.Flex.Grow = 1f;
                part.Size.Height = Length.Percent(100);
                if (i < 7) part.Spacing.MarginRight = 6f;
            }
            return stat;
        }

        private Btn Button(DisplayElement parent, float x, float y, float w, float h, string label, string hint, Action run, float size, Kind kind, string index = null)
        {
            var b = new Btn { Area = new Rect(x, y, w, h), Box = Abs(parent, x, y, w, h), Run = run, Kind = kind, Accent = accent };
            bool large = kind is Kind.Card or Kind.Primary;
            if (kind == Kind.Flat)
            {
                Center(b.Box);
                b.Box.Border.Width = 0f;
                b.Box.Border.BottomWidth = 2f;
            }
            else
            {
                b.Box.Border.Width = kind == Kind.Primary ? 2f : 1f;
                b.Box.Border.Radius = large ? 7f : 5f;
                b.Box.Display.Overflow = Overflow.Hidden;
            }
            if (large)
            {
                b.Box.Flex.Direction = FlexDirection.Column;
                b.Box.Align.JustifyContent = Justify.FlexEnd;
                b.Box.Spacing.PaddingLeft = 26f;
                b.Box.Spacing.PaddingRight = 26f;
                b.Box.Spacing.PaddingBottom = h > 10 ? 18f : 8f;
                var stripe = Fill(Abs(b.Box, 0, 0, 0, 100), kind == Kind.Primary ? accent : Track);
                stripe.Size.Width = 5f;
                if (index != null) b.Index = Txt(Px(b.Box, 26, 20, 60, 24), index, 15, Muted, FontType.RobotoMonoBold, 2);
                var arrowBox = Row(Abs(b.Box, 0, 0, 100, 0), Justify.FlexEnd);
                arrowBox.Position.Top = 14f;
                arrowBox.Size.Height = 34f;
                arrowBox.Spacing.PaddingRight = 22f;
                b.Arrow = Txt(arrowBox, "→", 26, Muted, FontType.RobotoMonoBold);
            }
            else if (kind != Kind.Flat) Center(b.Box);
            b.Label = Txt(b.Box, label, size, White, kind is Kind.Flat or Kind.Normal ? FontType.RobotoMonoBold : FontType.RobotoBold, kind == Kind.Flat ? 1 : 0);
            if (hint != null)
            {
                b.Sub = Txt(b.Box, hint, kind == Kind.Primary ? 15 : 12, Muted, FontType.RobotoMonoMedium, 1);
                b.Sub.Spacing.MarginTop = 6f;
            }
            return b;
        }

        private Rows RowPanel(DisplayElement parent, float x, float y, float w, float h, int count)
        {
            var rows = new Rows { Box = Fill(Abs(parent, x, y, w, h), Panel, 1, PanelLine, 6) };
            rows.Box.Spacing.PaddingLeft = 26f;
            rows.Box.Spacing.PaddingRight = 26f;
            rows.Box.Spacing.PaddingTop = 20f;
            var head = Row(rows.Box.AddElement(), Justify.SpaceBetween);
            head.Spacing.PaddingBottom = 12f;
            rows.Title = Txt(head, "", 15, Muted, FontType.RobotoMonoBold, 2);
            rows.Note = Txt(head, "", 15, Muted, FontType.RobotoMonoMedium, 1);
            for (int i = 0; i < count; i++)
            {
                var row = Row(rows.Box.AddElement(), Justify.SpaceBetween);
                if (i % 2 == 0) row.Background.Color = Hex("#172A36", .35f);
                row.Spacing.PaddingLeft = row.Spacing.PaddingRight = 9f;
                row.Spacing.PaddingTop = 6f;
                row.Spacing.PaddingBottom = 6f;
                row.Border.TopWidth = 1f;
                row.Border.TopColor = Line;
                rows.Items.Add((row, Txt(row, "", 20, Soft, FontType.RobotoRegular), Txt(row, "", 19, accent, FontType.RobotoMonoBold)));
                Show(row, false);
            }
            return rows;
        }

        private static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = alpha;
            return c;
        }

        private Color Tint(float alpha) => new(accent.r, accent.g, accent.b, alpha);

        private static DisplayElement Abs(DisplayElement parent, float x, float y, float w, float h)
        {
            var e = parent.AddElement();
            e.Position.Position = Position.Absolute;
            e.Position.Left = Length.Percent(x);
            e.Position.Top = Length.Percent(y);
            e.Size.Width = Length.Percent(w);
            e.Size.Height = Length.Percent(h);
            return e;
        }

        private static DisplayElement Px(DisplayElement parent, float x, float y, float w, float h)
        {
            var e = parent.AddElement();
            e.Position.Position = Position.Absolute;
            e.Position.Left = x;
            e.Position.Top = y;
            e.Size.Width = w;
            e.Size.Height = h;
            return e;
        }

        private static DisplayElement Fill(DisplayElement e, Color color, float border = 0, Color borderColor = default, float radius = 0)
        {
            e.Background.Color = color;
            if (border > 0)
            {
                e.Border.Width = border;
                e.Border.Color = borderColor;
            }
            if (radius > 0) e.Border.Radius = radius;
            return e;
        }

        private static DisplayElement Row(DisplayElement e, Justify justify = Justify.FlexStart)
        {
            e.Flex.Direction = FlexDirection.Row;
            e.Align.AlignItems = Align.Center;
            e.Align.JustifyContent = justify;
            return e;
        }

        private static DisplayElement Center(DisplayElement e)
        {
            e.Flex.Direction = FlexDirection.Column;
            e.Align.AlignItems = Align.Center;
            e.Align.JustifyContent = Justify.Center;
            return e;
        }

        private static DisplayElement Turn(DisplayElement e, float degrees)
        {
            e.Transform.Rotate = new UiRotate(Angle.Degrees(degrees));
            return e;
        }

        private static void Rule(DisplayElement parent, float x, float y, float w)
        {
            var rule = Fill(Abs(parent, x, y, w, 0), Line);
            rule.Size.Height = 1f;
        }

        private static DisplayText Txt(DisplayElement parent, string text, float size, Color color, FontType font, float spacing = 0)
        {
            var t = parent.AddText(zCore.Display.PlainText.Clean(text));
            t.Text.Font = font;
            t.Text.FontSize = size;
            t.Text.Color = color;
            if (spacing != 0) t.Text.LetterSpacing = spacing;
            return t;
        }

        // ---- zmiany z pamięcią poprzedniej wartości ----

        private void Animate(object key, float start, float length, Action<float> apply, bool cubic = false)
        {
            tweens.RemoveAll(t => t.Key == key);
            tweens.Add(new Tween { Key = key, Start = start, Length = length, Apply = apply, Cubic = cubic });
        }

        private void Set(DisplayText t, string value)
        {
            if (texts.TryGetValue(t, out var old) && old == value) return;
            texts[t] = value;
            t.Content = zCore.Display.PlainText.Clean(value);
        }

        private bool Changed((object, string) key, float value)
        {
            if (numbers.TryGetValue(key, out var old) && old == value) return false;
            numbers[key] = value;
            return true;
        }

        private void Show(DisplayElement e, bool visible)
        {
            if (Changed((e, "show"), visible ? 1 : 0)) e.Display.Display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Display<T>(Element<T> e, float opacity) where T : VisualElement, new()
        {
            opacity = Mathf.Round(opacity * 50) / 50;
            if (Changed((e, "o"), opacity)) e.Display.Opacity = opacity;
        }

        private void Width(DisplayElement e, float percent)
        {
            percent = Mathf.Round(percent * 2) / 2;
            if (Changed((e, "w"), percent)) e.Size.Width = Length.Percent(percent);
        }

        private void Place(DisplayElement e, float top, float height)
        {
            if (Changed((e, "top"), top)) e.Position.Top = Length.Percent(top);
            if (Changed((e, "h"), height)) e.Size.Height = Length.Percent(height);
        }

        private void Shift<T>(Element<T> e, float x, float y) where T : VisualElement, new()
        {
            x = Mathf.Round(x);
            y = Mathf.Round(y);
            if (Changed((e, "tx"), x) | Changed((e, "ty"), y)) e.Transform.Translate = new Translate(x, y);
        }

        private void ScaleY(DisplayElement e, float y)
        {
            y = Mathf.Round(y * 50) / 50;
            if (Changed((e, "sy"), y)) e.Transform.Scale = new UiScale(new Vector3(1, y, 1));
        }

        private void Spacing(DisplayText t, float px)
        {
            px = Mathf.Round(px);
            if (Changed((t, "ls"), px)) t.Text.LetterSpacing = px;
        }

        private void Tone(DisplayElement e, Color color)
        {
            if (colors.TryGetValue(e, out var old) && old == color) return;
            colors[e] = color;
            e.Background.Color = color;
        }

        private void Edge(DisplayElement e, Color color)
        {
            if (colors.TryGetValue((e, "edge"), out var old) && old == color) return;
            colors[(e, "edge")] = color;
            e.Border.Color = color;
        }

        private void Ink(DisplayText t, Color color)
        {
            if (colors.TryGetValue(t, out var old) && old == color) return;
            colors[t] = color;
            t.Text.Color = color;
        }
    }
}

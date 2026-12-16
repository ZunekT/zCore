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

namespace zCore.Features
{
    /// <summary>
    /// Canvas DisplayKit jednego gracza. Wszystko powstaje raz, przed wysłaniem do klienta; później zmieniają się tylko
    /// teksty, kolory i przezroczystość. Każda wartość jest porównywana z poprzednią, bo DisplayKit wysyła każde przypisanie.
    /// Przyciski mają pozycje w procentach ekranu, więc kursor sterowany kamerą trafia w nie prostym porównaniem prostokątów.
    /// </summary>
    internal sealed class MenuView
    {
        public const float SpanX = 50f, SpanY = 30f;
        private const int Home = -1, Play = 0, Profile = 1, MissionTab = 2, Queue = 3, Ranking = 4;
        private static readonly string[] TabNames = { "GRAJ", "PROFIL", "MISJE", "KOLEJKA", "RANKING" };
        private static readonly string[] TabHints = { "Lobby i start rundy", "Poziom, zCoiny, statystyki", "Dzienne i tygodniowe",
            "Kto czeka na rundę", "Najlepsi na serwerze" };
        private static readonly string[][] Options =
        {
            Array.Empty<string>(), Array.Empty<string>(), new[] { "DZIENNE", "TYGODNIOWE" }, Array.Empty<string>(),
            new[] { "POZIOM", "ZCOINY", "ZABÓJSTWA", "SEZON" }
        };

        private static readonly Color Backdrop = new(.035f, .04f, .05f, .985f), Panel = new(.075f, .085f, .1f, .96f),
            Line = new(1, 1, 1, .1f), Muted = new(.6f, .64f, .7f), Dark = new(.04f, .045f, .05f), Clear = new(0, 0, 0, 0);

        private sealed class Btn
        {
            public Rect Area;
            public DisplayElement Box;
            public DisplayText Label, Sub;
            public Action Run;
            public bool Flat;
            public bool? Lit;
        }

        private sealed class Rows
        {
            public DisplayElement Box;
            public DisplayText Title, Note;
            public readonly List<(DisplayElement Row, DisplayText Left, DisplayText Right)> Items = new();
        }

        private sealed class Tween
        {
            public DisplayElement Target;
            public float From, To, Start, Length;
        }

        private readonly Plugin plugin;
        private readonly LobbyMenu menu;
        public readonly Player Player;
        private readonly DisplayCanvas canvas;
        private readonly Color accent, glow;

        private readonly Dictionary<object, string> texts = new();
        private readonly Dictionary<object, Color> colors = new();
        private readonly Dictionary<object, float> numbers = new();
        private readonly List<Tween> tweens = new();

        private readonly DisplayElement logo, chrome, homeGroup, tabGroup, playGroup, detailGroup, cursor, brand;
        private readonly DisplayText title, cardName, cardXp, cardStats, online, countdownTop, countdownBig, cardCaption, cardSub,
            detailPath, detailTitle, detailText, detailTags, heading;
        private readonly DisplayElement cardFill, countdownFill, countdownBox;
        private readonly Rows missionRows, lobbyRows, listRows;
        private readonly Btn back, ready, hide;
        private readonly Btn[] homeButtons = new Btn[5], tabs = new Btn[5], options = new Btn[4];
        private readonly List<Btn> active = new();

        private int screen = Home, option;
        private Btn focus;
        private bool constructed;
        private float clock, centerYaw = float.NaN, centerPitch, cursorX = .5f, cursorY = .5f;
        public byte Buttons;
        private PlayerRoles.RoleTypeId role;

        public MenuView(Plugin plugin, LobbyMenu menu, Player player)
        {
            this.plugin = plugin;
            this.menu = menu;
            Player = player;
            accent = ColorUtility.TryParseHtmlString(PlayerSettings.Accent(player), out var c) ? c : new Color(.4f, .89f, .76f);
            glow = new Color(accent.r, accent.g, accent.b, .35f);

            canvas = DisplayCanvas.Create();
            canvas.SortOrder = 500;
            canvas.Flex.Grow = 1f;
            canvas.Background.Color = Backdrop;
            canvas.Text.Color = Color.white;
            canvas.Text.Font = FontType.RobotoRegular;
            var root = Abs(canvas, 0, 0, 100, 100);

            // Ukośne smugi w tle, jak na ekranie głównym z nagrania.
            for (int i = 0; i < 4; i++)
            {
                var streak = Abs(root, 18 + i * 17, -20, .18f, 140);
                streak.Background.Color = new Color(accent.r, accent.g, accent.b, .16f - i * .03f);
                streak.Transform.Rotate = new UnityEngine.UIElements.Rotate(UnityEngine.UIElements.Angle.Degrees(24f));
            }

            homeGroup = Abs(root, 0, 0, 100, 100);
            logo = Abs(root, 0, 24, 100, 18);
            logo.Flex.Direction = FlexDirection.Row;
            logo.Align.JustifyContent = Justify.Center;
            logo.Align.AlignItems = Align.Center;
            Txt(logo, "///", 120, accent, FontType.RobotoBold).Spacing.MarginRight = 14f;
            Txt(logo, plugin.Config.MenuTitle, 120, Color.white, FontType.RobotoBold);
            Display(logo, 0);
            Display(homeGroup, 0);

            chrome = Abs(root, 0, 0, 100, 100);
            Display(chrome, 0);
            var subtitle = Center(Abs(homeGroup, 0, 44.5f, 100, 3));
            Txt(subtitle, "WYBIERZ, CO CHCESZ ZROBIĆ", 15, Color.white, FontType.RobotoBold).Text.LetterSpacing = 2f;
            online = Txt(Center(Abs(homeGroup, 0, 48, 100, 3)), "", 13, accent, FontType.RobotoMedium);
            for (int i = 0; i < 5; i++)
            {
                int tab = i;
                homeButtons[i] = Button(homeGroup, 12.6f + i * 15.2f, 72, 14, 9, TabNames[i], TabHints[i], () => Open(tab), 22);
            }

            tabGroup = Abs(root, 0, 0, 100, 100);
            back = Button(tabGroup, 1.2f, 3, 2.4f, 4.6f, "<", null, () => Back(), 22);
            for (int i = 0; i < 5; i++)
            {
                int tab = i;
                tabs[i] = Button(tabGroup, 30 + i * 8.2f, 3.4f, 7.6f, 3.6f, TabNames[i], null, () => Open(tab), 14, true);
            }

            brand = Abs(chrome, 1.5f, 2.4f, 25, 7);
            brand.Flex.Direction = FlexDirection.Column;
            Txt(brand, plugin.Config.MenuTitle.ToUpperInvariant(), 13, accent, FontType.RobotoBold).Text.LetterSpacing = 2f;
            title = Txt(brand, "MENU GŁÓWNE", 32, Color.white, FontType.RobotoBold);
            var underline = brand.AddElement();
            underline.Size.Width = 96f;
            underline.Size.Height = 2f;
            underline.Background.Color = accent;

            var card = Abs(chrome, 74, 2.4f, 24.5f, 9.2f);
            Frame(card);
            card.Spacing.PaddingLeft = 14f;
            card.Spacing.PaddingRight = 14f;
            card.Spacing.PaddingTop = 8f;
            cardName = Txt(card, "", 17, Color.white, FontType.RobotoBold);
            cardXp = Txt(card, "", 12, Muted, FontType.RobotoMedium);
            var bar = card.AddElement();
            bar.Size.Height = 3f;
            bar.Spacing.MarginTop = 5f;
            bar.Spacing.MarginBottom = 5f;
            bar.Background.Color = Line;
            cardFill = bar.AddElement();
            cardFill.Size.Height = Length.Percent(100f);
            cardFill.Background.Color = accent;
            cardStats = Txt(card, "", 12, Color.white, FontType.RobotoMedium);

            var footer = Abs(chrome, 1.5f, 95.6f, 97, 3);
            footer.Flex.Direction = FlexDirection.Row;
            footer.Align.AlignItems = Align.Center;
            foreach (var (key, label) in new[] { ("MYSZ", "Kursor"), ("LPM", "Wybierz"), ("PPM", "Wstecz"), ("STRZAŁKI", "Nawigacja") })
            {
                var chip = footer.AddElement();
                chip.Background.Color = new Color(1, 1, 1, .08f);
                chip.Border.Width = 1f;
                chip.Border.Color = Line;
                chip.Spacing.PaddingLeft = 8f;
                chip.Spacing.PaddingRight = 8f;
                chip.Spacing.PaddingTop = 2f;
                chip.Spacing.PaddingBottom = 2f;
                Txt(chip, key, 11, Color.white, FontType.RobotoBold);
                Txt(footer, label, 13, Muted, FontType.RobotoMedium).Spacing.MarginLeft = 8f;
                footer.AddElement().Size.Width = 22f;
            }

            playGroup = Abs(root, 0, 0, 100, 100);
            countdownBox = Abs(playGroup, 38, .6f, 24, 2.4f);
            countdownBox.Align.AlignItems = Align.Center;
            countdownTop = Txt(countdownBox, "", 12, Color.white, FontType.RobotoBold);
            var topBar = countdownBox.AddElement();
            topBar.Size.Width = Length.Percent(100f);
            topBar.Size.Height = 2f;
            topBar.Spacing.MarginTop = 3f;
            topBar.Background.Color = Line;
            countdownFill = topBar.AddElement();
            countdownFill.Size.Height = Length.Percent(100f);
            countdownFill.Background.Color = accent;
            missionRows = RowPanel(playGroup, 1.5f, 12, 22, 33, 6, 12);
            lobbyRows = RowPanel(playGroup, 76, 12, 22.5f, 50, 14, 12);
            var match = Abs(playGroup, 1.5f, 74, 26, 11);
            Frame(match);
            match.Border.LeftWidth = 3f;
            match.Border.LeftColor = accent;
            match.Spacing.PaddingLeft = 14f;
            match.Spacing.PaddingTop = 10f;
            cardCaption = Txt(match, "", 11, accent, FontType.RobotoBold);
            Txt(match, plugin.Config.MenuTitle.ToUpperInvariant(), 28, Color.white, FontType.RobotoBold);
            cardSub = Txt(match, "", 12, Muted, FontType.RobotoMedium);
            var big = Abs(match, 70, 0, 30, 100);
            big.Border.LeftWidth = 1f;
            big.Border.LeftColor = Line;
            Center(big);
            countdownBig = Txt(big, "", 46, Color.white, FontType.RobotoBold);
            ready = Button(playGroup, 1.5f, 87, 12.6f, 4.8f, "GOTOWY", null, () => menu.ToggleReady(Player), 16);
            hide = Button(playGroup, 76, 87, 22.5f, 4.4f, "UKRYJ MENU", null, () => menu.Close(Player), 14);

            detailGroup = Abs(root, 0, 0, 100, 100);
            heading = Txt(Abs(detailGroup, 1.5f, 13, 30, 4), "", 26, Color.white, FontType.RobotoBold);
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                options[i] = Button(detailGroup, 1.5f, 18 + i * 5.4f, 15, 4.6f, "", null, () => SetOption(index), 15);
            }
            var detail = Abs(detailGroup, 40, 12, 58.5f, 26);
            detail.Align.AlignItems = Align.FlexEnd;
            detailPath = Txt(detail, "", 12, Muted, FontType.RobotoBold);
            detailTitle = Txt(detail, "", 48, Color.white, FontType.RobotoBold);
            var rule = detail.AddElement();
            rule.Size.Width = Length.Percent(100f);
            rule.Size.Height = 1f;
            rule.Spacing.MarginTop = 6f;
            rule.Spacing.MarginBottom = 8f;
            rule.Background.Color = Line;
            detailText = Txt(detail, "", 15, Color.white, FontType.RobotoRegular);
            detailText.Text.Align = TextAnchor.UpperRight;
            detailTags = Txt(detail, "", 13, accent, FontType.RobotoBold);
            detailTags.Spacing.MarginTop = 8f;
            listRows = RowPanel(detailGroup, 40, 40, 58.5f, 52, 14, 15);

            // Kursor: warstwa na cały ekran, przesuwana transformacją, więc klient nie przelicza układu przy każdym ruchu.
            cursor = Abs(root, 0, 0, 100, 100);
            var mark = cursor.AddElement();
            mark.Position.Position = Position.Absolute;
            mark.Position.Left = -14f;
            mark.Position.Top = -17f;
            mark.Size.Width = 28f;
            mark.Size.Height = 28f;
            Center(mark);
            var plus = Txt(mark, "+", 30, Color.white, FontType.RobotoLight);
            plus.Text.TextShadow = new TextShadow { color = Color.black, offset = new Vector2(1, 1), blurRadius = 2f };
            Display(cursor, 0);
            cursor.Transform.Translate = new Translate(Length.Percent(50), Length.Percent(50));

            Show(tabGroup, false);
            Show(playGroup, false);
            Show(detailGroup, false);
            UpdateActive();
            Refresh();

            canvas.OnPlayerCanvasConstructed += _ =>
            {
                constructed = true;
                clock = 0;
                Fade(logo, 0, 1, 0, .55f);
                Fade(chrome, 0, 1, .35f, .5f);
                Fade(homeGroup, 0, 1, .35f, .5f);
                Fade(cursor, 0, 1, .6f, .3f);
            };
            canvas.Spawn(player.ReferenceHub);
        }

        public void Destroy() => canvas.Destroy();

        /// <summary>Wywoływane co klatkę serwera. Dane z profilu odświeża tylko, gdy <paramref name="slow"/>.</summary>
        public void Frame(float delta, bool slow)
        {
            if (!constructed) return;
            clock += delta;
            for (int i = tweens.Count - 1; i >= 0; i--)
            {
                var t = tweens[i];
                float k = Mathf.Clamp01((clock - t.Start) / t.Length);
                Display(t.Target, Mathf.Lerp(t.From, t.To, 1 - (1 - k) * (1 - k)));
                if (k >= 1) tweens.RemoveAt(i);
            }
            MoveCursor();
            if (slow) Refresh();
        }

        public void Click()
        {
            if (constructed) Hit()?.Run();
        }

        public void Activate()
        {
            if (constructed) focus?.Run();
        }

        public void Move(int direction)
        {
            if (!constructed || active.Count == 0) return;
            int index = focus == null ? 0 : (active.IndexOf(focus) + direction + active.Count) % active.Count;
            focus = active[index];
            Paint();
        }

        public void Back()
        {
            if (!constructed) return;
            if (screen == Home) menu.Close(Player);
            else Open(Home);
        }

        private void MoveCursor()
        {
            var eye = Player.CameraTransform;
            if (eye == null) return;
            // Po zmianie roli kamera jest gdzie indziej, więc środek ekranu ustawia się na nowo.
            if (Player.Role.Type != role) { role = Player.Role.Type; centerYaw = float.NaN; }
            Vector3 f = eye.forward;
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, pitch = -Mathf.Asin(Mathf.Clamp(f.y, -1, 1)) * Mathf.Rad2Deg;
            if (float.IsNaN(centerYaw)) { centerYaw = yaw; centerPitch = pitch; }
            float x = LobbyMenu.CursorAxis(ref centerYaw, yaw, SpanX), y = LobbyMenu.CursorAxis(ref centerPitch, pitch, SpanY);
            if (Mathf.Abs(x - cursorX) < .0006f && Mathf.Abs(y - cursorY) < .0006f) return;
            cursorX = x;
            cursorY = y;
            cursor.Transform.Translate = new Translate(Length.Percent(x * 100), Length.Percent(y * 100));
            var hit = Hit();
            if (hit != null && hit != focus) { focus = hit; Paint(); }
        }

        private Btn Hit()
        {
            var point = new Vector2(cursorX * 100, cursorY * 100);
            foreach (var b in active)
                if (b.Area.Contains(point)) return b;
            return null;
        }

        private void Open(int target)
        {
            if (target == screen) return;
            screen = target;
            option = 0;
            Show(homeGroup, screen == Home);
            Show(logo, screen == Home);
            Show(tabGroup, screen != Home);
            Show(playGroup, screen == Play);
            Show(detailGroup, screen > Play);
            Set(title, screen == Home ? "MENU GŁÓWNE" : TabNames[screen]);
            Left(brand, screen == Home ? 1.5f : 4.4f);
            Fade(screen == Home ? homeGroup : screen == Play ? playGroup : detailGroup, 0, 1, clock, .18f);
            if (screen == Home) Fade(logo, 0, 1, clock, .18f);
            UpdateActive();
            Refresh();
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
            if (screen == Home) active.AddRange(homeButtons);
            else
            {
                active.Add(back);
                active.AddRange(tabs);
                if (screen == Play) { active.Add(ready); active.Add(hide); }
                for (int i = 0; i < options.Length; i++)
                {
                    bool used = screen > Play && i < Options[screen].Length;
                    Show(options[i].Box, used);
                    if (!used) continue;
                    Set(options[i].Label, Options[screen][i]);
                    active.Add(options[i]);
                }
            }
            focus = active.Contains(focus) ? focus : screen == Home ? homeButtons[0] : null;
            Paint();
        }

        private void Paint()
        {
            foreach (var b in active)
            {
                bool selected = b == focus || (screen >= 0 && (b == tabs[screen] || (screen > Play && b == options[option])));
                if (b.Lit == selected) continue;
                b.Lit = selected;
                b.Box.Background.Color = selected ? accent : b.Flat ? Clear : Panel;
                b.Box.Border.Color = selected ? glow : b.Flat ? Clear : Line;
                b.Label.Text.Color = selected ? Dark : Color.white;
                if (b.Sub != null) b.Sub.Text.Color = selected ? Dark : Muted;
            }
        }

        private void Refresh()
        {
            var profile = plugin.Profiles.Get(Player);
            var lobby = LobbyMenu.Lobby().ToList();
            short wait = Round.LobbyWaitingTime;
            bool counting = wait >= 0 && !Round.IsLobbyLocked;
            int readyCount = lobby.Count(menu.Ready.Contains);

            if (profile != null)
            {
                bool max = plugin.Levels.IsMaxLevel(profile);
                long need = max ? 0 : plugin.Levels.GetRequiredXp(profile.Level);
                Set(cardName, $"LVL {profile.Level}   {Player.Nickname}");
                Set(cardXp, max ? "MAKSYMALNY POZIOM" : $"{Math.Max(0, need - profile.Xp):N0} XP DO LVL {profile.Level + 1}");
                Width(cardFill, max || need <= 0 ? 100 : Mathf.Clamp01((float)profile.Xp / need) * 100);
                Set(cardStats, $"{profile.Coins:N0} zC     ZABÓJSTWA {profile.Kills}     PRESTIŻ {profile.Prestige}");
            }

            if (screen == Home)
                Set(online, $"{lobby.Count} {(lobby.Count == 1 ? "GRACZ" : "GRACZY")} ONLINE   |   " +
                    (counting ? $"RUNDA ZA {wait} S" : "CZEKAMY NA GRACZY"));
            else if (screen == Play) RefreshPlay(profile, lobby, wait, counting, readyCount);
            else RefreshDetail(profile, lobby, readyCount);
        }

        private void RefreshPlay(PlayerProfile profile, List<Player> lobby, short wait, bool counting, int readyCount)
        {
            Show(countdownBox, counting);
            Set(countdownTop, $"RUNDA ZACZNIE SIĘ ZA {wait}");
            Width(countdownFill, menu.Progress(wait) * 100);
            Set(cardCaption, counting ? "RUNDA ZARAZ SIĘ ZACZNIE..." : Round.IsLobbyLocked ? "LOBBY ZABLOKOWANE" : "CZEKAMY NA GRACZY");
            Set(cardSub, $"Gotowych: {readyCount} / {lobby.Count}");
            Set(countdownBig, counting ? wait.ToString("00") : "--");
            Set(ready.Label, menu.Ready.Contains(Player) ? "ANULUJ GOTOWOŚĆ" : "GOTOWY");

            var left = DateTime.Today.AddDays(1) - DateTime.Now;
            Fill(missionRows, "MISJE DNIA", $"RESET {left.Hours}H {left.Minutes:00}M", Missions(profile, false));
            Fill(lobbyRows, "LOBBY", $"{lobby.Count} / {Server.MaxPlayerCount}", lobby.Select(p =>
                ($"LVL {plugin.Profiles.Get(p)?.Level ?? 1}   {p.Nickname}", menu.Ready.Contains(p) ? "GOTOWY" : "")));
        }

        private void RefreshDetail(PlayerProfile profile, List<Player> lobby, int readyCount)
        {
            string path = $"{plugin.Config.MenuTitle.ToUpperInvariant()}  /  {TabNames[screen]}";
            if (screen == Profile && profile != null)
            {
                Set(heading, "Profil");
                Detail(path, Player.Nickname,
                    $"Poziom {profile.Level}{(profile.Prestige > 0 ? $"  •  Prestiż {profile.Prestige}" : "")}  •  {profile.Xp:N0} XP",
                    $"{plugin.Guilds.Of(profile)?.Name ?? "Bez gildii"}   /   " +
                    (plugin.Config.Specializations.Find(s => s.Id == profile.Specialization)?.Name ?? "Bez specjalizacji"));
                Fill(listRows, "STATYSTYKI", "", new[]
                {
                    ("zCoiny", $"{profile.Coins:N0}"),
                    ("Zabójstwa", profile.Kills.ToString()),
                    ("Honor", profile.Career.Reputation.ToString()),
                    ("Kontrakty", profile.Career.Contracts.ToString()),
                    ("Karta", profile.Career.CardNumber ?? "sesja prywatna"),
                    ("Bonus powrotu", profile.ReturnRounds > 0 ? $"x2 XP, rundy: {profile.ReturnRounds}" : "-"),
                });
            }
            else if (screen == MissionTab)
            {
                bool weekly = option == 1;
                var reset = weekly ? Features.Missions.Monday(DateTime.Now).AddDays(7) - DateTime.Now : DateTime.Today.AddDays(1) - DateTime.Now;
                Set(heading, "Misje");
                Detail(path, weekly ? "Misje tygodniowe" : "Misje dzienne",
                    "Nagroda wpada sama, gdy dobijesz do celu.", $"Reset za {(int)reset.TotalHours}h {reset.Minutes:00}m");
                Fill(listRows, weekly ? "TYGODNIOWE" : "DZIENNE", "", Missions(profile, weekly));
            }
            else if (screen == Queue)
            {
                Set(heading, "Kolejka");
                Detail(path, "Kolejka", "Gracze, którzy czekają na start rundy.",
                    $"{lobby.Count} / {Server.MaxPlayerCount}   /   gotowych {readyCount}");
                Fill(listRows, "KOLEJNOŚĆ", "", lobby.Select((p, i) => ($"#{i + 1}   LVL {plugin.Profiles.Get(p)?.Level ?? 1}   {p.Nickname}",
                    menu.Ready.Contains(p) ? "GOTOWY" : menu.IsOpen(p) ? "W MENU" : "W LOBBY")));
            }
            else if (screen == Ranking)
            {
                var type = (RankingType)option;
                var top = menu.Ranking(type);
                int place = top.FindIndex(e => e.UserId == Player.UserId);
                Set(heading, "Ranking");
                Detail(path, "Top 10  •  " + Options[Ranking][option].ToLowerInvariant(),
                    place >= 0 ? $"Twoje miejsce: #{place + 1} z {top.Count}" : "Nie ma Cię jeszcze w tym rankingu.", "Odświeżane co kilka sekund");
                Fill(listRows, "NAJLEPSI", "", top.Take(10).Select((e, i) => ($"#{i + 1}   {e.Nickname}", type switch
                {
                    RankingType.Coins => $"{e.Coins:N0} zC",
                    RankingType.Kills => $"{e.Kills} zab.",
                    RankingType.Season => $"{e.SeasonXp:N0} XP",
                    _ => e.Prestige > 0 ? $"P{e.Prestige}  LVL {e.Level}" : $"LVL {e.Level}",
                })));
            }
        }

        private IEnumerable<(string, string)> Missions(PlayerProfile profile, bool weekly) =>
            profile == null ? Enumerable.Empty<(string, string)>() : plugin.Missions.GetToday(profile, DateTime.Now, weekly).Select(m =>
                (m.Key.Name, m.Value.IsDone ? "UKOŃCZONA" : $"{Math.Min(m.Value.Progress, m.Key.Goal)} / {m.Key.Goal}   {m.Key.Xp} XP"));

        private void Detail(string path, string head, string text, string tags)
        {
            Set(detailPath, path);
            Set(detailTitle, head);
            Set(detailText, text);
            Set(detailTags, tags);
        }

        private void Fill(Rows rows, string head, string note, IEnumerable<(string Left, string Right)> items)
        {
            Set(rows.Title, head);
            Set(rows.Note, note);
            int i = 0;
            foreach (var (left, right) in items)
            {
                if (i >= rows.Items.Count) break;
                var row = rows.Items[i++];
                Show(row.Row, true);
                Set(row.Left, left);
                Set(row.Right, right);
            }
            for (; i < rows.Items.Count; i++) Show(rows.Items[i].Row, false);
        }

        private Rows RowPanel(DisplayElement parent, float x, float y, float w, float h, int count, float size)
        {
            var rows = new Rows { Box = Abs(parent, x, y, w, h) };
            Frame(rows.Box);
            rows.Box.Spacing.PaddingLeft = 14f;
            rows.Box.Spacing.PaddingRight = 14f;
            rows.Box.Spacing.PaddingTop = 10f;
            var head = rows.Box.AddElement();
            head.Flex.Direction = FlexDirection.Row;
            head.Align.JustifyContent = Justify.SpaceBetween;
            head.Spacing.PaddingBottom = 6f;
            rows.Title = Txt(head, "", 12, Color.white, FontType.RobotoBold);
            rows.Note = Txt(head, "", 12, Muted, FontType.RobotoBold);
            for (int i = 0; i < count; i++)
            {
                var row = rows.Box.AddElement();
                row.Flex.Direction = FlexDirection.Row;
                row.Align.JustifyContent = Justify.SpaceBetween;
                row.Spacing.PaddingTop = 6f;
                row.Spacing.PaddingBottom = 6f;
                row.Border.TopWidth = 1f;
                row.Border.TopColor = Line;
                rows.Items.Add((row, Txt(row, "", size, Color.white, FontType.RobotoMedium), Txt(row, "", size, accent, FontType.RobotoBold)));
                Show(row, false);
            }
            return rows;
        }

        private Btn Button(DisplayElement parent, float x, float y, float w, float h, string label, string sub, Action run, float size, bool flat = false)
        {
            var b = new Btn { Area = new Rect(x, y, w, h), Box = Abs(parent, x, y, w, h), Run = run, Flat = flat };
            Center(b.Box);
            b.Box.Border.Width = flat ? 0f : 1f;
            b.Box.Background.Color = flat ? Clear : Panel;
            b.Box.Border.Color = flat ? Clear : Line;
            b.Label = Txt(b.Box, label, size, Color.white, FontType.RobotoBold);
            if (sub != null) b.Sub = Txt(b.Box, sub, 12, Muted, FontType.RobotoMedium);
            b.Lit = false;
            return b;
        }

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

        private static DisplayElement Center(DisplayElement e)
        {
            e.Flex.Direction = FlexDirection.Column;
            e.Align.AlignItems = Align.Center;
            e.Align.JustifyContent = Justify.Center;
            return e;
        }

        private static void Frame(DisplayElement e)
        {
            e.Background.Color = Panel;
            e.Border.Width = 1f;
            e.Border.Color = Line;
            e.Flex.Direction = FlexDirection.Column;
        }

        private static DisplayText Txt(DisplayElement parent, string text, float size, Color color, FontType font)
        {
            var t = parent.AddText(text);
            t.Text.Font = font;
            t.Text.FontSize = size;
            t.Text.Color = color;
            return t;
        }

        private void Set(DisplayText t, string value)
        {
            if (texts.TryGetValue(t, out var old) && old == value) return;
            texts[t] = value;
            t.Content = value;
        }

        private void Show(DisplayElement e, bool visible)
        {
            float value = visible ? 1 : 0;
            if (numbers.TryGetValue((e, "show"), out var old) && old == value) return;
            numbers[(e, "show")] = value;
            e.Display.Display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Display(DisplayElement e, float opacity)
        {
            opacity = Mathf.Round(opacity * 50) / 50;
            if (numbers.TryGetValue(e, out var old) && old == opacity) return;
            numbers[e] = opacity;
            e.Display.Opacity = opacity;
        }

        private void Width(DisplayElement e, float percent)
        {
            percent = Mathf.Round(percent * 2) / 2;
            if (numbers.TryGetValue((e, "w"), out var old) && old == percent) return;
            numbers[(e, "w")] = percent;
            e.Size.Width = Length.Percent(percent);
        }

        private void Left(DisplayElement e, float percent)
        {
            if (numbers.TryGetValue((e, "x"), out var old) && old == percent) return;
            numbers[(e, "x")] = percent;
            e.Position.Left = Length.Percent(percent);
        }

        private void Fade(DisplayElement e, float from, float to, float start, float length)
        {
            tweens.RemoveAll(t => t.Target == e);
            tweens.Add(new Tween { Target = e, From = from, To = to, Start = start, Length = length });
        }
    }
}

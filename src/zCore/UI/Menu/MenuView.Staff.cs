using System;
using System.Collections.Generic;
using System.Linq;
using DisplayKit.Elements;
using DisplayKit.Enums;
using PlayerRoles;
using UnityEngine;
using UnityEngine.UIElements;
using zCore.Data;
using zCore.Staff;
using Player = Exiled.API.Features.Player;
using Round = Exiled.API.Features.Round;

namespace zCore.Features
{
    /// <summary>
    /// Zakładki ADMIN, DEV i VIP. Ten sam układ co reszta menu (podpis z rombami, karty, przyciski z zalewaniem), ale każdy panel
    /// ma własny akcent. ADMIN i DEV są za ekranem blokady z „FaceID”: uprawnienia czyta serwer raz, przy logowaniu, a panel rysuje
    /// tylko dozwolone przyciski. Akcje nieodwracalne wymagają drugiego kliknięcia w 3 s.
    /// </summary>
    internal sealed partial class MenuView
    {
        private static readonly Color AdminRed = Hex("#FF5468"), DevViolet = Hex("#9D7BFF"), VipGold = Hex("#F2B84B"), Ok = Hex("#5BE49B"),
            Danger = Hex("#FF4D5E"), IslandBg = Hex("#020405", .97f);

        private sealed class View
        {
            public string Name, Node;
            public DisplayElement Group;
            public Btn Tab;
            public readonly List<Btn> Buttons = new();
            public Action Refresh, Build;
        }

        private sealed class StaffPanel
        {
            public int Tab;
            public Color Accent;
            public DisplayElement Group;
            public readonly List<View> Views = new();
            public int Current;
            public View View => Views[Current];
        }

        private readonly Dictionary<int, StaffPanel> panels = new();
        private readonly Dictionary<Btn, string> needs = new();
        private readonly HashSet<Btn> dataHidden = new();
        private readonly HashSet<Btn> lit = new();
        private Access session;
        private string confirmKey;
        private float confirmUntil;
        private Btn confirmButton;
        private string confirmLabel;

        // blokada i Dynamic Island
        private DisplayElement lockGroup, faceBox, scanLine, islandRow, island, checkMark;
        private readonly DisplayElement[] corners = new DisplayElement[4];
        private DisplayText lockClock, lockTitle, lockHint, islandText;
        private Btn faceButton;
        private bool scanning;

        // ADMIN
        private Player selected;
        private int sortMode, filterMode, listPage, gridMode, itemCategory, reasonIndex, roleInPlace = 1;
        private readonly List<Btn> staffRows = new(), grid = new();
        private DisplayText cardName, cardId, cardMeta, cardFlags;
        private Rows historyRows, statRows;
        private Btn sortButton, filterButton, pageButton, reasonButton;
        private readonly List<Btn> reportRows = new();
        private Report selectedReport;
        private Rows reportInfo;
        private Rows roundInfo;
        private int cassieIndex, broadcastIndex, eventIndex;
        private Btn cassieButton, broadcastButton, eventButton, lockRoundButton, lockLobbyButton;
        private Rows auditRows;
        private int auditActor, auditType, auditPage;
        private bool auditPlayer;
        private Btn auditActorButton, auditTypeButton, auditPlayerButton, auditPageButton;
        private readonly List<Btn> rankRows = new(), nodeRows = new(), memberRows = new();
        private Rank selectedRank;
        private int nodePage, rankLength = 1, rankReason, templateIndex;
        private bool rankTrial, showPlayerNodes;
        private Grant selectedGrant;
        private Rows nodeInfo;
        private Btn lengthButton, rankReasonButton, trialButton, templateButton, colorButton, nodeModeButton;
        private DisplayText dutyBig, dutySub;
        private Rows dutyRows;

        // DEV
        private DisplayText tpsBig, tpsSub;
        private readonly List<DisplayElement> spark = new();
        private Rows dashRows, dbRows;
        private DisplayElement dbLamp;
        private readonly List<Btn> moduleRows = new(), knobRows = new(), knobMinus = new(), knobPlus = new(), pluginRows = new();
        private int knobPage, pluginIndex, consoleFilter;
        private bool consoleCore;
        private Rows pluginInfo, consoleRows, backupRows, exceptionRows;
        private Btn restartRoundButton, consoleFilterButton, consoleCoreButton, maintenanceButton, devEventButton;
        private int devEvent;

        // VIP
        private int classIndex;
        private DisplayText vipLevel, vipExpire, vipInfo, classIcon, className, classRoles, classPro, classCon, classState, previewTag, previewNick;
        private DisplayElement vipBar, previewSwatch;
        private Rows weeklyRows, perkRows, wallRows, voteRows;
        private readonly List<Btn> badgeButtons = new(), themeButtons = new(), voteButtons = new();
        private Btn pickButton, gradientButton;

        private static readonly string[] SortNames = { "DRUZYNA", "PING", "ZGLOSZENIA", "RANGA" };
        private static readonly string[] FilterNames = { "WSZYSCY", "ZYWI", "WIDZOWIE", "PODEJRZANI" };
        private static readonly (string Name, TimeSpan? Length)[] RankLengths =
            { ("7 DNI", TimeSpan.FromDays(7)), ("30 DNI", TimeSpan.FromDays(30)), ("SEZON (90 D)", TimeSpan.FromDays(90)), ("NA STALE", null) };
        private static readonly string[] Cassie =
            { "attention all personnel . this is a test", "warning . containment breach detected", "facility lockdown initiated . please stay calm", "all personnel report to the surface zone" };
        private static readonly string[] TemplateIds = { "pomocnik", "moderator", "admin", "vip", "sponsor" };
        private static readonly RoleTypeId[] Roles =
        {
            RoleTypeId.ClassD, RoleTypeId.Scientist, RoleTypeId.FacilityGuard, RoleTypeId.NtfPrivate, RoleTypeId.NtfSergeant, RoleTypeId.NtfSpecialist,
            RoleTypeId.NtfCaptain, RoleTypeId.ChaosConscript, RoleTypeId.ChaosRifleman, RoleTypeId.ChaosMarauder, RoleTypeId.ChaosRepressor, RoleTypeId.Scp049,
            RoleTypeId.Scp0492, RoleTypeId.Scp079, RoleTypeId.Scp096, RoleTypeId.Scp106, RoleTypeId.Scp173, RoleTypeId.Scp939,
            RoleTypeId.Scp3114, RoleTypeId.Tutorial, RoleTypeId.Spectator, RoleTypeId.Overwatch,
        };
        private static readonly (string Name, ItemType[] Items)[] ItemGroups =
        {
            ("KARTY", new[] { ItemType.KeycardJanitor, ItemType.KeycardScientist, ItemType.KeycardResearchCoordinator, ItemType.KeycardZoneManager, ItemType.KeycardGuard,
                ItemType.KeycardMTFPrivate, ItemType.KeycardContainmentEngineer, ItemType.KeycardMTFOperative, ItemType.KeycardMTFCaptain, ItemType.KeycardFacilityManager,
                ItemType.KeycardChaosInsurgency, ItemType.KeycardO5 }),
            ("BRON", new[] { ItemType.GunCOM15, ItemType.GunCOM18, ItemType.GunCom45, ItemType.GunFSP9, ItemType.GunCrossvec, ItemType.GunE11SR, ItemType.GunAK,
                ItemType.GunShotgun, ItemType.GunLogicer, ItemType.GunRevolver, ItemType.GunFRMG0, ItemType.GunA7, ItemType.ParticleDisruptor, ItemType.Jailbird, ItemType.MicroHID }),
            ("MEDYCZNE", new[] { ItemType.Medkit, ItemType.Painkillers, ItemType.Adrenaline, ItemType.SCP500 }),
            ("GRANATY", new[] { ItemType.GrenadeHE, ItemType.GrenadeFlash, ItemType.SCP018, ItemType.SCP2176 }),
            ("SCP", new[] { ItemType.SCP207, ItemType.AntiSCP207, ItemType.SCP268, ItemType.SCP1853, ItemType.SCP244a, ItemType.SCP330, ItemType.SCP1576, ItemType.SCP1344 }),
            ("INNE", new[] { ItemType.Radio, ItemType.Flashlight, ItemType.Coin, ItemType.ArmorLight, ItemType.ArmorCombat, ItemType.ArmorHeavy, ItemType.Ammo9x19,
                ItemType.Ammo556x45, ItemType.Ammo762x39, ItemType.Ammo12gauge, ItemType.Ammo44cal, ItemType.Lantern }),
        };

        private StaffSystem Staff => plugin.Staff;

        // ================= budowanie =================

        private void BuildStaff()
        {
            session = Staff.Session(Player);
            Staff.SessionEnded += OnSessionEnded;
        }

        /// <summary>Panel powstaje przy pierwszym wejściu w zakładkę: kilkaset elementów tylko u tych, którzy go otwierają.</summary>
        private void EnsurePanel(int tab)
        {
            if (tab is not (AdminTab or DevTab or VipTab) || panels.ContainsKey(tab)) return;
            var keep = accent;
            if (lockGroup == null) BuildLock();
            if (Locked) { accent = keep; return; }
            if (tab == AdminTab) BuildAdmin();
            else if (tab == DevTab) BuildDev();
            else BuildVip();
            accent = keep;
        }

        private StaffPanel NewPanel(int tab, Color color)
        {
            accent = color;
            var p = new StaffPanel { Tab = tab, Accent = color, Group = NewLayer(505) };
            Show(p.Group, false);
            panels[tab] = p;
            return p;
        }

        private View AddView(StaffPanel p, string name, string node, Action refresh)
        {
            var v = new View { Name = name, Node = node, Refresh = refresh };
            int index = p.Views.Count;
            v.Tab = Button(p.Group, 4 + index * 10.2f, 13.2f, 9.8f, 4.4f, name, null, () => SwitchView(p, index), 14, Kind.Normal);
            if (node != null) needs[v.Tab] = node;
            p.Views.Add(v);
            return v;
        }

        private Btn B(View v, float x, float y, float w, float h, string label, Action run, string node = null, float size = 14, Kind kind = Kind.Normal)
        {
            var b = Button(v.Group, x, y, w, h, label, null, run, size, kind);
            if (node != null) needs[b] = node;
            v.Buttons.Add(b);
            return b;
        }

        /// <summary>Wiersz listy: tekst po lewej, wartość po prawej, zalewa się akcentem pod kursorem.</summary>
        private Btn ListRow(View v, float x, float y, float w, float h, Action run)
        {
            var b = new Btn { Area = new Rect(x, y, w, h), Kind = Kind.Normal, Run = run, Accent = accent };
            b.Box = Fill(Abs(v.Group, x, y, w, h), Panel, 1, PanelLine, 9);
            b.Box.Display.Overflow = Overflow.Hidden;
            b.Fill = Fill(Abs(b.Box, 0, 0, 0, 100), accent);
            var left = Row(Abs(b.Box, 0, 0, 62, 100));
            left.Spacing.PaddingLeft = 16f;
            b.Label = Txt(left, "", 16, White, FontType.RobotoMedium);
            var right = Row(Abs(b.Box, 40, 0, 60, 100), Justify.FlexEnd);
            right.Spacing.PaddingRight = 16f;
            b.Arrow = Txt(right, "", 13, Muted, FontType.RobotoMonoBold, 1);
            v.Buttons.Add(b);
            return b;
        }

        private DisplayText Head(View v, float x, float y, float w, string text) => Caption(Abs(v.Group, x, y, w, 3.2f), 60).Also(t => t.Content = text);

        // ---- ADMIN ----

        private void BuildAdmin()
        {
            var p = NewPanel(AdminTab, AdminRed);

            var players = AddView(p, "GRACZE", Nodes.Panel, RefreshPlayers);
            players.Build = () =>
            {
                for (int i = 0; i < 13; i++)
                {
                    int index = i;
                    staffRows.Add(ListRow(players, 4, 19.6f + i * 5f, 30, 4.5f, () => SelectRow(index)));
                }
                sortButton = B(players, 4, 85.2f, 9.6f, 3.6f, "", () => { sortMode = (sortMode + 1) % SortNames.Length; Refresh(); }, null, 12);
                filterButton = B(players, 14.2f, 85.2f, 9.6f, 3.6f, "", () => { filterMode = (filterMode + 1) % FilterNames.Length; listPage = 0; Refresh(); }, null, 12);
                pageButton = B(players, 24.4f, 85.2f, 9.6f, 3.6f, "", () => { listPage++; Refresh(); }, null, 12);

                var card = Fill(Abs(players.Group, 36, 19.6f, 60, 12.2f), Panel, 1, PanelLine, 7);
                Fill(Abs(card, 0, 0, 30, 0), accent).Size.Height = 3f;
                card.Flex.Direction = FlexDirection.Column;
                card.Align.JustifyContent = Justify.Center;
                card.Spacing.PaddingLeft = 26f;
                var top = Row(card.AddElement());
                cardName = Txt(top, "", 34, White, FontType.RobotoBold);
                cardFlags = Txt(top, "", 15, AdminRed, FontType.RobotoMonoBold, 1);
                cardFlags.Spacing.MarginLeft = 20f;
                cardId = Txt(card, "", 15, Soft, FontType.RobotoMonoMedium, 1);
                cardMeta = Txt(card, "", 15, Muted, FontType.RobotoMonoMedium, 1);
                cardMeta.Spacing.MarginTop = 4f;
                historyRows = RowPanel(players.Group, 36, 32.6f, 29.6f, 22.6f, 5);
                statRows = RowPanel(players.Group, 66.4f, 32.6f, 29.6f, 22.6f, 5);
                for (int i = 0; i < 24; i++)
                {
                    int index = i;
                    grid.Add(B(players, 36 + i % 6 * 10, 56.4f + i / 6 * 6.3f, 9.6f, 5.6f, "", () => Grid(index), null, 13));
                }
                reasonButton = B(players, 36, 82.4f, 29.6f, 3.6f, "", () => { reasonIndex = (reasonIndex + 1) % (plugin.Config.StaffReasons.Count + 1); Refresh(); }, null, 12);
                B(players, 66.4f, 82.4f, 14.6f, 3.6f, "NOTATKA Z TEKSTU", AddNote, Nodes.Notes, 12);
                B(players, 81.4f, 82.4f, 14.6f, 3.6f, "WYBIERZ SIEBIE", () => { selected = Player; Refresh(); }, null, 12);
            };

            var round = AddView(p, "RUNDA", Nodes.RoundView, RefreshRound);
            round.Build = () =>
            {
                Head(round, 4, 19.6f, 44, "STAN RUNDY");
                roundInfo = RowPanel(round.Group, 4, 24, 44, 60, 11);
                Head(round, 52, 19.6f, 44, "STEROWANIE");
                lockRoundButton = B(round, 52, 24, 21.6f, 5.4f, "", () => Do("blokada rundy", () => { Round.IsLocked = !Round.IsLocked; return Round.IsLocked ? "Runda zablokowana." : "Runda odblokowana."; }), Nodes.RoundControl);
                lockLobbyButton = B(round, 74.4f, 24, 21.6f, 5.4f, "", () => Do("blokada lobby", () => { Round.IsLobbyLocked = !Round.IsLobbyLocked; return Round.IsLobbyLocked ? "Lobby zablokowane." : "Lobby odblokowane."; }), Nodes.RoundControl);
                B(round, 52, 30.4f, 21.6f, 5.4f, "RESPAWN MTF", () => Do("respawn", () => { Exiled.API.Features.Respawn.ForceWave(Exiled.API.Enums.SpawnableFaction.NtfWave); return "Wymuszono fale MTF."; }), Nodes.RoundControl);
                B(round, 74.4f, 30.4f, 21.6f, 5.4f, "RESPAWN CI", () => Do("respawn", () => { Exiled.API.Features.Respawn.ForceWave(Exiled.API.Enums.SpawnableFaction.ChaosWave); return "Wymuszono fale CI."; }), Nodes.RoundControl);
                var restart = B(round, 52, 36.8f, 44, 5.4f, "RESTART RUNDY", null, Nodes.RoundControl);
                restart.Run = () => Confirm(restart, "restart-rundy", () => Do("restart rundy", () => { Round.RestartSilently(); return "Restart rundy."; }));
                cassieButton = B(round, 52, 45, 33, 5.4f, "", () => { cassieIndex = (cassieIndex + 1) % Cassie.Length; Refresh(); }, Nodes.RoundControl, 12);
                B(round, 85.6f, 45, 10.4f, 5.4f, "WYSLIJ", () => Do("cassie", () => { Exiled.API.Features.Cassie.Message(Cassie[cassieIndex], false, true, true); return "CASSIE wyslane."; }), Nodes.RoundControl);
                broadcastButton = B(round, 52, 51.4f, 33, 5.4f, "", () => { broadcastIndex = (broadcastIndex + 1) % Math.Max(1, plugin.Config.StaffBroadcasts.Count + 1); Refresh(); }, Nodes.RoundControl, 12);
                B(round, 85.6f, 51.4f, 10.4f, 5.4f, "WYSLIJ", () => Do("broadcast", () =>
                {
                    string text = BroadcastText();
                    if (string.IsNullOrWhiteSpace(text)) return "Pusty tekst.";
                    Overlay.Announce("OGLOSZENIE", text, 8f, Overlay.Red);
                    return "Ogloszenie wyslane.";
                }), Nodes.RoundControl);
                eventButton = B(round, 52, 57.8f, 33, 5.4f, "", () => { eventIndex = (eventIndex + 1) % VipSystem.Votable.Length; Refresh(); }, Nodes.RoundControl, 12);
                B(round, 85.6f, 57.8f, 10.4f, 5.4f, "START", () => Do("event", () => { plugin.RoundEvents.Start(VipSystem.Votable[eventIndex]); return "Event rundy wlaczony."; }), Nodes.RoundControl);
            };

            var reports = AddView(p, "ZGLOSZENIA", Nodes.Reports, RefreshReports);
            reports.Build = () =>
            {
                Head(reports, 4, 19.6f, 40, "KOLEJKA");
                for (int i = 0; i < 12; i++)
                {
                    int index = i;
                    reportRows.Add(ListRow(reports, 4, 24 + i * 5f, 40, 4.5f, () => { selectedReport = plugin.Reports.Open.ElementAtOrDefault(index); Refresh(); }));
                }
                Head(reports, 47, 19.6f, 49, "ZGLOSZENIE");
                reportInfo = RowPanel(reports.Group, 47, 24, 49, 32, 6);
                B(reports, 47, 58, 15.6f, 5.4f, "BIORE", () => ReportAction(r => plugin.Reports.Take(Player, r)));
                B(reports, 63.6f, 58, 15.6f, 5.4f, "TP DO", () => ReportAction(r => Player.Get(r.TargetId) is { } t ? plugin.Moderation.TeleportTo(Player, t) : "Gracza nie ma."), Nodes.Teleport);
                B(reports, 80.2f, 58, 15.8f, 5.4f, "KARTA GRACZA", () => { selected = selectedReport == null ? selected : Player.Get(selectedReport.TargetId); SwitchView(p, 0); });
                B(reports, 47, 64.4f, 24, 5.4f, "ZASADNE", () => ReportAction(r => plugin.Reports.Close(Player, r, true)));
                B(reports, 72, 64.4f, 24, 5.4f, "NIEZASADNE", () => ReportAction(r => plugin.Reports.Close(Player, r, false)));
            };

            var audit = AddView(p, "AUDYT", Nodes.Audit, RefreshAudit);
            audit.Build = () =>
            {
                auditActorButton = B(audit, 4, 19.6f, 22, 4.4f, "", () => { auditActor++; auditPage = 0; Refresh(); }, null, 12);
                auditTypeButton = B(audit, 26.6f, 19.6f, 22, 4.4f, "", () => { auditType++; auditPage = 0; Refresh(); }, null, 12);
                auditPlayerButton = B(audit, 49.2f, 19.6f, 22, 4.4f, "", () => { auditPlayer = !auditPlayer; auditPage = 0; Refresh(); }, null, 12);
                auditPageButton = B(audit, 71.8f, 19.6f, 24.2f, 4.4f, "", () => { auditPage++; Refresh(); }, null, 12);
                auditRows = RowPanel(audit.Group, 4, 25.4f, 92, 62, 14);
            };

            var ranks = AddView(p, "RANGI", Nodes.RankGive, RefreshRanks);
            ranks.Build = () =>
            {
                Head(ranks, 4, 19.6f, 20, "RANGI");
                for (int i = 0; i < 11; i++)
                {
                    int index = i;
                    rankRows.Add(ListRow(ranks, 4, 24 + i * 4.9f, 20, 4.4f, () => { selectedRank = SortedRanks().ElementAtOrDefault(index); selectedGrant = null; Refresh(); }));
                }
                templateButton = B(ranks, 4, 78.6f, 20, 3.8f, "", () => { templateIndex = (templateIndex + 1) % TemplateIds.Length; Refresh(); }, Nodes.PermsEdit, 12);
                B(ranks, 4, 83, 20, 3.8f, "NOWA RANGA Z SZABLONU", CreateRank, Nodes.PermsEdit, 12);
                Head(ranks, 26, 19.6f, 40, "UPRAWNIENIA");
                for (int i = 0; i < 12; i++)
                {
                    int index = i;
                    nodeRows.Add(ListRow(ranks, 26, 24 + i * 4.6f, 40, 4.1f, () => ToggleNode(index)));
                }
                B(ranks, 26, 79.6f, 9.6f, 3.6f, "STRONA", () => { nodePage = (nodePage + 1) % ((Nodes.All.Length + 11) / 12); Refresh(); }, null, 12);
                colorButton = B(ranks, 36.2f, 79.6f, 9.6f, 3.6f, "KOLOR", () => EditRank(r => r.Color = VipSystem.BadgeColors[(Array.IndexOf(VipSystem.BadgeColors, r.Color) + 1) % VipSystem.BadgeColors.Length]), Nodes.PermsEdit, 12);
                B(ranks, 46.4f, 79.6f, 9.6f, 3.6f, "WAGA -5", () => EditRank(r => r.Weight = Math.Max(0, r.Weight - 5)), Nodes.PermsEdit, 12);
                B(ranks, 56.6f, 79.6f, 9.4f, 3.6f, "WAGA +5", () => EditRank(r => r.Weight = Math.Min(Staff.Of(Player).Owner ? 100 : Staff.Of(Player).Weight - 1, r.Weight + 5)), Nodes.PermsEdit, 12);
                B(ranks, 26, 83.8f, 19.8f, 3.6f, "NAZWA I TAG Z TEKSTU", () => EditRank(r =>
                {
                    string text = PlayerSettings.PanelText(Player);
                    if (string.IsNullOrWhiteSpace(text)) return;
                    r.Name = text.Trim();
                    r.Tag = text.Trim().ToUpperInvariant();
                }), Nodes.PermsEdit, 12);
                nodeModeButton = B(ranks, 46.4f, 83.8f, 19.6f, 3.6f, "", () => { showPlayerNodes = !showPlayerNodes; Refresh(); }, null, 12);
                Head(ranks, 68, 19.6f, 28, "CZLONKOWIE");
                for (int i = 0; i < 7; i++)
                {
                    int index = i;
                    memberRows.Add(ListRow(ranks, 68, 24 + i * 4.9f, 28, 4.4f, () => { selectedGrant = Members().ElementAtOrDefault(index); Refresh(); }));
                }
                nodeInfo = RowPanel(ranks.Group, 26, 24, 40, 55, 11);
                var extend = B(ranks, 68, 59, 13.7f, 4.2f, "PRZEDLUZ 30 D", () => GrantAction(g => plugin.Moderation.ExtendRank(Player, g.UserId, g.Nick, selectedRank, TimeSpan.FromDays(30))), Nodes.RankGive, 12);
                var take = B(ranks, 82.3f, 59, 13.7f, 4.2f, "ODBIERZ", null, Nodes.RankGive, 12);
                take.Run = () => Confirm(take, "odbierz", () => GrantAction(g => plugin.Moderation.TakeRank(Player, g.UserId, g.Nick, selectedRank)));
                B(ranks, 68, 63.8f, 13.7f, 4.2f, "ZATWIERDZ PROBE", () => GrantAction(g =>
                {
                    g.Trial = false;
                    g.Until = null;
                    Staff.Changed(g.UserId);
                    plugin.Admin.Audit(Player.Nickname, g.Nick, "ranga", "zatwierdzono okres probny", true);
                    return "Okres probny zatwierdzony.";
                }), Nodes.RankGive, 12);
                var reject = B(ranks, 82.3f, 63.8f, 13.7f, 4.2f, "ODRZUC PROBE", null, Nodes.RankGive, 12);
                reject.Run = () => Confirm(reject, "odrzuc", () => GrantAction(g => plugin.Moderation.TakeRank(Player, g.UserId, g.Nick, selectedRank)));
                lengthButton = B(ranks, 68, 70, 13.7f, 4.2f, "", () => { rankLength = (rankLength + 1) % RankLengths.Length; Refresh(); }, Nodes.RankGive, 12);
                rankReasonButton = B(ranks, 82.3f, 70, 13.7f, 4.2f, "", () => { rankReason = (rankReason + 1) % Math.Max(1, plugin.Config.StaffRankReasons.Count); Refresh(); }, Nodes.RankGive, 12);
                trialButton = B(ranks, 68, 74.8f, 13.7f, 4.2f, "", () => { rankTrial = !rankTrial; Refresh(); }, Nodes.RankGive, 12);
                B(ranks, 82.3f, 74.8f, 13.7f, 4.2f, "NADAJ WYBRANEMU", () => Do("ranga", () =>
                {
                    if (selected == null || selectedRank == null) return "Wybierz gracza (GRACZE) i range.";
                    var (_, length) = RankLengths[rankLength];
                    if (rankTrial) length = TimeSpan.FromDays(plugin.Config.StaffTrialDays);
                    string reason = plugin.Config.StaffRankReasons.ElementAtOrDefault(rankReason) ?? "";
                    return plugin.Moderation.GiveRank(Player, selected, selectedRank, length, reason, rankTrial);
                }), Nodes.RankGive, 12);
            };

            var duty = AddView(p, "SLUZBA", Nodes.Panel, RefreshDuty);
            duty.Build = () =>
            {
                var dutyCard = Fill(Abs(duty.Group, 4, 19.6f, 44, 16), Panel, 1, PanelLine, 6);
                Fill(Abs(dutyCard, 0, 0, 30, 0), accent).Size.Height = 3f;
                Center(dutyCard);
                dutyBig = Txt(dutyCard, "", 46, White, FontType.RobotoBold);
                dutySub = Txt(dutyCard, "", 15, Muted, FontType.RobotoMonoMedium, 1);
                B(duty, 4, 37.6f, 44, 7, "NA SLUZBIE  /  POZA SLUZBA", () => { Staff.ToggleDuty(Player); Refresh(); }, null, 20, Kind.Primary);
                Txt(Abs(duty.Group, 4, 46.6f, 44, 8), "Poza sluzba: bez odznaki, bez akcji heal/god/noclip/freeze i bez powiadomien o zgloszeniach.", 14, Muted, FontType.RobotoMedium);
                Head(duty, 52, 19.6f, 44, "EKIPA ONLINE");
                dutyRows = RowPanel(duty.Group, 52, 24, 44, 50, 10);
            };

        }

        // ---- DEV ----

        private void BuildDev()
        {
            var p = NewPanel(DevTab, DevViolet);

            var dash = AddView(p, "PULPIT", Nodes.Dev, RefreshDash);
            dash.Build = () =>
            {
                var tps = Fill(Abs(dash.Group, 4, 19.6f, 30, 16), Panel, 1, PanelLine, 7);
                Fill(Abs(tps, 0, 0, 30, 0), accent).Size.Height = 3f;
                tps.Flex.Direction = FlexDirection.Column;
                tps.Align.JustifyContent = Justify.Center;
                tps.Spacing.PaddingLeft = 26f;
                Txt(tps, "TPS", 14, Muted, FontType.RobotoMonoMedium, 2);
                tpsBig = Txt(tps, "", 52, accent, FontType.RobotoBold);
                tpsSub = Txt(tps, "", 14, Muted, FontType.RobotoMonoMedium, 1);
                var sparkBox = Fill(Abs(dash.Group, 35, 19.6f, 61, 16), Panel, 1, PanelLine, 6);
                var bars = Row(Abs(sparkBox, 2, 12, 96, 76));
                bars.Align.AlignItems = Align.FlexEnd;
                for (int i = 0; i < 30; i++)
                {
                    var bar = Fill(bars.AddElement(), accent, 0, Clear, 2);
                    bar.Flex.Grow = 1f;
                    bar.Size.Height = Length.Percent(2);
                    if (i < 29) bar.Spacing.MarginRight = 4f;
                    spark.Add(bar);
                }
                Head(dash, 4, 38, 44, "PETLE I PAMIEC");
                dashRows = RowPanel(dash.Group, 4, 42.4f, 44, 45, 9);
                Head(dash, 52, 38, 44, "BAZA I WERSJE");
                dbRows = RowPanel(dash.Group, 52, 42.4f, 44, 32, 6);
                dbLamp = Fill(Abs(dash.Group, 93.6f, 38.6f, 0, 0), Ok, 0, Clear, 8);
                dbLamp.Size.Width = 16f;
                dbLamp.Size.Height = 16f;
            };

            var modules = AddView(p, "MODULY", Nodes.DevModules, RefreshModules);
            modules.Build = () =>
            {
                Head(modules, 4, 19.6f, 60, "MODULY zCORE");
                for (int i = 0; i < StaffSystem.Modules.Length; i++)
                {
                    int index = i;
                    moduleRows.Add(ListRow(modules, 4 + i % 2 * 30.4f, 24 + i / 2 * 5.4f, 29.8f, 4.9f, () => CycleModule(index)));
                }
                var panic = B(modules, 66, 24, 30, 9, "PANIC", null, Nodes.DevModules, 26, Kind.Primary);
                panic.Run = () => Confirm(panic, "panic", () => { Staff.Panic(Player.Nickname); Island("PANIC  /  MODULY WYLACZONE", Danger); Refresh(); });
                B(modules, 66, 34.4f, 30, 5.4f, "WSZYSTKO WLACZ", () =>
                {
                    foreach (var (id, _) in StaffSystem.Modules) Staff.SetMode(id, "on", Player.Nickname);
                    Island("MODULY WLACZONE", Ok);
                    Refresh();
                }, Nodes.DevModules);
                Txt(Abs(modules.Group, 66, 41, 30, 20), "Klik zmienia tryb: WL / WYL / EKIPA / 25% / 50%. Dziala od razu, stan zostaje w staff.yml. Panic zostawia rdzen: profile i zapis.", 14, Muted, FontType.RobotoMedium);
            };

            var config = AddView(p, "CONFIG", Nodes.DevConfig, RefreshKnobs);
            config.Build = () =>
            {
                Head(config, 4, 19.6f, 70, "LIVE CONFIG");
                for (int i = 0; i < 11; i++)
                {
                    int index = i;
                    knobRows.Add(ListRow(config, 4, 24 + i * 5.4f, 58, 4.9f, null));
                    knobMinus.Add(B(config, 62.6f, 24 + i * 5.4f, 6, 4.9f, "-", () => Knob(index, -1), null, 18));
                    knobPlus.Add(B(config, 69.2f, 24 + i * 5.4f, 6, 4.9f, "+", () => Knob(index, 1), null, 18));
                }
                B(config, 78, 24, 18, 5.4f, "NASTEPNA STRONA", () => { knobPage++; Refresh(); }, null, 12);
                B(config, 78, 30.4f, 18, 5.4f, "COFNIJ DO PLIKU", () => { plugin.Dev.RevertAll(Player.Nickname); Island("COFNIETO", DevViolet); Refresh(); });
                B(config, 78, 36.8f, 18, 5.4f, "ZAPISZ DO PLIKU", () => { plugin.Dev.SaveAll(Player.Nickname, out string m); Island(m, DevViolet); Refresh(); });
            };

            var plugins = AddView(p, "PLUGINY", Nodes.DevPlugins, RefreshPlugins);
            plugins.Build = () =>
            {
                Head(plugins, 4, 19.6f, 44, "PLUGINY EXILED");
                for (int i = 0; i < 12; i++)
                {
                    int index = i;
                    pluginRows.Add(ListRow(plugins, 4, 24 + i * 5f, 44, 4.5f, () => { pluginIndex = index; Refresh(); }));
                }
                pluginInfo = RowPanel(plugins.Group, 52, 24, 44, 22, 4);
                var disable = B(plugins, 52, 47.4f, 21.6f, 5.4f, "WYL PO RESTARCIE", null, Nodes.DevPlugins, 13);
                disable.Run = () => Confirm(disable, "wyl-plugin", () =>
                {
                    var target = plugin.Dev.Plugins.ElementAtOrDefault(pluginIndex);
                    if (target == null) return;
                    plugin.Dev.DisableNextRestart(target, Player.Nickname, out string m);
                    Island(m, DevViolet);
                });
                restartRoundButton = B(plugins, 74.4f, 47.4f, 21.6f, 5.4f, "", () => { plugin.Dev.ToggleRestartAfterRound(Player.Nickname); Refresh(); }, Nodes.DevPlugins, 13);
                exceptionRows = RowPanel(plugins.Group, 52, 54.6f, 44, 32, 6);
            };

            var console = AddView(p, "KONSOLA", Nodes.Dev, RefreshConsole);
            console.Build = () =>
            {
                consoleFilterButton = B(console, 4, 19.6f, 14, 4.4f, "", () => { consoleFilter = 1 - consoleFilter; Refresh(); }, null, 12);
                consoleCoreButton = B(console, 18.6f, 19.6f, 14, 4.4f, "", () => { consoleCore = !consoleCore; Refresh(); }, null, 12);
                B(console, 33.2f, 19.6f, 20.4f, 4.4f, "ZAPISZ PROFILE", () => Do("profile", () => { plugin.Profiles.SaveAll(); return "Profile zapisane."; }), Nodes.Dev, 12);
                var reload = B(console, 54.2f, 19.6f, 20.4f, 4.4f, "PRZELADUJ CONFIG", null, Nodes.DevConfig, 12);
                reload.Run = () => Confirm(reload, "reload", () => Do("config", () => Exiled.Loader.ConfigManager.Reload() ? "Config przeladowany." : "EXILED nie przeladowal configu."));
                B(console, 75.2f, 19.6f, 20.8f, 4.4f, "WYCZYSC CACHE RANKINGU", () => Do("ranking", () => { menu.ClearRankings(); return "Cache rankingu wyczyszczony."; }), Nodes.Dev, 12);
                consoleRows = RowPanel(console.Group, 4, 25.4f, 92, 62, 16);
            };

            var tools = AddView(p, "NARZEDZIA", Nodes.DevTools, () => { Set(devEventButton.Label, "EVENT: " + RoundEvents.GetName(VipSystem.Votable[devEvent]).ToUpperInvariant()); });
            tools.Build = () =>
            {
                Head(tools, 4, 19.6f, 44, "TESTY");
                B(tools, 4, 24, 21.6f, 6, "SPAWN DUMMY", () => Do("dummy", () =>
                {
                    Exiled.API.Features.Npc.Spawn("Dummy", RoleTypeId.ClassD, Player.Position);
                    return "Dummy przy Tobie.";
                }), Nodes.DevTools);
                B(tools, 26.4f, 24, 21.6f, 6, "USUN DUMMY", () => Do("dummy", () =>
                {
                    int n = 0;
                    foreach (var npc in Exiled.API.Features.Npc.List.ToList()) { npc.Destroy(); n++; }
                    return $"Usunieto {n}.";
                }), Nodes.DevTools);
                devEventButton = B(tools, 4, 31, 32, 6, "", () => { devEvent = (devEvent + 1) % VipSystem.Votable.Length; Refresh(); }, Nodes.DevTools, 13);
                B(tools, 36.6f, 31, 11.4f, 6, "WYMUS", () => Do("event", () => { plugin.RoundEvents.Start(VipSystem.Votable[devEvent]); return "Event wymuszony."; }), Nodes.DevTools);
                var decont = B(tools, 4, 38, 44, 6, "PRZESKOCZ DO DEKONTAMINACJI", null, Nodes.DevTools);
                decont.Run = () => Confirm(decont, "decont", () => Do("dekontaminacja", () => { Exiled.API.Features.Map.StartDecontamination(); return "Dekontaminacja LCZ."; }));
                Txt(Abs(tools.Group, 4, 46, 44, 20), "Akcje testowe trafiaja do audytu z typem dev. Dummy to NPC z EXILED: nie liczy sie do statystyk ani rankingu.", 14, Muted, FontType.RobotoMedium);
            };

            var maint = AddView(p, "KONSERWACJA", Nodes.DevMaintenance, RefreshMaintenance);
            maint.Build = () =>
            {
                Head(maint, 4, 19.6f, 44, "SERWER");
                maintenanceButton = B(maint, 4, 24, 44, 6.4f, "", null, Nodes.DevMaintenance, 16);
                maintenanceButton.Run = () => Confirm(maintenanceButton, "przerwa", () => { plugin.Dev.ToggleMaintenance(Player.Nickname); Refresh(); });
                B(maint, 4, 31.4f, 21.6f, 6.4f, "BACKUP TERAZ", () => Do("backup", () => plugin.Dev.BackupNow(Player.Nickname)), Nodes.DevMaintenance);
                var announce = B(maint, 26.4f, 31.4f, 21.6f, 6.4f, "RESTART ZA 60 S", null, Nodes.DevMaintenance);
                announce.Run = () => Confirm(announce, "restart60", () => { plugin.Dev.AnnounceRestart(60, Player.Nickname); Island("RESTART ZA 60 S", Danger); });
                Txt(Abs(maint.Group, 4, 39.6f, 44, 20), "Przerwa techniczna wyrzuca graczy spoza ekipy z komunikatem z configu i wpuszcza tylko ekipe (waga 30+).", 14, Muted, FontType.RobotoMedium);
                Head(maint, 52, 19.6f, 44, "BACKUPY");
                backupRows = RowPanel(maint.Group, 52, 24, 44, 50, 10);
            };

        }

        // ---- VIP ----

        private void BuildVip()
        {
            var p = NewPanel(VipTab, VipGold);

            var status = AddView(p, "STATUS", null, RefreshVipStatus);
            status.Build = () =>
            {
                var card = Fill(Abs(status.Group, 4, 19.6f, 44, 22), Panel, 1, PanelLine, 7);
                Fill(Abs(card, 0, 0, 30, 0), accent).Size.Height = 3f;
                card.Flex.Direction = FlexDirection.Column;
                card.Align.JustifyContent = Justify.Center;
                card.Spacing.PaddingLeft = 28f;
                card.Spacing.PaddingRight = 28f;
                vipLevel = Txt(card, "", 52, VipGold, FontType.RobotoBold, 3);
                vipExpire = Txt(card, "", 17, White, FontType.RobotoMonoBold, 1);
                var track = Fill(card.AddElement(), Track, 0, Clear, 2);
                track.Size.Height = 6f;
                track.Spacing.MarginTop = 12f;
                vipBar = Fill(Abs(track, 0, 0, 0, 100), VipGold, 0, Clear, 2);
                vipInfo = Txt(card, "", 14, Muted, FontType.RobotoMedium);
                vipInfo.Spacing.MarginTop = 12f;
                Head(status, 4, 44.4f, 44, "KLASA TYGODNIA");
                weeklyRows = RowPanel(status.Group, 4, 48.8f, 44, 20, 3);
                Head(status, 52, 19.6f, 44, "SCIANA SPONSOROW");
                wallRows = RowPanel(status.Group, 52, 24, 44, 60, 12);
            };

            var classes = AddView(p, "KLASA", null, RefreshClass);
            classes.Build = () =>
            {
                var classCard = Fill(Abs(classes.Group, 24, 19.6f, 52, 50), Panel, 1, VipGold, 9);
                Center(classCard);
                classIcon = Txt(Center(Fill(classCard.AddElement(), Track, 2, VipGold, 42).Also(e => { e.Size.Width = 84f; e.Size.Height = 84f; })), "", 44, VipGold, FontType.RobotoBold);
                className = Txt(classCard, "", 46, White, FontType.RobotoBold);
                className.Spacing.MarginTop = 14f;
                classRoles = Txt(classCard, "", 15, Muted, FontType.RobotoMonoMedium, 1);
                classPro = Txt(classCard, "", 21, Ok, FontType.RobotoMedium);
                classPro.Spacing.MarginTop = 20f;
                classCon = Txt(classCard, "", 21, Danger, FontType.RobotoMedium);
                classState = Txt(classCard, "", 15, VipGold, FontType.RobotoMonoBold, 3);
                classState.Spacing.MarginTop = 20f;
                B(classes, 4, 38, 18, 12, "◂", () => { classIndex = (classIndex + plugin.Vip.Classes.Count - 1) % plugin.Vip.Classes.Count; Refresh(); }, null, 40, Kind.Card);
                B(classes, 78, 38, 18, 12, "▸", () => { classIndex = (classIndex + 1) % plugin.Vip.Classes.Count; Refresh(); }, null, 40, Kind.Card);
                pickButton = B(classes, 34, 72, 32, 8, "", () => { plugin.Vip.Pick(Player, plugin.Vip.Classes[classIndex]); Refresh(); }, null, 22, Kind.Primary);
                Txt(Abs(classes.Group, 4, 82.4f, 92, 4), "Klasa dziala, gdy wylosujesz jej role bazowa. Limit klas na runde: 1 na kilku graczy, nadmiar losuje z waga rangi.", 14, Muted, FontType.RobotoMedium);
            };

            var look = AddView(p, "WYGLAD", Nodes.VipCosmetic, RefreshLook);
            look.Build = () =>
            {
                var preview = Fill(Abs(look.Group, 4, 19.6f, 92, 12), Panel, 1, PanelLine, 6);
                var prow = Row(preview, Justify.Center);
                previewSwatch = Fill(prow.AddElement(), VipGold, 0, Clear, 4);
                previewSwatch.Size.Width = 14f;
                previewSwatch.Size.Height = 40f;
                previewTag = Txt(prow, "", 30, VipGold, FontType.RobotoBold, 2);
                previewTag.Spacing.MarginLeft = 18f;
                previewNick = Txt(prow, "", 30, White, FontType.RobotoBold);
                previewNick.Spacing.MarginLeft = 18f;
                Head(look, 4, 34, 92, "KOLOR ODZNAKI");
                for (int i = 0; i < VipSystem.BadgeColors.Length; i++)
                {
                    string color = VipSystem.BadgeColors[i];
                    badgeButtons.Add(B(look, 4 + i * 9.2f, 38.4f, 8.8f, 6, color.ToUpperInvariant(), () => { plugin.Vip.SetBadge(Player, color); Refresh(); }, Nodes.VipCosmetic, 12));
                }
                Head(look, 4, 47.6f, 92, "MOTYW MENU  /  PO ZAMKNIECIU MENU");
                for (int i = 0; i < VipSystem.Themes.Length; i++)
                {
                    string theme = VipSystem.Themes[i];
                    var b = B(look, 4 + i * 15.4f, 52, 15, 6.4f, theme == "" ? "Z USTAWIEN" : theme, () => { plugin.Vip.SetTheme(Player, theme); Island("MOTYW ZAPISANY", VipGold); Refresh(); }, Nodes.VipCosmetic, 13);
                    if (theme != "" && ColorUtility.TryParseHtmlString(theme, out var c)) { b.Accent = c; Tone(b.Fill, c); }
                    themeButtons.Add(b);
                }
                gradientButton = B(look, 4, 61, 44, 6, "", () => { plugin.Vip.ToggleGradient(Player); Refresh(); }, Nodes.Sponsor, 14);
            };

            var perks = AddView(p, "KORZYSCI", null, RefreshPerks);
            perks.Build = () =>
            {
                Head(perks, 4, 19.6f, 92, "CO DAJE KAZDY POZIOM");
                perkRows = RowPanel(perks.Group, 4, 24, 92, 62, 13);
            };

            var vote = AddView(p, "GLOSOWANIE", null, RefreshVote);
            vote.Build = () =>
            {
                Head(vote, 4, 19.6f, 92, "EVENT NASTEPNEJ RUNDY  /  VIP MA 2 GLOSY");
                for (int i = 0; i < VipSystem.Votable.Length; i++)
                {
                    int index = i;
                    voteButtons.Add(B(vote, 4 + i * 23.2f, 24, 22.6f, 14, "", () => { plugin.Vip.Vote(Player, index); Island("GLOS ODDANY", VipGold); Refresh(); }, null, 18, Kind.Card));
                }
                voteRows = RowPanel(vote.Group, 4, 41, 92, 26, 5);
            };

        }

        // ---- blokada FaceID i Dynamic Island ----

        private void BuildLock()
        {
            accent = AdminRed;
            var lockLayer = NewLayer(506);
            lockGroup = Fill(Abs(lockLayer, 4, 12.6f, 92, 76), Hex("#03070a", .985f), 1, PanelLine, 10);
            Fill(Abs(lockGroup, 31, 3, 38, 94), Hex("#101B24"), 1, PanelLine, 20);
            lockClock = Txt(Center(Abs(lockGroup, 0, 5, 100, 6)), "", 20, Muted, FontType.RobotoMonoMedium, 3);
            Txt(Center(Abs(lockGroup, 0, 12, 100, 6)), "///  " + plugin.Config.MenuTitle, 22, Soft, FontType.RobotoMonoBold, 2);
            lockTitle = Txt(Center(Abs(lockGroup, 0, 19, 100, 9)), "ZABLOKOWANE", 52, White, FontType.RobotoBold, 6);

            faceBox = Abs(lockGroup, 43, 33, 14, 26);
            faceButton = new Btn { Area = new Rect(4 + 92 * .43f, 12.6f + 76 * .33f, 92 * .14f, 76 * .26f), Kind = Kind.Flat, Run = StartScan, Accent = AdminRed };
            faceButton.Box = Fill(Abs(faceBox, 0, 0, 100, 100), Clear, 0, Clear, 18);
            faceButton.Label = Txt(Center(Abs(faceBox, 0, 104, 100, 14)), "FACE ID", 15, Muted, FontType.RobotoMonoBold, 3);
            var cornersAt = new[] { (0f, 0f), (78f, 0f), (0f, 78f), (78f, 78f) };
            for (int i = 0; i < 4; i++)
            {
                var (x, y) = cornersAt[i];
                corners[i] = Abs(faceBox, x, y, 22, 22);
                corners[i].Border.Color = White;
                if (y == 0) corners[i].Border.TopWidth = 4f; else corners[i].Border.BottomWidth = 4f;
                if (x == 0) corners[i].Border.LeftWidth = 4f; else corners[i].Border.RightWidth = 4f;
                if (x == 0 && y == 0) corners[i].Border.TopLeftRadius = 14f;
                if (x > 0 && y == 0) corners[i].Border.TopRightRadius = 14f;
                if (x == 0 && y > 0) corners[i].Border.BottomLeftRadius = 14f;
                if (x > 0 && y > 0) corners[i].Border.BottomRightRadius = 14f;
            }
            Fill(Abs(faceBox, 33, 36, 8, 10), White, 0, Clear, 4);
            Fill(Abs(faceBox, 59, 36, 8, 10), White, 0, Clear, 4);
            Fill(Abs(faceBox, 48, 42, 4, 16), White, 0, Clear, 2);
            Fill(Abs(faceBox, 36, 66, 28, 4), White, 0, Clear, 2);
            scanLine = Fill(Abs(faceBox, 6, 0, 88, 0), AdminRed, 0, Clear, 2);
            scanLine.Size.Height = 3f;
            Display(scanLine, 0);
            checkMark = Center(Abs(faceBox, 0, 0, 100, 100));
            Txt(checkMark, "✓", 120, Ok, FontType.RobotoBold);
            Display(checkMark, 0);
            lockHint = Txt(Center(Abs(lockGroup, 0, 82, 100, 6)), "Najedz kursorem na FACE ID i kliknij", 16, Muted, FontType.RobotoMonoMedium, 1);
            Show(lockGroup, false);

            islandRow = Row(Abs(lockLayer, 0, 1.4f, 100, 4.6f), Justify.Center);
            island = Row(Fill(islandRow.AddElement(), IslandBg, 1, PanelLine, 30), Justify.Center);
            island.Size.Height = Length.Percent(100);
            island.Size.Width = Length.Percent(0);
            islandText = Txt(island, "", 17, White, FontType.RobotoMonoBold, 1);
            Display(islandText, 0);
            Display(island, 0);
        }

        // ================= logika =================

        private StaffPanel CurrentPanel => panels.TryGetValue(screen, out var p) ? p : null;

        private bool Locked => screen is AdminTab or DevTab && session == null;

        private void ShowStaff()
        {
            EnsurePanel(screen);
            if (lockGroup == null) return;
            foreach (var p in panels.Values)
            {
                bool activePanel = p.Tab == screen && !Locked;
                Show(p.Group, activePanel);
                if (!activePanel && p.View.Group != null) Show(p.View.Group, false);
            }
            Show(lockGroup, Locked);
            if (Locked) { if (!scanning) IntroLock(); return; }
            var cur = CurrentPanel;
            if (cur == null) return;
            ShowView(cur);
            if (screen == VipTab && !plugin.Vip.IsVip(Player)) Island("BRAK VIP  /  WYSTAWA", VipGold);
        }

        private void AddStaffButtons()
        {
            if (Locked)
            {
                if (!scanning) active.Add(faceButton);
                return;
            }
            var cur = CurrentPanel;
            if (cur == null) return;
            foreach (var v in cur.Views)
            {
                ApplyVisibility(v.Tab, true);
                if (!v.Tab.Hidden) active.Add(v.Tab);
            }
            foreach (var b in cur.View.Buttons)
            {
                ApplyVisibility(b, !dataHidden.Contains(b));
                active.Add(b);
            }
        }

        private bool Can(string node)
        {
            if (node == null) return true;
            if (screen == VipTab) return Staff.Has(Player, node);
            return session != null && session.Has(node) && (node != Nodes.Cheat || Staff.OnDuty(Player));
        }

        private void ApplyVisibility(Btn b, bool wanted)
        {
            bool visible = wanted && (!needs.TryGetValue(b, out var node) || Can(node));
            b.Hidden = !visible;
            Show(b.Box, visible);
        }

        /// <summary>Widoczność z danych (np. pusty wiersz listy); uprawnienia sprawdza <see cref="ApplyVisibility"/>.</summary>
        private void Vis(Btn b, bool visible)
        {
            if (visible) dataHidden.Remove(b); else dataHidden.Add(b);
            ApplyVisibility(b, visible);
        }

        private bool IsStaffOn(Btn b) => lit.Contains(b) || CurrentPanel is { } p && !Locked && p.View.Tab == b;

        private void Lit(Btn b, bool on)
        {
            if (on == lit.Contains(b)) return;
            if (on) lit.Add(b); else lit.Remove(b);
            b.State = -1;
        }

        private void ShowView(StaffPanel panel)
        {
            var view = panel.View;
            if (view.Build != null)
            {
                var previous = accent;
                try
                {
                    accent = panel.Accent;
                    long stamp = System.Diagnostics.Stopwatch.GetTimestamp();
                    view.Group = NewLayer(505);
                    view.Build();
                    plugin.Admin.Sample("Panel budowa", stamp);
                    view.Build = null;
                }
                finally { accent = previous; }
            }
            foreach (var entry in panel.Views)
                if (entry.Group != null) Show(entry.Group, entry == view);
        }

        private void SwitchView(StaffPanel p, int index)
        {
            if (index < 0 || index >= p.Views.Count) return;
            if (!Can(p.Views[index].Node)) return;
            p.Current = index;
            foreach (var v in p.Views) v.Tab.State = -1;
            ShowView(p);
            confirmKey = null;
            UpdateActive();
            Refresh();
        }

        private void RefreshStaff(PlayerProfile profile)
        {
            if (Locked)
            {
                Set(lockClock, DateTime.Now.ToString("HH:mm") + "   /   " + (Round.IsLobby ? "LOBBY" : "RUNDA"));
                return;
            }
            var cur = CurrentPanel;
            if (cur == null) return;
            try { cur.View.Refresh?.Invoke(); }
            catch (Exception e) { Exiled.API.Features.Log.Error($"Panel {cur.View.Name}: {e}"); }
            if (cur.Tab == AdminTab) Set(cur.Views[2].Tab.Label, plugin.Reports.OpenCount > 0 ? $"ZGLOSZENIA {plugin.Reports.OpenCount}" : "ZGLOSZENIA");
        }

        /// <summary>Co klatkę: odliczanie potwierdzenia, migotanie kafelków blokady, Dynamic Island.</summary>
        private void StaffFrame()
        {
            if (confirmButton != null)
            {
                if (clock >= confirmUntil)
                {
                    Set(confirmButton.Label, confirmLabel);
                    confirmButton.State = -1;
                    confirmButton = null;
                    confirmKey = null;
                    Paint();
                }
                else
                {
                    Set(confirmButton.Label, $"POTWIERDZ  {Mathf.CeilToInt(confirmUntil - clock)}");
                    Ink(confirmButton.Label, confirmButton == focus ? Dark : Danger);
                    Edge(confirmButton.Box, Danger);
                }
            }
        }

        private void Confirm(Btn b, string key, Action run)
        {
            if (confirmKey == key && clock < confirmUntil)
            {
                Set(b.Label, confirmLabel);
                confirmButton = null;
                confirmKey = null;
                b.State = -1;
                run();
                Paint();
                return;
            }
            if (confirmButton != null) Set(confirmButton.Label, confirmLabel);
            confirmKey = key;
            confirmUntil = clock + 3f;
            confirmButton = b;
            confirmLabel = texts.TryGetValue(b.Label, out var t) ? t : "";
        }

        /// <summary>Akcja z panelu: wynik w Dynamic Island, błąd w logu zamiast zerwania menu.</summary>
        private void Do(string what, Func<string> action)
        {
            string result;
            try { result = action(); }
            catch (Exception e)
            {
                result = "Blad: " + e.Message;
                Exiled.API.Features.Log.Error($"Panel ({what}): {e}");
            }
            Island(result, CurrentPanel?.Accent ?? accent);
            Refresh();
        }

        private void Island(string text, Color color)
        {
            if (island == null) return;
            text = zCore.Display.PlainText.Clean(text ?? "").ToUpperInvariant();
            Set(islandText, text);
            Ink(islandText, color);
            Edge(island, color);
            float width = Mathf.Clamp(8 + text.Length * .62f, 14, 60);
            tweens.RemoveAll(t => (string)(t.Key as string) == "island-out");
            Animate("island", clock, .35f, k => { Display(island, Mathf.Min(1, k * 3)); Width(island, width * k); Display(islandText, k); }, true);
            Animate("island-out", clock + 2.4f, .3f, k => { Width(island, width * (1 - k)); Display(islandText, 1 - k); Display(island, 1 - k); }, true);
        }

        // ---- FaceID ----

        private void IntroLock()
        {
            scanning = false;
            Display(checkMark, 0);
            Display(scanLine, 0);
            Shift(lockGroup, 0, 0);
            Display(lockGroup, 1);
            Ink(faceButton.Label, Muted);
            Set(lockHint, "Najedz kursorem na FACE ID i kliknij");
            ScaleCorners(1);
        }

        private void ScaleCorners(float k)
        {
            float inset = 10 * (1 - k);
            for (int i = 0; i < 4; i++)
            {
                var c = corners[i];
                Shift(c, i % 2 == 0 ? inset : -inset, i < 2 ? inset : -inset);
            }
        }

        private void StartScan()
        {
            if (scanning || !Locked) return;
            scanning = true;
            UpdateActive();
            Set(lockHint, "SKANOWANIE...");
            float start = clock;
            Animate("face-narrow", start, .25f, k => ScaleCorners(1 - k * .6f + 0f), true);
            Display(scanLine, 1);
            Animate("face-scan", start, .8f, k =>
            {
                Shift(scanLine, 0, Mathf.PingPong(k * 2, 1) * 260f);

            });
            Animate("face-done", start + .82f, .01f, _ => FinishScan());
        }

        private void FinishScan()
        {
            Display(scanLine, 0);
            foreach (var c in corners) Edge(c, White);
            var access = Staff.Login(Player);
            bool allowed = access != null && (screen == AdminTab ? access.Has(Nodes.Panel) : access.Has(Nodes.Dev));
            if (!allowed)
            {
                if (access == null) Staff.End(Player, "BRAK DOSTEPU");
                scanning = false;
                ScaleCorners(1);
                Island("BRAK DOSTEPU", Danger);
                Set(lockHint, "Brak dostepu do tego panelu");
                Animate("face-shake", clock, .45f, k => Shift(faceBox, Mathf.Sin(k * 40) * 18 * (1 - k), 0));
                UpdateActive();
                return;
            }
            session = access;
            Animate("face-check", clock, .3f, k => { Display(checkMark, k); ScaleCorners(.4f + .6f * k); }, true);
            var rank = access.Top;
            Color rankColor = rank != null && ColorUtility.TryParseHtmlString(BadgeHex(rank.Color), out var rc) ? rc : AdminRed;
            Island($"Zalogowano  /  {(access.Owner ? "WLASCICIEL" : rank?.Name ?? "EKIPA")}  /  {Player.Nickname}", rankColor);
            Animate("lock-out", clock + .9f, .45f, k => { Shift(lockGroup, 0, -700 * k); Display(lockGroup, 1 - k); }, true);
            Animate("lock-done", clock + 1.4f, .01f, _ =>
            {
                scanning = false;
                ShowScreen();
                UpdateActive();
                Refresh();
            });
        }

        private void OnSessionEnded(Player who, string reason)
        {
            if (who != Player) return;
            session = null;
            if (screen is AdminTab or DevTab)
            {
                ShowScreen();
                UpdateActive();
                Island(reason, Danger);
            }
        }

        internal void DetachStaff() => Staff.SessionEnded -= OnSessionEnded;

        private static string BadgeHex(string color) => color switch
        {
            "red" => "#FF3B3B", "crimson" => "#DC143C", "tomato" => "#FF6448", "pink" => "#FF96DE", "deep_pink" => "#FF1493", "magenta" => "#FF0090",
            "orange" => "#FF9600", "yellow" => "#FAFF86", "cyan" => "#00B7EB", "aqua" => "#00FFFF", "lime" => "#BFFF00", "mint" => "#98FB98",
            "green" => "#228B22", "silver" => "#A0A0A0", "light_green" => "#32CD32", "emerald" => "#50C878", "blue_green" => "#4DFFB8", _ => "#FFFFFF",
        };

        // ================= ADMIN: widoki =================

        private List<Player> Listed()
        {
            var list = LobbyMenu.Lobby().ToList();
            list = filterMode switch
            {
                1 => list.Where(p => p.IsAlive).ToList(),
                2 => list.Where(p => p.IsDead).ToList(),
                3 => list.Where(Suspicious).ToList(),
                _ => list,
            };
            return sortMode switch
            {
                1 => list.OrderByDescending(p => p.Ping).ToList(),
                2 => list.OrderByDescending(p => plugin.Reports.Against(p.UserId)).ToList(),
                3 => list.OrderByDescending(p => Staff.Of(p).Weight).ToList(),
                _ => list.OrderBy(p => p.Role.Team).ThenBy(p => p.Nickname).ToList(),
            };
        }

        private bool Suspicious(Player p) => plugin.Moderation.HadBans(p.UserId) || plugin.Reports.Against(p.UserId) > 0 || plugin.Moderation.Stats(p).TeamKills > 0;

        private string Flags(Player p)
        {
            var parts = new List<string>();
            if (plugin.Moderation.HadBans(p.UserId)) parts.Add("BAN");
            int tk = plugin.Moderation.Stats(p).TeamKills;
            if (tk > 0) parts.Add("TK" + tk);
            int reports = plugin.Reports.Against(p.UserId);
            if (reports > 0) parts.Add("Z" + reports);
            if (plugin.Profiles.Get(p) is { } profile && profile.Level <= 1 && profile.Kills == 0) parts.Add("NOWY");
            return string.Join(" ", parts);
        }

        private static Color TeamColor(Team team) => team switch
        {
            Team.SCPs => Hex("#FF5468"), Team.FoundationForces => Hex("#5EA8FF"), Team.ChaosInsurgency => Hex("#4CCF6A"),
            Team.Scientists => Hex("#F2E27A"), Team.ClassD => Hex("#FF9A3C"), Team.Dead => Muted, _ => Soft,
        };

        private void SelectRow(int index)
        {
            var list = Listed();
            int i = listPage * staffRows.Count + index;
            if (i < list.Count) selected = list[i];
            gridMode = 0;
            Refresh();
        }

        private void RefreshPlayers()
        {
            var list = Listed();
            int pages = Math.Max(1, (list.Count + staffRows.Count - 1) / staffRows.Count);
            listPage %= pages;
            for (int i = 0; i < staffRows.Count; i++)
            {
                var b = staffRows[i];
                var p = list.ElementAtOrDefault(listPage * staffRows.Count + i);
                Vis(b, p != null);
                if (p == null) continue;
                string flags = Flags(p);
                Set(b.Label, (flags != "" ? flags + "  " : "") + Short(p.Nickname));
                var rank = Staff.Of(p).Top;
                Set(b.Arrow, $"{p.Role.Type}  /  {rank?.Tag ?? "-"}  /  {p.Ping} MS  /  {(int)(DateTime.UtcNow - Staff.Joined(p)).TotalMinutes} MIN");
                if (b.State != 2) Ink(b.Arrow, TeamColor(p.Role.Team));
                Lit(b, p == selected);
            }
            Set(sortButton.Label, "SORT: " + SortNames[sortMode]);
            Set(filterButton.Label, "FILTR: " + FilterNames[filterMode]);
            Set(pageButton.Label, $"STRONA {listPage + 1} / {pages}");
            string reason = Reason();
            Set(reasonButton.Label, "POWOD: " + reason.ToUpperInvariant());

            if (selected == null || !selected.IsConnected)
            {
                selected = null;
                Set(cardName, "Wybierz gracza");
                Set(cardFlags, "");
                Set(cardId, "Lista po lewej, kliknij wiersz");
                Set(cardMeta, "");
                Fill(historyRows, "HISTORIA KAR", "", Array.Empty<(string, string)>());
                Fill(statRows, "RUNDA I NOTATKI", "", Array.Empty<(string, string)>());
                foreach (var b in grid) Vis(b, false);
                return;
            }
            var t = selected;
            var profile = plugin.Profiles.Get(t);
            var access = Staff.Of(t);
            Set(cardName, t.Nickname);
            Set(cardFlags, Flags(t));
            Set(cardId, t.UserId);
            Set(cardMeta, $"{access.Top?.Name ?? "Gracz"}   /   {(profile == null ? "-" : $"{(profile.Prestige > 0 ? $"P{profile.Prestige} " : "")}LVL {profile.Level}")}   /   {profile?.Coins ?? 0:N0} zC   /   {t.Role.Type}");
            Fill(historyRows, "HISTORIA KAR", $"{plugin.Moderation.History(t.UserId).Count()}",
                plugin.Moderation.History(t.UserId).Take(5).Select(h => ($"{h.At.ToLocalTime():dd.MM}  {h.Type.ToUpperInvariant()}  {h.Reason}", h.Admin)));
            var score = plugin.Report.Get(t.UserId);
            var stats = plugin.Moderation.Stats(t);
            var notes = plugin.Moderation.Notes(t.UserId);
            Fill(statRows, "RUNDA I NOTATKI", $"zgloszen {plugin.Reports.Against(t.UserId)}", new[]
            {
                ("Zabojstwa / teamkille", $"{score.Kills} / {stats.TeamKills}"),
                ("Obrazenia sojusznikom", $"{stats.AllyDamage:0}"),
                ("Ucieczki", score.Escapes.ToString()),
            }.Concat(notes.Take(2).Select(n => ($"{n.At.ToLocalTime():dd.MM} {n.Text}", n.Admin))));
            RefreshGrid();
        }

        private string Reason()
        {
            var list = plugin.Config.StaffReasons;
            if (reasonIndex < list.Count) return list[reasonIndex];
            string own = PlayerSettings.PanelText(Player);
            return string.IsNullOrWhiteSpace(own) ? "wlasny (wpisz .tekst w konsoli)" : own.Trim();
        }

        private (string Label, string Node, Action Run)[] Actions()
        {
            var t = selected;
            switch (gridMode)
            {
                case 1:
                    return Roles.Select(r => (r.ToString().ToUpperInvariant(), Nodes.Role, (Action)(() => Act(() => plugin.Moderation.Role(Player, t, r, roleInPlace == 1)))))
                        .Append((roleInPlace == 1 ? "W MIEJSCU" : "NA SPAWNIE", Nodes.Role, () => { roleInPlace = 1 - roleInPlace; Refresh(); }))
                        .Append(("WSTECZ", null, () => { gridMode = 0; Refresh(); })).ToArray();
                case 2:
                    var group = ItemGroups[itemCategory];
                    return group.Items.Select(i => (i.ToString().ToUpperInvariant(), Nodes.Items, (Action)(() => Act(() => plugin.Moderation.Give(Player, t, i)))))
                        .Append(("KAT: " + group.Name, Nodes.Items, () => { itemCategory = (itemCategory + 1) % ItemGroups.Length; Refresh(); }))
                        .Append(("WSTECZ", null, () => { gridMode = 0; Refresh(); })).ToArray();
            }
            string reason = Reason();
            return new (string, string, Action)[]
            {
                ("OSTRZEZ", Nodes.Warn, () => Act(() => plugin.Moderation.Warn(Player, t, reason))),
                (t.IsMuted ? "ODCISZ" : "MUTE", Nodes.Mute, () => Act(() => plugin.Moderation.Mute(Player, t, false))),
                (t.IsIntercomMuted ? "INTERKOM ON" : "INTERKOM OFF", Nodes.Mute, () => Act(() => plugin.Moderation.Mute(Player, t, true))),
                ("KICK", Nodes.Kick, () => Act(() => plugin.Moderation.Kick(Player, t, reason))),
                ("BAN 1 H", Nodes.Ban, () => Act(() => plugin.Moderation.Ban(Player, t, TimeSpan.FromHours(1), reason))),
                ("BAN 1 D", Nodes.Ban, () => Act(() => plugin.Moderation.Ban(Player, t, TimeSpan.FromDays(1), reason))),
                ("BAN 7 D", Nodes.Ban, () => Act(() => plugin.Moderation.Ban(Player, t, TimeSpan.FromDays(7), reason))),
                ("BAN 30 D", Nodes.Ban, () => Act(() => plugin.Moderation.Ban(Player, t, TimeSpan.FromDays(30), reason))),
                ("BAN PERM", Nodes.BanPerm, () => Act(() => plugin.Moderation.Ban(Player, t, null, reason))),
                ("ROLA", Nodes.Role, () => { gridMode = 1; Refresh(); }),
                ("PRZEDMIOT", Nodes.Items, () => { gridMode = 2; Refresh(); }),
                ("TP DO", Nodes.Teleport, () => Act(() => plugin.Moderation.TeleportTo(Player, t))),
                ("DO MNIE", Nodes.Teleport, () => Act(() => plugin.Moderation.Bring(Player, t))),
                ("HEAL", Nodes.Cheat, () => Act(() => plugin.Moderation.Heal(Player, t))),
                (t.IsGodModeEnabled ? "GOD OFF" : "GODMODE", Nodes.Cheat, () => Act(() => plugin.Moderation.God(Player, t))),
                (t.IsNoclipPermitted ? "NOCLIP OFF" : "NOCLIP", Nodes.Cheat, () => Act(() => plugin.Moderation.Noclip(Player, t))),
                (plugin.Moderation.IsFrozen(t) ? "ODMROZ" : "FREEZE", Nodes.Cheat, () => Act(() => plugin.Moderation.Freeze(Player, t))),
                ("+100 ZC", Nodes.Economy, () => Act(() => plugin.Moderation.Economy(Player, t, "dodaj", 100))),
                ("-100 ZC", Nodes.Economy, () => Act(() => plugin.Moderation.Economy(Player, t, "usun", 100))),
                ("+100 XP", Nodes.Economy, () => Act(() => plugin.Moderation.Economy(Player, t, "xp", 100))),
                ("RANGA", Nodes.RankGive, () => SwitchView(panels[AdminTab], 4)),
            };
        }

        private static readonly HashSet<string> Irreversible = new() { "KICK", "BAN 1 H", "BAN 1 D", "BAN 7 D", "BAN 30 D", "BAN PERM" };

        private void RefreshGrid()
        {
            var actions = Actions();
            for (int i = 0; i < grid.Count; i++)
            {
                var b = grid[i];
                bool used = i < actions.Length;
                if (used)
                {
                    var (label, node, run) = actions[i];
                    if (node != null) needs[b] = node; else needs.Remove(b);
                    if (confirmButton != b) Set(b.Label, label);
                    b.Run = Irreversible.Contains(label) ? () => Confirm(b, label + selected?.UserId, run) : run;
                }
                Vis(b, used);
            }
        }

        private void Grid(int index) => grid[index].Run?.Invoke();

        private void Act(Func<string> action) => Do("akcja", action);

        private void AddNote() => Do("notatka", () =>
        {
            if (selected == null) return "Wybierz gracza.";
            string text = PlayerSettings.PanelText(Player);
            if (string.IsNullOrWhiteSpace(text)) return "Najpierw wpisz w konsoli: .tekst [tresc].";
            plugin.Moderation.AddNote(Player, selected, text);
            return "Notatka zapisana.";
        });

        private string BroadcastText()
        {
            var list = plugin.Config.StaffBroadcasts;
            return broadcastIndex < list.Count ? list[broadcastIndex] : PlayerSettings.PanelText(Player);
        }

        private void RefreshRound()
        {
            var all = LobbyMenu.Lobby().ToList();
            int Count(Team t) => all.Count(p => p.Role.Team == t);
            var waves = Respawning.WaveManager.Waves.OfType<Respawning.Waves.TimeBasedWave>().ToList();
            float next = waves.Count == 0 ? -1 : waves.Min(w => w.Timer.TimeLeft);
            var elapsed = Round.ElapsedTime;
            Fill(roundInfo, "RUNDA", Round.IsLobby ? "LOBBY" : Round.IsEnded ? "KONIEC" : "TRWA", new[]
            {
                ("Czas rundy", $"{(int)elapsed.TotalMinutes:00}:{elapsed.Seconds:00}"),
                ("MTF / Ochrona", $"{Count(Team.FoundationForces)}"),
                ("Chaos", $"{Count(Team.ChaosInsurgency)}"),
                ("Klasa D / Naukowcy", $"{Count(Team.ClassD)} / {Count(Team.Scientists)}"),
                ("SCP", $"{Count(Team.SCPs)}"),
                ("Widzowie", $"{Count(Team.Dead)}"),
                ("Nastepny respawn", next < 0 ? "-" : $"{(int)next / 60}:{(int)next % 60:00}  {Exiled.API.Features.Respawn.NextKnownSpawnableFaction}"),
                ("Warhead", Exiled.API.Features.Warhead.IsDetonated ? "ZDETONOWANY" : Exiled.API.Features.Warhead.IsInProgress ? $"ODLICZA {Exiled.API.Features.Warhead.DetonationTimer:0}" : Exiled.API.Features.Warhead.Status.ToString()),
                ("Dekontaminacja", Exiled.API.Features.Map.DecontaminationState.ToString()),
                ("Event rundy", RoundEvents.GetName(plugin.RoundEvents.Current)),
                ("Zgloszenia otwarte", plugin.Reports.OpenCount.ToString()),
            });
            Set(lockRoundButton.Label, Round.IsLocked ? "ODBLOKUJ RUNDE" : "BLOKADA RUNDY");
            Lit(lockRoundButton, Round.IsLocked);
            Set(lockLobbyButton.Label, Round.IsLobbyLocked ? "ODBLOKUJ LOBBY" : "BLOKADA LOBBY");
            Lit(lockLobbyButton, Round.IsLobbyLocked);
            Set(cassieButton.Label, "CASSIE: " + Cassie[cassieIndex].ToUpperInvariant());
            string broadcast = BroadcastText();
            Set(broadcastButton.Label, (broadcastIndex < plugin.Config.StaffBroadcasts.Count ? "TEKST: " : "WLASNY: ") + (string.IsNullOrWhiteSpace(broadcast) ? "(wpisz .tekst w konsoli)" : broadcast).ToUpperInvariant());
            Set(eventButton.Label, "EVENT: " + RoundEvents.GetName(VipSystem.Votable[eventIndex]).ToUpperInvariant());
        }

        private void ReportAction(Func<Report, string> action) => Do("zgloszenie", () => selectedReport == null ? "Wybierz zgloszenie." : action(selectedReport));

        private void RefreshReports()
        {
            var open = plugin.Reports.Open.ToList();
            if (selectedReport != null && selectedReport.Verdict != "") selectedReport = null;
            for (int i = 0; i < reportRows.Count; i++)
            {
                var b = reportRows[i];
                var r = open.ElementAtOrDefault(i);
                Vis(b, r != null);
                if (r == null) continue;
                int same = open.Count(x => x.TargetId == r.TargetId);
                Set(b.Label, $"#{r.Id}  {Short(r.Target)}{(same > 1 ? $"  x{same}" : "")}");
                Set(b.Arrow, r.TakenBy != "" ? "BIERZE " + r.TakenBy.ToUpperInvariant() : r.Reason.ToUpperInvariant());
                Lit(b, r == selectedReport);
            }
            var s = selectedReport;
            Fill(reportInfo, s == null ? "BRAK WYBORU" : $"#{s.Id}", s == null ? $"otwarte {open.Count}" : $"{(DateTime.UtcNow - s.At).TotalMinutes:0} min temu", s == null
                ? new[] { ("Kliknij zgloszenie po lewej", "") }
                : new[]
                {
                    ("Zglaszajacy", s.Reporter), ("Zgloszony", s.Target), ("ID", s.TargetId), ("Powod", s.Reason),
                    ("Przejal", s.TakenBy == "" ? "nikt" : s.TakenBy), ("Zgloszen na gracza (24 h)", plugin.Reports.Against(s.TargetId).ToString()),
                });
        }

        private void RefreshAudit()
        {
            var timeline = plugin.Admin.Timeline;
            var actors = timeline.Select(e => e.Actor).Distinct().ToList();
            var types = timeline.Select(e => e.Type).Distinct().ToList();
            string actor = auditActor % (actors.Count + 1) == 0 ? null : actors[auditActor % (actors.Count + 1) - 1];
            string type = auditType % (types.Count + 1) == 0 ? null : types[auditType % (types.Count + 1) - 1];
            string target = auditPlayer ? selected?.Nickname : null;
            var rows = timeline.Where(e => (actor == null || e.Actor == actor) && (type == null || e.Type == type) && (target == null || e.Target == target)).ToList();
            int pages = Math.Max(1, (rows.Count + 13) / 14);
            auditPage %= pages;
            Set(auditActorButton.Label, "ADMIN: " + (actor ?? "WSZYSCY").ToUpperInvariant());
            Set(auditTypeButton.Label, "TYP: " + (type ?? "WSZYSTKIE").ToUpperInvariant());
            Set(auditPlayerButton.Label, "GRACZ: " + (auditPlayer ? selected?.Nickname ?? "(wybierz w GRACZE)" : "WSZYSCY").ToUpperInvariant());
            Set(auditPageButton.Label, $"STRONA {auditPage + 1} / {pages}");
            Fill(auditRows, "OS CZASU", $"{rows.Count} wpisow", rows.Skip(auditPage * 14).Take(14).Select(e =>
                ($"{e.At:dd.MM HH:mm}  {e.Actor}  >  {e.Target}   {e.Text}", (e.Ok ? "" : "BLAD  ") + e.Type.ToUpperInvariant())));
        }

        // ---- RANGI ----

        private IEnumerable<Rank> SortedRanks() => Staff.Book.Ranks.OrderByDescending(r => r.Weight);

        private IEnumerable<Grant> Members() => selectedRank == null ? Enumerable.Empty<Grant>() :
            Staff.Book.Grants.Where(g => g.RankId == selectedRank.Id).OrderBy(g => g.Until ?? DateTime.MaxValue);

        private void EditRank(Action<Rank> edit) => Do("ranga", () =>
        {
            var actor = Staff.Of(Player);
            if (selectedRank == null) return "Wybierz range.";
            if (!actor.Owner && selectedRank.Weight >= actor.Weight) return "Nie edytujesz rangi rownej albo wyzszej od swojej.";
            edit(selectedRank);
            Staff.ChangedAll();
            plugin.Admin.Audit(Player.Nickname, selectedRank.Name, "ranga", $"edycja: {selectedRank.Color} / waga {selectedRank.Weight}", true);
            return "Ranga zapisana.";
        });

        private void CreateRank() => Do("ranga", () =>
        {
            var template = RankBook.Template(TemplateIds[templateIndex]);
            var actor = Staff.Of(Player);
            if (template == null) return "Brak szablonu.";
            template.Weight = actor.Owner ? template.Weight : Math.Min(template.Weight, actor.Weight - 1);
            template.Nodes.RemoveAll(n => !Staff.Book.CanGiveNode(actor, n));
            int n = 2;
            string id = template.Id;
            while (Staff.Book.Find(id) != null) id = template.Id + n++;
            template.Id = id;
            template.Name += n > 2 ? $" {n - 1}" : "";
            Staff.Book.Ranks.Add(template);
            Staff.Save();
            selectedRank = template;
            plugin.Admin.Audit(Player.Nickname, template.Name, "ranga", "nowa z szablonu " + TemplateIds[templateIndex], true);
            return $"Nowa ranga: {template.Name}.";
        });

        private void ToggleNode(int index) => Do("uprawnienia", () =>
        {
            if (showPlayerNodes || selectedRank == null) return "Wybierz range.";
            if (!Can(Nodes.PermsEdit)) return "Brak uprawnienia zcore.perms.edit.";
            var (_, node, text) = Nodes.All.ElementAtOrDefault(nodePage * 12 + index);
            if (node == null) return "";
            var actor = Staff.Of(Player);
            if (!actor.Owner && selectedRank.Weight >= actor.Weight) return "Nie edytujesz rangi rownej albo wyzszej od swojej.";
            if (!Staff.Book.CanGiveNode(actor, node)) return "Nie dajesz wezla, ktorego sam nie masz.";
            bool had = selectedRank.Nodes.Remove(node);
            if (!had) selectedRank.Nodes.Add(node);
            Staff.ChangedAll();
            plugin.Admin.Audit(Player.Nickname, selectedRank.Name, "uprawnienia", (had ? "-" : "+") + node, true);
            return (had ? "Zabrano: " : "Dodano: ") + text;
        });

        private void GrantAction(Func<Grant, string> action) => Do("ranga", () => selectedGrant == null ? "Wybierz czlonka po prawej." : action(selectedGrant));

        private void RefreshRanks()
        {
            selectedRank ??= SortedRanks().FirstOrDefault();
            var ranks = SortedRanks().ToList();
            var now = DateTime.UtcNow;
            for (int i = 0; i < rankRows.Count; i++)
            {
                var b = rankRows[i];
                var r = ranks.ElementAtOrDefault(i);
                Vis(b, r != null);
                if (r == null) continue;
                Set(b.Label, r.Name);
                Set(b.Arrow, $"{r.Weight}  /  {Staff.Book.Members(r, now)}");
                if (b.State != 2 && ColorUtility.TryParseHtmlString(BadgeHex(r.Color), out var c)) Ink(b.Arrow, c);
                Lit(b, r == selectedRank);
            }
            Set(templateButton.Label, "SZABLON: " + TemplateIds[templateIndex].ToUpperInvariant());

            Set(nodeModeButton.Label, showPlayerNodes ? "POKAZ RANGE" : "UPRAWNIENIA GRACZA");
            Show(nodeInfo.Box, showPlayerNodes);
            var chain = selectedRank == null ? new List<(string Node, string Source)>() : Staff.Book.Chain(selectedRank).ToList();
            for (int i = 0; i < nodeRows.Count; i++)
            {
                var b = nodeRows[i];
                var entry = Nodes.All.ElementAtOrDefault(nodePage * 12 + i);
                Vis(b, !showPlayerNodes && entry.Node != null);
                if (showPlayerNodes || entry.Node == null) continue;
                bool own = selectedRank.Nodes.Contains(entry.Node);
                var from = chain.FirstOrDefault(c => RankBook.Matches(new[] { c.Node }, entry.Node));
                bool on = RankBook.Matches(chain.Select(c => c.Node), entry.Node);
                Set(b.Label, $"{entry.Category}  /  {entry.Text}");
                Set(b.Arrow, own ? "WL" : on ? from.Source.ToUpperInvariant() : "WYL");
                Lit(b, own);
                if (b.State != 2) Ink(b.Label, on ? White : Muted);
            }
            if (showPlayerNodes)
            {
                var who = selected ?? Player;
                var access = Staff.Of(who);
                Fill(nodeInfo, "WYNIKOWE: " + who.Nickname, access.Top?.Name ?? "Gracz",
                    access.Nodes.Take(11).Select(n => (n.Node, n.Source)));
            }

            var members = Members().ToList();
            if (selectedGrant != null && !members.Contains(selectedGrant)) selectedGrant = null;
            for (int i = 0; i < memberRows.Count; i++)
            {
                var b = memberRows[i];
                var g = members.ElementAtOrDefault(i);
                Vis(b, g != null);
                if (g == null) continue;
                Set(b.Label, (g.Trial ? "PROBA  " : "") + Short(g.Nick));
                Set(b.Arrow, g.Until == null ? "STALA" : $"{Math.Max(0, (g.Until.Value - now).TotalDays):0} D");
                if (b.State != 2) Ink(b.Arrow, g.Trial && g.Until - now < TimeSpan.FromDays(2) ? Danger : Muted);
                Lit(b, g == selectedGrant);
            }
            Set(lengthButton.Label, "CZAS: " + RankLengths[rankLength].Name);
            Set(rankReasonButton.Label, "POWOD: " + (plugin.Config.StaffRankReasons.ElementAtOrDefault(rankReason) ?? "-").ToUpperInvariant());
            Set(trialButton.Label, rankTrial ? $"PROBA {plugin.Config.StaffTrialDays} D: TAK" : "PROBA: NIE");
            Lit(trialButton, rankTrial);
        }

        private void RefreshDuty()
        {
            bool on = Staff.OnDuty(Player);
            Set(dutyBig, on ? "NA SLUZBIE" : "POZA SLUZBA");
            Ink(dutyBig, on ? Ok : Muted);
            Set(dutySub, $"{Staff.DutyHours(Player):0.0} H NA SLUZBIE LACZNIE");
            Fill(dutyRows, "EKIPA", "", LobbyMenu.Lobby().Where(p => Staff.Of(p).Weight >= 30).OrderByDescending(p => Staff.Of(p).Weight)
                .Select(p => ($"{Staff.Of(p).Top?.Name ?? "Wlasciciel"}  {p.Nickname}", $"{(Staff.OnDuty(p) ? "SLUZBA" : "POZA")}  {Staff.DutyHours(p):0.0} H")));
        }

        // ================= DEV: widoki =================

        private void RefreshDash()
        {
            float tps = (float)Exiled.API.Features.Server.SmoothTps, max = Mathf.Max(1, (float)Exiled.API.Features.Server.MaxTps);
            Set(tpsBig, $"{tps:0.0}");
            Ink(tpsBig, tps < max * .7f ? Danger : DevViolet);
            Set(tpsSub, $"MAX {max:0}  /  KLATKA {Exiled.API.Features.Server.Frametime:0.0} MS");
            int i = 0;
            foreach (float v in plugin.Dev.TpsHistory())
            {
                var bar = spark[i++];
                float h = v <= 0 ? 2 : Mathf.Clamp(v / max * 100, 4, 100);
                if (Changed((bar, "spark"), Mathf.Round(h))) bar.Size.Height = Length.Percent(Mathf.Round(h));
                Tone(bar, v > 0 && v < max * .7f ? Danger : DevViolet);
            }
            var up = DateTime.Now - plugin.Dev.Started;
            Fill(dashRows, "KOSZT PETLI (MS)", "", plugin.Admin.Measurements().Where(m => m.Label is not ("Odstep ruchu" or "DK potwierdzenie")).OrderByDescending(m => m.Label is "Menu" or "GPS" or "HUD" or "DisplayKit").Take(6).Select(m => (m.Label, m.Text))
                .Concat(new[]
                {
                    ("Pamiec GC", $"{plugin.Dev.HeapMb} MB"),
                    ("Uptime", $"{(int)up.TotalHours} h {up.Minutes:00} m"),
                    ("Gracze", $"{LobbyMenu.Lobby().Count()} / {Exiled.API.Features.Server.MaxPlayerCount}"),
                }));
            int errors = plugin.Profiles.SaveErrors;
            Tone(dbLamp, errors > 0 ? Danger : Ok);
            Fill(dbRows, "BAZA", errors > 0 ? "BLEDY ZAPISU" : "OK", new[]
            {
                ("Kolejka zapisow", plugin.Profiles.PendingSaves.ToString()),
                ("Ostatni zapis", plugin.Profiles.LastSave == default ? "-" : plugin.Profiles.LastSave.ToString("HH:mm:ss")),
                ("Bledy zapisu", errors.ToString()),
                ("Wyjatki (1 h)", plugin.Dev.ExceptionsLastHour.ToString()),
                ("Wersje", plugin.Dev.Versions),
                ("Serwer", plugin.Config.StaffServerId),
            });
        }

        private static readonly string[] ModeCycle = { "on", "off", "staff", "25", "50" };

        private void CycleModule(int index) => Do("modul", () =>
        {
            var (id, name) = StaffSystem.Modules[index];
            string next = ModeCycle[(Array.IndexOf(ModeCycle, Staff.Mode(id)) + 1) % ModeCycle.Length];
            Staff.SetMode(id, next, Player.Nickname);
            return $"{name}: {ModeName(next)}";
        });

        private static string ModeName(string mode) => mode switch { "on" => "WL", "off" => "WYL", "staff" => "TYLKO EKIPA", _ => mode + "% GRACZY" };

        private void RefreshModules()
        {
            for (int i = 0; i < moduleRows.Count; i++)
            {
                var b = moduleRows[i];
                var (id, name) = StaffSystem.Modules[i];
                string mode = Staff.Mode(id);
                Set(b.Label, name);
                Set(b.Arrow, ModeName(mode));
                if (b.State != 2) Ink(b.Arrow, mode == "on" ? Ok : mode == "off" ? Danger : VipGold);
                Lit(b, mode == "on");
            }
        }

        private void Knob(int index, int direction) => Do("config", () =>
        {
            var knob = plugin.Dev.Knobs.ElementAtOrDefault(knobPage * knobRows.Count + index);
            if (knob == null) return "";
            plugin.Dev.Nudge(knob, direction, Player.Nickname);
            return $"{knob.Name}: {knob.Get()}";
        });

        private void RefreshKnobs()
        {
            var knobs = plugin.Dev.Knobs;
            int pages = Math.Max(1, (knobs.Count + knobRows.Count - 1) / knobRows.Count);
            knobPage %= pages;
            for (int i = 0; i < knobRows.Count; i++)
            {
                var k = knobs.ElementAtOrDefault(knobPage * knobRows.Count + i);
                Vis(knobRows[i], k != null);
                Vis(knobMinus[i], k != null);
                Vis(knobPlus[i], k != null);
                if (k == null) continue;
                int v = k.Get();
                Set(knobRows[i].Label, k.Name);
                Set(knobRows[i].Arrow, v == k.Original ? v.ToString() : $"{v}   (PLIK {k.Original})");
                if (knobRows[i].State != 2) Ink(knobRows[i].Arrow, v == k.Original ? Muted : VipGold);
            }
        }

        private void RefreshPlugins()
        {
            var list = plugin.Dev.Plugins.ToList();
            for (int i = 0; i < pluginRows.Count; i++)
            {
                var b = pluginRows[i];
                var pl = list.ElementAtOrDefault(i);
                Vis(b, pl != null);
                if (pl == null) continue;
                Set(b.Label, pl.Name);
                Set(b.Arrow, $"{pl.Version}  /  {(pl.Config.IsEnabled ? "WL" : "WYL PO RESTARCIE")}");
                Lit(b, i == pluginIndex);
            }
            var cur = list.ElementAtOrDefault(pluginIndex);
            Fill(pluginInfo, cur?.Name ?? "-", cur == null ? "" : cur.Prefix, cur == null ? Array.Empty<(string, string)>() : new[]
            {
                ("Wersja", cur.Version.ToString()), ("Autor", cur.Author ?? "-"), ("Wlaczony", cur.Config.IsEnabled ? "tak" : "nie, po restarcie"),
                ("Cudze pluginy", "tylko wylaczenie po restarcie"),
            });
            Set(restartRoundButton.Label, plugin.Dev.RestartAfterRound ? "RESTART PO RUNDZIE: TAK" : "RESTART PO RUNDZIE");
            Lit(restartRoundButton, plugin.Dev.RestartAfterRound);
            Fill(exceptionRows, "WYJATKI WG MIEJSCA", $"{plugin.Dev.ExceptionsLastHour} / 1 h", plugin.Dev.TopExceptions().Take(6).Select(e => (e.Place, "x" + e.Count)));
        }

        private void RefreshConsole()
        {
            Set(consoleFilterButton.Label, consoleFilter == 1 ? "TYLKO BLEDY" : "WSZYSTKO");
            Lit(consoleFilterButton, consoleFilter == 1);
            Set(consoleCoreButton.Label, consoleCore ? "TYLKO ZCORE" : "WSZYSTKIE PLUGINY");
            Lit(consoleCoreButton, consoleCore);
            var lines = plugin.Dev.Lines(consoleFilter == 1, consoleCore);
            Fill(consoleRows, "OSTATNIE LOGI", $"{lines.Count}", lines.Take(16).Select(l => (l.Length > 2 ? l.Substring(2) : l, l.Length > 0 ? l.Substring(0, 1) : "")));
        }

        private void RefreshMaintenance()
        {
            bool on = Staff.Data.Maintenance;
            if (confirmButton != maintenanceButton) Set(maintenanceButton.Label, on ? "ZAKONCZ PRZERWE TECHNICZNA" : "PRZERWA TECHNICZNA");
            Lit(maintenanceButton, on);
            Fill(backupRows, "OSTATNIE", "", plugin.Dev.Backups().Select(b => (b, "")));
        }

        // ================= VIP: widoki =================

        private void RefreshVipStatus()
        {
            string level = plugin.Vip.Level(Player);
            var (until, since) = plugin.Vip.Expiry(Player);
            Set(vipLevel, level == "" ? "BRAK VIP" : level);
            Ink(vipLevel, level == "" ? Muted : VipGold);
            if (level == "") Set(vipExpire, "Klasa tygodnia jest dla wszystkich. Reszta to wystawa.");
            else if (until == null) Set(vipExpire, $"{level}  /  NA STALE");
            else Set(vipExpire, $"{level}  /  WYGASA ZA {Math.Max(0, (until.Value - DateTime.UtcNow).TotalDays):0} DNI");
            float left = until == null || since == null ? (level == "" ? 0 : 100) :
                Mathf.Clamp01((float)((until.Value - DateTime.UtcNow).TotalSeconds / Math.Max(1, (until.Value - since.Value).TotalSeconds))) * 100;
            Width(vipBar, left);
            Set(vipInfo, plugin.Config.VipInfo);
            var weekly = plugin.Vip.Weekly;
            Fill(weeklyRows, weekly.Name.ToUpperInvariant(), string.Join(", ", weekly.Roles.Select(r => r.ToString())), new[] { ("Zaleta", weekly.Pro), ("Wada", weekly.Con), ("Wybor", "zakladka KLASA") });
            var sponsors = Staff.Book.Grants.Where(g => g.Until == null || g.Until > DateTime.UtcNow)
                .Select(g => (Grant: g, Rank: Staff.Book.Find(g.RankId))).Where(x => x.Rank != null && Staff.Book.Chain(x.Rank).Any(n => n.Node == Nodes.Sponsor || n.Node == Nodes.Patron))
                .OrderByDescending(x => x.Rank.Weight).Take(12).ToList();
            Fill(wallRows, "DZIEKUJEMY", plugin.Config.VipPatronRoom == "" ? "" : "pokoj: " + plugin.Config.VipPatronRoom,
                sponsors.Count == 0 ? new[] { ("Jeszcze nikt", "") } : sponsors.Select(x => (x.Grant.Nick, x.Rank.Name.ToUpperInvariant())));
        }

        private void RefreshClass()
        {
            var c = plugin.Vip.Classes[classIndex % plugin.Vip.Classes.Count];
            bool can = plugin.Vip.CanUse(Player, c), weekly = c == plugin.Vip.Weekly;
            bool picked = Staff.Data.Vip.TryGetValue(Player.UserId, out var choice) && choice.Class == c.Id;
            Set(classIcon, c.Icon);
            Set(className, c.Name.ToUpperInvariant());
            Set(classRoles, string.Join("  /  ", c.Roles.Select(r => r.ToString().ToUpperInvariant())));
            Set(classPro, "+  " + c.Pro);
            Set(classCon, "-  " + c.Con);
            Set(classState, picked ? "WYBRANA" : weekly ? "KLASA TYGODNIA  /  DLA WSZYSTKICH" : can ? $"{classIndex + 1} / {plugin.Vip.Classes.Count}" : "ZABLOKOWANA  /  VIP");
            Ink(classState, can ? VipGold : Muted);
            Set(pickButton.Label, picked ? "ODZNACZ" : can ? "WYBIERZ" : "TYLKO VIP");
            Vis(pickButton, can);
        }

        private void RefreshLook()
        {
            var access = Staff.Of(Player);
            var choice = plugin.Vip.Choice(Player);
            string badge = choice.Badge != "" ? choice.Badge : access.Top?.Color ?? "yellow";
            if (ColorUtility.TryParseHtmlString(BadgeHex(badge), out var bc)) { Ink(previewTag, bc); Tone(previewSwatch, bc); }
            Set(previewTag, access.Top?.Tag ?? "VIP");
            Set(previewNick, Player.Nickname);
            foreach (var b in badgeButtons) Lit(b, texts.TryGetValue(b.Label, out var t) && string.Equals(t, badge, StringComparison.OrdinalIgnoreCase));
            for (int i = 0; i < themeButtons.Count; i++) Lit(themeButtons[i], VipSystem.Themes[i] == choice.Theme);
            Set(gradientButton.Label, choice.Gradient ? "ANIMOWANY GRADIENT: WL (SPONSOR)" : "ANIMOWANY GRADIENT (SPONSOR)");
            Lit(gradientButton, choice.Gradient);
            // Podgląd motywu na kursorze: tło podglądu przyjmuje kolor przycisku motywu.
            int hover = themeButtons.IndexOf(focus);
            if (hover >= 0 && ColorUtility.TryParseHtmlString(VipSystem.Themes[hover] == "" ? PlayerSettings.Accent(Player) : VipSystem.Themes[hover], out var hc)) Tone(previewSwatch, hc);
        }

        private void RefreshPerks()
        {
            var a = Staff.Of(Player);
            string Mark(string node) => a.Has(node) ? "TAK" : "ZABLOKOWANE";
            Fill(perkRows, "KORZYSCI", plugin.Vip.Level(Player) == "" ? "BRAK VIP" : plugin.Vip.Level(Player), new[]
            {
                ("VIP  /  klasy specjalne (wybor w lobby)", Mark(Nodes.VipClass)),
                ("VIP  /  kolor odznaki, motyw menu, efekty zabojstw", Mark(Nodes.VipCosmetic)),
                ($"VIP  /  +{plugin.Config.VipXpPercent}% XP i 2 glosy na event", Mark(Nodes.VipBonus)),
                ("VIP  /  rezerwowany slot i pominiecie intro", Mark(Nodes.Vip)),
                ("SPONSOR  /  animowany gradient odznaki", Mark(Nodes.Sponsor)),
                ("SPONSOR  /  ogloszenie wejscia na serwer", Mark(Nodes.Sponsor)),
                ("SPONSOR  /  miejsce na scianie sponsorow", Mark(Nodes.Sponsor)),
                ("PATRON  /  wspolprojektowana klasa specjalna", Mark(Nodes.Patron)),
                ("PATRON  /  nazwa pokoju na minimapie na sezon", Mark(Nodes.Patron)),
                ("WSZYSCY  /  klasa tygodnia", "TAK"),
            });
        }

        private void RefreshVote()
        {
            var mine = plugin.Vip.Voted(Player);
            for (int i = 0; i < voteButtons.Count; i++)
            {
                var b = voteButtons[i];
                Set(b.Label, RoundEvents.GetName(VipSystem.Votable[i]).ToUpperInvariant());
                if (b.Sub != null) Set(b.Sub, $"{plugin.Vip.Tally(i)} GLOSOW");
                Lit(b, mine == VipSystem.Votable[i]);
            }
            Fill(voteRows, "ZASADY", "", new[]
            {
                ("Wygrywa event z najwieksza liczba glosow", ""),
                ("Glos VIP liczy sie podwojnie", plugin.Vip.IsVip(Player) ? "MASZ 2" : "MASZ 1"),
                ("Twoj glos", mine == null ? "-" : RoundEvents.GetName(mine.Value)),
            });
        }
    }

    internal static class DisplayExtensions
    {
        public static T Also<T>(this T value, Action<T> action)
        {
            action(value);
            return value;
        }
    }
}

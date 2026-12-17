using System;
using System.Collections.Generic;
using System.Linq;
using DisplayKit.Elements;
using DisplayKit.Enums;
using UnityEngine;
using UnityEngine.UIElements;
using zCore.Data;

namespace zCore.Features
{
    /// <summary>
    /// Zakładki HUD (wygląd i części HUD), PASS (oś tierów z nagrodami) i SKILLE (drzewko umiejętności).
    /// Każda powstaje przy pierwszym wejściu, a wszystko zapisuje się w profilu.
    /// </summary>
    internal sealed partial class MenuView
    {
        private const int PassColumns = 8, SkillTiles = 10;
        private static readonly string[] SizeNames = { "MALY", "SREDNI", "DUZY" };
        private static readonly string[] AnchorNames = { "DOL", "NISKO", "GORA" };

        private DisplayElement hudGroup, passGroup, skillGroup;
        private DisplayText notice;

        // ---- HUD ----
        private readonly List<Btn> swatches = new(), sizes = new(), anchors = new();
        private readonly List<Toggle> partRows = new();
        private Toggle hideRow, compactRow;
        private zCore.Display.HudView preview;
        private DisplayElement previewStage;

        // ---- PASS ----
        private DisplayText passTier, passSub, passXp, premTitle, premNote;
        private DisplayElement passFill;
        private Btn premButton, claimButton, prevButton, nextButton;
        private readonly List<PassColumn> passCols = new();
        private int passStart = -1;

        private sealed class PassColumn
        {
            public DisplayElement Box, Top, Free, Prem;
            public DisplayText Tier, FreeText, FreeState, PremText, PremState;
        }

        // ---- SKILLE ----
        private readonly List<Btn> branchButtons = new();
        private readonly List<(Btn Button, DisplayElement[] Pips)> skillTiles = new();
        private DisplayText freeBig, freeNote, branchTitle, branchNote;
        private int branch;
        private readonly List<Skill> branchSkills = new();

        private bool IsExtra(int s) => s is HudTab or PassTab or SkillTab;

        private void EnsureExtra()
        {
            if (screen == HudTab && hudGroup == null) BuildHud();
            if (screen == PassTab && passGroup == null) BuildPass();
            if (screen == SkillTab && skillGroup == null) BuildSkills();
        }

        private void ShowExtra()
        {
            EnsureExtra();
            if (hudGroup != null) Show(hudGroup, screen == HudTab);
            if (passGroup != null) Show(passGroup, screen == PassTab);
            if (skillGroup != null) Show(skillGroup, screen == SkillTab);
            Set(notice, "");
        }

        /// <summary>Krótki komunikat nad stopką: menu zasłania powiadomienia, więc wynik akcji pokazuje się tutaj.</summary>
        private void Note(string text, bool good)
        {
            Set(notice, text.ToUpperInvariant());
            Ink(notice, good ? accent : Danger);
            Animate(notice, clock, .2f, k => { Display(notice, k); Shift(notice, 0, 8 * (1 - k)); }, true);
        }

        private void AddExtraButtons()
        {
            if (screen == HudTab && hudGroup != null)
            {
                active.AddRange(swatches);
                active.AddRange(sizes);
                active.AddRange(anchors);
                active.Add(hideRow.Button);
                active.Add(compactRow.Button);
                active.AddRange(partRows.Select(r => r.Button));
            }
            if (screen == PassTab && passGroup != null) { active.Add(prevButton); active.Add(nextButton); active.Add(claimButton); active.Add(premButton); }
            if (screen == SkillTab && skillGroup != null)
            {
                active.AddRange(branchButtons);
                var profile = plugin.Profiles.Get(Player);
                if (profile != null)
                    for (int i = 0; i < skillTiles.Count && i < branchSkills.Count; i++)
                        if (Learnable(profile, branchSkills[i])) active.Add(skillTiles[i].Button);
            }
        }

        private bool IsExtraOn(Btn b)
        {
            if (screen != HudTab) return screen == SkillTab && branchButtons.IndexOf(b) == branch;
            var c = plugin.Profiles.Get(Player)?.Career;
            if (c == null) return false;
            int sw = swatches.IndexOf(b);
            if (sw >= 0) return PlayerSettings.Palette[sw].Hex.Equals(PlayerSettings.Accent(Player), StringComparison.OrdinalIgnoreCase);
            int si = sizes.IndexOf(b), ai = anchors.IndexOf(b);
            return si >= 0 && c.HudSize == si || ai >= 0 && c.HudAnchor == ai;
        }

        private void Repaint(IEnumerable<Btn> buttons)
        {
            foreach (var b in buttons) b.State = -1;
            Paint();
        }

        private Toggle ToggleRow(DisplayElement parent, float x, float y, float w, float h, string label, string note, Action run)
        {
            var b = new Btn { Area = new Rect(x, y, w, h), Kind = Kind.Normal, Run = run, Accent = accent };
            b.Box = Fill(Abs(parent, x, y, w, h), Panel, 1, PanelLine, 6);
            var text = Abs(b.Box, 0, 0, 72, 100);
            text.Flex.Direction = FlexDirection.Column;
            text.Align.JustifyContent = Justify.Center;
            text.Spacing.PaddingLeft = 22f;
            b.Label = Txt(text, label, 16, White, FontType.RobotoMonoBold, 1);
            if (note != null)
            {
                b.Sub = Txt(text, note, 12, Muted, FontType.RobotoMedium);
                b.Sub.Spacing.MarginTop = 3f;
            }
            var right = Row(Abs(b.Box, 60, 0, 40, 100), Justify.FlexEnd);
            right.Spacing.PaddingRight = 20f;
            b.Arrow = Txt(right, "", 12, Muted, FontType.RobotoMonoBold, 2);
            b.Arrow.Spacing.MarginRight = 14f;
            var track = Fill(right.AddElement(), Track, 0, Clear, 12);
            track.Size.Width = 46f;
            track.Size.Height = 24f;
            var knob = Fill(Px(track, 3, 3, 18, 18), White, 2, Dark, 9);
            return new Toggle { Button = b, Track = track, Knob = knob };
        }

        private void SetToggle(Toggle t, bool on)
        {
            Set(t.Button.Arrow, on ? "WL" : "WYL");
            Tone(t.Track, on ? accent : Track);
            var knob = t.Knob;
            bool first = !numbers.ContainsKey((knob, "on"));
            if (!Changed((knob, "on"), on ? 1 : 0)) return;
            if (first) Shift(knob, on ? 22 : 0, 0);
            else Animate(knob, clock, .18f, k => Shift(knob, on ? 22 * k : 22 * (1 - k), 0), true);
        }

        private Btn Chip(DisplayElement parent, float x, float y, float w, float h, string label, Action run)
        {
            var b = Button(parent, x, y, w, h, label, null, run, 15, Kind.Normal);
            return b;
        }

        // ================= HUD =================

        private void BuildHud()
        {
            hudGroup = NewLayer(505);

            Caption(Abs(hudGroup, 4, 13.2f, 46, 3.2f), 90).Content = "PODGLAD";
            previewStage = Fill(Abs(hudGroup, 4, 17.6f, 46, 13f), Hex("#081016", .92f), 1, PanelLine, 8);
            preview = new zCore.Display.HudView(previewStage);

            Caption(Abs(hudGroup, 4, 33.2f, 46, 3.2f), 90).Content = "KOLOR";
            for (int i = 0; i < PlayerSettings.Palette.Length; i++)
            {
                int index = i;
                var (n, hex) = PlayerSettings.Palette[i];
                float x = 4 + i % 4 * 11.6f, y = 37.4f + i / 4 * 7.6f;
                var b = Chip(hudGroup, x, y, 11f, 6.8f, n, () => SetColor(index));
                var dot = Fill(Px(b.Box, 14, 0, 22, 16), Hex(hex), 1, Dark, 5);
                dot.Position.Top = Length.Percent(50);
                dot.Transform.Translate = new Translate(0, -7);
                b.Label.Spacing.MarginLeft = 18f;
                swatches.Add(b);
            }

            Caption(Abs(hudGroup, 4, 53.4f, 22.4f, 3.2f), 30).Content = "ROZMIAR";
            Caption(Abs(hudGroup, 27.6f, 53.4f, 22.4f, 3.2f), 30).Content = "POZYCJA";
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                sizes.Add(Chip(hudGroup, 4 + i * 7.6f, 57.6f, 7.2f, 6.4f, SizeNames[i], () => SetSize(index)));
                anchors.Add(Chip(hudGroup, 27.6f + i * 7.6f, 57.6f, 7.2f, 6.4f, AnchorNames[i], () => SetAnchor(index)));
            }
            hideRow = ToggleRow(hudGroup, 4, 66.4f, 46, 7.6f, "HUD WIDOCZNY", "Wylaczony: zostaja tylko powiadomienia", () => Career(c => c.HideHud = !c.HideHud));
            compactRow = ToggleRow(hudGroup, 4, 75, 46, 7.6f, "TRYB KOMPAKTOWY", "Wezszy panel bez misji i znacznikow", () => Career(c => c.Compact = !c.Compact));

            Caption(Abs(hudGroup, 53, 13.2f, 43, 3.2f), 80).Content = "ELEMENTY HUD";
            for (int i = 0; i < Hud.Parts.Length; i++)
            {
                string key = Hud.Parts[i].Key;
                partRows.Add(ToggleRow(hudGroup, 53, 17.6f + i * 7.6f, 43, 7f, Hud.Parts[i].Name, Hud.Parts[i].Note,
                    () => Career(c => { if (!c.HudHidden.Remove(key)) c.HudHidden.Add(key); })));
            }
        }

        private void Career(Action<Career> change)
        {
            var profile = plugin.Profiles.Get(Player);
            if (profile == null) return;
            change(profile.Career);
            plugin.Profiles.Save(profile);
            Repaint(active);
            Refresh();
        }

        private void SetColor(int index)
        {
            Career(c => c.HudColor = index == 0 ? "" : PlayerSettings.Palette[index].Hex);
            Note("Kolor zapisany  ·  menu zmieni go po ponownym otwarciu", true);
        }

        private void SetSize(int index) => Career(c => c.HudSize = index);

        private void SetAnchor(int index) => Career(c => c.HudAnchor = index);

        private void RefreshHud(PlayerProfile profile)
        {
            var c = profile.Career;
            preview.Apply(plugin.Hud.State(Player, profile), clock, true);
            Display(previewStage, c.HideHud ? .35f : 1);

            SetToggle(hideRow, !c.HideHud);
            SetToggle(compactRow, c.Compact);
            for (int i = 0; i < partRows.Count; i++) SetToggle(partRows[i], !c.HudHidden.Contains(Hud.Parts[i].Key));
        }

        // ================= PASS =================

        private void BuildPass()
        {
            passGroup = NewLayer(505);
            var head = Fill(Abs(passGroup, 4, 13.2f, 58, 19f), Panel, 1, PanelLine, 8);
            head.Spacing.PaddingLeft = 30f;
            head.Spacing.PaddingTop = 22f;
            head.Spacing.PaddingRight = 30f;
            Fill(Abs(head, 0, 0, 22, 0), accent).Size.Height = 3f;
            Txt(Center(Abs(head, 69, 13, 30, 48)), "PASS", 70, Tint(.06f), FontType.RobotoBold, 5);
            passSub = Txt(head, "", 14, Muted, FontType.RobotoMonoBold, 3);
            var row = Row(head.AddElement());
            row.Align.AlignItems = Align.FlexEnd;
            passTier = Txt(row, "", 64, White, FontType.RobotoBold);
            passXp = Txt(row, "", 16, accent, FontType.RobotoMonoBold, 1);
            passXp.Spacing.MarginLeft = 20f;
            passXp.Spacing.MarginBottom = 14f;
            var track = Fill(head.AddElement(), Track, 0, Clear, 4);
            track.Size.Height = 8f;
            track.Spacing.MarginTop = 10f;
            passFill = Fill(track.AddElement(), accent, 0, Clear, 4);
            passFill.Size.Height = Length.Percent(100);

            var prem = Fill(Abs(passGroup, 63.4f, 13.2f, 32.6f, 19f), Hex("#1a140a", .94f), 2, Gold, 8);
            prem.Spacing.PaddingLeft = 26f;
            prem.Spacing.PaddingTop = 20f;
            Fill(Abs(prem, 0, 12, .7f, 76), Gold);
            premTitle = Txt(prem, "PREMIUM", 30, Gold, FontType.RobotoBold, 4);
            premNote = Txt(prem, "", 14, Soft, FontType.RobotoMonoMedium, 1);
            premNote.Spacing.MarginTop = 6f;
            premButton = Button(passGroup, 65, 24.4f, 29.4f, 5.6f, "", null, BuyPremium, 16, Kind.Primary);
            premButton.Accent = Gold;
            Edge(premButton.Box, Gold);

            float colW = 92f / PassColumns;
            for (int i = 0; i < PassColumns; i++)
            {
                float x = 4 + i * colW;
                var col = new PassColumn { Box = Abs(passGroup, x, 35.2f, colW - .8f, 45) };
                col.Top = Fill(Abs(col.Box, 0, 0, 100, 0), Track, 0, Clear, 2);
                col.Top.Size.Height = 4f;
                col.Tier = Txt(Center(Abs(col.Box, 0, 1.6f, 100, 8)), "", 20, White, FontType.RobotoMonoBold, 2);
                (col.Free, col.FreeText, col.FreeState) = RewardCard(col.Box, 11, Panel, PanelLine);
                (col.Prem, col.PremText, col.PremState) = RewardCard(col.Box, 56, Hex("#171209", .94f), new Color(Gold.r, Gold.g, Gold.b, .45f));
                passCols.Add(col);
            }
            prevButton = Chip(passGroup, 4, 81.6f, 6, 5.6f, "◂", () => Scroll(-PassColumns + 1));
            nextButton = Chip(passGroup, 10.6f, 81.6f, 6, 5.6f, "▸", () => Scroll(PassColumns - 1));
            claimButton = Button(passGroup, 70, 81.6f, 26, 5.6f, "", null, ClaimPass, 18, Kind.Primary);
        }

        private (DisplayElement, DisplayText, DisplayText) RewardCard(DisplayElement col, float y, Color bg, Color line)
        {
            var box = Fill(Abs(col, 0, y, 100, 42), bg, 1, line, 6);
            Center(box);
            Txt(box, y > 50 ? "PREMIUM" : "FREE", 11, y > 50 ? Gold : accent, FontType.RobotoMonoBold, 2).Spacing.MarginBottom = 12f;
            box.Spacing.PaddingLeft = 8f;
            box.Spacing.PaddingRight = 8f;
            var text = Txt(box, "", 15, White, FontType.RobotoBold);
            text.Text.Align = TextAnchor.MiddleCenter;
            var state = Txt(box, "", 11, Muted, FontType.RobotoMonoBold, 2);
            state.Spacing.MarginTop = 8f;
            return (box, text, state);
        }

        private static string Short(PassReward r)
        {
            if (r.Extension != null) return Ui.Safe(r.Extension.Name);
            var parts = new List<string>();
            if (r.Coins > 0) parts.Add($"{r.Coins:N0} zC");
            if (r.Xp > 0) parts.Add($"{r.Xp:N0} XP");
            if (r.SkillPoints > 0) parts.Add($"+{r.SkillPoints} PKT");
            if (r.Item != ItemType.None) parts.Add(r.Item.ToString().ToUpperInvariant());
            return string.Join("\n", parts);
        }

        private void Scroll(int by)
        {
            var profile = plugin.Profiles.Get(Player);
            if (profile == null) return;
            passStart = Mathf.Clamp(PassFirst(profile) + by, 1, Math.Max(1, plugin.Pass.MaxTier - PassColumns + 1));
            Refresh();
        }

        private int PassFirst(PlayerProfile profile) => passStart > 0 ? passStart
            : Mathf.Clamp(plugin.Pass.GetTier(profile) - 1, 1, Math.Max(1, plugin.Pass.MaxTier - PassColumns + 1));

        private void ClaimPass()
        {
            var profile = plugin.Profiles.Get(Player);
            if (profile == null) return;
            var claimed = plugin.Pass.Claim(Player, profile, out string problem);
            if (claimed.Count > 0) plugin.Achievements.Check(Player);
            Note(claimed.Count > 0 ? $"Odebrano {claimed.Count} nagrod" + (problem != null ? "  ·  " + problem : "") : problem ?? "Nie masz nic do odebrania", claimed.Count > 0);
            Refresh();
        }

        private void BuyPremium()
        {
            var profile = plugin.Profiles.Get(Player);
            if (profile == null || profile.HasPremiumPass) return;
            Confirm(premButton, "premium", () =>
            {
                bool ok = plugin.Pass.TryBuyPremium(profile, out string error);
                Note(ok ? "Premium aktywne do konca sezonu" : error, ok);
                Refresh();
            });
        }

        private void RefreshPass(PlayerProfile profile)
        {
            var pass = plugin.Pass;
            int tier = pass.GetTier(profile), max = pass.MaxTier, per = Math.Max(1, plugin.Config.PassXpPerTier);
            long into = tier >= max ? per : profile.SeasonXp - (long)tier * per;
            Set(passSub, $"BATTLE PASS  ·  SEZON {plugin.Seasons.Number}  ·  KONIEC: {plugin.Seasons.TimeLeftText}".ToUpperInvariant());
            Set(passTier, $"TIER {tier}");
            Set(passXp, tier >= max ? "MAKSYMALNY TIER" : $"/ {max}     {into:N0} / {per:N0} XP");
            Width(passFill, Mathf.Clamp01((float)into / per) * 100);
            Set(premNote, profile.HasPremiumPass ? "AKTYWNE  ·  ZLOTY TOR NAGROD" : $"DRUGI TOR NAGROD  ·  {plugin.Config.PassPremiumPrice:N0} zC");
            Show(premButton.Box, !profile.HasPremiumPass);
            premButton.Hidden = profile.HasPremiumPass;
            if (confirmButton != premButton) Set(premButton.Label, "ODBLOKUJ PREMIUM");

            int available = pass.GetAvailable(profile).Count;
            Set(claimButton.Label, available > 0 ? $"ODBIERZ  ·  {available}" : "BRAK NAGROD");
            var rewards = pass.Rewards(profile).Where(r => r.Tier > 0).ToLookup(r => r.Tier);
            int first = PassFirst(profile);
            for (int i = 0; i < passCols.Count; i++)
            {
                var col = passCols[i];
                int t = first + i;
                bool exists = t <= max;
                Show(col.Box, exists);
                if (!exists) continue;
                bool reached = t <= tier, current = t == tier + 1 || (tier >= max && t == max);
                Set(col.Tier, t.ToString("00"));
                Ink(col.Tier, current ? accent : reached ? White : Muted);
                Tone(col.Top, reached ? accent : current ? Tint(.5f) : Track);
                Card(profile, rewards[t].FirstOrDefault(r => !r.Premium), reached, true, col.Free, col.FreeText, col.FreeState);
                Card(profile, rewards[t].FirstOrDefault(r => r.Premium), reached, profile.HasPremiumPass, col.Prem, col.PremText, col.PremState);
            }
        }

        private void Card(PlayerProfile profile, PassReward r, bool reached, bool owned, DisplayElement box, DisplayText text, DisplayText state)
        {
            bool premium = r?.Premium == true;
            if (r == null)
            {
                Set(text, "-");
                Set(state, "");
                Ink(text, Track);
                Display(box, .5f);
                return;
            }
            bool claimed = profile.ClaimedRewards.Contains(r.GetKey()), ready = reached && owned && !claimed;
            Set(text, Short(r));
            Set(state, claimed ? "ODEBRANE" : ready ? "DO ODEBRANIA" : !owned ? "PREMIUM" : "ZABLOKOWANE");
            Ink(text, claimed ? Muted : premium ? Gold : White);
            Ink(state, ready ? (premium ? Gold : accent) : Muted);
            Edge(box, ready ? (premium ? Gold : accent) : premium ? new Color(Gold.r, Gold.g, Gold.b, .35f) : PanelLine);
            Display(box, claimed ? .55f : reached || premium ? 1 : .8f);
        }

        // ================= SKILLE =================

        private void BuildSkills()
        {
            skillGroup = NewLayer(505);
            var branches = (SkillBranch[])Enum.GetValues(typeof(SkillBranch));
            Caption(Abs(skillGroup, 4, 13.2f, 22, 3.2f), 24).Content = "GALEZIE";
            for (int i = 0; i < branches.Length; i++)
            {
                int index = i;
                var b = Button(skillGroup, 4, 17.6f + i * 9.4f, 22, 8.6f, SkillTree.GetName(branches[i]).ToUpperInvariant(), "", () => SetBranch(index), 19, Kind.Normal);
                b.Box.Align.AlignItems = Align.FlexStart;
                b.Box.Spacing.PaddingLeft = 60f;
                b.Index = Txt(Center(Abs(b.Box, 0, 0, 14, 100)), (i + 1).ToString("00"), 16, Muted, FontType.RobotoMonoBold);
                branchButtons.Add(b);
            }
            var points = Fill(Abs(skillGroup, 4, 66, 22, 21), Panel, 1, accent, 8);
            Center(points);
            Txt(points, "WOLNE PUNKTY", 14, Muted, FontType.RobotoMonoBold, 3);
            freeBig = Txt(points, "", 72, accent, FontType.RobotoBold);
            freeNote = Txt(points, "", 13, Muted, FontType.RobotoMonoMedium, 1);

            var head = Row(Abs(skillGroup, 28.4f, 13.2f, 67.6f, 6), Justify.SpaceBetween);
            branchTitle = Txt(head, "", 40, White, FontType.RobotoBold, 2);
            branchNote = Txt(head, "", 15, Gold, FontType.RobotoMonoBold, 1);
            for (int i = 0; i < SkillTiles; i++)
            {
                float x = 28.4f + i % 2 * 34, y = 20.6f + i / 2 * 13.4f;
                var b = new Btn { Area = new Rect(x, y, 33.6f, 12.6f), Kind = Kind.Normal, Accent = accent };
                int index = i;
                b.Run = () => Learn(index);
                b.Box = Fill(Abs(skillGroup, x, y, 33.6f, 12.6f), Panel, 1, PanelLine, 8);
                var text = Abs(b.Box, 0, 0, 76, 100);
                text.Flex.Direction = FlexDirection.Column;
                text.Align.JustifyContent = Justify.Center;
                text.Spacing.PaddingLeft = 24f;
                b.Label = Txt(text, "", 19, White, FontType.RobotoBold);
                b.Sub = Txt(text, "", 13, Muted, FontType.RobotoMedium);
                b.Sub.Spacing.MarginTop = 4f;
                var pipRow = Row(text.AddElement());
                pipRow.Spacing.MarginTop = 9f;
                var pips = new DisplayElement[5];
                for (int p = 0; p < pips.Length; p++)
                {
                    pips[p] = Fill(pipRow.AddElement(), Track, 0, Clear, 2);
                    pips[p].Size.Width = 26f;
                    pips[p].Size.Height = 5f;
                    pips[p].Spacing.MarginRight = 5f;
                }
                var right = Center(Fill(Abs(b.Box, 75, 26, 23, 48), Tint(.12f), 0, Clear, 10));
                b.Arrow = Txt(right, "", 13, Muted, FontType.RobotoMonoBold, 1);
                skillTiles.Add((b, pips));
            }
        }

        private void SetBranch(int index)
        {
            branch = index;
            Refresh();
            UpdateActive();
            Repaint(branchButtons);
        }

        private bool Learnable(PlayerProfile profile, Skill s) =>
            plugin.Skills.GetRank(profile, s) < s.MaxRank && plugin.Skills.GetSpent(profile, s.Branch) >= s.RequiredPoints;

        private void Learn(int index)
        {
            var profile = plugin.Profiles.Get(Player);
            if (profile == null || index >= branchSkills.Count) return;
            var skill = branchSkills[index];
            if (!plugin.Skills.TryLearn(profile, skill, out string error)) { Note(error, false); return; }
            plugin.Upgrades.Apply(Player);
            plugin.Speed.Apply(Player);
            plugin.Achievements.Check(Player);
            Note($"{skill.Name.Split(':')[0]}  ·  {plugin.Skills.GetRank(profile, skill)}/{skill.MaxRank}", true);
            skillTiles[index].Button.State = -1;
            Refresh();
            UpdateActive();
        }

        private void RefreshSkills(PlayerProfile profile)
        {
            var branches = (SkillBranch[])Enum.GetValues(typeof(SkillBranch));
            var current = branches[branch];
            int free = plugin.Skills.GetFree(profile);
            Set(freeBig, free.ToString());
            Set(freeNote, $"NOWY CO {plugin.Config.SkillPointInterval} LVL");
            for (int i = 0; i < branchButtons.Count; i++)
                Set(branchButtons[i].Sub, $"{plugin.Skills.GetSpent(profile, branches[i])} PKT WYDANE");

            int spent = plugin.Skills.GetSpent(profile, current);
            Set(branchTitle, SkillTree.GetName(current).ToUpperInvariant());
            Set(branchNote, $"ULTI: {Ultimates.GetName(current).ToUpperInvariant()}  ·  {Math.Min(spent, plugin.Config.UltimateRequiredPoints)}/{plugin.Config.UltimateRequiredPoints} PKT");

            var before = branchSkills.Select(s => Learnable(profile, s)).ToList();
            branchSkills.Clear();
            branchSkills.AddRange(plugin.Config.SkillTree.Where(s => s.Branch == current).Take(SkillTiles));
            bool changed = before.Count != branchSkills.Count || branchSkills.Where((s, i) => Learnable(profile, s) != before[i]).Any();

            for (int i = 0; i < skillTiles.Count; i++)
            {
                var (b, pips) = skillTiles[i];
                bool exists = i < branchSkills.Count;
                Show(b.Box, exists);
                if (!exists) continue;
                var s = branchSkills[i];
                int rank = plugin.Skills.GetRank(profile, s), cost = rank + 1;
                bool maxed = rank >= s.MaxRank, locked = spent < s.RequiredPoints;
                int colon = s.Name.IndexOf(':');
                Set(b.Label, (colon > 0 ? s.Name.Substring(0, colon) : s.Name).ToUpperInvariant());
                Set(b.Sub, colon > 0 ? s.Name.Substring(colon + 1).Trim() : "");
                Set(b.Arrow, maxed ? "MAX" : locked ? $"OD {s.RequiredPoints} PKT" : $"{cost} PKT");
                for (int p = 0; p < pips.Length; p++)
                {
                    Show(pips[p], p < s.MaxRank);
                    Tone(pips[p], p < rank ? (maxed ? Gold : accent) : Track);
                }
                if (!maxed && !locked) continue;
                Tone(b.Box, Panel);
                Edge(b.Box, maxed ? new Color(Gold.r, Gold.g, Gold.b, .5f) : PanelLine);
                Ink(b.Label, maxed ? Gold : Muted);
                Ink(b.Sub, locked ? Track : Muted);
                Ink(b.Arrow, maxed ? Gold : Danger);
            }
            if (changed) UpdateActive();
        }

        // ================= SZUFLADA =================

        private static readonly (string Name, int[] Tabs)[] DrawerSections =
        {
            ("GRA", new[] { Play, Map, Profile, MissionTab, PassTab, SkillTab, Queue, Ranking }),
            ("WYGLAD", new[] { HudTab, Settings }),
            ("EKIPA", new[] { AdminTab, DevTab, VipTab }),
        };

        private DisplayElement drawerRoot, drawerSlide, drawerDim, pathBox;
        private bool drawerOpen;

        /// <summary>Przycisk MENU z dwiema kreskami; sama szuflada powstaje przy pierwszym otwarciu.</summary>
        private void InitDrawer()
        {
            notice = Txt(Center(Abs(tabGroup, 30, 86.4f, 40, 2.8f)), "", 15, accent, FontType.RobotoMonoBold, 2);
            Row(menuButton.Box, Justify.Center);
            var bars = menuButton.Box.AddElement();
            bars.Spacing.MarginLeft = 16f;
            bars.Align.AlignItems = Align.FlexEnd;
            var first = Fill(bars.AddElement(), White);
            first.Size.Width = 22f;
            var second = Fill(bars.AddElement(), accent);
            second.Size.Width = 13f;
            second.Spacing.MarginTop = 6f;
            foreach (var bar in new[] { first, second }) bar.Size.Height = 2f;
        }

        // Prepare one common hidden layer at a time, away from the click path.
        private Btn warmCandidate;
        private float warmAt;

        private void WarmNavigation()
        {
            if (drawerOpen)
            {
                if (focus != warmCandidate)
                {
                    warmCandidate = focus;
                    warmAt = clock + .085f;
                }
                else if (focus != null && clock >= warmAt)
                {
                    warmAt = float.PositiveInfinity;
                    // Prepare only the hovered public tab. Keep privileged views on demand.
                    switch (focus.Target)
                    {
                        case SkillTab when skillGroup == null: BuildSkills(); Show(skillGroup, false); break;
                        case PassTab when passGroup == null: BuildPass(); Show(passGroup, false); break;
                        case HudTab when hudGroup == null: BuildHud(); Show(hudGroup, false); break;
                        case Settings when settingsGroup == null: BuildSettings(); Show(settingsGroup, false); break;
                        case Play or Profile or MissionTab or Queue or Ranking when content == null:
                            BuildOverview(); Show(content, false); break;
                    }
                }
                return;
            }
            warmCandidate = null;
            if (hidden || clock < .18f || screen != (InRound ? Map : Home)) return;
            if (drawerRoot == null)
            {
                drawerRoot = NewLayer(520);
                BuildDrawer();
                Show(drawerRoot, false);
            }
            else if (!InRound && content == null && clock >= .45f)
            {
                BuildOverview();
                Show(content, false);
            }
        }

        private void BuildDrawer()
        {
            drawerDim = Fill(Abs(drawerRoot, 0, 0, 100, 100), new Color(0, 0, 0, .62f));
            drawerSlide = Abs(drawerRoot, 0, 0, 100, 100);
            var panel = Fill(Abs(drawerSlide, 0, 0, 22, 100), Hex("#071016", .985f));
            panel.Border.RightWidth = 1f;
            panel.Border.RightColor = PanelLine;
            Fill(Abs(panel, 0, 0, 100, 0), accent).Size.Height = 3f;
            Fill(Abs(panel, 0, 0, 100, 8), Hex("#101E28"));
            Txt(Row(Abs(panel, 7, 0, 90, 8)), "NAWIGACJA", 22, White, FontType.RobotoBold, 2);
            var head = Row(Abs(drawerSlide, 1.6f, 10.2f, 19, 3));
            Txt(head, "///", 18, accent, FontType.RobotoMonoBold).Spacing.MarginRight = 14f;
            Txt(head, plugin.Config.MenuTitle, 16, Soft, FontType.RobotoMonoBold, 3);

            float y = 15f;
            int n = 1;
            foreach (var (section, list) in DrawerSections)
            {
                var visible = list.Where(screens.Contains).ToList();
                if (visible.Count == 0) continue;
                var cap = Row(Abs(drawerSlide, 1.6f, y, 19, 2.6f));
                Txt(cap, section, 12, Muted, FontType.RobotoMonoBold, 4);
                Fill(cap.AddElement(), PanelLine).Also(l => { l.Size.Height = 1f; l.Flex.Grow = 1f; l.Spacing.MarginLeft = 14f; });
                y += 3.2f;
                foreach (int tab in visible)
                {
                    int target = tab;
                    var b = Button(drawerSlide, 1.2f, y, 19.6f, 4.6f, TabNames[tab], null, () => Open(target), 17, Kind.Normal);
                    b.Target = tab;
                    if (tab is AdminTab or DevTab or VipTab) b.Accent = tab == AdminTab ? AdminRed : tab == DevTab ? DevViolet : VipGold;
                    b.Box.Align.AlignItems = Align.FlexStart;
                    b.Box.Spacing.PaddingLeft = 60f;
                    b.Index = Txt(Center(Abs(b.Box, 0, 0, 0, 100)).Also(e => e.Size.Width = 54f), n++.ToString("00"), 13, Muted, FontType.RobotoMonoBold, 1);
                    b.Sub = Txt(Row(Abs(b.Box, 40, 0, 60, 100), Justify.FlexEnd).Also(e => e.Spacing.PaddingRight = 16f), TabHints[tab], 10, Muted, FontType.RobotoMonoMedium, 1);
                    tabs.Add(b);
                    y += 5.1f;
                }
                y += 1.2f;
            }
            Txt(Row(Abs(drawerSlide, 1.6f, 92, 19, 2.6f)), "KLIK POZA PANELEM  ·  ZAMKNIJ", 11, Muted, FontType.RobotoMonoMedium, 2);
        }

        private void ToggleDrawer()
        {

            drawerOpen = !drawerOpen;
            bool open = drawerOpen;
            if (drawerRoot == null) { drawerRoot = NewLayer(520); BuildDrawer(); }
            Show(drawerRoot, open);
            if (screen == Map && open) { hovered = null; Show(tip, false); }
            foreach (var b in tabs) b.State = -1;
            UpdateActive();
        }

        // ================= PLÓTNA =================
        // DisplayKit wysyła graczowi elementy dodane po spawnie tylko przy płótnie spawnowanym globalnie, a menu jest per gracz.
        // Dlatego każda budowana później część to osobne płótno: najpierw całe drzewo i dane, spawn dopiero w Frame.
        // Osobne płótna to też osobne panele UI Toolkit u klienta: ruch kursora czy animacja nie przelicza układu całego menu.

        private readonly List<DisplayCanvas> layers = new(), unspawned = new();

        private DisplayElement NewLayer(int sort) => NewLayer(sort, out _);

        private DisplayElement NewLayer(int sort, out DisplayCanvas c)
        {
            c = DisplayCanvas.Create();
            global::zCore.Display.Dk.SetLayer(c, sort);
            c.Flex.Grow = 1f;
            c.Text.Color = White;
            c.Text.Font = FontType.RobotoRegular;
            layers.Add(c);
            unspawned.Add(c);
            return Abs(c, 0, 0, 100, 100);
        }

        /// <summary><paramref name="late"/>: płótno dobudowane w trakcie, więc zmiany wysłane przed jego konstrukcją u klienta przepadły.</summary>
        private void SpawnLayers(bool late)
        {
            foreach (var c in unspawned)
            {
                if (late)
                {
                    int version = interactionVersion;
                    c.OnPlayerCanvasConstructed += _ =>
                    {
                        if (hidden) { c.Display.Display = DisplayStyle.None; return; }
                        if (version != interactionVersion) resyncPending = true;
                    };
                }
                long sent = System.Diagnostics.Stopwatch.GetTimestamp();
                c.OnPlayerCanvasConstructed += _ => plugin.Admin.Sample("DK potwierdzenie", sent);
                c.Spawn(Player.ReferenceHub);
            }
            unspawned.Clear();
        }

        /// <summary>Wysyła ponownie bieżący stan: pamięć „już wysłane” zerujemy, więc kolejne przypisania znowu idą do klienta.</summary>
        private int interactionVersion;
        private bool resyncPending;

        private void Resync()
        {
            resyncPending = false;
            texts.Clear();
            colors.Clear();
            numbers.Clear();
            foreach (var b in active) b.State = -1;
            ShowScreen();
            UpdateActive();
            if (drawerRoot != null) Show(drawerRoot, drawerOpen);
            Refresh();
            Paint();
        }

        private void ShowLayers(bool visible)
        {
            foreach (var c in layers) Show(c, visible);
        }

        private void DestroyLayers()
        {
            foreach (var c in layers) c.Destroy();
            layers.Clear();
            unspawned.Clear();
        }
    }
}

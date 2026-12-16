using System.Collections.Generic;
using DisplayKit.Elements;
using DisplayKit.Enums;
using UnityEngine;
using UnityEngine.UIElements;
using zCore.Data;

namespace zCore.Features
{
    /// <summary>
    /// Zakładka USTAWIENIA: tier minimapy z drabinką progów i przełączniki zapisywane w profilu (<see cref="PlayerProfile.MinimapOptions"/>).
    /// Przełącznik działa dopiero od swojego tieru; zablokowany pokazuje, od którego.
    /// </summary>
    internal sealed partial class MenuView
    {
        private const int OptRotate = 0, OptMemory = 1, OptAllies = 2, OptNicks = 3, OptItems = 4, OptValuable = 5, OptEnemies = 6;

        internal static readonly (string Key, string Name, string Note, int Tier, bool Default)[] MinimapToggles =
        {
            ("rotate", "OBRACAJ MAPĘ Z KAMERĄ", "Wyłączone: północ zawsze u góry", 1, true),
            ("memory", "PAMIĘĆ ODWIEDZONYCH", "Odwiedzone pokoje zostają przygaszone we mgle", 2, true),
            ("allies", "SOJUSZNICY", "Znaczniki twojej drużyny", 2, true),
            ("nicks", "NICKI I NAZWY", "Plakietki przy graczach i przedmiotach", 2, true),
            ("items", "PRZEDMIOTY", "Leżące przedmioty w zasięgu", 3, true),
            ("valuable", "TYLKO WARTOŚCIOWE", "Ukrywa amunicję i zwykłe rzeczy", 4, false),
            ("enemies", "WROGOWIE", "Przeciwnicy w zasięgu", 4, true),
        };

        private sealed class Toggle
        {
            public Btn Button;
            public DisplayElement Track, Knob;
        }

        private DisplayElement settingsGroup;
        private DisplayText tierBig, tierName, tierNext;
        private readonly List<DisplayElement> tierParts = new();
        private readonly List<(DisplayElement Box, DisplayElement Stripe, DisplayText Name, DisplayText Need)> ladder = new();
        private readonly List<Toggle> toggleRows = new();
        private readonly bool[] toggles = new bool[MinimapToggles.Length];
        private int baseTier = 1;

        private void BuildSettings()
        {
            settingsGroup = Abs(content, 0, 0, 100, 100);

            Caption(Abs(settingsGroup, 4, 13.2f, 46, 3.2f), 80).Content = "TIER MINIMAPY";
            var card = Fill(Abs(settingsGroup, 4, 17.6f, 46, 15.4f), Panel, 1, PanelLine, 6);
            Fill(Abs(card, 0, 0, 30, 0), accent).Size.Height = 3f;
            card.Flex.Direction = FlexDirection.Column;
            card.Align.JustifyContent = Justify.Center;
            card.Spacing.PaddingLeft = 28f;
            card.Spacing.PaddingRight = 28f;
            var head = Row(card.AddElement());
            tierBig = Txt(head, "", 50, accent, FontType.RobotoBold);
            tierName = Txt(head, "", 24, White, FontType.RobotoMonoBold, 3);
            tierName.Spacing.MarginLeft = 22f;
            var strip = Row(card.AddElement());
            strip.Size.Height = 8f;
            strip.Spacing.MarginTop = 12f;
            for (int i = 0; i < Minimap.MaxTier; i++)
            {
                var part = Fill(strip.AddElement(), Track, 0, Clear, 2);
                part.Flex.Grow = 1f;
                part.Size.Height = Length.Percent(100);
                if (i < Minimap.MaxTier - 1) part.Spacing.MarginRight = 6f;
                tierParts.Add(part);
            }
            tierNext = Txt(card, "", 14, Muted, FontType.RobotoMonoMedium, 1);
            tierNext.Spacing.MarginTop = 12f;

            for (int i = 0; i < Minimap.MaxTier; i++)
            {
                var box = Fill(Abs(settingsGroup, 4, 35.2f + i * 10.2f, 46, 9.4f), Panel, 1, PanelLine, 6);
                box.Flex.Direction = FlexDirection.Column;
                box.Align.JustifyContent = Justify.Center;
                box.Spacing.PaddingLeft = 30f;
                box.Spacing.PaddingRight = 26f;
                var stripe = Fill(Abs(box, 0, 0, 0, 100), Track);
                stripe.Size.Width = 5f;
                var line = Row(box.AddElement(), Justify.SpaceBetween);
                var name = Txt(line, $"T{i + 1}   {Minimap.TierNames[i]}", 19, White, FontType.RobotoBold, 1);
                var need = Txt(line, "", 13, Muted, FontType.RobotoMonoBold, 2);
                Txt(box, Minimap.TierPerks[i], 13, Muted, FontType.RobotoMonoMedium).Spacing.MarginTop = 6f;
                ladder.Add((box, stripe, name, need));
            }

            Caption(Abs(settingsGroup, 53, 13.2f, 43, 3.2f), 80).Content = "USTAWIENIA MINIMAPY";
            for (int i = 0; i < MinimapToggles.Length; i++)
            {
                int index = i;
                float y = 17.6f + i * 9.2f;
                var b = new Btn { Area = new Rect(53, y, 43, 8.4f), Kind = Kind.Normal, Run = () => Flip(index) };
                b.Box = Fill(Abs(settingsGroup, 53, y, 43, 8.4f), Panel, 1, PanelLine, 6);
                b.Fill = Fill(Abs(b.Box, 0, 0, 0, 100), accent);
                var text = Abs(b.Box, 0, 0, 70, 100);
                text.Flex.Direction = FlexDirection.Column;
                text.Align.JustifyContent = Justify.Center;
                text.Spacing.PaddingLeft = 26f;
                b.Label = Txt(text, MinimapToggles[i].Name, 18, White, FontType.RobotoMonoBold, 1);
                b.Sub = Txt(text, MinimapToggles[i].Note, 13, Muted, FontType.RobotoMedium);
                b.Sub.Spacing.MarginTop = 5f;
                var right = Row(Abs(b.Box, 55, 0, 45, 100), Justify.FlexEnd);
                right.Spacing.PaddingRight = 24f;
                b.Arrow = Txt(right, "", 13, Muted, FontType.RobotoMonoBold, 2);
                b.Arrow.Spacing.MarginRight = 16f;
                var track = Fill(right.AddElement(), Track, 0, Clear, 13);
                track.Size.Width = 52f;
                track.Size.Height = 26f;
                var knob = Fill(Px(track, 3, 3, 20, 20), White, 2, Dark, 10);
                toggleRows.Add(new Toggle { Button = b, Track = track, Knob = knob });
            }
            Txt(Abs(settingsGroup, 53, 82.6f, 43, 3), "Zapisuje się w profilu  ·  tier rośnie z poziomem  ·  widz widzi całą mapę", 14, Muted, FontType.RobotoMonoMedium);
            Show(settingsGroup, false);
        }

        /// <summary>Wartości przełączników z profilu (brak wpisu = domyślna).</summary>
        private void LoadToggles()
        {
            var options = plugin.Profiles.Get(Player)?.MinimapOptions;
            for (int i = 0; i < toggles.Length; i++)
                toggles[i] = options != null && options.TryGetValue(MinimapToggles[i].Key, out bool on) ? on : MinimapToggles[i].Default;
        }

        /// <summary>Przełącznik działa na mapie, jeśli tier (widz ma 5) go odblokował i gracz go nie wyłączył.</summary>
        private bool Opt(int index) => tier >= MinimapToggles[index].Tier && toggles[index];

        private bool IsToggleOn(Btn b)
        {
            if (screen != Settings) return false;
            int index = toggleRows.FindIndex(t => t.Button == b);
            return index >= 0 && toggles[index] && baseTier >= MinimapToggles[index].Tier;
        }

        private void AddToggles()
        {
            var profile = plugin.Profiles.Get(Player);
            baseTier = profile == null ? 1 : Minimap.Tier(plugin, profile);
            for (int i = 0; i < toggleRows.Count; i++)
                if (baseTier >= MinimapToggles[i].Tier) active.Add(toggleRows[i].Button);
        }

        private void Flip(int index)
        {
            var profile = plugin.Profiles.Get(Player);
            var (key, _, _, need, fallback) = MinimapToggles[index];
            if (profile == null || Minimap.Tier(plugin, profile) < need) return;
            toggles[index] = !toggles[index];
            if (toggles[index] == fallback) profile.MinimapOptions.Remove(key);
            else profile.MinimapOptions[key] = toggles[index];
            plugin.Profiles.Save(profile);
            toggleRows[index].Button.State = -1;
            Paint();
            RefreshSettings(profile);
        }

        /// <summary>Wiersze wjeżdżają po kolei przy wejściu na zakładkę.</summary>
        private void IntroSettings()
        {
            for (int i = 0; i < ladder.Count; i++)
            {
                var box = ladder[i].Box;
                Display(box, 0);
                Animate(box, clock + .05f + i * .045f, .28f, k => { Display(box, k); Shift(box, -24 * (1 - k), 0); }, true);
            }
            for (int i = 0; i < toggleRows.Count; i++)
            {
                var box = toggleRows[i].Button.Box;
                Display(box, 0);
                Animate(box, clock + .08f + i * .04f, .28f, k => { Display(box, k); Shift(box, 24 * (1 - k), 0); }, true);
            }
        }

        private void RefreshSettings(PlayerProfile profile)
        {
            int t = Minimap.Tier(plugin, profile);
            if (t != baseTier) UpdateActive();
            LoadToggles();
            var levels = plugin.Config.MinimapTierLevels;

            Set(tierBig, $"TIER {t}");
            Set(tierName, Minimap.TierNames[t - 1]);
            for (int i = 0; i < tierParts.Count; i++) Tone(tierParts[i], i < t ? accent : Track);
            if (t < Minimap.MaxTier && levels.Count > t)
            {
                int missing = Mathf.Max(0, levels[t] - profile.Level);
                Set(tierNext, $"NASTĘPNY: T{t + 1} {Minimap.TierNames[t]}  ·  LVL {levels[t]}  ·  BRAKUJE {missing} POZ.");
            }
            else Set(tierNext, "MAKSYMALNY TIER  ·  WIDZISZ CAŁĄ MAPĘ");

            for (int i = 0; i < ladder.Count; i++)
            {
                var (box, stripe, name, need) = ladder[i];
                bool open = i < t, current = i == t - 1;
                Edge(box, current ? accent : PanelLine);
                Tone(stripe, current ? accent : open ? Tint(.45f) : Track);
                Ink(name, current ? accent : open ? White : Muted);
                Set(need, current ? "AKTUALNY" : open ? "ODBLOKOWANY" : levels.Count > i ? $"LVL {levels[i]}" : "-");
                Ink(need, current ? accent : open ? Muted : Gold);
            }

            for (int i = 0; i < toggleRows.Count; i++)
            {
                var row = toggleRows[i];
                var b = row.Button;
                bool locked = t < MinimapToggles[i].Tier, on = toggles[i] && !locked;
                Set(b.Arrow, locked ? $"OD TIER {MinimapToggles[i].Tier}" : on ? "WŁ" : "WYŁ");
                Show(row.Track, !locked);
                Tone(row.Track, on ? accent : Track);
                var knob = row.Knob;
                bool first = !numbers.ContainsKey((knob, "on"));
                if (Changed((knob, "on"), on ? 1 : 0))
                {
                    if (first) Shift(knob, on ? 26 : 0, 0);
                    else Animate(knob, clock, .18f, k => Shift(knob, on ? 26 * k : 26 * (1 - k), 0), true);
                }
                if (!locked) continue;
                b.State = -1;
                Tone(b.Box, Panel);
                Edge(b.Box, PanelLine);
                Ink(b.Label, Muted);
                Ink(b.Sub, Track);
                Ink(b.Arrow, Gold);
            }
        }
    }
}

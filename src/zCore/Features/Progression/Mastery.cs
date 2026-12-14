using System;
using System.Collections.Generic;
using System.Linq;
using zCore.Data;

namespace zCore.Features
{
    public static class Mastery
    {
        public static int Points(PlayerProfile p, string id) =>
            id != null && p.Career.Training.TryGetValue(id, out int value) ? value : 0;

        public static int Level(Config c, PlayerProfile p, string id) =>
            Math.Min(50, 1 + Points(p, id) / Math.Max(1, c.MasteryPerLevel));

        public static int Gain(SkillEffect effect, RoundReport.Score score)
        {
            int focus = effect switch
            {
                SkillEffect.Aura or SkillEffect.Healing or SkillEffect.ShieldOnMedical or SkillEffect.StartPainkillers
                    => (int)(score.Healed / 5) + 4 * score.Medicines,
                SkillEffect.HackTime or SkillEffect.HackSpeed or SkillEffect.HackCooldown or SkillEffect.DeviceSaver or SkillEffect.HackXp
                    => 6 * score.Hacks,
                SkillEffect.CoinSaver or SkillEffect.CoinLuck => 4 * score.Flips,
                SkillEffect.CrateLuck or SkillEffect.ShopDiscount => 3 * score.Purchases,
                SkillEffect.MissionXp or SkillEffect.PassXp => 8 * score.Missions,
                SkillEffect.WinXp => score.Won ? 14 : 0,
                SkillEffect.TeamSpirit or SkillEffect.DamageResistance => 6 * (score.Assists + score.Escorts),
                SkillEffect.EscapeXp or SkillEffect.StartFlashlight => 12 * score.Escapes + 8 * score.Escorts,
                _ => score.Minutes + (score.Deaths == 0 ? Math.Min(6, score.Minutes) : 0)
            };
            return Math.Min(30, Math.Min(score.Minutes, 8) + focus);
        }

        public static int Train(Config c, PlayerProfile p, string id, RoundReport.Score score)
        {
            var spec = c.Specializations.Find(s => s.Id == id);
            if (spec == null || !p.IsPersistent) return 0;
            int old = Points(p, id);
            int next = Math.Min(49 * c.MasteryPerLevel, old + Gain(spec.Effect, score));
            if (next <= old) return 0;
            p.Career.Training[id] = next;
            int level = Level(c, p, id);
            foreach (var item in c.Cosmetics.Where(x => x.MasteryLevel > 0 && x.MasteryLevel <= level &&
                (x.Specialty == null || x.Specialty == id)))
                if (!p.Collection.Contains(item.Id)) p.Collection.Add(item.Id);
            p.IsDirty = true;
            return next - old;
        }

        // Poziom 20 umożliwia zamianę wzmocnienia pasywki na premię do XP z misji.
        public static int Bonus(Config c, PlayerProfile p, Specialty spec, SkillEffect effect)
        {
            if (spec == null) return 0;
            int level = Level(c, p, spec.Id);
            bool alternate = level >= 20 && p.Career.Alternative.Contains(spec.Id);
            int amount = effect == spec.Effect ? spec.Amount : 0;
            if (level >= 10 && !alternate && effect == spec.Effect && spec.Amount > 1)
                amount += Math.Max(1, spec.Amount / 5);
            if (level >= 10 && !alternate && spec.Amount == 1 && effect == SkillEffect.PassXp) amount += 4;
            if (alternate && effect == SkillEffect.MissionXp) amount += 8;
            return amount;
        }
    }
}

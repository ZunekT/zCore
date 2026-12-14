using System;
using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using Exiled.API.Enums;
using Exiled.API.Features;
using Exiled.API.Features.Roles;
using zCore.Data;

namespace zCore.Features
{
    /// <summary>
    /// Zamienia szybkość gracza na efekt MovementBoost (1 punkt siły = 1%).
    /// Stałe ulepszenie i umiejętności działają tylko na ludzi, a zakupy na rundę osobno na ludzi i na SCP.
    /// </summary>
    public class SpeedBoost
    {
        private readonly ProfileStore profiles;
        private readonly SkillTree skills;
        private readonly Dictionary<string, int> humanSpeed = new Dictionary<string, int>();
        private readonly Dictionary<string, int> scpSpeed = new Dictionary<string, int>();
        private readonly List<Temporary> temporary = new List<Temporary>();

        // Siła efektu nałożonego ostatnio przez plugin. Tylko taki efekt wolno osłabić albo zdjąć.
        private readonly Dictionary<string, byte> applied = new Dictionary<string, byte>();

        public SpeedBoost(ProfileStore profiles, SkillTree skills)
        {
            this.profiles = profiles;
            this.skills = skills;
        }

        /// <summary>Dodatkowa szybkość wszystkich SCP z eventu rundy.</summary>
        public int ScpEventSpeed { get; set; }

        public int GetRoundSpeed(string userId, bool scp) =>
            (scp ? scpSpeed : humanSpeed).TryGetValue(userId, out int speed) ? speed : 0;

        public void AddRoundSpeed(string userId, int percent, Audience audience)
        {
            if (audience != Audience.Scp)
                humanSpeed[userId] = GetRoundSpeed(userId, false) + percent;

            if (audience != Audience.Human)
                scpSpeed[userId] = GetRoundSpeed(userId, true) + percent;
        }

        /// <summary>Bonus dla człowieka na kilka sekund. Kolejny z tego samego źródła zastępuje poprzedni.</summary>
        public void AddTemporary(string userId, string source, int percent, double seconds)
        {
            DateTime now = DateTime.UtcNow;
            temporary.RemoveAll(t => t.Until <= now || (t.UserId == userId && t.Source == source));
            temporary.Add(new Temporary { UserId = userId, Source = source, Percent = percent, Until = now.AddSeconds(seconds) });
        }

        public int GetTemporary(string userId, DateTime now) => temporary.Where(t => t.UserId == userId && t.Until > now).Sum(t => t.Percent);

        public void ResetRound()
        {
            humanSpeed.Clear();
            scpSpeed.Clear();
            temporary.Clear();
            applied.Clear();
        }

        /// <summary>
        /// Ustawia efekt na aktualną szybkość, także gdy gra go zdjęła (zmiana roli, SCP-500, koniec innego efektu).
        /// Silniejszy boost z innego źródła zostaje nietknięty.
        /// </summary>
        public void Apply(Player player)
        {
            if (!player.IsAlive || !(player.Role is FpcRole))
                return;

            PlayerProfile profile = profiles.Get(player);

            if (profile == null || !player.TryGetEffect(out MovementBoost effect))
                return;

            int speed = player.IsScp
                ? GetRoundSpeed(profile.UserId, true) + ScpEventSpeed
                : profile.PermanentSpeed + skills.GetBonus(profile, SkillEffect.Speed) + GetRoundSpeed(profile.UserId, false) + GetTemporary(profile.UserId, DateTime.UtcNow);

            byte wanted = (byte)Math.Max(0, Math.Min(byte.MaxValue, speed));
            bool isOurs = applied.TryGetValue(profile.UserId, out byte last) && last == effect.Intensity && effect.Duration <= 0;

            if (effect.Intensity == wanted || (effect.Intensity > wanted && !isOurs))
                return;

            applied[profile.UserId] = wanted;

            if (wanted == 0)
                player.DisableEffect(EffectType.MovementBoost);
            else
                player.EnableEffect(EffectType.MovementBoost, wanted, 0f, false);
        }

        private class Temporary
        {
            public string UserId { get; set; }

            public string Source { get; set; }

            public int Percent { get; set; }

            public DateTime Until { get; set; }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using zCore.Data;

namespace zCore.Features
{
    public sealed class Honor
    {
        public static readonly string[] Categories = { "Współpraca", "Pomoc", "Przywództwo", "Kreatywność", "Fair play" };
        private readonly ProfileStore profiles;
        private readonly Config config;

        public Honor(Config config, ProfileStore profiles)
        {
            this.profiles = profiles;
            this.config = config;
        }

        public void OpenBallot(IEnumerable<PlayerProfile> participants, DateTime now)
        {
            string round = Guid.NewGuid().ToString("N");
            foreach (var p in participants.Where(p => p.IsPersistent))
            {
                p.Career.Ballot = round;
                p.Career.VoteUntil = now.AddMinutes(10).Ticks;
                p.IsDirty = true;
            }
        }

        public bool Vote(PlayerProfile from, PlayerProfile to, int category, DateTime now)
        {
            if (from?.IsPersistent != true || to?.IsPersistent != true || from.UserId == to.UserId ||
                category < 0 || category >= Categories.Length) return false;
            var a = from.Career;
            var b = to.Career;
            if (string.IsNullOrEmpty(a.Ballot) || a.Ballot != b.Ballot || a.Voted == a.Ballot ||
                now.Ticks >= a.VoteUntil || now.Ticks >= b.VoteUntil) return false;
            long threshold = now.AddHours(-config.HonorCooldownHours).Ticks;
            if ((a.Endorsed.TryGetValue(to.UserId, out long sent) && sent > threshold) ||
                (b.Endorsed.TryGetValue(from.UserId, out long received) && received > threshold)) return false;
            string name = Categories[category];
            b.Honor.TryGetValue(name, out int previous);
            string old = a.Voted;
            a.Voted = a.Ballot;
            foreach (var id in a.Endorsed.Where(kv => kv.Value <= threshold).Select(kv => kv.Key).ToList()) a.Endorsed.Remove(id);
            a.Endorsed[to.UserId] = now.Ticks;
            b.Reputation++;
            b.Honor[name] = previous + 1;
            if (profiles.Commit(new[] { from, to })) return true;
            a.Endorsed.Remove(to.UserId);
            a.Voted = old;
            b.Reputation--;
            b.Honor[name] = previous;
            return false;
        }
    }
}

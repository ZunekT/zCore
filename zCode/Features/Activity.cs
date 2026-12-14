using System;
using System.Collections.Generic;
using Exiled.API.Features;
using Exiled.API.Features.Roles;
using UnityEngine;

namespace zCore.Features
{
    /// <summary>Liczy aktywny czas gry. Martwi, obserwatorzy i gracze, którzy stoją bez ruchu, nic nie zbierają.</summary>
    public class Activity
    {
        private readonly Config config;
        private readonly Dictionary<string, State> states = new Dictionary<string, State>();

        public Activity(Config config)
        {
            this.config = config;
        }

        public void ResetRound() => states.Clear();

        /// <summary>Czy w tej rundzie gracz był aktywny przynajmniej minutę.</summary>
        public bool HasPlayed(string userId) => userId != null && states.TryGetValue(userId, out State state) && state.HasPlayed;

        /// <summary>Wywoływane co kilka sekund dla każdego gracza. Zwraca true, gdy uzbierał kolejną minutę.</summary>
        public bool Update(Player player, int seconds)
        {
            if (!player.IsAlive || player.UserId == null)
                return false;

            Vector3 position = player.Position;
            Quaternion rotation = player.Rotation;

            // SCP-079 nie ma postaci, więc liczy się ruch kamery.
            if (player.Role is Scp079Role computer && computer.Camera != null)
            {
                position = computer.Camera.Position;
                rotation = computer.Camera.Rotation;
            }

            return Update(player.UserId, position, rotation, seconds, DateTime.UtcNow);
        }

        public bool Update(string userId, Vector3 position, Quaternion rotation, int seconds, DateTime now)
        {
            if (!states.TryGetValue(userId, out State state))
                states[userId] = state = new State { Position = position, Rotation = rotation, LastMove = now };

            if ((position - state.Position).sqrMagnitude > 0.01f || Math.Abs(Quaternion.Dot(rotation, state.Rotation)) < 0.9999f)
            {
                state.Position = position;
                state.Rotation = rotation;
                state.LastMove = now;
            }

            if (config.AfkSeconds > 0 && (now - state.LastMove).TotalSeconds >= config.AfkSeconds)
                return false;

            state.Seconds += seconds;

            if (state.Seconds < 60)
                return false;

            state.Seconds -= 60;
            state.HasPlayed = true;
            return true;
        }

        private class State
        {
            public Vector3 Position { get; set; }

            public Quaternion Rotation { get; set; }

            public DateTime LastMove { get; set; }

            public int Seconds { get; set; }

            public bool HasPlayed { get; set; }
        }
    }
}

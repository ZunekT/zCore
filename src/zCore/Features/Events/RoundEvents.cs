using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Enums;
using Exiled.API.Features;
using UnityEngine;
using Random = System.Random;

namespace zCore.Features
{
    public enum RoundEventType
    {
        None,
        DarkFacility,
        DoubleCoin,
        FastScps,
        DoubleXp,
        CoinForAll,
    }

    /// <summary>Losowy modyfikator na całą rundę.</summary>
    public class RoundEvents
    {
        private readonly Config config;
        private readonly LevelSystem levels;
        private readonly SpeedBoost speed;
        private readonly Random random = new Random();
        private RoundEventType planned;

        public RoundEvents(Config config, LevelSystem levels, SpeedBoost speed)
        {
            this.config = config;
            this.levels = levels;
            this.speed = speed;
        }

        public RoundEventType Current { get; private set; }

        public static string GetName(RoundEventType type)
        {
            switch (type)
            {
                case RoundEventType.DarkFacility: return "Ciemna placówka";
                case RoundEventType.DoubleCoin: return "Podwójne monetki";
                case RoundEventType.FastScps: return "Szybkie SCP";
                case RoundEventType.DoubleXp: return "Podwójne XP";
                case RoundEventType.CoinForAll: return "Monetka dla każdego";
                default: return "Brak";
            }
        }

        public string GetDescription(RoundEventType type)
        {
            switch (type)
            {
                case RoundEventType.DarkFacility: return "Światła ledwo działają. Przyda się latarka";
                case RoundEventType.DoubleCoin: return "Każdy rzut monetą losuje dwa efekty";
                case RoundEventType.FastScps: return $"SCP są szybsze o {config.RoundEventScpSpeed}%";
                case RoundEventType.DoubleXp: return "Całe XP w tej rundzie liczy się podwójnie";
                case RoundEventType.CoinForAll: return config.CoinRequiresScp914 ? "Każdy człowiek dostaje monetkę. Wrzuć ją do SCP-914 na Fine" : "Każdy człowiek dostaje monetkę na start";
                default: return string.Empty;
            }
        }

        /// <summary>Wymusza event w następnej rundzie.</summary>
        public void Plan(RoundEventType type) => planned = type;

        /// <summary>Wybiera event dla dwóch liczb od 0 do 1: czy w ogóle będzie i który.</summary>
        public RoundEventType Pick(double chanceRoll, double typeRoll)
        {
            if (chanceRoll * 100 >= config.RoundEventChance)
                return RoundEventType.None;

            List<KeyValuePair<RoundEventType, int>> weights = config.RoundEventWeights.Where(w => w.Value > 0 && w.Key != RoundEventType.None).ToList();
            double left = typeRoll * weights.Sum(w => w.Value);

            foreach (KeyValuePair<RoundEventType, int> weight in weights)
            {
                left -= weight.Value;

                if (left < 0)
                    return weight.Key;
            }

            return RoundEventType.None;
        }

        public void OnRoundStarted()
        {
            RoundEventType type = planned != RoundEventType.None ? planned
                : config.RoundEventsEnabled ? Pick(random.NextDouble(), random.NextDouble())
                : RoundEventType.None;

            planned = RoundEventType.None;

            if (type != RoundEventType.None)
                Start(type);
        }

        public void Start(RoundEventType type)
        {
            if (Plugin.Instance?.Staff?.On("events") == false) return;
            Stop();
            SetModifiers(type);

            if (type == RoundEventType.DarkFacility)
                Map.ChangeLightsColor(new Color(0.12f, 0.12f, 0.18f));

            foreach (Player player in Player.List)
                Ui.Notify(player, Overlay.Purple, $"EVENT RUNDY: {GetName(type).ToUpperInvariant()}", GetDescription(type));
        }

        /// <summary>Kończy event w trakcie rundy.</summary>
        public void Stop()
        {
            if (Current == RoundEventType.DarkFacility)
                Map.ResetLightsColor();

            // Szybkość kupiona przez SCP wróci sama przy następnym sprawdzeniu.
            if (Current == RoundEventType.FastScps)
            {
                foreach (Player player in Player.List.Where(p => p.IsScp))
                    player.DisableEffect(EffectType.MovementBoost);
            }

            SetModifiers(RoundEventType.None);
        }

        /// <summary>Nowa runda ma nową mapę, więc świateł nie trzeba naprawiać.</summary>
        public void ResetRound() => SetModifiers(RoundEventType.None);

        private void SetModifiers(RoundEventType type)
        {
            Current = type;
            levels.RoundMultiplier = type == RoundEventType.DoubleXp ? 2 : 1;
            speed.ScpEventSpeed = type == RoundEventType.FastScps ? config.RoundEventScpSpeed : 0;
        }
    }
}

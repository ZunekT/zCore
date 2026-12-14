using System;
using Exiled.API.Features;

namespace zCore.Features.Coin
{
    public enum CoinKind
    {
        Positive,
        Neutral,
        Negative,
    }

    public enum CoinRarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary,
        Mythic,
    }

    public class CoinEffect
    {
        private readonly Func<Player, string> run;

        /// <param name="id">Nazwa używana w configu i w komendzie testowej.</param>
        /// <param name="kind">Rodzaj efektu.</param>
        /// <param name="rarity">Rzadkość efektu.</param>
        /// <param name="name">Krótki opis na listę.</param>
        /// <param name="run">Wykonuje efekt i zwraca tekst dla gracza albo null, jeśli efekt nie ma teraz sensu (wtedy nie może nic zmienić).</param>
        public CoinEffect(string id, CoinKind kind, CoinRarity rarity, string name, Func<Player, string> run)
        {
            Id = id;
            Kind = kind;
            Rarity = rarity;
            Name = name;
            this.run = run;
        }

        public string Id { get; }

        public CoinKind Kind { get; }

        public CoinRarity Rarity { get; }

        public string Name { get; }

        public string Run(Player player)
        {
            try
            {
                return run(player);
            }
            catch (Exception e)
            {
                Log.Error($"Efekt monetki {Id} nie zadziałał: {e}");
                return null;
            }
        }
    }
}

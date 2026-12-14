using System;
using zCore.Data;

namespace zCore.Features
{
    public class Transfers
    {
        private readonly Config config;
        private readonly ProfileStore profiles;
        private readonly Wallet wallet;
        private readonly SkillTree skills;

        public Transfers(Config config, ProfileStore profiles, Wallet wallet, SkillTree skills)
        {
            this.config = config;
            this.profiles = profiles;
            this.wallet = wallet;
            this.skills = skills;
        }

        /// <summary>Podatek od kwoty, zaokrąglony w górę (np. 5% z 50 = 2,5, czyli 3).</summary>
        public long GetTax(PlayerProfile sender, long amount)
        {
            decimal percent = Math.Max(0m, Math.Min(100m, config.TransferTaxPercent - skills.GetBonus(sender, SkillEffect.TransferTax)));
            return (long)Math.Ceiling(amount * percent / 100m);
        }

        public bool TryTransfer(PlayerProfile sender, PlayerProfile receiver, long amount, out long received, out string error)
        {
            received = 0;
            error = null;

            if (sender.UserId == receiver.UserId)
                error = "Nie możesz przelać zCoinów samemu sobie.";
            else if (!sender.IsPersistent)
                error = "Twój profil nie jest zapisywany (Do Not Track), więc przelewy są wyłączone.";
            else if (!receiver.IsPersistent)
                error = "Profil tego gracza nie jest zapisywany (Do Not Track), więc zCoiny by przepadły.";
            else if (amount <= 0)
                error = "Kwota musi być większa od zera.";
            else if (sender.Coins < amount)
                error = $"Nie masz tylu zCoinów. Masz: {sender.Coins}.";
            else if (amount - GetTax(sender, amount) <= 0)
                error = "Kwota jest za mała, cała poszłaby na podatek.";

            if (error != null)
                return false;

            received = amount - GetTax(sender, amount);
            if (wallet.Settle(profiles, $"Przelew {sender.Nickname} → {receiver.Nickname}, podatek {amount - received}",
                null, null, (sender, -amount), (receiver, received))) return true;
            error = "Nie zatwierdzono przelewu. Sprawdź saldo i zapis profili.";
            received = 0;
            return false;
        }
    }
}

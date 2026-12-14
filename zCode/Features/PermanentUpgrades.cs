using System;
using Exiled.API.Features;
using Exiled.API.Features.Roles;
using PlayerRoles;
using zCore.Data;

namespace zCore.Features
{
    /// <summary>Stałe ulepszenia HP, staminy i ekwipunku startowego. Szybkością zajmuje się SpeedBoost.</summary>
    public class PermanentUpgrades
    {
        private readonly ProfileStore profiles;
        private readonly SkillTree skills;

        public PermanentUpgrades(ProfileStore profiles, SkillTree skills)
        {
            this.profiles = profiles;
            this.skills = skills;
        }

        public void Apply(Player player)
        {
            PlayerProfile profile = profiles.Get(player);

            if (profile == null || !player.IsAlive || !player.IsHuman)
                return;

            int health = profile.PermanentHealth + skills.GetBonus(profile, SkillEffect.Health);
            int stamina = profile.PermanentStamina + skills.GetBonus(profile, SkillEffect.Stamina);

            if (health > 0 && player.Role.Base is IHealthbarRole role)
            {
                // Liczone od bazowego HP roli, więc ponowne wywołanie nie dodaje bonusu drugi raz.
                float missing = role.MaxHealth + health - player.MaxHealth;

                if (missing > 0)
                {
                    player.MaxHealth += missing;
                    player.Health += missing;
                }
            }

            if (stamina > 0 && player.Role is FpcRole fpcRole)
                fpcRole.StaminaUsageMultiplier = 1f - Math.Min(100, stamina) / 100f;
        }

        public void GiveStartItems(Player player)
        {
            PlayerProfile profile = profiles.Get(player);

            if (profile == null || !player.IsAlive || !player.IsHuman)
                return;

            foreach (ItemType item in profile.StartItems)
            {
                if (player.IsInventoryFull)
                {
                    player.SendConsoleMessage("[zCore] Pełny ekwipunek, więc nie dostajesz wszystkich przedmiotów startowych.", "yellow");
                    return;
                }

                player.AddItem(item);
            }
        }
    }
}

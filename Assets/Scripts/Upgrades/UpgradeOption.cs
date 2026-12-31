using UnityEngine;
using ArenaSurvivor.Player;

namespace ArenaSurvivor.Upgrades
{
    public enum UpgradeType
    {
        MoveSpeed,
        MaxHP,
        HPRegen,
        Damage,
        FireRate,
        SpecialAbility
    }

    public class UpgradeOption
    {
        public UpgradeType Type { get; }
        public string Title { get; }
        public string Description { get; }
        public string BadgeText { get; }
        public Color AccentColor { get; }
        public Sprite Icon { get; }
        public SpecialAbilityType AbilityType { get; }

        public UpgradeOption(
            UpgradeType type,
            string title,
            string description,
            string badgeText,
            Color accentColor,
            Sprite icon = null,
            SpecialAbilityType abilityType = SpecialAbilityType.None)
        {
            Type = type;
            Title = title;
            Description = description;
            BadgeText = badgeText;
            AccentColor = accentColor;
            Icon = icon;
            AbilityType = abilityType;
        }
    }
}

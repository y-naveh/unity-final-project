using UnityEngine;

namespace ArenaSurvivor.Upgrades
{
    public enum UpgradeType
    {
        MoveSpeed,
        MaxHP,
        HPRegen,
        Damage,
        FireRate
    }

    public class UpgradeOption
    {
        public UpgradeType Type { get; }
        public string Title { get; }
        public string Description { get; }
        public string BadgeText { get; }
        public Color AccentColor { get; }

        public UpgradeOption(UpgradeType type, string title, string description, string badgeText, Color accentColor)
        {
            Type = type;
            Title = title;
            Description = description;
            BadgeText = badgeText;
            AccentColor = accentColor;
        }
    }
}

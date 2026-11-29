using Rootbound.Core;
using UnityEngine;

namespace Rootbound.Combat
{
    public sealed class WeaponStats
    {
        public WeaponType Type { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public int UnlockCostSeeds { get; }
        public int[] ComboDamages { get; }
        public float Cooldown { get; }
        public float Reach { get; }
        public Vector2 HitboxSize { get; }
        public float Knockback { get; }
        public float ChargedMultiplier { get; }
        public float SlowDuration { get; }

        public WeaponStats(
            WeaponType type,
            string displayName,
            string description,
            int unlockCostSeeds,
            int[] comboDamages,
            float cooldown,
            float reach,
            Vector2 hitboxSize,
            float knockback,
            float chargedMultiplier,
            float slowDuration)
        {
            Type = type;
            DisplayName = displayName;
            Description = description;
            UnlockCostSeeds = unlockCostSeeds;
            ComboDamages = comboDamages;
            Cooldown = cooldown;
            Reach = reach;
            HitboxSize = hitboxSize;
            Knockback = knockback;
            ChargedMultiplier = chargedMultiplier;
            SlowDuration = slowDuration;
        }
    }

    public static class WeaponCatalog
    {
        private static readonly WeaponStats Blade = new WeaponStats(
            WeaponType.LamaDiRovo,
            "Lama di Rovo",
            "Rapida e agile. Combo a 3 colpi fluida (10/12/18 danni).",
            0,
            new[] { 10, 12, 18 },
            0.22f,
            1.45f,
            new Vector2(1.75f, 1.4f),
            4.6f,
            2.1f,
            0f);

        private static readonly WeaponStats Hammer = new WeaponStats(
            WeaponType.MartelloDiCorteccia,
            "Martello di Corteccia",
            "Lento ma devastante. Forte contraccolpo e stordimento (18/22/32).",
            15,
            new[] { 18, 22, 32 },
            0.44f,
            1.65f,
            new Vector2(2.05f, 1.7f),
            9.5f,
            2.35f,
            0f);

        private static readonly WeaponStats Whip = new WeaponStats(
            WeaponType.FrustaDiLiana,
            "Frusta di Liana",
            "Ampio raggio di controllo: colpisce lontano e rallenta (11/13/19).",
            20,
            new[] { 11, 13, 19 },
            0.29f,
            2.45f,
            new Vector2(2.9f, 1.35f),
            5.5f,
            2.05f,
            1.35f);

        public static WeaponStats Get(WeaponType type)
        {
            return type switch
            {
                WeaponType.MartelloDiCorteccia => Hammer,
                WeaponType.FrustaDiLiana => Whip,
                _ => Blade
            };
        }

        public static readonly WeaponStats[] All = { Blade, Hammer, Whip };
    }
}

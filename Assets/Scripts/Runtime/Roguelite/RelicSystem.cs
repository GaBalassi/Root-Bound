using System;
using System.Collections.Generic;
using Rootbound.Core;
using Rootbound.Player;

namespace Rootbound.Roguelite
{
    public sealed class RelicDefinition
    {
        public RelicType Type { get; }
        public string DisplayName { get; }
        public string Description { get; }

        public RelicDefinition(RelicType type, string displayName, string description)
        {
            Type = type;
            DisplayName = displayName;
            Description = description;
        }
    }

    public static class RelicCatalog
    {
        public static readonly RelicDefinition PoisonThorn = new RelicDefinition(
            RelicType.SpinaVelenosa,
            "Spina Velenosa",
            "I colpi avvelenano i nemici infliggendo danni nel tempo.");

        public static readonly RelicDefinition FuriousRoot = new RelicDefinition(
            RelicType.RadiceFuriosa,
            "Radice Furiosa",
            "+50% danni quando la tua vita scende sotto o pari al 50%.");

        public static readonly RelicDefinition WindLeaf = new RelicDefinition(
            RelicType.FogliaDelVento,
            "Foglia del Vento",
            "Dash +40% piu' lungo, -20% ricarica e +35% danni in aria.");

        public static readonly RelicDefinition HealingSap = new RelicDefinition(
            RelicType.LinfaCurativa,
            "Linfa Curativa",
            "Recuperi 1 HP completando la combo di 3 colpi (ricarica 4 s).");

        public static readonly RelicDefinition OakHeart = new RelicDefinition(
            RelicType.CuoreDiQuercia,
            "Cuore di Quercia",
            "+3 HP massimi e -1 danno subito, ma -12% velocita'.");

        public static readonly RelicDefinition[] All =
        {
            PoisonThorn,
            FuriousRoot,
            WindLeaf,
            HealingSap,
            OakHeart
        };

        public static RelicDefinition Get(RelicType type)
        {
            return type switch
            {
                RelicType.SpinaVelenosa => PoisonThorn,
                RelicType.RadiceFuriosa => FuriousRoot,
                RelicType.FogliaDelVento => WindLeaf,
                RelicType.LinfaCurativa => HealingSap,
                RelicType.CuoreDiQuercia => OakHeart,
                _ => PoisonThorn
            };
        }
    }

    /// <summary>
    /// Inventario reliquie della run corrente e calcolo dei modificatori cumulativi.
    /// </summary>
    public sealed class RelicInventory
    {
        private readonly List<RelicType> _owned = new List<RelicType>();

        public IReadOnlyList<RelicType> Owned => _owned;

        public event Action<RelicType> OnRelicAdded;

        public bool Has(RelicType type) => _owned.Contains(type);

        public void Clear()
        {
            _owned.Clear();
        }

        public void Add(RelicType type)
        {
            _owned.Add(type);
            OnRelicAdded?.Invoke(type);
        }

        public List<RelicDefinition> DrawChoices(int maxChoices, Random rng)
        {
            var pool = new List<RelicDefinition>();
            for (int i = 0; i < RelicCatalog.All.Length; i++)
            {
                RelicDefinition def = RelicCatalog.All[i];
                if (!Has(def.Type))
                {
                    pool.Add(def);
                }
            }

            if (pool.Count == 0)
            {
                pool.AddRange(RelicCatalog.All);
            }

            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng != null ? rng.Next(0, i + 1) : UnityEngine.Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            int take = Math.Max(0, Math.Min(maxChoices, pool.Count));
            return pool.GetRange(0, take);
        }

        public PlayerStatsModifiers ComputeModifiers(MetaSaveData meta = null)
        {
            var mods = PlayerStatsModifiers.Default;
            if (meta != null)
            {
                mods.bonusMaxHp += meta.vitalityLevel * 2;
                mods.damageMultiplier *= 1f + meta.strengthLevel * 0.15f;
                float cooldown = 1f - meta.agilityLevel * 0.15f;
                mods.dashCooldownMultiplier *= cooldown;
                mods.rootCooldownMultiplier *= cooldown;
                mods.currencyMultiplier *= 1f + meta.harvestLevel * 0.25f;
            }

            for (int i = 0; i < _owned.Count; i++)
            {
                switch (_owned[i])
                {
                    case RelicType.SpinaVelenosa:
                        mods.poisonOnHit = true;
                        break;
                    case RelicType.RadiceFuriosa:
                        mods.lowHpDamageMultiplier *= 1.5f;
                        break;
                    case RelicType.FogliaDelVento:
                        mods.dashDistanceMultiplier *= 1.4f;
                        mods.dashCooldownMultiplier *= 0.8f;
                        mods.airDamageMultiplier *= 1.35f;
                        break;
                    case RelicType.LinfaCurativa:
                        mods.healingSapOnCombo = true;
                        break;
                    case RelicType.CuoreDiQuercia:
                        mods.bonusMaxHp += 3;
                        mods.incomingDamageReduction += 1;
                        mods.moveSpeedMultiplier *= 0.88f;
                        break;
                }
            }

            return mods;
        }
    }
}

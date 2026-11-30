using NUnit.Framework;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Player;
using UnityEngine;

namespace Rootbound.Tests
{
    public sealed class CombatTests
    {
        [Test]
        public void WeaponsOfferDistinctSpeedDamageAndReach()
        {
            var blade = WeaponCatalog.Get(WeaponType.LamaDiRovo);
            var hammer = WeaponCatalog.Get(WeaponType.MartelloDiCorteccia);
            var whip = WeaponCatalog.Get(WeaponType.FrustaDiLiana);
            Assert.AreEqual(3, WeaponCatalog.All.Length);
            Assert.Greater(hammer.ComboDamages[2], blade.ComboDamages[2]);
            Assert.Greater(hammer.Cooldown, blade.Cooldown);
            Assert.Greater(whip.Reach, blade.Reach);
            Assert.Greater(whip.SlowDuration, 0f);
        }

        [Test]
        public void DamageCombinesChargedAirAndLowHealthBonuses()
        {
            var modifiers = PlayerStatsModifiers.Default;
            modifiers.damageMultiplier = 1.2f;
            modifiers.airDamageMultiplier = 1.35f;
            modifiers.lowHpDamageMultiplier = 1.5f;
            Assert.AreEqual(12, CombatDamageCalculator.CalculateDamage(10, false, 2.1f,
                false, false, false, 10, 10, modifiers));
            Assert.AreEqual(51, CombatDamageCalculator.CalculateDamage(10, true, 2.1f,
                false, false, true, 4, 10, modifiers));
        }

        [Test]
        public void ConfiguringHealthRestoresLifeAndClearsInvulnerability()
        {
            var target = new GameObject("HealthTest");
            try
            {
                var health = target.AddComponent<HealthComponent>();
                health.Configure(10, 1f);
                Assert.AreEqual(3, health.ApplyDamage(3, Vector2.zero, 0f));
                Assert.AreEqual(0, health.ApplyDamage(3, Vector2.zero, 0f));
                health.SetExternalInvulnerable(true);
                health.Configure(10, 1f);
                Assert.AreEqual(10, health.CurrentHp);
                Assert.IsFalse(health.IsInvulnerable);
                Assert.AreEqual(3, health.ApplyDamage(3, Vector2.zero, 0f));
            }
            finally { Object.DestroyImmediate(target); }
        }

        [Test]
        public void RootBindStopsMovementAndPoisonBypassesDamageReduction()
        {
            var target = new GameObject("StatusTest");
            try
            {
                var health = target.AddComponent<HealthComponent>();
                health.Configure(40, 0f);
                health.SetDamageReduction(1);
                var status = target.AddComponent<StatusEffectComponent>();
                status.BindHealth(health);
                status.ApplyRootBind(1.5f);
                Assert.AreEqual(0f, status.SpeedMultiplier);
                Assert.AreEqual(1.25f, status.IncomingDamageMultiplier);
                Assert.AreEqual(4, health.ApplyDamage(5, Vector2.zero, 0f));
                status.ApplyPoison(2.5f, 3);
                status.Tick(0.8f);
                Assert.AreEqual(33, health.CurrentHp);
            }
            finally { Object.DestroyImmediate(target); }
        }
    }
}

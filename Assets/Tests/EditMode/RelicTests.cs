using System.Linq;
using NUnit.Framework;
using Rootbound.Core;
using Rootbound.Roguelite;

namespace Rootbound.Tests
{
    public sealed class RelicTests
    {
        [Test]
        public void CatalogContainsFiveDistinctRelicsWithDescriptions()
        {
            Assert.AreEqual(5, RelicCatalog.All.Length);
            Assert.AreEqual(5, RelicCatalog.All.Select(r => r.Type).Distinct().Count());
            foreach (var relic in RelicCatalog.All)
            {
                Assert.IsNotEmpty(relic.DisplayName);
                Assert.IsNotEmpty(relic.Description);
            }
        }

        [Test]
        public void ChoicesAreDistinctReproducibleAndExcludeOwnedRelics()
        {
            var inventory = new RelicInventory();
            inventory.Add(RelicType.CuoreDiQuercia);
            var first = inventory.DrawChoices(3, new System.Random(37));
            var second = inventory.DrawChoices(3, new System.Random(37));
            Assert.AreEqual(3, first.Count);
            Assert.AreEqual(3, first.Select(r => r.Type).Distinct().Count());
            Assert.IsFalse(first.Any(r => r.Type == RelicType.CuoreDiQuercia));
            CollectionAssert.AreEqual(first.Select(r => r.Type), second.Select(r => r.Type));
        }

        [Test]
        public void FiveRelicsCombineCombatMobilityAndHealthModifiers()
        {
            var inventory = new RelicInventory();
            foreach (var relic in RelicCatalog.All) inventory.Add(relic.Type);
            var modifiers = inventory.ComputeModifiers();
            Assert.IsTrue(modifiers.poisonOnHit);
            Assert.IsTrue(modifiers.healingSapOnCombo);
            Assert.AreEqual(1.5f, modifiers.lowHpDamageMultiplier);
            Assert.AreEqual(1.35f, modifiers.airDamageMultiplier);
            Assert.AreEqual(1.4f, modifiers.dashDistanceMultiplier);
            Assert.AreEqual(0.8f, modifiers.dashCooldownMultiplier);
            Assert.AreEqual(3, modifiers.bonusMaxHp);
            Assert.AreEqual(1, modifiers.incomingDamageReduction);
            Assert.AreEqual(0.88f, modifiers.moveSpeedMultiplier);
        }

        [Test]
        public void ClearingInventoryRemovesBonusesAndFullCollectionStillOffersChoices()
        {
            var inventory = new RelicInventory();
            foreach (var relic in RelicCatalog.All) inventory.Add(relic.Type);
            Assert.AreEqual(3, inventory.DrawChoices(3, new System.Random(11)).Count);
            Assert.IsEmpty(inventory.DrawChoices(0, null));
            inventory.Clear();
            Assert.IsEmpty(inventory.Owned);
            var modifiers = inventory.ComputeModifiers();
            Assert.IsFalse(modifiers.poisonOnHit || modifiers.healingSapOnCombo);
            Assert.AreEqual(0, modifiers.bonusMaxHp);
            Assert.AreEqual(0, modifiers.incomingDamageReduction);
            Assert.AreEqual(1f, modifiers.dashDistanceMultiplier);
            Assert.AreEqual(1f, modifiers.moveSpeedMultiplier);
        }
    }
}

using System;
using System.IO;
using NUnit.Framework;
using Rootbound.Core;
using Rootbound.Roguelite;

namespace Rootbound.Tests
{
    public sealed class MetaProgressionTests
    {
        private string _path;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), "rootbound-meta-tests-" + Guid.NewGuid().ToString("N") + ".json");
            MetaProgressionService.SetSavePathOverride(_path);
        }

        [TearDown]
        public void TearDown()
        {
            MetaProgressionService.SetSavePathOverride(null);
            if (File.Exists(_path)) File.Delete(_path);
            if (File.Exists(_path + ".tmp")) File.Delete(_path + ".tmp");
        }

        [Test]
        public void PurchasesRejectInsufficientFundsInvalidTypesAndMaximumLevels()
        {
            Assert.IsFalse(MetaProgressionService.TryBuyUpgrade(MetaUpgradeType.Vitality));
            var data = MetaProgressionService.GetOrLoad();
            data.seeds = 1000;
            Assert.IsFalse(MetaProgressionService.TryBuyUpgrade((MetaUpgradeType)99));
            Assert.AreEqual(1000, data.seeds);
            foreach (MetaUpgradeType type in Enum.GetValues(typeof(MetaUpgradeType)))
            {
                int max = MetaProgressionService.GetUpgradeMaxLevel(type);
                for (int i = 0; i < max; i++)
                {
                    int before = data.seeds;
                    int cost = MetaProgressionService.GetUpgradeCost(type);
                    Assert.IsTrue(MetaProgressionService.TryBuyUpgrade(type));
                    Assert.AreEqual(before - cost, data.seeds);
                }
                int remaining = data.seeds;
                Assert.IsFalse(MetaProgressionService.TryBuyUpgrade(type));
                Assert.AreEqual(remaining, data.seeds);
                Assert.AreEqual(0, MetaProgressionService.GetUpgradeCost(type));
            }
        }

        [Test]
        public void SeedsUpgradesAndRecordsSurviveReloadWithoutATemporaryFile()
        {
            MetaProgressionService.GetOrLoad().seeds = 30;
            Assert.IsTrue(MetaProgressionService.TryBuyUpgrade(MetaUpgradeType.Vitality));
            MetaProgressionService.RecordRunCompleted(5, 3, false);
            MetaProgressionService.ResetCache();
            var data = MetaProgressionService.GetOrLoad();
            Assert.AreEqual(27, data.seeds);
            Assert.AreEqual(1, data.vitalityLevel);
            Assert.AreEqual(1, data.totalRuns);
            Assert.AreEqual(3, data.bestStage);
            Assert.AreEqual(12, MetaProgressionService.GetBaseMaxHp());
            Assert.IsTrue(File.Exists(_path));
            Assert.IsFalse(File.Exists(_path + ".tmp"));
        }

        [Test]
        public void InvalidJsonAndOutOfRangeValuesLoadSafely()
        {
            File.WriteAllText(_path, "{broken");
            Assert.AreEqual(0, MetaProgressionService.GetOrLoad().seeds);
            File.WriteAllText(_path, "{\"seeds\":-5,\"totalRuns\":-1,\"vitalityLevel\":99,\"agilityLevel\":-3,\"bestStage\":90}");
            MetaProgressionService.ResetCache();
            var data = MetaProgressionService.GetOrLoad();
            Assert.AreEqual(0, data.seeds);
            Assert.AreEqual(0, data.totalRuns);
            Assert.AreEqual(3, data.vitalityLevel);
            Assert.AreEqual(0, data.agilityLevel);
            Assert.AreEqual(5, data.bestStage);
        }

        [Test]
        public void PermanentModifiersCombineWithRelicsOnce()
        {
            var data = new MetaSaveData { vitalityLevel = 2, strengthLevel = 2, agilityLevel = 2, harvestLevel = 1 };
            var inventory = new RelicInventory();
            inventory.Add(RelicType.CuoreDiQuercia);
            inventory.Add(RelicType.FogliaDelVento);
            var modifiers = inventory.ComputeModifiers(data);
            Assert.AreEqual(7, modifiers.bonusMaxHp);
            Assert.AreEqual(1.3f, modifiers.damageMultiplier, 0.001f);
            Assert.AreEqual(0.7f, modifiers.rootCooldownMultiplier, 0.001f);
            Assert.AreEqual(0.56f, modifiers.dashCooldownMultiplier, 0.001f);
            Assert.AreEqual(1.25f, modifiers.currencyMultiplier, 0.001f);
            Assert.AreEqual(0, new RelicInventory().ComputeModifiers().bonusMaxHp);
        }

        [Test]
        public void WeaponUnlocksChargeOnceAndSelectedWeaponSurvivesReload()
        {
            Assert.AreEqual(WeaponType.LamaDiRovo, MetaProgressionService.GetSelectedWeapon());
            Assert.IsFalse(MetaProgressionService.TryUnlockOrEquipWeapon(WeaponType.MartelloDiCorteccia));
            var data = MetaProgressionService.GetOrLoad();
            data.seeds = 35;
            Assert.IsFalse(MetaProgressionService.TryUnlockOrEquipWeapon((WeaponType)99));
            Assert.AreEqual(35, data.seeds);
            Assert.IsTrue(MetaProgressionService.TryUnlockOrEquipWeapon(WeaponType.MartelloDiCorteccia));
            Assert.AreEqual(20, data.seeds);
            Assert.IsTrue(MetaProgressionService.TryUnlockOrEquipWeapon(WeaponType.FrustaDiLiana));
            Assert.AreEqual(0, data.seeds);
            Assert.IsTrue(MetaProgressionService.TryUnlockOrEquipWeapon(WeaponType.MartelloDiCorteccia));
            Assert.IsTrue(MetaProgressionService.TryUnlockOrEquipWeapon(WeaponType.FrustaDiLiana));
            Assert.AreEqual(0, data.seeds);
            MetaProgressionService.ResetCache();
            Assert.AreEqual(WeaponType.FrustaDiLiana, MetaProgressionService.GetSelectedWeapon());
            Assert.IsTrue(MetaProgressionService.IsWeaponUnlocked(WeaponType.MartelloDiCorteccia));
            Assert.IsFalse(MetaProgressionService.IsWeaponUnlocked((WeaponType)99));
            Assert.AreEqual(3, MetaProgressionService.GetOrLoad().unlockedWeapons.Count);
        }

        [Test]
        public void OlderProgressKeepsSeedsAndUpgradesWithTheBladeAvailable()
        {
            File.WriteAllText(_path, "{\"seeds\":17,\"totalRuns\":4,\"strengthLevel\":2}");
            var data = MetaProgressionService.GetOrLoad();
            Assert.AreEqual(17, data.seeds);
            Assert.AreEqual(4, data.totalRuns);
            Assert.AreEqual(2, data.strengthLevel);
            Assert.IsTrue(MetaProgressionService.IsWeaponUnlocked(WeaponType.LamaDiRovo));
            Assert.IsFalse(MetaProgressionService.IsWeaponUnlocked(WeaponType.FrustaDiLiana));
            Assert.AreEqual(WeaponType.LamaDiRovo, MetaProgressionService.GetSelectedWeapon());
        }

        [TestCase("null", 2)]
        [TestCase("[1,1,99,-1]", 2)]
        [TestCase("[1,1,99,-1]", 99)]
        public void InvalidWeaponDataCannotSelectALockedWeapon(string unlocked, int selected)
        {
            File.WriteAllText(_path, "{\"unlockedWeapons\":" + unlocked + ",\"selectedWeapon\":" + selected + "}");
            var data = MetaProgressionService.GetOrLoad();
            CollectionAssert.AreEquivalent(unlocked == "null" ? new[] { 0 } : new[] { 0, 1 }, data.unlockedWeapons);
            Assert.AreEqual(WeaponType.LamaDiRovo, MetaProgressionService.GetSelectedWeapon());
        }

        [Test]
        public void ProgressionUsesItsOwnDefaultFilename()
        {
            MetaProgressionService.SetSavePathOverride(null);
            Assert.AreEqual("rootbound_progress.json", Path.GetFileName(MetaProgressionService.SaveFilePath));
            MetaProgressionService.SetSavePathOverride(_path);
        }
    }
}

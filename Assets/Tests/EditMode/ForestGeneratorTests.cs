using System.Linq;
using NUnit.Framework;
using Rootbound.Core;
using Rootbound.World;
using UnityEngine;

namespace Rootbound.Tests
{
    public sealed class ForestGeneratorTests
    {
        [Test]
        public void SeedReproducesEnemyPositions()
        {
            var a = ForestRunGenerator.BuildStage(1, RoomType.Entrance, 357);
            var b = ForestRunGenerator.BuildStage(1, RoomType.Entrance, 357);
            CollectionAssert.AreEqual(a.Enemies.Select(e => e.Position), b.Enemies.Select(e => e.Position));
            Assert.IsTrue(Enumerable.Range(358, 30).Any(seed =>
                !a.Enemies.Select(e => e.Position).SequenceEqual(ForestRunGenerator.BuildStage(1, RoomType.Entrance, seed).Enemies.Select(e => e.Position))));
        }

        [Test]
        public void EveryBranchLeadsToThePreBossRoomAndGuardian()
        {
            foreach (int seed in Enumerable.Range(1, 64))
            {
                var entrance = ForestRunGenerator.BuildStage(1, RoomType.Entrance, seed);
                foreach (var firstExit in entrance.Exits)
                {
                    var second = ForestRunGenerator.BuildStage(2, firstExit.TargetType, seed);
                    foreach (var secondExit in second.Exits)
                    {
                        var third = ForestRunGenerator.BuildStage(3, secondExit.TargetType, seed);
                        var fourth = ForestRunGenerator.BuildStage(4, third.Exits.Single().TargetType, seed);
                        var fifth = ForestRunGenerator.BuildStage(5, fourth.Exits.Single().TargetType, seed);
                        Assert.AreEqual(RoomType.PreBoss, fourth.Type);
                        Assert.IsTrue(fifth.SpawnBoss);
                        Assert.AreEqual(RoomType.Boss, fifth.Type);
                        Assert.IsEmpty(fifth.Exits);
                    }
                }
            }
        }

        [TestCase(1, RoomType.Entrance)]
        [TestCase(2, RoomType.Parkour)]
        [TestCase(2, RoomType.EliteCombat)]
        [TestCase(3, RoomType.Merchant)]
        [TestCase(3, RoomType.SecretRoots)]
        [TestCase(4, RoomType.PreBoss)]
        public void SameSeedReproducesGeometryEnemiesAndRewards(int stage, RoomType type)
        {
            foreach (int seed in new[] { int.MinValue, -1, 0, 1, 357, 99999, int.MaxValue })
            {
                var a = ForestRunGenerator.BuildStage(stage, type, seed);
                var b = ForestRunGenerator.BuildStage(stage, type, seed);
                Assert.AreEqual(a.VariantIndex, b.VariantIndex);
                Assert.AreEqual(a.Title, b.Title);
                Assert.AreEqual(a.Width, b.Width);
                Assert.AreEqual(a.Height, b.Height);
                Assert.AreEqual(a.PlayerSpawn, b.PlayerSpawn);
                Assert.AreEqual(a.ChestPos, b.ChestPos);
                Assert.AreEqual(a.MerchantPos, b.MerchantPos);
                Assert.AreEqual(a.NaturalSwitchPos, b.NaturalSwitchPos);
                Assert.AreEqual(a.SecretBridge?.Bounds, b.SecretBridge?.Bounds);
                CollectionAssert.AreEqual(a.SolidGrounds.Select(p => p.Bounds), b.SolidGrounds.Select(p => p.Bounds));
                CollectionAssert.AreEqual(a.OneWayPlatforms.Select(p => p.Bounds), b.OneWayPlatforms.Select(p => p.Bounds));
                CollectionAssert.AreEqual(a.HazardZones, b.HazardZones);
                CollectionAssert.AreEqual(a.RootAnchors, b.RootAnchors);
                CollectionAssert.AreEqual(a.Enemies.Select(e => (e.Kind, e.Position, e.Hp)), b.Enemies.Select(e => (e.Kind, e.Position, e.Hp)));
                CollectionAssert.AreEqual(a.Exits.Select(e => (e.TargetType, e.IsHardRoute)), b.Exits.Select(e => (e.TargetType, e.IsHardRoute)));
            }
        }

        [TestCase(1, RoomType.Entrance)]
        [TestCase(2, RoomType.Parkour)]
        [TestCase(2, RoomType.EliteCombat)]
        [TestCase(3, RoomType.Merchant)]
        [TestCase(3, RoomType.SecretRoots)]
        [TestCase(4, RoomType.PreBoss)]
        public void DifferentSeedsProvideThreeDistinctRoomLayouts(int stage, RoomType type)
        {
            var rooms = Enumerable.Range(1, 128).Select(seed => ForestRunGenerator.BuildStage(stage, type, seed)).ToArray();
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, rooms.Select(r => r.VariantIndex).Distinct());
            var variants = rooms.GroupBy(r => r.VariantIndex).Select(g => g.First()).ToArray();
            Assert.AreEqual(3, variants.Select(r => r.Title).Distinct().Count());
            for (int i = 0; i < variants.Length; i++)
                for (int j = i + 1; j < variants.Length; j++)
                    Assert.IsFalse(variants[i].SolidGrounds.Concat(variants[i].OneWayPlatforms).Select(p => p.Bounds)
                        .SequenceEqual(variants[j].SolidGrounds.Concat(variants[j].OneWayPlatforms).Select(p => p.Bounds)));
        }

        [TestCase(1, RoomType.Entrance)]
        [TestCase(2, RoomType.Parkour)]
        [TestCase(2, RoomType.EliteCombat)]
        [TestCase(3, RoomType.Merchant)]
        [TestCase(3, RoomType.SecretRoots)]
        [TestCase(4, RoomType.PreBoss)]
        public void VariantsKeepSpawnsRewardsAndExitsOnSafeGeometry(int stage, RoomType type)
        {
            foreach (int seed in Enumerable.Range(1, 128))
            {
                var room = ForestRunGenerator.BuildStage(stage, type, seed);
                Assert.AreEqual(stage, room.StageIndex);
                Assert.AreEqual(type, room.Type);
                Assert.IsTrue(room.SolidGrounds.Any(g => Supports(g.Bounds, room.PlayerSpawn, 0.01f)), room.Title);
                Assert.IsFalse(room.HazardZones.Any(h => h.Contains(room.PlayerSpawn)));
                var platforms = room.SolidGrounds.Concat(room.OneWayPlatforms).ToList();
                if (room.SecretBridge != null) platforms.Add(room.SecretBridge);
                foreach (var ground in platforms)
                {
                    Assert.Greater(ground.Bounds.width, 0f);
                    Assert.Greater(ground.Bounds.height, 0f);
                    Assert.GreaterOrEqual(ground.Bounds.xMin, 0f);
                    Assert.LessOrEqual(ground.Bounds.xMax, room.Width);
                    Assert.Less(ground.Bounds.yMax, room.Height);
                }
                Assert.IsTrue(room.ChestPos.HasValue);
                Assert.IsTrue(platforms.Any(p => Supports(p.Bounds, room.ChestPos.Value, 0.85f)), room.Title + " forziere");
                foreach (var enemy in room.Enemies)
                    Assert.IsTrue(platforms.Any(p => Supports(p.Bounds, enemy.Position, 0.85f)), room.Title + " nemico " + enemy.Position);
                foreach (var anchor in room.RootAnchors)
                    Assert.IsTrue(new Rect(0f, 0f, room.Width, room.Height).Contains(anchor));
                if (type == RoomType.Merchant)
                {
                    Assert.IsEmpty(room.Enemies);
                    Assert.IsTrue(room.MerchantPos.HasValue);
                    Assert.IsTrue(room.SolidGrounds.Any(p => Supports(p.Bounds, room.MerchantPos.Value, 0.01f)));
                }
                if (type == RoomType.SecretRoots)
                {
                    Assert.IsTrue(room.NaturalSwitchPos.HasValue);
                    Assert.IsNotNull(room.SecretBridge);
                    Assert.IsNotEmpty(room.HazardZones);
                }
                for (int i = 0; i < room.Exits.Count; i++)
                {
                    float x = room.Exits.Count == 1 ? room.Width - 3.5f : room.Width - 7.2f + i * 3.8f;
                    var support = room.SolidGrounds.Last(p => x >= p.Bounds.xMin && x <= p.Bounds.xMax);
                    Assert.IsFalse(room.HazardZones.Any(h => h.Contains(new Vector2(x, support.Bounds.yMax))));
                }
            }
        }

        private static bool Supports(Rect surface, Vector2 foot, float tolerance)
        {
            float height = foot.y - surface.yMax;
            return foot.x >= surface.xMin && foot.x <= surface.xMax && height >= -0.02f && height <= tolerance;
        }
    }
}

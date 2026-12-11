using System.Linq;
using NUnit.Framework;
using Rootbound.Core;
using Rootbound.World;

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
            var entrance = ForestRunGenerator.BuildStage(1, RoomType.Entrance, 123);
            foreach (var firstExit in entrance.Exits)
            {
                var second = ForestRunGenerator.BuildStage(2, firstExit.TargetType, 123);
                foreach (var secondExit in second.Exits)
                {
                    var third = ForestRunGenerator.BuildStage(3, secondExit.TargetType, 123);
                    var fourth = ForestRunGenerator.BuildStage(4, third.Exits.Single().TargetType, 123);
                    var fifth = ForestRunGenerator.BuildStage(5, fourth.Exits.Single().TargetType, 123);
                    Assert.AreEqual(RoomType.PreBoss, fourth.Type);
                    Assert.IsTrue(fifth.SpawnBoss);
                    Assert.AreEqual(RoomType.Boss, fifth.Type);
                    Assert.IsEmpty(fifth.Exits);
                }
            }
        }
    }
}

using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Enemies;
using Rootbound.Player;
using Rootbound.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Rootbound.Tests
{
    [ProgressIsolation]
    public sealed class PrototypeRewardsTests
    {
        private Keyboard _keyboard;
        private InputSettings.BackgroundBehavior _backgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;
#endif
        private PlayerController2D Player => Object.FindAnyObjectByType<PlayerController2D>();
        private PrototypeRewards Rewards => Object.FindAnyObjectByType<PrototypeRewards>();
        private static ResourcePickup[] Pickups => Object.FindObjectsByType<ResourcePickup>(FindObjectsSortMode.None);
        private static int Amount(PickupKind kind) => Pickups.Where(p => p.Kind == kind).Sum(p => p.Amount);

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _backgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _editorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            SceneManager.LoadScene("MovementPrototype");
            yield return null;
            yield return new WaitForSeconds(0.35f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _backgroundBehavior;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorBehavior;
#endif
            var oldScene = SceneManager.GetActiveScene();
            var empty = SceneManager.CreateScene("EmptyRewardsTestScene");
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(oldScene);
            var audio = GameObject.Find("RootboundAudioManager");
            if (audio != null) Object.Destroy(audio);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PickupWaitsForThePlayerToApproachAndCollectsItsAmountOnlyOnce()
        {
            int calls = 0, collected = 0;
            var pickup = ResourcePickup.Spawn(new Vector2(15f, 2.1f), PickupKind.Coin, 7, null,
                (kind, amount) => { calls++; collected += amount; });
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, calls);
            float startX = pickup.transform.position.x;
            Player.Body.position = new Vector2(12f, 2.03f);
            Player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.08f);
            Assert.Less(pickup.transform.position.x, startX);
            Assert.AreEqual(0, calls);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(1, calls);
            Assert.AreEqual(7, collected);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1, calls);
        }

        [UnityTest]
        public IEnumerator CourseResourcesUpdateTheHudAndRestartRestoresTheCourseAndWallet()
        {
            Assert.AreEqual(3, Amount(PickupKind.Coin));
            Assert.AreEqual(1, Amount(PickupKind.Seed));
            foreach (var pickup in Pickups) Assert.IsNotNull(pickup.GetComponent<SpriteRenderer>().sprite);
            Player.GetComponent<PlayerCombat>().SetWeapon(WeaponType.MartelloDiCorteccia);
            Player.Body.position = new Vector2(10f, 4.65f);
            Player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.9f);
            Assert.AreEqual(3, Rewards.Coins);
            Assert.AreEqual(0, Rewards.Seeds);
            Player.Body.position = new Vector2(17.5f, 6.85f);
            Player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(1, Rewards.Seeds);
            StringAssert.Contains("Monete: 3", GameObject.Find("CurrencyStatus").GetComponent<Text>().text);
            StringAssert.Contains("Semi Magici: 1", GameObject.Find("CurrencyStatus").GetComponent<Text>().text);
            yield return MovementPrototypeSceneTests.CaptureScene("course-rewards.png");
            yield return Press(Key.R);
            Assert.AreEqual(0, Rewards.Coins);
            Assert.AreEqual(0, Rewards.Seeds);
            Assert.AreEqual(3, Amount(PickupKind.Coin));
            Assert.AreEqual(1, Amount(PickupKind.Seed));
            Assert.AreEqual(WeaponType.MartelloDiCorteccia, Player.GetComponent<PlayerCombat>().CurrentWeapon);
        }

        [UnityTest]
        public IEnumerator EachOpponentDropsItsRewardExactlyOnceAfterDefeat()
        {
            int[] coins = { 2, 3, 2 };
            int[] seeds = { 1, 2, 2 };
            for (int i = 0; i < 3; i++)
            {
                var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
                enemy.TakePlayerHit(1000, Vector2.zero, 0f, false, false);
                Assert.AreEqual(3 + coins[i], Amount(PickupKind.Coin));
                Assert.AreEqual(1 + seeds[i], Amount(PickupKind.Seed));
                enemy.TakePlayerHit(1000, Vector2.zero, 0f, false, false);
                Assert.AreEqual(3 + coins[i], Amount(PickupKind.Coin));
                Assert.AreEqual(1 + seeds[i], Amount(PickupKind.Seed));
                Assert.AreEqual(0, Rewards.Coins, "Le ricompense vanno raccolte, non accreditate a distanza.");
                yield return Press(Key.Tab);
            }
        }

        [UnityTest]
        public IEnumerator DeadPlayerCannotCollectAndRestartRemovesNearbyOldPickups()
        {
            Player.GetComponent<HealthComponent>().ApplyDamage(10, Vector2.zero, 0f, true);
            int calls = 0;
            var pickup = ResourcePickup.Spawn(new Vector2(3f, 2.5f), PickupKind.Seed, 5, null,
                (kind, amount) => calls++);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, calls);
            Assert.IsNotNull(pickup);
            yield return Press(Key.R);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(pickup == null);
            Assert.AreEqual(0, calls);
            Assert.AreEqual(0, Rewards.Seeds);
            Assert.AreEqual(10, Player.GetComponent<HealthComponent>().CurrentHp);
            Assert.AreEqual(4, Pickups.Length);
        }

        [UnityTest]
        public IEnumerator SwitchingOpponentClearsCollectedAndUncollectedRewards()
        {
            Player.Body.position = new Vector2(10f, 4.65f);
            Player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.9f);
            Assert.AreEqual(3, Rewards.Coins);
            var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            enemy.TakePlayerHit(1000, Vector2.zero, 0f, false, false);
            Assert.Greater(Pickups.Length, 1);
            yield return Press(Key.Tab);
            Assert.AreEqual(0, Rewards.Coins);
            Assert.AreEqual(0, Rewards.Seeds);
            Assert.AreEqual(4, Pickups.Length);
            Assert.IsInstanceOf<CorruptWolfEnemy>(Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy);
        }

        [UnityTest]
        public IEnumerator BossRewardCanBeCollectedAndDoesNotLeakAcrossSceneChanges()
        {
            yield return Press(Key.B);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, Pickups.Length);
            var boss = Object.FindAnyObjectByType<BossPrototypeController>().Boss;
            boss.TakePlayerHit(1000, Vector2.zero, 0f, false, false);
            Assert.AreEqual(15, Amount(PickupKind.Coin));
            Assert.AreEqual(12, Amount(PickupKind.Seed));
            yield return MovementPrototypeSceneTests.CaptureScene("boss-rewards.png");
            Player.Body.position = new Vector2(21f, 2.03f);
            Player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.9f);
            Assert.AreEqual(15, Rewards.Coins);
            Assert.AreEqual(12, Rewards.Seeds);
            Assert.AreEqual(0, Pickups.Length);
            yield return Press(Key.B);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, Rewards.Coins);
            Assert.AreEqual(0, Rewards.Seeds);
            var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            enemy.TakePlayerHit(1000, Vector2.zero, 0f, false, false);
            Assert.AreEqual(5, Amount(PickupKind.Coin), "Il vecchio gestore dell'arena non deve duplicare i drop.");
            Assert.AreEqual(2, Amount(PickupKind.Seed));
        }

        [UnityTest]
        public IEnumerator RewardsIgnoreEnemiesBelongingToAnotherScene()
        {
            var otherScene = SceneManager.CreateScene("OtherRewardsScene");
            var obj = new GameObject("OtherSceneEnemy");
            SceneManager.MoveGameObjectToScene(obj, otherScene);
            var enemy = obj.AddComponent<MossSlimeEnemy>();
            enemy.InitializeEnemy(null, Player.transform, 10, 9, 9);
            enemy.TakePlayerHit(1000, Vector2.zero, 0f, false, false);
            Assert.AreEqual(3, Amount(PickupKind.Coin));
            Assert.AreEqual(1, Amount(PickupKind.Seed));
            yield return SceneManager.UnloadSceneAsync(otherScene);
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }
    }
}

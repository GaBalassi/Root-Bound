using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rootbound.Combat;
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
    public sealed class TreasureChestTests
    {
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private InputSettings.BackgroundBehavior _backgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;
#endif
        private PrototypeRewards Rewards => Object.FindAnyObjectByType<PrototypeRewards>();
        private PlayerController2D Player => Object.FindAnyObjectByType<PlayerController2D>();
        private static ResourcePickup[] Pickups => Object.FindObjectsByType<ResourcePickup>(FindObjectsSortMode.None);
        private static Text Prompt => GameObject.Find("InteractionPrompt").GetComponent<Text>();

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
            // Le risorse del percorso sono già coperte dai test delle ricompense.
            foreach (var pickup in Pickups) Object.Destroy(pickup.gameObject);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(_keyboard);
            if (_gamepad != null) InputSystem.RemoveDevice(_gamepad);
            _gamepad = null;
            InputSystem.settings.backgroundBehavior = _backgroundBehavior;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorBehavior;
#endif
            var oldScene = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("EmptyChestTestScene"));
            yield return SceneManager.UnloadSceneAsync(oldScene);
            var audio = GameObject.Find("RootboundAudioManager");
            if (audio != null) Object.Destroy(audio);
            yield return null;
        }

        [UnityTest]
        public IEnumerator KeyboardOpensOnlyANearbyChestAndGrantsEachRewardOnce()
        {
            Assert.AreEqual(2, Rewards.Chests.Count);
            yield return Press(Key.E);
            Assert.IsTrue(Rewards.Chests.All(c => !c.IsOpened));
            Assert.AreEqual(string.Empty, Prompt.text);
            yield return ApproachChest();
            var chest = Rewards.Chests[0];
            Assert.AreSame(chest, Rewards.NearestChest);
            StringAssert.Contains("Apri forziere", Prompt.text);
            yield return MovementPrototypeSceneTests.CaptureScene("chest-closed.png");
            yield return Press(Key.E);
            Assert.IsTrue(chest.IsOpened);
            Assert.IsFalse(Rewards.Chests[1].IsOpened);
            Assert.AreEqual(3, Pickups.Where(p => p.Kind == PickupKind.Coin).Sum(p => p.Amount));
            Assert.AreEqual(2, Pickups.Where(p => p.Kind == PickupKind.Seed).Sum(p => p.Amount));
            Assert.IsFalse(chest.TryOpen());
            yield return Press(Key.E);
            Assert.AreEqual(5, Pickups.Length);
            Assert.AreEqual(string.Empty, Prompt.text);
            yield return MovementPrototypeSceneTests.CaptureScene("chest-open.png");
        }

        [UnityTest]
        public IEnumerator GamepadOpensTheChestAndChangesItsVisibleSprite()
        {
            yield return ApproachChest();
            var chest = Rewards.Chests[0];
            var renderer = chest.GetComponent<SpriteRenderer>();
            var closed = renderer.sprite;
            Assert.IsNotNull(closed);
            _gamepad = InputSystem.AddDevice<Gamepad>();
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.DpadUp));
            yield return null;
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null;
            Assert.IsTrue(chest.IsOpened);
            Assert.IsNotNull(renderer.sprite);
            Assert.AreNotSame(closed, renderer.sprite);
            foreach (var pickup in Pickups) Assert.IsNotNull(pickup.GetComponent<SpriteRenderer>().sprite);
        }

        [UnityTest]
        public IEnumerator ChestResourcesAreCollectedThroughTheMagnetAndUpdateTheWallet()
        {
            yield return ApproachChest();
            yield return Press(Key.E);
            Assert.AreEqual(0, Rewards.Coins);
            Assert.AreEqual(0, Rewards.Seeds);
            yield return new WaitForSeconds(0.9f);
            Assert.AreEqual(3, Rewards.Coins);
            Assert.AreEqual(2, Rewards.Seeds);
            Assert.AreEqual(0, Pickups.Length);
            StringAssert.Contains("Monete: 3", GameObject.Find("CurrencyStatus").GetComponent<Text>().text);
            StringAssert.Contains("Semi Magici: 2", GameObject.Find("CurrencyStatus").GetComponent<Text>().text);
        }

        [UnityTest]
        public IEnumerator RestartRemovesOldChestsAndLootAndRestoresClosedChests()
        {
            yield return ApproachChest();
            var oldChest = Rewards.Chests[0];
            yield return Press(Key.E);
            var oldLoot = Pickups;
            Assert.AreEqual(5, oldLoot.Length);
            yield return Press(Key.R);
            Assert.IsTrue(oldChest == null);
            Assert.IsTrue(oldLoot.All(p => p == null));
            Assert.AreEqual(2, Rewards.Chests.Count);
            Assert.IsTrue(Rewards.Chests.All(c => !c.IsOpened));
            Assert.AreEqual(4, Pickups.Length);
            Assert.AreEqual(0, Rewards.Coins);
            Assert.AreEqual(0, Rewards.Seeds);
            Assert.AreEqual(string.Empty, Prompt.text);
        }

        [UnityTest]
        public IEnumerator DeadOrLockedPlayerCannotOpenChests()
        {
            yield return ApproachChest();
            var chest = Rewards.Chests[0];
            Player.SetControlLocked(true);
            yield return Press(Key.E);
            Assert.IsFalse(chest.IsOpened);
            Assert.AreEqual(string.Empty, Prompt.text);
            Player.SetControlLocked(false);
            Player.GetComponent<HealthComponent>().ApplyDamage(10, Vector2.zero, 0f, true);
            yield return Press(Key.E);
            Assert.IsFalse(chest.IsOpened);
            Assert.AreEqual(0, Pickups.Length);
            yield return Press(Key.R);
            yield return ApproachChest();
            yield return Press(Key.E);
            Assert.IsTrue(Rewards.Chests[0].IsOpened);
        }

        [UnityTest]
        public IEnumerator SwitchingArenaReplacesTheChestPromptAndCreatesNoDuplicateChests()
        {
            yield return ApproachChest();
            Assert.IsNotEmpty(Prompt.text);
            yield return Press(Key.B);
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(1, Rewards.Chests.Count);
            Assert.AreEqual(1, Object.FindObjectsByType<TreasureChest>(FindObjectsSortMode.None).Length);
            StringAssert.Contains("forziere delle reliquie", Prompt.text);
            yield return Press(Key.B);
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(2, Rewards.Chests.Count);
            Assert.AreEqual(2, Object.FindObjectsByType<TreasureChest>(FindObjectsSortMode.None).Length);
            Assert.IsTrue(Rewards.Chests.All(c => !c.IsOpened));
            Assert.AreEqual(string.Empty, Prompt.text);
        }

        private IEnumerator ApproachChest()
        {
            Vector2 point = (Vector2)Rewards.Chests[0].transform.position + new Vector2(-1.5f, 0.05f);
            Player.Body.position = point;
            Player.transform.position = point;
            Player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.15f);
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

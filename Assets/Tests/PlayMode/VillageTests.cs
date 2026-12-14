using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rootbound.Combat;
using Rootbound.Enemies;
using Rootbound.Player;
using Rootbound.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Rootbound.Tests
{
    [ProgressIsolation]
    public sealed class VillageTests
    {
        private Keyboard _keyboard;
        private Mouse _mouse;
        private Gamepad _gamepad;
        private InputSettings.BackgroundBehavior _backgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;
#endif
        private VillageController Village => Object.FindAnyObjectByType<VillageController>();
        private PlayerController2D Player => Object.FindAnyObjectByType<PlayerController2D>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _backgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _editorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            PlayerCombat.HitstopEnabled = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene("Village");
            yield return null;
            yield return new WaitForSeconds(0.35f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(_keyboard);
            InputSystem.RemoveDevice(_mouse);
            if (_gamepad != null) InputSystem.RemoveDevice(_gamepad);
            _gamepad = null;
            InputSystem.settings.backgroundBehavior = _backgroundBehavior;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorBehavior;
#endif
            var oldScene = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("EmptyVillageTest"));
            yield return SceneManager.UnloadSceneAsync(oldScene);
            var audio = GameObject.Find("RootboundAudioManager");
            if (audio != null) Object.Destroy(audio);
            Time.timeScale = 1f;
            PlayerCombat.HitstopEnabled = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator VillageIsSafeAndRespondsToMovementAndJump()
        {
            Assert.IsEmpty(Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None));
            Assert.IsTrue(Player.IsGrounded);
            Assert.AreEqual(10, Player.GetComponent<HealthComponent>().CurrentHp);
            Assert.IsNotNull(Village.Elder.GetComponent<SpriteRenderer>().sprite);
            Assert.IsNotNull(Village.Portal.GetComponent<SpriteRenderer>().sprite);
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    Assert.IsNotNull(component, "Script mancante nel villaggio.");
            float start = Player.Body.position.x;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.D));
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(Player.Body.position.x, start + 1f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Space));
            yield return new WaitForSeconds(0.15f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            Assert.Greater(Player.Body.position.y, 2.6f);
            yield return MovementPrototypeSceneTests.CaptureScene("village.png");
        }

        [UnityTest]
        public IEnumerator ElderNeedsNearbyInteractionAndDialogueBlocksMovementAndMenu()
        {
            yield return Press(Key.E);
            Assert.IsFalse(Village.IsDialogueOpen);
            yield return Approach(Village.Elder);
            yield return Press(Key.E);
            Assert.IsTrue(Village.IsDialogueOpen);
            Assert.IsTrue(Player.IsControlLocked);
            Assert.AreEqual(0f, Time.timeScale);
            Vector2 point = Player.Body.position;
            yield return Press(Key.D);
            yield return Press(Key.M);
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.AreEqual("Village", SceneManager.GetActiveScene().name);
            Assert.Less(Vector2.Distance(point, Player.Body.position), 0.01f);
            yield return MovementPrototypeSceneTests.CaptureScene("village-elder.png");
            yield return Press(Key.Escape);
            Assert.IsFalse(Village.IsDialogueOpen);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator MouseClosesTheElderDialogue()
        {
            yield return Approach(Village.Elder);
            yield return Press(Key.E);
            Assert.IsTrue(Village.IsDialogueOpen);
            yield return Click("Chiudi");
            Assert.IsFalse(Village.IsDialogueOpen);
            Assert.IsFalse(Player.IsControlLocked);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator GamepadOpensAndClosesDialogueWithoutBufferingAJumpOrDash()
        {
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return Approach(Village.Elder);
            yield return Pad(GamepadButton.DpadUp);
            Assert.IsTrue(Village.IsDialogueOpen);
            yield return Pad(GamepadButton.East);
            yield return new WaitForSeconds(0.12f);
            Assert.IsFalse(Village.IsDialogueOpen);
            Assert.IsFalse(Player.IsDashing);
            yield return Pad(GamepadButton.DpadUp);
            Assert.IsTrue(Village.IsDialogueOpen);
            Assert.AreEqual("Chiudi", EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text);
            float ground = Player.Body.position.y;
            yield return Pad(GamepadButton.South);
            yield return new WaitForSeconds(0.15f);
            Assert.IsFalse(Village.IsDialogueOpen);
            Assert.Less(Player.Body.position.y - ground, 0.1f);
        }

        [UnityTest]
        public IEnumerator PortalStartsForestAndVReturnsAfterDefeat()
        {
            yield return Approach(Village.Portal);
            yield return MovementPrototypeSceneTests.CaptureScene("village-portal.png");
            yield return Press(Key.E);
            Assert.AreEqual("ForestRun", SceneManager.GetActiveScene().name);
            Assert.AreEqual(1, Object.FindAnyObjectByType<ForestRunController>().CurrentBlueprint.StageIndex);
            Player.GetComponent<HealthComponent>().ApplyDamage(1000, Vector2.zero, 0f, true, true);
            yield return null;
            yield return Press(Key.V);
            Assert.AreEqual("Village", SceneManager.GetActiveScene().name);
            Assert.IsFalse(Player.IsControlLocked);
            Assert.AreEqual(10, Player.GetComponent<HealthComponent>().CurrentHp);
        }

        [UnityTest]
        public IEnumerator SelectReturnsFromForestAndMReturnsToMainMenu()
        {
            yield return Approach(Village.Portal);
            yield return Press(Key.E);
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return Pad(GamepadButton.Select);
            Assert.AreEqual("Village", SceneManager.GetActiveScene().name);
            yield return Press(Key.M);
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator MainMenuButtonLoadsTheVillage()
        {
            yield return Press(Key.M);
            yield return Click("Villaggio della Radura");
            Assert.AreEqual("Village", SceneManager.GetActiveScene().name);
            Assert.AreEqual(1, Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length);
            Assert.IsNotNull(Village.Portal);
        }

        [UnityTest]
        public IEnumerator RestartClosesDialogueAndRestoresSpawn()
        {
            yield return Approach(Village.Elder);
            yield return Press(Key.E);
            Assert.IsTrue(Village.IsDialogueOpen);
            yield return Press(Key.R);
            Assert.IsFalse(Village.IsDialogueOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Player.IsControlLocked);
            Assert.AreEqual(3f, Player.Body.position.x, 0.1f);
        }

        private IEnumerator Approach(InteractableStation station)
        {
            Vector2 position = station.transform.position + new Vector3(-1.5f, 0.05f, 0f);
            Player.Body.position = position;
            Player.transform.position = position;
            Player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.15f);
        }

        private IEnumerator Click(string label)
        {
            var button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.GetComponentInChildren<Text>().text == label);
            Canvas.ForceUpdateCanvases();
            var rect = button.GetComponent<RectTransform>();
            Vector2 point = RectTransformUtility.WorldToScreenPoint(button.GetComponentInParent<Canvas>().worldCamera, rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point, buttons = 1 });
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            yield return null;
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator Pad(GamepadButton button)
        {
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(button));
            yield return null;
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null;
            yield return null;
        }
    }
}

using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rootbound.Combat;
using Rootbound.Player;
using Rootbound.UI;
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
    public sealed class MainMenuTests
    {
        private Keyboard _keyboard;
        private Mouse _mouse;
        private Gamepad _gamepad;
        private InputSettings.BackgroundBehavior _backgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;
#endif
        private MainMenuController Menu => Object.FindAnyObjectByType<MainMenuController>();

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
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return new WaitForSeconds(0.2f);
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
            SceneManager.SetActiveScene(SceneManager.CreateScene("EmptyMainMenuTest"));
            yield return SceneManager.UnloadSceneAsync(oldScene);
            var audio = GameObject.Find("RootboundAudioManager");
            if (audio != null) Object.Destroy(audio);
            Time.timeScale = 1f;
            PlayerCombat.HitstopEnabled = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator BuildStartsWithMainMenuAndSelectsTheRunButton()
        {
            Assert.AreEqual("Assets/Scenes/MainMenu.unity", SceneUtility.GetScenePathByBuildIndex(0));
            Assert.IsFalse(Menu.IsControlsOpen);
            Assert.AreEqual("Avvia Nuova Run", SelectedLabel());
            Assert.AreEqual(5, Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length);
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    Assert.IsNotNull(component, "Script mancante nel menu principale.");
            yield return MovementPrototypeSceneTests.CaptureScene("main-menu.png");
        }

        [UnityTest]
        public IEnumerator ControlsBlockTheHomeButtonsAndEscapeRestoresTheirFocus()
        {
            var run = Button("Avvia Nuova Run");
            var runRect = run.GetComponent<RectTransform>();
            var canvas = run.GetComponentInParent<Canvas>();
            Vector2 hiddenRunPoint = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, runRect.TransformPoint(runRect.rect.center));
            yield return Click("Comandi");
            Assert.IsTrue(Menu.IsControlsOpen);
            Assert.IsFalse(run.gameObject.activeInHierarchy);
            Assert.AreEqual("Chiudi", SelectedLabel());
            yield return ClickAt(hiddenRunPoint);
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            Assert.IsTrue(Menu.IsControlsOpen);
            yield return MovementPrototypeSceneTests.CaptureScene("main-menu-controls.png");
            yield return Press(Key.Escape);
            Assert.IsFalse(Menu.IsControlsOpen);
            Assert.IsTrue(run.gameObject.activeInHierarchy);
            Assert.AreEqual("Comandi", SelectedLabel());
        }

        [UnityTest]
        public IEnumerator MouseClosesControlsAndStartsTraining()
        {
            yield return Click("Comandi");
            yield return Click("Chiudi");
            Assert.IsFalse(Menu.IsControlsOpen);
            yield return Click("Allenamento");
            Assert.AreEqual("MovementPrototype", SceneManager.GetActiveScene().name);
            Assert.IsNotNull(Object.FindAnyObjectByType<MovementPrototypeController>());
        }

        [UnityTest]
        public IEnumerator MouseStartsAForestRunWithResponsiveKeyboardMovement()
        {
            yield return Click("Avvia Nuova Run");
            Assert.AreEqual("ForestRun", SceneManager.GetActiveScene().name);
            Assert.IsNotNull(Object.FindAnyObjectByType<ForestRunController>());
            yield return new WaitForSeconds(0.2f);
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            float start = player.Body.position.x;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.D));
            yield return new WaitForSeconds(0.3f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            Assert.Greater(player.Body.position.x, start + 1f);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator KeyboardNavigationSelectsAndStartsTraining()
        {
            yield return Press(Key.DownArrow);
            Assert.AreEqual("Allenamento", SelectedLabel());
            yield return Press(Key.Enter);
            Assert.AreEqual("MovementPrototype", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator GamepadOpensControlsAndCancelRestoresTheCommandsButton()
        {
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            yield return Pad(GamepadButton.DpadDown);
            Assert.AreEqual("Allenamento", SelectedLabel());
            yield return Pad(GamepadButton.DpadDown);
            Assert.AreEqual("Villaggio della Radura", SelectedLabel());
            yield return Pad(GamepadButton.DpadDown);
            Assert.AreEqual("Comandi", SelectedLabel());
            yield return Pad(GamepadButton.South);
            Assert.IsTrue(Menu.IsControlsOpen);
            Assert.AreEqual("Chiudi", SelectedLabel());
            yield return Pad(GamepadButton.East);
            Assert.IsFalse(Menu.IsControlsOpen);
            Assert.AreEqual("Comandi", SelectedLabel());
        }

        [UnityTest]
        public IEnumerator TrainingCanReturnToMainMenuAfterDeath()
        {
            yield return Click("Allenamento");
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            player.GetComponent<HealthComponent>().ApplyDamage(1000, Vector2.zero, 0f, true, true);
            yield return null;
            Assert.IsTrue(player.IsControlLocked);
            yield return Press(Key.M);
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            Assert.AreEqual("Avvia Nuova Run", SelectedLabel());
            Assert.AreEqual(1, Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator RelicSelectionBlocksMenuShortcutAndSelectReturnsAfterRestart()
        {
            yield return Click("Allenamento");
            var relics = Object.FindAnyObjectByType<PrototypeRelicController>();
            Assert.IsTrue(relics.OpenDraft());
            yield return Press(Key.M);
            Assert.AreEqual("MovementPrototype", SceneManager.GetActiveScene().name);
            Assert.AreEqual(0f, Time.timeScale);
            yield return Press(Key.R);
            Assert.AreEqual(1f, Time.timeScale);
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            yield return Pad(GamepadButton.Select);
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual("Avvia Nuova Run", SelectedLabel());
        }

        private Button Button(string label) => Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .First(b => b.GetComponentInChildren<Text>().text == label);

        private string SelectedLabel() => EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text;

        private IEnumerator Click(string label)
        {
            var button = Button(label);
            Canvas.ForceUpdateCanvases();
            var rect = button.GetComponent<RectTransform>();
            var canvas = button.GetComponentInParent<Canvas>();
            yield return ClickAt(RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, rect.TransformPoint(rect.rect.center)));
        }

        private IEnumerator ClickAt(Vector2 point)
        {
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
            yield return null;
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null;
            yield return null;
        }
    }
}

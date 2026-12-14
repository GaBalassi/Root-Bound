using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Player;
using Rootbound.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Rootbound.Tests
{
    [ProgressIsolation]
    public sealed class HazardSpikesTests
    {
        private Keyboard _keyboard;
        private InputSettings.BackgroundBehavior _backgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;
#endif
        private PlayerController2D Player => Object.FindAnyObjectByType<PlayerController2D>();
        private HealthComponent Health => Player.GetComponent<HealthComponent>();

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
            PlayerCombat.HitstopEnabled = false;
            Time.timeScale = 1f;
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
            SceneManager.SetActiveScene(SceneManager.CreateScene("EmptyHazardTestScene"));
            yield return SceneManager.UnloadSceneAsync(oldScene);
            var audio = GameObject.Find("RootboundAudioManager");
            if (audio != null) Object.Destroy(audio);
            Time.timeScale = 1f;
            PlayerCombat.HitstopEnabled = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ContactHurtsAndPushesUpWithoutRepeatedDamageDuringIFrames()
        {
            var hazard = Object.FindAnyObjectByType<HazardSpikes>();
            Assert.AreEqual(RootboundLayers.Hazard, hazard.gameObject.layer);
            Assert.IsTrue(hazard.GetComponent<BoxCollider2D>().isTrigger);
            Assert.AreEqual(2, hazard.GetComponentsInChildren<SpriteRenderer>().Length);
            Assert.IsTrue(hazard.GetComponentsInChildren<SpriteRenderer>().All(s => s.sprite != null));
            int damageEvents = 0;
            Health.OnDamaged += (_, _, _) => damageEvents++;
            Place(21.3f);
            yield return new WaitForSeconds(0.08f);
            Assert.AreEqual(9, Health.CurrentHp);
            Assert.Greater(Player.Body.position.y, 2.03f);
            Place(21.3f);
            yield return new WaitForSeconds(0.12f);
            Assert.AreEqual(9, Health.CurrentHp);
            Assert.AreEqual(1, damageEvents);
        }

        [UnityTest]
        public IEnumerator JumpCrossesTheThornsWithoutDamage()
        {
            Place(20.1f);
            yield return new WaitForSeconds(0.1f);
            Rootbound.Visuals.CameraFollow2D.Instance.SnapToTarget();
            yield return MovementPrototypeSceneTests.CaptureScene("thorns-course.png");
            Assert.IsTrue(Player.IsGrounded);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.D, Key.Space));
            float deadline = Time.time + 1.5f;
            while (Player.Body.position.x <= 23.5f && Health.CurrentHp == 10 && Time.time < deadline)
                yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            Assert.AreEqual(10, Health.CurrentHp);
            Assert.Greater(Player.Body.position.x, 23.5f);
        }

        [UnityTest]
        public IEnumerator DashCrossesTheThornsWithoutDamage()
        {
            Place(20.5f);
            yield return new WaitForSeconds(0.1f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.D, Key.LeftShift));
            yield return new WaitForSeconds(0.3f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            Assert.Greater(Player.Body.position.x, 23.5f);
            Assert.AreEqual(10, Health.CurrentHp);
        }

        [UnityTest]
        public IEnumerator ASecondContactCanHurtAfterInvulnerabilityExpires()
        {
            Place(21.3f);
            yield return new WaitForSeconds(0.08f);
            Assert.AreEqual(9, Health.CurrentHp);
            Place(3f);
            yield return new WaitForSeconds(0.8f);
            Place(21.3f);
            yield return new WaitForSeconds(0.08f);
            Assert.AreEqual(8, Health.CurrentHp);
        }

        [UnityTest]
        public IEnumerator RelicMenuPausesDamageAndContactResumesWhenItCloses()
        {
            var relics = Object.FindAnyObjectByType<PrototypeRelicController>();
            Assert.IsTrue(relics.OpenDraft());
            Place(21.3f);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(10, Health.CurrentHp);
            int choice = Enumerable.Range(0, relics.Choices.Count)
                .First(i => relics.Choices[i].Type != RelicType.CuoreDiQuercia);
            relics.SelectChoice(choice);
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(9, Health.CurrentHp);
        }

        [UnityTest]
        public IEnumerator LethalContactLocksThePlayerAndRestartRestoresTheCourse()
        {
            Health.SetCurrentHp(1);
            Place(21.3f);
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(Health.IsDead);
            Assert.IsTrue(Player.IsControlLocked);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.R));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(10, Health.CurrentHp);
            Assert.IsFalse(Player.IsControlLocked);
            Assert.AreEqual(3f, Player.Body.position.x, 0.1f);
            Assert.IsNotNull(Object.FindAnyObjectByType<HazardSpikes>());
        }

        private void Place(float x)
        {
            Player.ResetMotion();
            Player.Body.position = new Vector2(x, 2.03f);
            Player.transform.position = Player.Body.position;
            Player.Body.linearVelocity = Vector2.zero;
        }
    }
}

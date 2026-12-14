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
    public sealed class BossPrototypeSceneTests
    {
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private InputSettings.BackgroundBehavior _backgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;
#endif
        private BossPrototypeController Controller => Object.FindAnyObjectByType<BossPrototypeController>();
        private PlayerController2D Player => Object.FindAnyObjectByType<PlayerController2D>();
        private static SpriteRenderer[] Spikes => Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
            .Where(s => s.gameObject.name == "RootSpikeWarning").ToArray();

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
            SceneManager.LoadScene("BossPrototype");
            yield return null;
            yield return new WaitForSeconds(0.3f);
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
            var empty = SceneManager.CreateScene("EmptyBossTestScene");
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(oldScene);
            var audio = GameObject.Find("RootboundAudioManager");
            if (audio != null) Object.Destroy(audio);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ArenaLoadsAndKeyboardAndGamepadNavigateBetweenScenes()
        {
            Assert.IsNotNull(Controller.Boss.GetComponentInChildren<SpriteRenderer>().sprite);
            Assert.IsTrue(Player.IsGrounded);
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    Assert.IsNotNull(component, "La scena contiene uno script mancante.");
            yield return MovementPrototypeSceneTests.CaptureScene("boss-arena.png");
            yield return Press(Key.B);
            Assert.IsNotNull(Object.FindAnyObjectByType<MovementPrototypeController>());
            Assert.IsNull(Object.FindAnyObjectByType<RootGuardianBoss>());
            _gamepad = InputSystem.AddDevice<Gamepad>();
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.DpadLeft));
            yield return null;
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return new WaitForSeconds(0.15f);
            Assert.IsNotNull(Controller.Boss);
            Assert.IsNull(Object.FindAnyObjectByType<MovementPrototypeController>());
            Assert.AreEqual(0, Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator PhaseTwoStartsExactlyAtHalfHealthAndUpdatesTheBarOnce()
        {
            var boss = Controller.Boss;
            boss.enabled = false;
            int phaseEvents = 0;
            boss.OnPhaseTwoEntered += () => phaseEvents++;
            boss.TakePlayerHit(129, Vector2.zero, 0f, false, false);
            Assert.IsFalse(boss.IsPhaseTwo);
            boss.TakePlayerHit(1, Vector2.zero, 0f, false, false);
            Assert.IsTrue(boss.IsPhaseTwo);
            Assert.AreEqual(0.5f, GameObject.Find("BossHealthFill").GetComponent<Image>().fillAmount, 0.001f);
            StringAssert.Contains("FASE 2", GameObject.Find("BossStatus").GetComponent<Text>().text);
            boss.TakePlayerHit(1, Vector2.zero, 0f, false, false);
            Assert.AreEqual(1, phaseEvents);
            yield return MovementPrototypeSceneTests.CaptureScene("boss-phase-two.png");
        }

        [UnityTest]
        public IEnumerator RootInputExposesTheBossWithoutAllowingAnEndlessStagger()
        {
            var boss = Controller.Boss;
            boss.GetComponent<Rigidbody2D>().position = new Vector2(22f, 2.03f);
            Player.Body.position = new Vector2(18.5f, 2.03f);
            Player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.1f);
            Assert.AreSame(boss, Player.GetComponent<RootPowerController>().CurrentBestTarget);
            yield return Press(Key.Q);
            Assert.AreEqual(RootGuardianBoss.BossState.Stagger, boss.CurrentState);
            Assert.IsFalse(boss.IsRootTargetAvailable);
            yield return new WaitForSeconds(1f);
            boss.ApplyRootBind(10f);
            yield return new WaitForSeconds(1.3f);
            Assert.AreNotEqual(RootGuardianBoss.BossState.Stagger, boss.CurrentState,
                "Ripetere le radici durante lo stagger non deve prolungarlo.");
        }

        [UnityTest]
        public IEnumerator CombatAppliesRootBonusOnceAndUsesTheSeparateStaggerBonus()
        {
            var boss = Controller.Boss;
            boss.enabled = false;
            var body = boss.GetComponent<Rigidbody2D>();
            body.constraints = RigidbodyConstraints2D.FreezeAll;
            body.position = new Vector2(21f, 2.03f);
            Player.Body.position = new Vector2(19.5f, 2.03f);
            Player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.1f);
            var combat = Player.GetComponent<PlayerCombat>();
            var status = boss.GetComponent<StatusEffectComponent>();
            status.ApplyRootBind(2f);
            int before = boss.HealthComp.CurrentHp;
            Assert.AreEqual(1, combat.ExecuteAttack());
            Assert.AreEqual(12, before - boss.HealthComp.CurrentHp, "Il bonus radici 1.25 va applicato una sola volta.");
            status.Tick(3f);
            boss.ApplyRootBind(2f);
            combat.ResetCombatState();
            before = boss.HealthComp.CurrentHp;
            Assert.AreEqual(1, combat.ExecuteAttack());
            Assert.AreEqual(14, before - boss.HealthComp.CurrentHp, "Lo stagger applica il suo bonus 1.4.");
        }

        [UnityTest]
        public IEnumerator AttackCycleTelegraphsSpikesAndAddsMoreProjectilesInPhaseTwo()
        {
            Player.GetComponent<HealthComponent>().Configure(1000, 0.7f);
            yield return ObserveCycle(2, 3, 3);
            Controller.ResetEncounter();
            Player.GetComponent<HealthComponent>().Configure(1000, 0.7f);
            Controller.Boss.TakePlayerHit(130, Vector2.zero, 0f, false, false);
            yield return ObserveCycle(4, 4, 5);
        }

        private IEnumerator ObserveCycle(int slamCount, int eruptionCount, int volleyCount)
        {
            var boss = Controller.Boss;
            int slam = 0, eruption = 0, volley = 0;
            bool sawWarning = false, sawActiveSpike = false, recovered = false;
            float deadline = Time.time + 10f;
            while (Time.time < deadline)
            {
                var spikes = Spikes;
                sawWarning |= spikes.Any(s => s.transform.position.y > 2.4f);
                sawActiveSpike |= spikes.Any(s => s.transform.position.y < 2.1f);
                foreach (var spike in spikes)
                    Assert.That(spike.transform.position.x, Is.InRange(1f, 27f));
                switch (boss.CurrentState)
                {
                    case RootGuardianBoss.BossState.Slam: slam = Mathf.Max(slam, spikes.Length); break;
                    case RootGuardianBoss.BossState.Eruption: eruption = Mathf.Max(eruption, spikes.Length); break;
                    case RootGuardianBoss.BossState.SporeVolley:
                        volley = Mathf.Max(volley, Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Length);
                        break;
                    case RootGuardianBoss.BossState.Stagger: recovered = true; break;
                }
                if (recovered) break;
                yield return null;
            }
            Assert.AreEqual(slamCount, slam);
            Assert.AreEqual(eruptionCount, eruption);
            Assert.AreEqual(volleyCount, volley);
            Assert.IsTrue(sawWarning && sawActiveSpike, "Le radici devono essere segnalate prima di diventare pericolose.");
            Assert.IsTrue(recovered, "Dopo i tre attacchi il boss deve esporsi.");
        }

        [UnityTest]
        public IEnumerator VictoryClearsHazardsAndRestartRestoresTheFightAndSelectedWeapon()
        {
            var boss = Controller.Boss;
            var combat = Player.GetComponent<PlayerCombat>();
            yield return Press(Key.Digit2);
            Assert.AreEqual(WeaponType.MartelloDiCorteccia, combat.CurrentWeapon);
            float deadline = Time.time + 3f;
            while (Spikes.Length == 0 && Time.time < deadline) yield return null;
            Assert.Greater(Spikes.Length, 0);
            EnemyProjectile.Spawn(new Vector2(14f, 6f), Vector2.left, 1, null);
            boss.TakePlayerHit(1000, Vector2.zero, 0f, false, false);
            yield return null;
            Assert.AreEqual(0, Spikes.Length);
            Assert.AreEqual(0, Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Length);
            StringAssert.Contains("Guardiano sconfitto", GameObject.Find("CombatStatus").GetComponent<Text>().text);
            Assert.AreEqual(0f, GameObject.Find("BossHealthFill").GetComponent<Image>().fillAmount);
            yield return Press(Key.R);
            Assert.AreEqual(260, Controller.Boss.HealthComp.CurrentHp);
            Assert.IsFalse(Controller.Boss.IsPhaseTwo);
            Assert.AreEqual(10, Player.GetComponent<HealthComponent>().CurrentHp);
            Assert.AreEqual(WeaponType.MartelloDiCorteccia, combat.CurrentWeapon);
            Assert.AreEqual(4f, Player.Body.position.x, 0.1f);
            Assert.IsFalse(Player.IsControlLocked);
        }

        [UnityTest]
        public IEnumerator DeathStopsTheBossAndRestartClearsProjectilesBeforeUnlockingThePlayer()
        {
            Player.GetComponent<HealthComponent>().ApplyDamage(10, Vector2.zero, 0f, true);
            Assert.IsTrue(Player.IsControlLocked);
            Assert.IsFalse(Controller.Boss.enabled);
            EnemyProjectile.Spawn(new Vector2(4f, 2.7f), Vector2.zero, 1, null);
            yield return Press(Key.R);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(10, Player.GetComponent<HealthComponent>().CurrentHp);
            Assert.IsFalse(Player.IsControlLocked);
            Assert.IsTrue(Controller.Boss.enabled);
            Assert.AreEqual(0, Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Length);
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

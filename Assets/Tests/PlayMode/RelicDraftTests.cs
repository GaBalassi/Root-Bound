using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rootbound.Combat;
using Rootbound.Core;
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
    public sealed class RelicDraftTests
    {
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private Mouse _mouse;
        private InputSettings.BackgroundBehavior _backgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;
#endif
        private PrototypeRelicController Relics => Object.FindAnyObjectByType<PrototypeRelicController>();
        private PrototypeRewards Rewards => Object.FindAnyObjectByType<PrototypeRewards>();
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
            PlayerCombat.HitstopEnabled = false;
            SceneManager.LoadScene("MovementPrototype");
            yield return null;
            yield return new WaitForSeconds(0.35f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(_keyboard);
            if (_gamepad != null) InputSystem.RemoveDevice(_gamepad);
            if (_mouse != null) InputSystem.RemoveDevice(_mouse);
            _gamepad = null;
            _mouse = null;
            InputSystem.settings.backgroundBehavior = _backgroundBehavior;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorBehavior;
#endif
            var oldScene = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("EmptyRelicTestScene"));
            yield return SceneManager.UnloadSceneAsync(oldScene);
            var audio = GameObject.Find("RootboundAudioManager");
            if (audio != null) Object.Destroy(audio);
            Time.timeScale = 1f;
            PlayerCombat.HitstopEnabled = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator RelicChestPausesAndNumberSelectionKeepsTheEquippedWeapon()
        {
            Player.GetComponent<PlayerCombat>().SetWeapon(WeaponType.MartelloDiCorteccia);
            yield return ApproachRelicChest();
            yield return Press(Key.E);
            Assert.IsTrue(Relics.IsOpen);
            Assert.AreEqual(3, Relics.Choices.Count);
            Assert.AreEqual(3, Relics.Choices.Select(c => c.Type).Distinct().Count());
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(Player.IsControlLocked);
            Assert.IsFalse(Relics.SelectChoice(-1));
            Vector2 position = Player.Body.position;
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.AreEqual(position, Player.Body.position);
            yield return MovementPrototypeSceneTests.CaptureScene("relic-draft.png");
            var chosen = Relics.Choices[0];
            yield return Press(Key.Digit1);
            yield return null;
            Assert.IsFalse(Relics.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Player.IsControlLocked);
            Assert.AreEqual(chosen.Type, Relics.Inventory.Owned.Single());
            Assert.AreEqual(WeaponType.MartelloDiCorteccia, Player.GetComponent<PlayerCombat>().CurrentWeapon);
            Assert.IsFalse(Relics.SelectChoice(0));
            StringAssert.Contains(chosen.DisplayName, GameObject.Find("RelicStatus").GetComponent<Text>().text);
        }

        [UnityTest]
        public IEnumerator GamepadCanNavigateAndConfirmWithoutChangingEnemyOrJumping()
        {
            yield return ApproachRelicChest();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return Pad(GamepadButton.DpadUp);
            Assert.IsTrue(Relics.IsOpen);
            var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            var chosen = Relics.Choices[1].Type;
            yield return Pad(GamepadButton.DpadRight);
            Assert.AreEqual("RelicCard_2", EventSystem.current.currentSelectedGameObject.name);
            Assert.AreSame(enemy, Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy);
            float startY = Player.Body.position.y;
            yield return Pad(GamepadButton.South);
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(chosen, Relics.Inventory.Owned.Single());
            Assert.AreEqual(startY, Player.Body.position.y, 0.15f);
            Assert.IsFalse(Player.IsControlLocked);
        }

        [UnityTest]
        public IEnumerator CardsRespondToMouseClicksWhileGameplayIsPaused()
        {
            yield return ApproachRelicChest();
            yield return Press(Key.E);
            var chosen = Relics.Choices[2].Type;
            _mouse = InputSystem.AddDevice<Mouse>();
            var card = GameObject.Find("RelicCard_3").GetComponent<RectTransform>();
            var canvas = card.GetComponentInParent<Canvas>();
            Canvas.ForceUpdateCanvases();
            Vector2 point = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, card.TransformPoint(card.rect.center));
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point, buttons = 1 });
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            yield return null;
            Assert.AreEqual(chosen, Relics.Inventory.Owned.Single());
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator RestartDuringDraftClearsRelicsBonusesAndThePause()
        {
            Relics.AddRelic(RelicType.CuoreDiQuercia);
            StringAssert.Contains("13 / 13", GameObject.Find("CombatStatus").GetComponent<Text>().text);
            yield return ApproachRelicChest();
            yield return Press(Key.E);
            Assert.IsTrue(Relics.IsOpen);
            Assert.IsFalse(Relics.Choices.Any(c => c.Type == RelicType.CuoreDiQuercia));
            yield return Press(Key.R);
            Assert.IsFalse(Relics.IsOpen);
            Assert.IsEmpty(Relics.Inventory.Owned);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Player.IsControlLocked);
            var health = Player.GetComponent<HealthComponent>();
            Assert.AreEqual(10, health.MaxHp);
            Assert.AreEqual(10, health.CurrentHp);
            Assert.AreEqual(2, health.ApplyDamage(2, Vector2.zero, 0f, true));
            Assert.AreEqual(0, Player.Modifiers.incomingDamageReduction);
            Assert.IsTrue(Rewards.Chests.All(c => !c.IsOpened));
        }

        [UnityTest]
        public IEnumerator PausedBossProjectilesAndActiveSpikesCannotDamageThePlayer()
        {
            SceneManager.LoadScene("BossPrototype");
            yield return null;
            yield return new WaitForSeconds(0.3f);
            var boss = Object.FindAnyObjectByType<BossPrototypeController>().Boss;
            GameObject spike = null;
            float deadline = Time.time + 3f;
            while (spike == null && Time.time < deadline)
            {
                var renderer = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                    .FirstOrDefault(s => s.name == "RootSpikeWarning" && s.transform.position.y < 2.1f);
                if (renderer != null) spike = renderer.gameObject;
                yield return null;
            }
            Assert.IsNotNull(spike);
            yield return Press(Key.E);
            Assert.IsTrue(Relics.IsOpen);
            boss.transform.position = Player.transform.position;
            boss.GetComponent<Rigidbody2D>().position = Player.Body.position;
            spike.transform.position = new Vector3(Player.Body.position.x, 2f, 0f);
            var projectile = EnemyProjectile.Spawn(Player.Body.position + Vector2.up * 0.6f, Vector2.right, 1, null);
            Physics2D.SyncTransforms();
            int hp = Player.GetComponent<HealthComponent>().CurrentHp;
            var state = boss.CurrentState;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(hp, Player.GetComponent<HealthComponent>().CurrentHp);
            Assert.IsNotNull(projectile);
            Assert.IsNotNull(spike);
            Assert.AreEqual(state, boss.CurrentState);
            Assert.IsTrue(Relics.SelectChoice(0));
        }

        [UnityTest]
        public IEnumerator OakHeartUpdatesHealthArmorAndHudAndWindLeafExtendsTheDash()
        {
            Relics.AddRelic(RelicType.CuoreDiQuercia);
            var health = Player.GetComponent<HealthComponent>();
            Assert.AreEqual(13, health.MaxHp);
            Assert.AreEqual(13, health.CurrentHp);
            Assert.AreEqual(2, health.ApplyDamage(3, Vector2.zero, 0f, true));
            StringAssert.Contains("11 / 13", GameObject.Find("CombatStatus").GetComponent<Text>().text);
            Relics.AddRelic(RelicType.FogliaDelVento);
            Player.Body.position = new Vector2(8f, 2.03f);
            Player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.1f);
            float startX = Player.Body.position.x;
            yield return Press(Key.LeftShift);
            yield return new WaitForSeconds(0.22f);
            Assert.Greater(Player.Body.position.x - startX, 3.2f);
            Assert.AreEqual(0.88f, Player.Modifiers.moveSpeedMultiplier);
            yield return MovementPrototypeSceneTests.CaptureScene("relic-bonuses.png");
        }

        [UnityTest]
        public IEnumerator PoisonLowHealthDamageAndComboHealingAffectCombat()
        {
            var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            enemy.enabled = false;
            enemy.GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeAll;
            enemy.GetComponent<Rigidbody2D>().position = new Vector2(39.9f, 4.03f);
            enemy.HealthComp.Configure(500, 0f);
            Player.Body.position = new Vector2(38.5f, 4.03f);
            Player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.12f);
            var combat = Player.GetComponent<PlayerCombat>();
            var health = Player.GetComponent<HealthComponent>();
            Relics.AddRelic(RelicType.SpinaVelenosa);
            Assert.AreEqual(1, combat.ExecuteAttack());
            var status = enemy.GetComponent<StatusEffectComponent>();
            Assert.IsTrue(status.IsPoisoned);
            int before = enemy.HealthComp.CurrentHp;
            status.Tick(0.8f);
            Assert.AreEqual(3, before - enemy.HealthComp.CurrentHp);
            Relics.AddRelic(RelicType.RadiceFuriosa);
            health.SetCurrentHp(5);
            combat.ResetCombatState();
            before = enemy.HealthComp.CurrentHp;
            Assert.AreEqual(1, combat.ExecuteAttack());
            Assert.AreEqual(15, before - enemy.HealthComp.CurrentHp);
            Relics.AddRelic(RelicType.LinfaCurativa);
            combat.ResetCombatState();
            Assert.AreEqual(1, combat.ExecuteAttack(true));
            Assert.AreEqual(5, health.CurrentHp, "Un singolo attacco caricato non deve contare come combo completa.");
            combat.ResetCombatState();
            for (int i = 0; i < 3; i++) Assert.AreEqual(1, combat.ExecuteAttack());
            Assert.AreEqual(6, health.CurrentHp);
            StringAssert.Contains("6 / 10", GameObject.Find("CombatStatus").GetComponent<Text>().text);
        }

        [UnityTest]
        public IEnumerator ChangingSceneDuringDraftRestoresTimeAndStartsWithNoRelics()
        {
            yield return ApproachRelicChest();
            yield return Press(Key.E);
            Assert.IsTrue(Relics.IsOpen);
            SceneManager.LoadScene("BossPrototype");
            yield return null;
            yield return null;
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Relics.IsOpen);
            Assert.IsEmpty(Relics.Inventory.Owned);
            Assert.IsFalse(Player.IsControlLocked);
        }

        private IEnumerator ApproachRelicChest()
        {
            var chest = Rewards.Chests.First(c => c.GrantsRelic);
            Vector2 point = (Vector2)chest.transform.position + new Vector2(-1.5f, 0.05f);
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

        private IEnumerator Pad(GamepadButton button)
        {
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(button));
            yield return null;
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null;
        }
    }
}

using System.Collections;
using System.IO;
using NUnit.Framework;
using Rootbound.Core;
using Rootbound.Combat;
using Rootbound.Enemies;
using Rootbound.Player;
using Rootbound.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Rootbound.Tests
{
    [ProgressIsolation]
    public sealed class MovementPrototypeSceneTests
    {
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private InputSettings.BackgroundBehavior _backgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;
#endif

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
            yield return new WaitForSeconds(0.4f);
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
            var scene = SceneManager.CreateScene("EmptyMovementTestScene");
            SceneManager.SetActiveScene(scene);
            yield return SceneManager.UnloadSceneAsync("MovementPrototype");
            var audio = GameObject.Find("RootboundAudioManager");
            if (audio != null) Object.Destroy(audio);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SceneLoadsWithVisiblePlayerAndKeyboardMovementAndRestart()
        {
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            Assert.IsNotNull(player);
            Assert.IsNotNull(player.GetComponent<PlayerInputReader>());
            Assert.IsNotNull(player.GetComponentInChildren<SpriteRenderer>().sprite);
            Assert.IsTrue(player.IsGrounded);
            Assert.IsNotNull(GraphicsSettings.currentRenderPipeline);
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    Assert.IsNotNull(component, "La scena contiene uno script mancante.");

            float startX = player.Body.position.x;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.D));
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(player.Body.position.x - startX, 1f,
                $"Input orizzontale: {player.GetComponent<PlayerInputReader>().MoveX}; tastiera attiva: {_keyboard.enabled}");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            player.Body.position = new Vector2(22f, 8f);
            yield return new WaitForSeconds(0.4f);
            Assert.Greater(Camera.main.transform.position.x, 15f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.R));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(3f, player.Body.position.x, 0.1f);
            Assert.IsTrue(player.IsGrounded);

            yield return CaptureScene("movement-prototype.png");
        }

        internal static IEnumerator CaptureScene(string fileName)
        {
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                var camera = Camera.main;
                var target = new RenderTexture(1280, 720, 24);
                var previous = camera.targetTexture;
                camera.targetTexture = target;
                yield return null;
                yield return null;
                var active = RenderTexture.active;
                RenderTexture.active = target;
                var image = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                image.Apply();
                Directory.CreateDirectory("Logs");
                File.WriteAllBytes(Path.Combine("Logs", fileName), image.EncodeToPNG());
                RenderTexture.active = active;
                camera.targetTexture = previous;
                Object.Destroy(image);
                Object.Destroy(target);
            }
        }

        [UnityTest]
        public IEnumerator TabCyclesOpponentsAndRestartKeepsTheSelectedEnemy()
        {
            var controller = Object.FindAnyObjectByType<MovementPrototypeController>();
            yield return ChangeOpponent();
            Assert.IsInstanceOf<CorruptWolfEnemy>(controller.TrainingEnemy);
            Assert.AreEqual(38, controller.TrainingEnemy.HealthComp.CurrentHp);
            StringAssert.Contains("Lupo Corrotto", GameObject.Find("CombatStatus").GetComponent<UnityEngine.UI.Text>().text);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.R));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            Assert.IsInstanceOf<CorruptWolfEnemy>(controller.TrainingEnemy);
            yield return ChangeOpponent();
            Assert.IsInstanceOf<CarnivorousPlantEnemy>(controller.TrainingEnemy);
            Assert.AreEqual(36, controller.TrainingEnemy.HealthComp.CurrentHp);
            yield return ChangeOpponent();
            Assert.IsInstanceOf<SwampToadEnemy>(controller.TrainingEnemy);
            yield return ChangeOpponent();
            Assert.IsInstanceOf<BlightMothEnemy>(controller.TrainingEnemy);
            yield return ChangeOpponent();
            Assert.IsInstanceOf<MossSlimeEnemy>(controller.TrainingEnemy);
        }

        [UnityTest]
        public IEnumerator GamepadDpadChangesOpponentWithoutChangingWeapon()
        {
            _gamepad = InputSystem.AddDevice<Gamepad>();
            var controller = Object.FindAnyObjectByType<MovementPrototypeController>();
            var combat = Object.FindAnyObjectByType<PlayerCombat>();
            combat.SetWeapon(WeaponType.FrustaDiLiana);
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.DpadRight));
            yield return null;
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null;
            Assert.IsInstanceOf<CorruptWolfEnemy>(controller.TrainingEnemy);
            Assert.AreEqual(WeaponType.FrustaDiLiana, combat.CurrentWeapon);
        }

        [UnityTest]
        public IEnumerator WolfTelegraphsItsLungeAndRootsInterruptIt()
        {
            yield return ChangeOpponent();
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            var wolf = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            var body = wolf.GetComponent<Rigidbody2D>();
            body.position = new Vector2(42.4f, 4.03f);
            body.linearVelocity = Vector2.zero;
            player.Body.position = new Vector2(39f, 4.03f);
            player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.12f);
            Assert.Less(Mathf.Abs(body.linearVelocity.x), 1f, "Il lupo deve fermarsi per preparare la carica.");
            yield return new WaitForSeconds(0.35f);
            Assert.Greater(Mathf.Abs(body.linearVelocity.x), 8f);
            wolf.ApplyRootBind(0.5f);
            yield return new WaitForSeconds(0.05f);
            Assert.IsTrue(wolf.GetComponent<StatusEffectComponent>().IsRootBound);
            Assert.Less(Mathf.Abs(body.linearVelocity.x), 0.1f);
            yield return CaptureScene("wolf-prototype.png");
        }

        [UnityTest]
        public IEnumerator PlantFiresDamagingSporesAndRootsDelayTheNextShot()
        {
            yield return ChangeOpponent();
            yield return ChangeOpponent();
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            var plant = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            player.Body.position = new Vector2(38.5f, 4.03f);
            player.Body.linearVelocity = Vector2.zero;
            player.Body.constraints = RigidbodyConstraints2D.FreezeAll;
            var health = player.GetComponent<HealthComponent>();
            bool sawProjectile = false;
            float deadline = Time.time + 3f;
            while (Time.time < deadline && health.CurrentHp == 10)
            {
                if (!sawProjectile && Object.FindAnyObjectByType<EnemyProjectile>() != null)
                {
                    sawProjectile = true;
                    yield return CaptureScene("plant-prototype.png");
                }
                yield return null;
            }
            Assert.IsTrue(sawProjectile);
            Assert.Less(health.CurrentHp, 10);
            int remainingHealth = health.CurrentHp;
            plant.ApplyRootBind(2.5f);
            yield return new WaitForSeconds(2.2f);
            Assert.IsTrue(plant.GetComponent<StatusEffectComponent>().IsRootBound);
            Assert.AreEqual(remainingHealth, health.CurrentHp);
            Assert.IsNull(Object.FindAnyObjectByType<EnemyProjectile>());
        }

        [UnityTest]
        public IEnumerator SporesDamageThePlayerDisappearOnTerrainAndClearWhenChangingOpponent()
        {
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            var health = player.GetComponent<HealthComponent>();
            var projectile = EnemyProjectile.Spawn((Vector2)player.transform.position + Vector2.up * 0.6f, Vector2.zero, 2, null);
            yield return null;
            yield return new WaitForSeconds(0.05f);
            Assert.AreEqual(8, health.CurrentHp);
            Assert.IsTrue(projectile == null);
            var groundShot = EnemyProjectile.Spawn(new Vector2(5f, 1f), Vector2.zero, 1, null);
            yield return null;
            yield return null;
            Assert.IsTrue(groundShot == null);
            var stray = EnemyProjectile.Spawn(new Vector2(39f, 7f), Vector2.zero, 1, null);
            yield return ChangeOpponent();
            Assert.IsTrue(stray == null);
            Assert.IsNull(Object.FindAnyObjectByType<EnemyProjectile>());
            Assert.AreEqual(10, health.CurrentHp);
        }

        [UnityTest]
        public IEnumerator ToadSpitsTwoSporesAtDistantTargetsAndRestartClearsThem()
        {
            for (int i = 0; i < 3; i++) yield return ChangeOpponent();
            var controller = Object.FindAnyObjectByType<MovementPrototypeController>();
            Assert.IsInstanceOf<SwampToadEnemy>(controller.TrainingEnemy);
            Assert.AreEqual(42, controller.TrainingEnemy.HealthComp.MaxHp);
            Assert.IsNotNull(controller.TrainingEnemy.GetComponent<SpriteRenderer>().sprite);
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            player.Body.position = new Vector2(32.5f, 4.03f);
            player.Body.constraints = RigidbodyConstraints2D.FreezeAll;
            float deadline = Time.time + 3f;
            while (Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Length < 2 && Time.time < deadline)
                yield return null;
            Assert.AreEqual(2, Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Length);
            yield return CaptureScene("toad-spores.png");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.R));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            Assert.IsNull(Object.FindAnyObjectByType<EnemyProjectile>());
            Assert.IsInstanceOf<SwampToadEnemy>(controller.TrainingEnemy);
        }

        [UnityTest]
        public IEnumerator RootsStopTheToadBeforeItCanLeap()
        {
            for (int i = 0; i < 3; i++) yield return ChangeOpponent();
            var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            var body = enemy.GetComponent<Rigidbody2D>();
            body.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            player.Body.position = new Vector2(36f, 4.03f);
            player.Body.constraints = RigidbodyConstraints2D.FreezeAll;
            enemy.ApplyRootBind(2f);
            yield return new WaitForSeconds(1.7f);
            Assert.Less(Mathf.Abs(body.linearVelocity.y), 0.1f);
            float deadline = Time.time + 3f;
            while (body.linearVelocity.y < 3f && Time.time < deadline) yield return null;
            Assert.Greater(body.linearVelocity.y, 3f);
            Assert.IsNull(Object.FindAnyObjectByType<EnemyProjectile>());
        }

        [UnityTest]
        public IEnumerator MothFliesAboveThePlayerAndFiresSpores()
        {
            for (int i = 0; i < 4; i++) yield return ChangeOpponent();
            var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            Assert.IsInstanceOf<BlightMothEnemy>(enemy);
            Assert.IsNotNull(enemy.GetComponent<SpriteRenderer>().sprite);
            Assert.AreEqual(0f, enemy.GetComponent<Rigidbody2D>().gravityScale);
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            player.Body.position = new Vector2(39f, 4.03f);
            player.Body.constraints = RigidbodyConstraints2D.FreezeAll;
            float deadline = Time.time + 3f;
            while (Object.FindAnyObjectByType<EnemyProjectile>() == null && Time.time < deadline) yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<EnemyProjectile>());
            Assert.Greater(enemy.transform.position.y, player.transform.position.y + 1.5f);
            yield return CaptureScene("moth-prototype.png");
            while (player.GetComponent<HealthComponent>().CurrentHp == 10 && Time.time < deadline) yield return null;
            Assert.Less(player.GetComponent<HealthComponent>().CurrentHp, 10);
        }

        [UnityTest]
        public IEnumerator RootsStopTheMothAndRestartRestoresTheSameOpponent()
        {
            for (int i = 0; i < 4; i++) yield return ChangeOpponent();
            var controller = Object.FindAnyObjectByType<MovementPrototypeController>();
            var enemy = controller.TrainingEnemy;
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            player.Body.position = new Vector2(39f, 4.03f);
            player.Body.constraints = RigidbodyConstraints2D.FreezeAll;
            enemy.ApplyRootBind(2f);
            Vector2 point = enemy.transform.position;
            yield return new WaitForSeconds(1.7f);
            Assert.Less(Vector2.Distance(point, enemy.transform.position), 0.05f);
            Assert.IsNull(Object.FindAnyObjectByType<EnemyProjectile>());
            float deadline = Time.time + 4f;
            while (Object.FindAnyObjectByType<EnemyProjectile>() == null && Time.time < deadline) yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<EnemyProjectile>());
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.R));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            Assert.IsNull(Object.FindAnyObjectByType<EnemyProjectile>());
            Assert.IsInstanceOf<BlightMothEnemy>(controller.TrainingEnemy);
            Assert.AreEqual(32, controller.TrainingEnemy.HealthComp.CurrentHp);
        }

        private IEnumerator ChangeOpponent()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Tab));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator NumberKeysSelectWeaponsAndUpdateTheHud()
        {
            var combat = Object.FindAnyObjectByType<PlayerCombat>();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Digit2));
            yield return null;
            Assert.AreEqual(WeaponType.MartelloDiCorteccia, combat.CurrentWeapon);
            StringAssert.Contains("Martello di Corteccia", GameObject.Find("CombatStatus").GetComponent<UnityEngine.UI.Text>().text);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Digit3));
            yield return null;
            Assert.AreEqual(WeaponType.FrustaDiLiana, combat.CurrentWeapon);
            StringAssert.Contains("Frusta di Liana", GameObject.Find("CombatStatus").GetComponent<UnityEngine.UI.Text>().text);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Digit1));
            yield return null;
            Assert.AreEqual(WeaponType.LamaDiRovo, combat.CurrentWeapon);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
        }

        [UnityTest]
        public IEnumerator GamepadShoulderCyclesThroughAllWeapons()
        {
            _gamepad = InputSystem.AddDevice<Gamepad>();
            var combat = Object.FindAnyObjectByType<PlayerCombat>();
            foreach (var expected in new[] { WeaponType.MartelloDiCorteccia, WeaponType.FrustaDiLiana, WeaponType.LamaDiRovo })
            {
                InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.LeftShoulder));
                yield return null;
                Assert.AreEqual(expected, combat.CurrentWeapon);
                InputSystem.QueueStateEvent(_gamepad, new GamepadState());
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator WeaponChangeCancelsChargeWithoutSkippingAttackRecovery()
        {
            yield return PlaceCombatants();
            var combat = Object.FindAnyObjectByType<PlayerCombat>();
            var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.J));
            yield return new WaitForSeconds(0.52f);
            Assert.IsTrue(combat.IsChargeReady);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.J, Key.Digit2));
            yield return null;
            Assert.AreEqual(WeaponType.MartelloDiCorteccia, combat.CurrentWeapon);
            Assert.IsFalse(combat.IsChargeReady);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(34, enemy.HealthComp.CurrentHp);

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.J));
            yield return new WaitForSeconds(0.05f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(16, enemy.HealthComp.CurrentHp);

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Digit3));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.J));
            yield return new WaitForSeconds(0.035f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.05f);
            Assert.AreEqual(16, enemy.HealthComp.CurrentHp, "Il cambio arma non deve saltare il recupero dell'attacco.");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Digit2));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return CaptureScene("hammer-prototype.png");
        }

        [UnityTest]
        public IEnumerator WhipReachesFurtherSlowsTheEnemyAndStaysEquippedAfterRestart()
        {
            yield return PlaceCombatants();
            var combat = Object.FindAnyObjectByType<PlayerCombat>();
            var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            enemy.GetComponent<Rigidbody2D>().position = new Vector2(41.2f, 4.03f);
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, combat.ExecuteAttack(), "La lama non deve raggiungere questo bersaglio lontano.");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Digit3));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.25f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.J));
            yield return new WaitForSeconds(0.05f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(23, enemy.HealthComp.CurrentHp);
            Assert.IsTrue(enemy.GetComponent<StatusEffectComponent>().IsSlowed);
            yield return CaptureScene("whip-prototype.png");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.R));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(WeaponType.FrustaDiLiana, combat.CurrentWeapon);
        }

        [UnityTest]
        public IEnumerator BladeComboDefeatsSlimeAndRestartRestoresEncounter()
        {
            yield return PlaceCombatants();
            var controller = Object.FindAnyObjectByType<MovementPrototypeController>();
            bool defeated = false;
            controller.TrainingEnemy.HealthComp.OnDied += () => defeated = true;
            for (int hit = 0; hit < 3; hit++)
            {
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.J));
                yield return new WaitForSeconds(0.05f);
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                yield return new WaitForSeconds(0.28f);
            }
            Assert.IsTrue(defeated, "La combo completa deve sconfiggere lo Slime.");
            Assert.IsTrue(controller.TrainingEnemy == null);
            StringAssert.Contains("Avversario sconfitto", GameObject.Find("CombatStatus").GetComponent<UnityEngine.UI.Text>().text);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.R));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.2f);
            Assert.IsNotNull(controller.TrainingEnemy);
            Assert.AreEqual(34, controller.TrainingEnemy.HealthComp.CurrentHp);
        }

        [UnityTest]
        public IEnumerator HoldingAttackProducesChargedBladeDamage()
        {
            yield return PlaceCombatants();
            var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            enemy.HealthComp.Configure(100, 0.08f, enemy.GetComponentInChildren<SpriteRenderer>());
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.J));
            yield return new WaitForSeconds(0.52f);
            Assert.IsTrue(Object.FindAnyObjectByType<PlayerCombat>().IsChargeReady);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(62, enemy.HealthComp.CurrentHp);
            yield return CaptureScene("combat-prototype.png");
        }

        [UnityTest]
        public IEnumerator DownwardAirAttackDamagesEnemyOnLanding()
        {
            yield return PlaceCombatants();
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            player.Body.position = new Vector2(39f, 7.2f);
            player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.06f);
            Assert.IsFalse(player.IsGrounded);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.S, Key.J));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.45f);
            Assert.AreEqual(8, enemy.HealthComp.CurrentHp);
        }

        [UnityTest]
        public IEnumerator RootBoundEnemyReceivesDamageBonusOnlyOnce()
        {
            yield return PlaceCombatants();
            var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            enemy.ApplyRootBind(1f);
            var combat = Object.FindAnyObjectByType<PlayerCombat>();
            Assert.AreEqual(1, combat.ExecuteAttack());
            Assert.AreEqual(22, enemy.HealthComp.CurrentHp);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SlimeContactDamagesPlayerAndDeathCanBeRestarted()
        {
            yield return PlaceCombatants(false);
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            player.Body.position = enemy.GetComponent<Rigidbody2D>().position + new Vector2(-0.65f, 0f);
            yield return new WaitForSeconds(0.15f);
            var health = player.GetComponent<HealthComponent>();
            Assert.Less(health.CurrentHp, 10, "Il contatto con lo Slime deve infliggere danni.");
            health.ApplyDamage(100, Vector2.zero, 0f, bypassInvuln: true);
            Assert.IsTrue(player.IsControlLocked);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.R));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(10, health.CurrentHp);
            Assert.IsFalse(player.IsControlLocked);
            Assert.AreEqual(3f, player.Body.position.x, 0.1f);
        }

        private IEnumerator PlaceCombatants(bool freezeEnemy = true)
        {
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            var enemy = Object.FindAnyObjectByType<MovementPrototypeController>().TrainingEnemy;
            enemy.enabled = !freezeEnemy;
            var enemyBody = enemy.GetComponent<Rigidbody2D>();
            enemyBody.constraints = freezeEnemy ? RigidbodyConstraints2D.FreezeAll : RigidbodyConstraints2D.FreezeRotation;
            enemyBody.position = new Vector2(39.7f, 4.03f);
            enemyBody.linearVelocity = Vector2.zero;
            player.Body.position = new Vector2(38.5f, 4.03f);
            player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.12f);
            Assert.IsTrue(player.IsGrounded);
        }

        [UnityTest]
        public IEnumerator RootInputPullsPlayerTowardsAnchorAndEnforcesCooldown()
        {
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            var rootPower = player.GetComponent<RootPowerController>();
            player.Body.position = new Vector2(8f, 2.05f);
            player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.1f);
            Assert.IsNotNull(rootPower.CurrentBestTarget);
            Assert.AreEqual(RootTargetKind.Anchor, rootPower.CurrentBestTarget.Kind);

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Q));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(player.IsRootPulling);
            Assert.Greater(rootPower.CooldownNormalized, 0f);
            Assert.IsFalse(rootPower.TryCastRoot(), "La ricarica deve impedire un secondo aggancio immediato.");
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(player.Body.position.x, 10f);
            Assert.Greater(player.Body.position.y, 4f);
        }

        [UnityTest]
        public IEnumerator RootSwitchRevealsBridgeAndActivatesOnlyOnce()
        {
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            var naturalSwitch = Object.FindAnyObjectByType<NaturalSwitch>();
            var bridge = GameObject.Find("TrainingGround").transform.Find("RootBridge").gameObject;
            Assert.IsFalse(bridge.activeSelf);
            int activations = 0;
            naturalSwitch.OnActivated += () => activations++;
            player.Body.position = new Vector2(26f, 2.05f);
            player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.1f);
            Assert.AreSame(naturalSwitch, player.GetComponent<RootPowerController>().CurrentBestTarget);

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Q));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            Assert.IsTrue(naturalSwitch.IsActivated);
            Assert.IsTrue(bridge.activeSelf);
            Assert.IsFalse(naturalSwitch.IsRootTargetAvailable);
            naturalSwitch.ActivateFromRoot();
            Assert.AreEqual(1, activations);
        }

        [UnityTest]
        public IEnumerator PlayerJumpsThroughAndLandsOnTheOneWayPlatform()
        {
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            player.Body.position = new Vector2(9f, 2.05f);
            player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.1f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Space));
            yield return new WaitForSeconds(0.45f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.7f);
            Assert.IsTrue(player.IsGrounded);
            Assert.AreEqual(4.6f, player.Body.position.y, 0.15f);
        }
    }
}

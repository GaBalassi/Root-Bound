using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Player;
using Rootbound.Roguelite;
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
    public sealed class PermanentProgressionTests
    {
        private Keyboard _keyboard;
        private Mouse _mouse;
        private Gamepad _gamepad;
        private InputSettings.BackgroundBehavior _backgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;
#endif
        private PlayerController2D Player => Object.FindAnyObjectByType<PlayerController2D>();
        private PrototypeRewards Wallet => Object.FindAnyObjectByType<PrototypeRewards>();
        private VillageProgressionController Upgrades => Object.FindAnyObjectByType<VillageProgressionController>();
        private VillageWeaponController Weapons => Object.FindAnyObjectByType<VillageWeaponController>();
        private PlayerCombat Combat => Player.GetComponent<PlayerCombat>();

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
            yield return Load("Village");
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
            SceneManager.SetActiveScene(SceneManager.CreateScene("EmptyPermanentProgressionTest"));
            yield return SceneManager.UnloadSceneAsync(oldScene);
            var audio = GameObject.Find("RootboundAudioManager");
            if (audio != null) Object.Destroy(audio);
            Time.timeScale = 1f;
            PlayerCombat.HitstopEnabled = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator DeathBanksCollectedSeedsOnlyOnceAndRestartKeepsThem()
        {
            yield return Load("ForestRun");
            Wallet.AddSeeds(7);
            Player.GetComponent<HealthComponent>().ApplyDamage(1000, Vector2.zero, 0f, true, true);
            yield return null;
            Assert.AreEqual(7, MetaProgressionService.GetOrLoad().seeds);
            Assert.AreEqual(1, MetaProgressionService.GetOrLoad().totalRuns);
            yield return Press(Key.R);
            MetaProgressionService.ResetCache();
            Assert.AreEqual(7, MetaProgressionService.GetOrLoad().seeds);
            Assert.AreEqual(1, MetaProgressionService.GetOrLoad().totalRuns);
            Assert.AreEqual(0, Wallet.Seeds);
        }

        [UnityTest]
        public IEnumerator ReturningToVillageOrTrainingBanksEachRunOnce()
        {
            yield return Load("ForestRun");
            Wallet.AddSeeds(3);
            yield return Press(Key.V);
            Assert.AreEqual(3, MetaProgressionService.GetOrLoad().seeds);
            Assert.AreEqual(1, MetaProgressionService.GetOrLoad().totalRuns);
            yield return Load("ForestRun");
            Wallet.AddSeeds(4);
            yield return Press(Key.B);
            Assert.AreEqual("MovementPrototype", SceneManager.GetActiveScene().name);
            Assert.AreEqual(7, MetaProgressionService.GetOrLoad().seeds);
            Assert.AreEqual(2, MetaProgressionService.GetOrLoad().totalRuns);
        }

        [UnityTest]
        public IEnumerator PermanentHpStacksWithRelicsAndDoesNotAffectTraining()
        {
            MetaProgressionService.GetOrLoad().seeds = 20;
            yield return OpenAltar();
            yield return Press(Key.Digit1);
            Assert.AreEqual(1, MetaProgressionService.GetOrLoad().vitalityLevel);
            Assert.AreEqual(12, Player.GetComponent<HealthComponent>().MaxHp);
            Upgrades.Close(false);
            yield return Load("ForestRun");
            Assert.AreEqual(12, Player.GetComponent<HealthComponent>().MaxHp);
            Object.FindAnyObjectByType<PrototypeRelicController>().AddRelic(RelicType.CuoreDiQuercia);
            Assert.AreEqual(15, Player.GetComponent<HealthComponent>().MaxHp);
            yield return Press(Key.R);
            Assert.AreEqual(12, Player.GetComponent<HealthComponent>().MaxHp);
            yield return Load("MovementPrototype");
            Assert.AreEqual(10, Player.GetComponent<HealthComponent>().MaxHp);
        }

        [UnityTest]
        public IEnumerator AltarAppliesAllFourUpgradesAndRestartClosesIt()
        {
            MetaProgressionService.GetOrLoad().seeds = 100;
            yield return OpenAltar();
            Assert.AreEqual(0f, Time.timeScale);
            yield return MovementPrototypeSceneTests.CaptureScene("altar-upgrades.png");
            foreach (var key in new[] { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 }) yield return Press(key);
            var data = MetaProgressionService.GetOrLoad();
            Assert.AreEqual(61, data.seeds);
            Assert.AreEqual(1, data.vitalityLevel);
            Assert.AreEqual(1, data.strengthLevel);
            Assert.AreEqual(1, data.agilityLevel);
            Assert.AreEqual(1, data.harvestLevel);
            Assert.AreEqual(1.15f, Player.Modifiers.damageMultiplier, 0.001f);
            Assert.AreEqual(0.85f, Player.Modifiers.rootCooldownMultiplier, 0.001f);
            Assert.AreEqual(1.25f, Player.Modifiers.currencyMultiplier, 0.001f);
            yield return Press(Key.M);
            Assert.IsTrue(Upgrades.IsOpen);
            yield return Press(Key.R);
            Assert.IsFalse(Upgrades.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(12, Player.GetComponent<HealthComponent>().CurrentHp);
            yield return MovementPrototypeSceneTests.CaptureScene("village-progress.png");
        }

        [UnityTest]
        public IEnumerator InsufficientFundsAreNotSpentAndMouseCanBuyVitality()
        {
            yield return OpenAltar();
            Assert.IsFalse(Upgrades.TryBuy(MetaUpgradeType.Vitality));
            Assert.AreEqual(0, MetaProgressionService.GetOrLoad().seeds);
            Upgrades.Close(false);
            yield return null;
            MetaProgressionService.GetOrLoad().seeds = 8;
            yield return OpenAltar();
            yield return ClickOption(1);
            Assert.AreEqual(0, MetaProgressionService.GetOrLoad().seeds);
            Assert.AreEqual(1, MetaProgressionService.GetOrLoad().vitalityLevel);
            Assert.IsFalse(GameObject.Find("UpgradeOption_1").GetComponent<Button>().interactable);
            yield return ClickOption(5);
            Assert.IsFalse(Upgrades.IsOpen);
        }

        [UnityTest]
        public IEnumerator GamepadBuysStrengthAndCancelDoesNotTriggerDash()
        {
            MetaProgressionService.GetOrLoad().seeds = 20;
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return OpenAltar();
            Assert.AreEqual("UpgradeOption_1", EventSystem.current.currentSelectedGameObject.name);
            yield return Pad(GamepadButton.DpadDown);
            Assert.AreEqual("UpgradeOption_2", EventSystem.current.currentSelectedGameObject.name);
            yield return Pad(GamepadButton.South);
            Assert.AreEqual(1, MetaProgressionService.GetOrLoad().strengthLevel);
            yield return Pad(GamepadButton.East);
            Assert.IsFalse(Upgrades.IsOpen);
            Assert.IsFalse(Player.IsDashing);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator RackRequiresNearbyInteractionAndDoesNotSpendMissingSeeds()
        {
            yield return Press(Key.E);
            Assert.IsFalse(Weapons.IsOpen);
            Assert.IsFalse(Weapons.TrySelect(WeaponType.FrustaDiLiana));
            yield return OpenRack();
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(Player.IsControlLocked);
            Assert.IsFalse(GameObject.Find("WeaponOption_2").GetComponent<Button>().interactable);
            StringAssert.Contains("15 Semi", GameObject.Find("WeaponOption_2").GetComponentInChildren<Text>().text);
            Assert.IsFalse(Weapons.TrySelect(WeaponType.MartelloDiCorteccia));
            yield return Press(Key.Digit3);
            Assert.AreEqual(0, MetaProgressionService.GetOrLoad().seeds);
            Assert.AreEqual(WeaponType.LamaDiRovo, Combat.CurrentWeapon);
            Vector2 point = Player.Body.position;
            yield return Press(Key.D);
            yield return Press(Key.M);
            Assert.AreEqual("Village", SceneManager.GetActiveScene().name);
            Assert.Less(Vector2.Distance(point, Player.Body.position), 0.01f);
            yield return MovementPrototypeSceneTests.CaptureScene("weapon-rack-locked.png");
            yield return Press(Key.Escape);
            Assert.IsFalse(Weapons.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator RackUnlockAndFreeEquipPersistThroughPortalAndRestart()
        {
            MetaProgressionService.GetOrLoad().seeds = 35;
            yield return OpenRack();
            yield return Press(Key.Digit2);
            yield return Press(Key.Digit3);
            Assert.AreEqual(0, MetaProgressionService.GetOrLoad().seeds);
            Assert.AreEqual(WeaponType.FrustaDiLiana, Combat.CurrentWeapon);
            yield return Press(Key.Digit1);
            yield return Press(Key.Digit3);
            Assert.AreEqual(0, MetaProgressionService.GetOrLoad().seeds);
            yield return MovementPrototypeSceneTests.CaptureScene("weapon-rack-unlocked.png");
            yield return Press(Key.R);
            Assert.IsFalse(Weapons.IsOpen);
            Assert.IsFalse(Player.IsControlLocked);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(WeaponType.FrustaDiLiana, Combat.CurrentWeapon);
            MetaProgressionService.ResetCache();
            yield return Load("Village");
            Assert.AreEqual(WeaponType.FrustaDiLiana, Combat.CurrentWeapon);
            var portal = Object.FindAnyObjectByType<VillageController>().Portal;
            Place(portal.transform.position + new Vector3(-1.5f, 0.05f, 0f));
            yield return new WaitForSeconds(0.15f);
            yield return Press(Key.E);
            Assert.AreEqual("ForestRun", SceneManager.GetActiveScene().name);
            Assert.AreEqual(WeaponType.FrustaDiLiana, Combat.CurrentWeapon);
            yield return Press(Key.Digit2);
            yield return Press(Key.R);
            Assert.AreEqual(WeaponType.MartelloDiCorteccia, Combat.CurrentWeapon);
            Assert.AreEqual(WeaponType.FrustaDiLiana, MetaProgressionService.GetSelectedWeapon());
        }

        [UnityTest]
        public IEnumerator MouseUnlockSharesThePermanentSeedBalanceWithTheAltar()
        {
            MetaProgressionService.GetOrLoad().seeds = 23;
            yield return OpenRack();
            yield return ClickOption(2, "WeaponOption_");
            Assert.AreEqual(8, MetaProgressionService.GetOrLoad().seeds);
            Assert.AreEqual(WeaponType.MartelloDiCorteccia, Combat.CurrentWeapon);
            yield return ClickOption(4, "WeaponOption_");
            yield return OpenAltar();
            yield return Press(Key.Digit1);
            Assert.AreEqual(0, MetaProgressionService.GetOrLoad().seeds);
            Assert.AreEqual(12, Player.GetComponent<HealthComponent>().MaxHp);
            Assert.AreEqual(WeaponType.MartelloDiCorteccia, Combat.CurrentWeapon);
            yield return Press(Key.R);
            yield return OpenRack();
            Assert.IsTrue(GameObject.Find("WeaponOption_2").GetComponent<Button>().interactable);
            Assert.IsFalse(GameObject.Find("WeaponOption_3").GetComponent<Button>().interactable);
        }

        [UnityTest]
        public IEnumerator GamepadUnlocksHammerAndCancelDoesNotTriggerDash()
        {
            MetaProgressionService.GetOrLoad().seeds = 15;
            _gamepad = InputSystem.AddDevice<Gamepad>();
            Place(Weapons.Rack.transform.position + new Vector3(-1.5f, 0.05f, 0f));
            yield return new WaitForSeconds(0.15f);
            yield return Pad(GamepadButton.DpadUp);
            Assert.IsTrue(Weapons.IsOpen);
            Assert.AreEqual("WeaponOption_1", EventSystem.current.currentSelectedGameObject.name);
            yield return Pad(GamepadButton.DpadDown);
            Assert.AreEqual("WeaponOption_2", EventSystem.current.currentSelectedGameObject.name);
            yield return Pad(GamepadButton.South);
            Assert.AreEqual(0, MetaProgressionService.GetOrLoad().seeds);
            Assert.AreEqual(WeaponType.MartelloDiCorteccia, Combat.CurrentWeapon);
            yield return Pad(GamepadButton.East);
            Assert.IsFalse(Weapons.IsOpen);
            Assert.IsFalse(Player.IsDashing);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator ForestOnlyCyclesUnlockedWeaponsAndTrainingStillHasAllThree()
        {
            yield return Load("ForestRun");
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return Press(Key.Digit2);
            yield return Press(Key.Digit3);
            yield return Pad(GamepadButton.LeftShoulder);
            Assert.AreEqual(WeaponType.LamaDiRovo, Combat.CurrentWeapon);
            Assert.AreEqual(0, MetaProgressionService.GetOrLoad().seeds);
            MetaProgressionService.GetOrLoad().seeds = 20;
            Assert.IsTrue(MetaProgressionService.TryUnlockOrEquipWeapon(WeaponType.FrustaDiLiana));
            yield return Pad(GamepadButton.LeftShoulder);
            Assert.AreEqual(WeaponType.FrustaDiLiana, Combat.CurrentWeapon);
            yield return Press(Key.Digit2);
            Assert.AreEqual(WeaponType.FrustaDiLiana, Combat.CurrentWeapon);
            yield return Pad(GamepadButton.LeftShoulder);
            Assert.AreEqual(WeaponType.LamaDiRovo, Combat.CurrentWeapon);
            yield return Load("MovementPrototype");
            yield return Press(Key.Digit2);
            Assert.AreEqual(WeaponType.MartelloDiCorteccia, Combat.CurrentWeapon);
            yield return Press(Key.Digit3);
            Assert.AreEqual(WeaponType.FrustaDiLiana, Combat.CurrentWeapon);
            Assert.IsFalse(MetaProgressionService.IsWeaponUnlocked(WeaponType.MartelloDiCorteccia));
        }

        [UnityTest]
        public IEnumerator VictoryBanksLateCollectedSeedsAndTheGuardianRecord()
        {
            yield return Load("ForestRun");
            Player.Body.simulated = false;
            var run = Object.FindAnyObjectByType<ForestRunController>();
            while (run.CurrentBlueprint.StageIndex < 5)
            {
                foreach (var enemy in run.Rooms.SpawnedEnemies.ToArray())
                    if (enemy != null && !enemy.IsDead) enemy.TakePlayerHit(10000, Vector2.zero, 0f, true, true);
                yield return null;
                var relics = run.GetComponent<PrototypeRelicController>();
                if (relics.IsOpen) { relics.SelectChoice(0); yield return null; }
                yield return null;
                var door = run.Rooms.SpawnedDoors[0];
                Place(door.transform.position);
                door.EnterDoor();
                yield return null;
            }
            run.Rooms.SpawnedBoss.TakePlayerHit(10000, Vector2.zero, 0f, true, true);
            yield return null;
            Assert.IsTrue(run.IsVictorious);
            Wallet.AddSeeds(5);
            int collected = Wallet.Seeds;
            yield return Press(Key.V);
            MetaProgressionService.ResetCache();
            var data = MetaProgressionService.GetOrLoad();
            Assert.AreEqual(collected, data.seeds);
            Assert.AreEqual(1, data.totalRuns);
            Assert.AreEqual(1, data.bossDefeatedCount);
            Assert.AreEqual(5, data.bestStage);
        }

        private IEnumerator OpenRack()
        {
            Place(Weapons.Rack.transform.position + new Vector3(-1.5f, 0.05f, 0f));
            yield return new WaitForSeconds(0.15f);
            yield return Press(Key.E);
            Assert.IsTrue(Weapons.IsOpen);
        }

        private IEnumerator Load(string name)
        {
            SceneManager.LoadScene(name);
            yield return null;
            yield return new WaitForSeconds(0.3f);
        }

        private IEnumerator OpenAltar()
        {
            Place(Upgrades.Altar.transform.position + new Vector3(-1.5f, 0.05f, 0f));
            yield return new WaitForSeconds(0.15f);
            yield return Press(Key.E);
            Assert.IsTrue(Upgrades.IsOpen);
        }

        private void Place(Vector2 point)
        {
            Player.Body.position = point;
            Player.transform.position = point;
            Player.Body.linearVelocity = Vector2.zero;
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

        private IEnumerator ClickOption(int option, string prefix = "UpgradeOption_")
        {
            var rect = GameObject.Find(prefix + option).GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases();
            Vector2 point = RectTransformUtility.WorldToScreenPoint(rect.GetComponentInParent<Canvas>().worldCamera, rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point, buttons = 1 });
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            yield return null;
        }
    }
}

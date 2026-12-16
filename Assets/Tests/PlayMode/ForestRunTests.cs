using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Player;
using Rootbound.Roguelite;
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
    public sealed class ForestRunTests
    {
        private Keyboard _keyboard;
        private InputSettings.BackgroundBehavior _backgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;
#endif
        private ForestRunController Run => Object.FindAnyObjectByType<ForestRunController>();
        private PlayerController2D Player => Object.FindAnyObjectByType<PlayerController2D>();
        private HealthComponent Health => Player.GetComponent<HealthComponent>();
        private PrototypeRewards Wallet => Run.GetComponent<PrototypeRewards>();
        private PrototypeRelicController Relics => Run.GetComponent<PrototypeRelicController>();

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
            SceneManager.LoadScene("ForestRun");
            yield return null;
            yield return new WaitForSeconds(0.3f);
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
            SceneManager.SetActiveScene(SceneManager.CreateScene("EmptyForestRunTest"));
            yield return SceneManager.UnloadSceneAsync(oldScene);
            var audio = GameObject.Find("RootboundAudioManager");
            if (audio != null) Object.Destroy(audio);
            Time.timeScale = 1f;
            PlayerCombat.HitstopEnabled = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator EntranceHasTerrainEnemiesChestsAndResponsiveMovement()
        {
            Assert.AreEqual(1, Run.CurrentBlueprint.StageIndex);
            Assert.AreEqual(3, Run.Rooms.SpawnedEnemies.Count);
            Assert.AreEqual(2, Run.Rooms.SpawnedDoors.Count);
            Assert.AreEqual(1, Wallet.Chests.Count);
            Assert.IsTrue(Player.IsGrounded);
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    Assert.IsNotNull(component, "Script mancante nella foresta.");
            float start = Player.Body.position.x;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.D));
            yield return new WaitForSeconds(0.3f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            Assert.Greater(Player.Body.position.x, start + 1f);
            yield return MovementPrototypeSceneTests.CaptureScene("forest-entrance.png");
        }

        [UnityTest]
        public IEnumerator DoorsRequireAClearedRoomAndNearbyInteraction()
        {
            Player.Body.simulated = false;
            var door = Run.Rooms.SpawnedDoors[0];
            Place(door.transform.position);
            yield return Press(Key.E);
            Assert.AreEqual(1, Run.CurrentBlueprint.StageIndex);
            yield return ClearRoom();
            Assert.IsTrue(door.IsUnlocked);
            Rootbound.Visuals.CameraFollow2D.Instance.SnapToTarget();
            yield return MovementPrototypeSceneTests.CaptureScene("forest-doors.png");
            Place(new Vector2(3f, 2f));
            door.EnterDoor();
            Assert.AreEqual(1, Run.CurrentBlueprint.StageIndex);
            var oldRoot = door.transform.parent.gameObject;
            Place(door.transform.position);
            door.EnterDoor();
            Assert.AreEqual(2, Run.CurrentBlueprint.StageIndex);
            Assert.IsFalse(oldRoot.activeSelf, "I collider della stanza precedente devono disattivarsi subito.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator CollectedCurrencyRelicsHealthAndWeaponSurviveTheDoor()
        {
            Player.Body.simulated = false;
            var chest = Wallet.Chests[0];
            Place(chest.transform.position);
            yield return Press(Key.E);
            Assert.IsTrue(Relics.IsOpen);
            yield return Press(Key.Digit1);
            yield return new WaitForSeconds(0.9f);
            Assert.AreEqual(3, Wallet.Coins);
            Assert.AreEqual(2, Wallet.Seeds);
            Assert.AreEqual(1, Relics.Inventory.Owned.Count);
            Health.SetCurrentHp(7);
            MetaProgressionService.GetOrLoad().seeds = 20;
            Assert.IsTrue(MetaProgressionService.TryUnlockOrEquipWeapon(WeaponType.FrustaDiLiana));
            yield return Press(Key.Digit3);
            yield return ClearRoom();
            int coins = Wallet.Coins;
            int seeds = Wallet.Seeds;
            yield return Enter(RoomType.Parkour);
            Assert.AreEqual(7, Health.CurrentHp);
            Assert.AreEqual(coins, Wallet.Coins);
            Assert.AreEqual(seeds, Wallet.Seeds);
            Assert.AreEqual(1, Relics.Inventory.Owned.Count);
            Assert.AreEqual(WeaponType.FrustaDiLiana, Player.GetComponent<PlayerCombat>().CurrentWeapon);
        }

        [UnityTest]
        public IEnumerator ParkourAndMerchantRouteReachesTheBossAndVictory()
        {
            Player.Body.simulated = false;
            var rewardPositions = Run.Rooms.SpawnedEnemies.Select(e => (Vector2)e.transform.position).ToArray();
            yield return ClearRoom();
            foreach (var point in rewardPositions)
            {
                Place(point);
                yield return new WaitForSeconds(0.9f);
            }
            Assert.GreaterOrEqual(Wallet.Coins, 6);
            yield return Enter(RoomType.Parkour);
            Assert.IsNotEmpty(Object.FindObjectsByType<HazardSpikes>(FindObjectsSortMode.None));
            yield return ClearRoom();
            yield return Enter(RoomType.Merchant);
            Assert.IsNotNull(Run.Rooms.MerchantStation);
            Place(Run.Rooms.MerchantStation.transform.position);
            Rootbound.Visuals.CameraFollow2D.Instance.SnapToTarget();
            yield return MovementPrototypeSceneTests.CaptureScene("forest-merchant.png");
            Health.SetCurrentHp(6);
            int beforePurchase = Wallet.Coins;
            yield return Press(Key.E);
            Assert.IsTrue(Run.GetComponent<PrototypeMerchantController>().IsOpen);
            yield return Press(Key.Digit1);
            Assert.AreEqual(10, Health.CurrentHp);
            Assert.AreEqual(beforePurchase - 6, Wallet.Coins);
            yield return MovementPrototypeSceneTests.CaptureScene("forest-shop.png");
            yield return Press(Key.Escape);
            yield return ClearRoom();
            yield return Enter(RoomType.PreBoss);
            yield return ClearRoom();
            yield return Enter(RoomType.Boss);
            Assert.AreEqual(5, Run.CurrentBlueprint.StageIndex);
            Assert.IsNotNull(Run.Rooms.SpawnedBoss);
            Assert.IsFalse(Run.IsVictorious);
            Place(new Vector2(20f, 2.05f));
            Rootbound.Visuals.CameraFollow2D.Instance.SnapToTarget();
            yield return MovementPrototypeSceneTests.CaptureScene("forest-boss.png");
            yield return ClearRoom();
            Assert.IsTrue(Run.IsVictorious);
            Assert.IsFalse(Health.IsDead);
            Assert.AreEqual(0, Run.Rooms.SpawnedDoors.Count);
            yield return MovementPrototypeSceneTests.CaptureScene("forest-victory.png");
        }

        [UnityTest]
        public IEnumerator EliteAndSecretRoutesGrantExtraRelicAndBuildRootBridge()
        {
            Player.Body.simulated = false;
            yield return ClearRoom();
            yield return Enter(RoomType.EliteCombat);
            foreach (var enemy in Run.Rooms.SpawnedEnemies.ToArray())
                enemy.TakePlayerHit(10000, Vector2.zero, 0f, true, true);
            yield return null;
            Assert.IsTrue(Relics.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);
            yield return Press(Key.Digit1);
            Assert.AreEqual(1, Relics.Inventory.Owned.Count);
            yield return Enter(RoomType.SecretRoots);
            Assert.IsNotNull(Object.FindAnyObjectByType<NaturalSwitch>());
            Assert.IsNotEmpty(Object.FindObjectsByType<RootAnchor>(FindObjectsSortMode.None));
            Assert.IsNotEmpty(Object.FindObjectsByType<HazardSpikes>(FindObjectsSortMode.None));
            Assert.IsNull(Run.Rooms.MerchantStation);
            yield return MovementPrototypeSceneTests.CaptureScene("forest-secret.png");
        }

        [UnityTest]
        public IEnumerator RelicPauseBlocksDoorsAndArenaExitAndRestartClearsTheRun()
        {
            Player.Body.simulated = false;
            yield return ClearRoom();
            Place(Run.Rooms.SpawnedDoors[0].transform.position);
            Assert.IsTrue(Relics.OpenDraft());
            Run.Rooms.SpawnedDoors[0].EnterDoor();
            yield return Press(Key.B);
            Assert.AreEqual("ForestRun", SceneManager.GetActiveScene().name);
            Assert.AreEqual(1, Run.CurrentBlueprint.StageIndex);
            yield return Press(Key.R);
            Assert.IsFalse(Relics.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(10, Health.CurrentHp);
            Assert.AreEqual(0, Wallet.Coins);
            Assert.AreEqual(0, Relics.Inventory.Owned.Count);
            Assert.IsFalse(Run.IsRoomCleared);
            Assert.AreEqual(3, Run.Rooms.SpawnedEnemies.Count);
        }

        [UnityTest]
        public IEnumerator DeathStopsEnemiesAndRestartReturnsToTheEntrance()
        {
            Health.ApplyDamage(1000, Vector2.zero, 0f, true, true);
            yield return null;
            Assert.IsTrue(Player.IsControlLocked);
            Assert.IsTrue(Run.Rooms.SpawnedEnemies.All(e => !e.gameObject.activeSelf));
            yield return Press(Key.R);
            Assert.IsFalse(Health.IsDead);
            Assert.IsFalse(Player.IsControlLocked);
            Assert.AreEqual(1, Run.CurrentBlueprint.StageIndex);
            Assert.AreEqual(3f, Player.Body.position.x, 0.1f);
        }

        [UnityTest]
        public IEnumerator FirstLayoutsHaveSafeSpawnsRewardsAndWorkingExits() => CheckLayouts(0);

        [UnityTest]
        public IEnumerator SecondLayoutsHaveSafeSpawnsRewardsAndWorkingExits() => CheckLayouts(1);

        [UnityTest]
        public IEnumerator ThirdLayoutsHaveSafeSpawnsRewardsAndWorkingExits() => CheckLayouts(2);

        private IEnumerator CheckLayouts(int variant)
        {
            foreach (var target in new[]
            {
                (stage: 1, type: RoomType.Entrance), (stage: 2, type: RoomType.Parkour),
                (stage: 2, type: RoomType.EliteCombat), (stage: 3, type: RoomType.Merchant),
                (stage: 3, type: RoomType.SecretRoots), (stage: 4, type: RoomType.PreBoss)
            })
            {
                int seed = Enumerable.Range(1, 512).First(s => ForestRunGenerator.BuildStage(target.stage, target.type, s).VariantIndex == variant);
                Player.Body.simulated = false;
                Run.StartNewRun(seed);
                yield return null;
                while (Run.CurrentBlueprint.StageIndex < target.stage)
                {
                    yield return ClearRoom();
                    var next = Run.CurrentBlueprint.StageIndex == 1
                        ? (target.stage == 2 ? target.type : RoomType.Parkour)
                        : (Run.CurrentBlueprint.StageIndex == 2 ? (target.stage == 3 ? target.type : RoomType.Merchant) : RoomType.PreBoss);
                    yield return Enter(next);
                }
                var room = Run.CurrentBlueprint;
                Assert.AreEqual(target.type, room.Type);
                Assert.AreEqual(variant, room.VariantIndex);
                Assert.AreEqual(room.Enemies.Count, Run.Rooms.SpawnedEnemies.Count);
                Assert.AreEqual(room.RootAnchors.Count, Object.FindObjectsByType<RootAnchor>(FindObjectsSortMode.None).Length);
                StringAssert.Contains($"Variante {variant + 1}/3", GameObject.Find("ForestStatus").GetComponent<UnityEngine.UI.Text>().text);
                Player.Body.simulated = true;
                yield return new WaitForSeconds(0.25f);
                Assert.IsTrue(Player.IsGrounded, room.Title);
                Assert.AreEqual(10, Health.CurrentHp, room.Title);
                float startX = Player.Body.position.x;
                float startY = Player.Body.position.y;
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.D));
                yield return new WaitForSeconds(0.15f);
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Space));
                yield return new WaitForSeconds(0.14f);
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                Assert.Greater(Player.Body.position.x, startX + 0.3f, room.Title);
                Assert.Greater(Player.Body.position.y, startY + 0.6f, room.Title);
                Player.Body.simulated = false;
                yield return ClearRoom();
                foreach (var door in Run.Rooms.SpawnedDoors)
                {
                    Assert.IsTrue(door.IsUnlocked);
                    var hit = Physics2D.Raycast((Vector2)door.transform.position + Vector2.up * 0.3f, Vector2.down, 0.6f, RootboundLayers.GroundMask);
                    Assert.IsNotNull(hit.collider, room.Title + " uscita senza terreno");
                }
                if (room.Type == RoomType.SecretRoots)
                {
                    var naturalSwitch = Object.FindAnyObjectByType<NaturalSwitch>();
                    var bridge = naturalSwitch.transform.parent.GetComponentsInChildren<BoxCollider2D>(true)
                        .Single(c => c.gameObject.layer == RootboundLayers.OneWayPlatform &&
                            Vector2.Distance(c.transform.position, room.SecretBridge.Bounds.center) < 0.01f);
                    Assert.IsFalse(bridge.gameObject.activeSelf);
                    Place(naturalSwitch.RootPoint + Vector2.left * 1.4f - Vector2.up * 0.6f);
                    Physics2D.SyncTransforms();
                    yield return Press(Key.Q);
                    Assert.IsTrue(naturalSwitch.IsActivated, room.Title);
                    Assert.IsTrue(bridge.gameObject.activeSelf);
                }
                var chest = Wallet.Chests.Single();
                Place(chest.transform.position);
                yield return Press(Key.E);
                Assert.IsTrue(chest.IsOpened, room.Title);
                if (room.ChestGrantsRelic)
                {
                    Assert.IsTrue(Relics.IsOpen, room.Title);
                    Relics.SelectChoice(0);
                    yield return null;
                    yield return null;
                }
                if (room.Type == RoomType.Merchant)
                {
                    Place(Run.Rooms.MerchantStation.transform.position);
                    yield return Press(Key.E);
                    Assert.IsTrue(Run.GetComponent<PrototypeMerchantController>().IsOpen, room.Title);
                    yield return Press(Key.Escape);
                }
                var camera = Camera.main;
                var follow = camera.GetComponent<Rootbound.Visuals.CameraFollow2D>();
                float size = camera.orthographicSize;
                follow.enabled = false;
                camera.orthographicSize = room.Width / (2f * 1280f / 720f) + 0.8f;
                camera.transform.position = new Vector3(room.Width * 0.5f, room.Height * 0.5f, camera.transform.position.z);
                yield return MovementPrototypeSceneTests.CaptureScene($"forest-layout-{target.type}-{variant + 1}.png");
                camera.orthographicSize = size;
                follow.enabled = true;
                follow.SnapToTarget();
                yield return Enter(room.Exits[0].TargetType);
                Assert.IsFalse(Health.IsDead);
            }
        }

        [UnityTest]
        public IEnumerator TrainingShortcutEntersForestAndBReturnsToTraining()
        {
            yield return Press(Key.B);
            Assert.AreEqual("MovementPrototype", SceneManager.GetActiveScene().name);
            yield return Press(Key.N);
            Assert.AreEqual("ForestRun", SceneManager.GetActiveScene().name);
            Assert.AreEqual(1, Run.CurrentBlueprint.StageIndex);
        }

        private IEnumerator ClearRoom()
        {
            foreach (var enemy in Run.Rooms.SpawnedEnemies.ToArray())
                if (enemy != null && !enemy.IsDead) enemy.TakePlayerHit(10000, Vector2.zero, 0f, true, true);
            yield return null;
            if (Relics.IsOpen) { Relics.SelectChoice(0); yield return null; }
            yield return null;
            Assert.IsTrue(Run.IsRoomCleared);
        }

        private IEnumerator Enter(RoomType type)
        {
            var door = Run.Rooms.SpawnedDoors.First(d => d.Spec.TargetType == type);
            int oldStage = Run.CurrentBlueprint.StageIndex;
            Place(door.transform.position);
            yield return Press(Key.E);
            Assert.AreEqual(oldStage + 1, Run.CurrentBlueprint.StageIndex);
            Assert.AreEqual(type, Run.CurrentBlueprint.Type);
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
    }
}

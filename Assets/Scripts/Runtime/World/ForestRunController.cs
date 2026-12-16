using System.Linq;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Enemies;
using Rootbound.Player;
using Rootbound.Roguelite;
using Rootbound.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Rootbound.World
{
    [DefaultExecutionOrder(50)]
    public sealed class ForestRunController : MonoBehaviour
    {
        [SerializeField] private RootboundArtLibrary artLibrary;
        [SerializeField] private PlayerController2D player;
        [SerializeField] private RoomBuilder roomBuilder;
        [SerializeField] private CameraFollow2D followCamera;
        [SerializeField] private Text status;
        [SerializeField] private Text prompt;
        private PlayerInputReader _input;
        private HealthComponent _health;
        private PlayerCombat _combat;
        private PrototypeRewards _rewards;
        private PrototypeMenuPause _pause;
        private PrototypeRelicController _relics;
        private PrototypeMerchantController _merchant;
        private bool _runRecorded;
        private int _lastCollectedSeeds;

        public RoomBlueprint CurrentBlueprint { get; private set; }
        public RoomBuilder Rooms => roomBuilder;
        public int Seed { get; private set; }
        public bool IsRoomCleared { get; private set; }
        public bool IsVictorious { get; private set; }

        public void Configure(RootboundArtLibrary art, PlayerController2D controller, RoomBuilder builder,
            CameraFollow2D camera, Text areaStatus, Text interaction)
        {
            artLibrary = art;
            player = controller;
            roomBuilder = builder;
            followCamera = camera;
            status = areaStatus;
            prompt = interaction;
        }

        private void Start()
        {
            RootboundLayers.ConfigureCollisionMatrix();
            VfxFactory.SetArtLibrary(artLibrary);
            _input = player.GetComponent<PlayerInputReader>();
            _health = player.GetComponent<HealthComponent>();
            _combat = player.GetComponent<PlayerCombat>();
            _rewards = GetComponent<PrototypeRewards>();
            _pause = GetComponent<PrototypeMenuPause>();
            _relics = GetComponent<PrototypeRelicController>();
            _merchant = GetComponent<PrototypeMerchantController>();
            _merchant.Station.gameObject.SetActive(false);
            player.Initialize(artLibrary);
            player.GetComponent<RootPowerController>().Initialize(player, artLibrary);
            _combat.Initialize(player, _health, MetaProgressionService.GetSelectedWeapon());
            _health.OnDamaged += HandlePlayerDamaged;
            _health.OnDied += HandlePlayerDied;
            followCamera.SetTarget(player.transform);
            StartNewRun();
        }

        public void StartNewRun(int? seed = null)
        {
            RecordCurrentRun();
            _combat.ResetCombatState();
            player.ResetMotion();
            _health.Configure(MetaProgressionService.GetBaseMaxHp(), 0.7f, player.GetComponentInChildren<SpriteRenderer>());
            _rewards.ResetRewards();
            _runRecorded = false;
            _lastCollectedSeeds = 0;
            Seed = seed ?? Random.Range(1000, 999999);
            IsVictorious = false;
            LoadStage(1, RoomType.Entrance);
        }

        private void LoadStage(int stage, RoomType roomType)
        {
            _combat.ResetCombatState();
            player.ResetMotion();
            ClearHazards();
            _rewards.ClearRoomPickups();
            IsRoomCleared = false;
            CurrentBlueprint = ForestRunGenerator.BuildStage(stage, roomType, Seed);
            roomBuilder.BuildRoom(CurrentBlueprint, artLibrary, player.transform,
                _rewards.HandleChestOpened, HandleDoorEntered, () => _merchant.OpenShop());
            _rewards.SetRoomContent(roomBuilder.SpawnedChests, roomBuilder.MerchantStation);
            player.Body.position = CurrentBlueprint.PlayerSpawn + Vector2.up * 0.05f;
            player.transform.position = player.Body.position;
            followCamera.SetBounds(roomBuilder.CurrentRoomBounds);
            if (roomBuilder.SpawnedBoss != null)
                roomBuilder.SpawnedBoss.OnBossDefeated += CompleteVictory;
            UpdateStatus();
        }

        private void Update()
        {
            _lastCollectedSeeds = _rewards.Seeds;
            if (_input.RestartPressed || player.Body.position.y < -6f)
            {
                StartNewRun();
                return;
            }
            UpdateStatus();
            if (_pause.BlocksGameplayInput) return;
            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            if (_input.VillagePressed || (gamepad != null && gamepad.selectButton.wasPressedThisFrame))
            {
                RecordCurrentRun();
                SceneManager.LoadScene("Village");
                return;
            }
            if ((keyboard != null && keyboard.bKey.wasPressedThisFrame) ||
                (gamepad != null && gamepad.dpad.left.wasPressedThisFrame))
            {
                RecordCurrentRun();
                SceneManager.LoadScene("MovementPrototype");
                return;
            }
            if (_health.IsDead) return;
            if (keyboard != null && keyboard.digit1Key.wasPressedThisFrame) TryEquipWeapon(WeaponType.LamaDiRovo);
            else if (keyboard != null && keyboard.digit2Key.wasPressedThisFrame) TryEquipWeapon(WeaponType.MartelloDiCorteccia);
            else if (keyboard != null && keyboard.digit3Key.wasPressedThisFrame) TryEquipWeapon(WeaponType.FrustaDiLiana);
            else if (gamepad != null && gamepad.leftShoulder.wasPressedThisFrame)
            {
                int current = System.Array.FindIndex(WeaponCatalog.All, w => w.Type == _combat.CurrentWeapon);
                for (int step = 1; step <= WeaponCatalog.All.Length; step++)
                    if (TryEquipWeapon(WeaponCatalog.All[(current + step) % WeaponCatalog.All.Length].Type)) break;
            }

            if (!IsRoomCleared && roomBuilder.SpawnedEnemies.All(e => e == null || e.IsDead))
            {
                IsRoomCleared = true;
                foreach (var door in roomBuilder.SpawnedDoors) door.SetUnlocked(true);
                if (CurrentBlueprint.Type == RoomType.EliteCombat) _relics.OpenDraft();
                if (CurrentBlueprint.Type == RoomType.Boss) CompleteVictory();
            }
            if (_pause.BlocksGameplayInput) return;
            var nearest = roomBuilder.SpawnedDoors
                .Where(d => d != null && Vector2.Distance(d.transform.position, player.transform.position) <= 2.4f)
                .OrderBy(d => Vector2.Distance(d.transform.position, player.transform.position)).FirstOrDefault();
            if (nearest != null && _rewards.NearestChest == null)
            {
                prompt.text = nearest.IsUnlocked ? "[E / D-pad su] " + nearest.Spec.Label : "Sconfiggi i nemici per aprire il passaggio";
                if (_input.InteractPressed) nearest.EnterDoor();
            }
        }

        public bool TryEquipWeapon(WeaponType weapon)
        {
            if (_health.IsDead || _pause.BlocksGameplayInput || !MetaProgressionService.IsWeaponUnlocked(weapon)) return false;
            _combat.SetWeapon(weapon);
            return true;
        }

        private void HandleDoorEntered(RoomExitSpec exit)
        {
            if (!IsRoomCleared || IsVictorious || _health.IsDead || _pause.BlocksGameplayInput) return;
            var door = roomBuilder.SpawnedDoors.FirstOrDefault(d => d.Spec == exit);
            if (door == null || !door.IsUnlocked || Vector2.Distance(door.transform.position, player.transform.position) > 2.4f) return;
            LoadStage(CurrentBlueprint.StageIndex + 1, exit.TargetType);
        }

        private void CompleteVictory()
        {
            if (_health.IsDead || IsVictorious) return;
            IsRoomCleared = true;
            IsVictorious = true;
            ClearHazards();
            UpdateStatus();
        }

        private void ClearHazards()
        {
            foreach (var projectile in FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None))
                RemoveHazard(projectile.gameObject);
            foreach (var spike in FindObjectsByType<EruptingRootSpike>(FindObjectsSortMode.None))
                RemoveHazard(spike.gameObject);
        }

        private void RemoveHazard(GameObject hazard)
        {
            if (hazard.scene != gameObject.scene) return;
            hazard.SetActive(false);
            Destroy(hazard);
        }

        private void HandlePlayerDamaged(int damage, int current, int maximum) => player.TriggerHurtVisual();

        private void HandlePlayerDied()
        {
            RecordCurrentRun();
            player.SetControlLocked(true);
            foreach (var enemy in roomBuilder.SpawnedEnemies)
                if (enemy != null) enemy.gameObject.SetActive(false);
            ClearHazards();
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            string objective = _health.IsDead ? "Sei caduto. R per una nuova run." : IsVictorious ?
                "FORESTA LIBERATA! R per una nuova run." :
                IsRoomCleared ? "Stanza libera: scegli un passaggio." :
                $"Nemici rimasti: {roomBuilder.SpawnedEnemies.Count(e => e != null && !e.IsDead)}";
            string boss = roomBuilder.SpawnedBoss != null && !roomBuilder.SpawnedBoss.IsDead ?
                $"\nGuardiano: {roomBuilder.SpawnedBoss.HealthComp.CurrentHp} / {roomBuilder.SpawnedBoss.HealthComp.MaxHp} HP · fase {(roomBuilder.SpawnedBoss.IsPhaseTwo ? 2 : 1)}" : string.Empty;
            string layout = CurrentBlueprint.Type == RoomType.Boss ? string.Empty : $" · Variante {CurrentBlueprint.VariantIndex + 1}/3";
            status.text = $"FORESTA ANTICA — {CurrentBlueprint.Title} ({CurrentBlueprint.StageIndex}/5)\n" +
                $"Vita: {_health.CurrentHp} / {_health.MaxHp} · {WeaponCatalog.Get(_combat.CurrentWeapon).DisplayName}\n" +
                objective + boss + $"\nSeme: {Seed}" + layout;
        }

        private void RecordCurrentRun()
        {
            if (CurrentBlueprint == null || _runRecorded) return;
            int seeds = _rewards != null ? _rewards.Seeds : _lastCollectedSeeds;
            MetaProgressionService.RecordRunCompleted(seeds, CurrentBlueprint.StageIndex, IsVictorious);
            _runRecorded = true;
        }

        private void OnApplicationQuit() => RecordCurrentRun();

        private void OnDestroy()
        {
            RecordCurrentRun();
            if (_health == null) return;
            _health.OnDamaged -= HandlePlayerDamaged;
            _health.OnDied -= HandlePlayerDied;
        }
    }
}

using Rootbound.Core;
using Rootbound.Combat;
using Rootbound.Enemies;
using Rootbound.Player;
using Rootbound.Visuals;
using UnityEngine;
using UnityEngine.UI;

namespace Rootbound.World
{
    public sealed class MovementPrototypeController : MonoBehaviour
    {
        [SerializeField] private RootboundArtLibrary artLibrary;
        [SerializeField] private PlayerController2D player;
        [SerializeField] private CameraFollow2D followCamera;
        [SerializeField] private RootAnchor[] rootAnchors;
        [SerializeField] private NaturalSwitch trainingSwitch;
        [SerializeField] private GameObject rootBridge;
        [SerializeField] private Text combatStatus;
        [SerializeField] private Vector2 spawnPoint = new Vector2(3f, 2.1f);
        private IPlayerInput _input;
        private HealthComponent _health;
        private PlayerCombat _combat;
        private MossSlimeEnemy _trainingEnemy;
        private bool _enemyDefeated;

        public MossSlimeEnemy TrainingEnemy => _trainingEnemy;

        public void Configure(RootboundArtLibrary art, PlayerController2D controller, CameraFollow2D camera,
            RootAnchor[] anchors, NaturalSwitch naturalSwitch, GameObject bridge, Text status)
        {
            artLibrary = art;
            player = controller;
            followCamera = camera;
            rootAnchors = anchors;
            trainingSwitch = naturalSwitch;
            rootBridge = bridge;
            combatStatus = status;
        }

        private void Start()
        {
            RootboundLayers.ConfigureCollisionMatrix();
            VfxFactory.SetArtLibrary(artLibrary);
            player.Initialize(artLibrary);
            foreach (var anchor in rootAnchors)
            {
                anchor.Initialize(artLibrary);
            }
            trainingSwitch.Initialize(artLibrary, rootBridge);
            player.GetComponent<RootPowerController>().Initialize(player, artLibrary);
            _health = player.GetComponent<HealthComponent>();
            _combat = player.GetComponent<PlayerCombat>();
            _health.Configure(10, 0.7f, player.GetComponentInChildren<SpriteRenderer>());
            _health.OnDamaged += HandlePlayerDamaged;
            _health.OnDied += HandlePlayerDied;
            _combat.Initialize(player, _health, WeaponType.LamaDiRovo);
            SpawnTrainingEnemy();
            _input = player.GetComponent<IPlayerInput>();
            followCamera.SetTarget(player.transform);
            followCamera.SetBounds(new Bounds(new Vector3(22f, 8f, 0f), new Vector3(44f, 16f, 1f)));
        }

        private void Update()
        {
            if ((_input != null && _input.RestartPressed) || player.Body.position.y < -6f)
            {
                ResetPlayer();
            }
        }

        public void ResetPlayer()
        {
            player.ResetMotion();
            _combat.ResetCombatState();
            _health.Configure(10, 0.7f, player.GetComponentInChildren<SpriteRenderer>());
            player.Body.position = spawnPoint;
            player.Body.linearVelocity = Vector2.zero;
            player.transform.position = spawnPoint;
            followCamera.SnapToTarget();
            SpawnTrainingEnemy();
        }

        private void SpawnTrainingEnemy()
        {
            if (_trainingEnemy != null)
            {
                _trainingEnemy.HealthComp.OnDied -= HandleEnemyDefeated;
                Destroy(_trainingEnemy.gameObject);
            }
            _enemyDefeated = false;
            var enemy = new GameObject("TrainingMossSlime");
            enemy.transform.position = new Vector3(40.5f, 4.1f, 0f);
            _trainingEnemy = enemy.AddComponent<MossSlimeEnemy>();
            _trainingEnemy.InitializeEnemy(artLibrary, player.transform, 34, 0, 0);
            _trainingEnemy.HealthComp.OnDied += HandleEnemyDefeated;
            UpdateCombatStatus();
        }

        private void HandlePlayerDamaged(int damage, int current, int maximum)
        {
            player.TriggerHurtVisual();
            UpdateCombatStatus();
        }

        private void HandlePlayerDied()
        {
            player.SetControlLocked(true);
            UpdateCombatStatus();
        }

        private void HandleEnemyDefeated()
        {
            _enemyDefeated = true;
            UpdateCombatStatus();
        }

        private void UpdateCombatStatus()
        {
            if (combatStatus == null) return;
            string objective = _health.IsDead ? "Sei caduto. Premi R per ripartire." :
                _enemyDefeated ? "Slime sconfitto! R per riprovare." : "Supera la parete e affronta lo Slime.";
            combatStatus.text = $"Vita: {_health.CurrentHp} / {_health.MaxHp}\nLama di Rovo\n{objective}";
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.OnDamaged -= HandlePlayerDamaged;
                _health.OnDied -= HandlePlayerDied;
            }
            if (_trainingEnemy != null && _trainingEnemy.HealthComp != null)
                _trainingEnemy.HealthComp.OnDied -= HandleEnemyDefeated;
        }
    }
}

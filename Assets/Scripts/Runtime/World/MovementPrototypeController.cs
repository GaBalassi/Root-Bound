using Rootbound.Core;
using Rootbound.Combat;
using Rootbound.Enemies;
using Rootbound.Player;
using Rootbound.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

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
        private EnemyBase _trainingEnemy;
        private bool _enemyDefeated;
        private int _opponentIndex;

        public EnemyBase TrainingEnemy => _trainingEnemy;
        public string TrainingEnemyName => _opponentIndex switch
        {
            1 => "Lupo Corrotto",
            2 => "Pianta Carnivora",
            3 => "Rospo della Palude",
            4 => "Falena della Piaga",
            _ => "Slime di Muschio"
        };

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
            _health.OnHealed += HandlePlayerHealed;
            _combat.Initialize(player, _health, WeaponType.LamaDiRovo);
            _combat.OnWeaponChanged += HandleWeaponChanged;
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
                return;
            }

            if (GetComponent<PrototypeMenuPause>()?.BlocksGameplayInput == true) return;
            var keyboard = Keyboard.current;
            if ((keyboard != null && keyboard.mKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame))
            {
                SceneManager.LoadScene("MainMenu");
                return;
            }
            if ((keyboard != null && keyboard.nKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame))
            {
                SceneManager.LoadScene("ForestRun");
                return;
            }
            if ((keyboard != null && keyboard.bKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.dpad.left.wasPressedThisFrame))
            {
                SceneManager.LoadScene("BossPrototype");
                return;
            }
            if ((keyboard != null && keyboard.tabKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.dpad.right.wasPressedThisFrame))
            {
                _opponentIndex = (_opponentIndex + 1) % 5;
                ResetPlayer();
                return;
            }
            if (player.IsControlLocked) return;
            if (keyboard != null && keyboard.digit1Key.wasPressedThisFrame)
                _combat.SetWeapon(WeaponType.LamaDiRovo);
            else if (keyboard != null && keyboard.digit2Key.wasPressedThisFrame)
                _combat.SetWeapon(WeaponType.MartelloDiCorteccia);
            else if (keyboard != null && keyboard.digit3Key.wasPressedThisFrame)
                _combat.SetWeapon(WeaponType.FrustaDiLiana);
            else if (Gamepad.current != null && Gamepad.current.leftShoulder.wasPressedThisFrame)
                _combat.SetWeapon((WeaponType)(((int)_combat.CurrentWeapon + 1) % WeaponCatalog.All.Length));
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
            GetComponent<PrototypeRewards>()?.ResetRewards();
        }

        private void SpawnTrainingEnemy()
        {
            if (_trainingEnemy != null)
            {
                _trainingEnemy.HealthComp.OnDied -= HandleEnemyDefeated;
                _trainingEnemy.gameObject.SetActive(false);
                Destroy(_trainingEnemy.gameObject);
            }
            foreach (var projectile in FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None))
            {
                if (projectile.gameObject.scene != gameObject.scene) continue;
                projectile.gameObject.SetActive(false);
                Destroy(projectile.gameObject);
            }
            _enemyDefeated = false;
            var enemy = new GameObject("TrainingOpponent");
            enemy.transform.position = new Vector3(40.5f, _opponentIndex == 4 ? 8f : (_opponentIndex == 2 ? 4f : 4.1f), 0f);
            int health;
            switch (_opponentIndex)
            {
                case 1:
                    _trainingEnemy = enemy.AddComponent<CorruptWolfEnemy>();
                    health = 38;
                    break;
                case 2:
                    _trainingEnemy = enemy.AddComponent<CarnivorousPlantEnemy>();
                    health = 36;
                    break;
                case 3:
                    _trainingEnemy = enemy.AddComponent<SwampToadEnemy>();
                    health = 42;
                    break;
                case 4:
                    _trainingEnemy = enemy.AddComponent<BlightMothEnemy>();
                    health = 32;
                    break;
                default:
                    _trainingEnemy = enemy.AddComponent<MossSlimeEnemy>();
                    health = 34;
                    break;
            }
            int coins = _opponentIndex == 1 ? 3 : 2;
            int seeds = _opponentIndex == 0 ? 1 : 2;
            _trainingEnemy.InitializeEnemy(artLibrary, player.transform, health, coins, seeds);
            _trainingEnemy.HealthComp.OnDied += HandleEnemyDefeated;
            UpdateCombatStatus();
        }

        private void HandlePlayerDamaged(int damage, int current, int maximum)
        {
            player.TriggerHurtVisual();
            UpdateCombatStatus();
        }

        private void HandlePlayerHealed(int amount, int current, int maximum) => UpdateCombatStatus();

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

        private void HandleWeaponChanged(WeaponType weapon)
        {
            UpdateCombatStatus();
        }

        private void UpdateCombatStatus()
        {
            if (combatStatus == null) return;
            string objective = _health.IsDead ? "Sei caduto. Premi R per ripartire." :
                _enemyDefeated ? "Avversario sconfitto! R per riprovare." : "Raggiungi l'arena oltre la parete.";
            combatStatus.text = $"Vita: {_health.CurrentHp} / {_health.MaxHp}\n{_combat.Weapon.DisplayName}\nAvversario: {TrainingEnemyName}\n{objective}";
        }

        private void OnDestroy()
        {
            if (_combat != null) _combat.OnWeaponChanged -= HandleWeaponChanged;
            if (_health != null)
            {
                _health.OnDamaged -= HandlePlayerDamaged;
                _health.OnDied -= HandlePlayerDied;
                _health.OnHealed -= HandlePlayerHealed;
            }
            if (_trainingEnemy != null && _trainingEnemy.HealthComp != null)
                _trainingEnemy.HealthComp.OnDied -= HandleEnemyDefeated;
        }
    }
}

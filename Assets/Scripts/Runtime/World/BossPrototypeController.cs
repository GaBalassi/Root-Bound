using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Enemies;
using Rootbound.Player;
using Rootbound.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Rootbound.World
{
    public sealed class BossPrototypeController : MonoBehaviour
    {
        [SerializeField] private RootboundArtLibrary artLibrary;
        [SerializeField] private PlayerController2D player;
        [SerializeField] private CameraFollow2D followCamera;
        [SerializeField] private RootAnchor[] rootAnchors;
        [SerializeField] private Text statusText;
        [SerializeField] private Text bossText;
        [SerializeField] private Image bossHealthFill;
        private readonly Vector2 _spawnPoint = new Vector2(4f, 2.1f);
        private HealthComponent _health;
        private PlayerCombat _combat;
        private IPlayerInput _input;
        private RootGuardianBoss _boss;
        private bool _victory;
        private RootGuardianBoss.BossState _displayedState;

        public RootGuardianBoss Boss => _boss;

        public void Configure(RootboundArtLibrary art, PlayerController2D controller, CameraFollow2D camera,
            RootAnchor[] anchors, Text status, Text bossLabel, Image healthFill)
        {
            artLibrary = art;
            player = controller;
            followCamera = camera;
            rootAnchors = anchors;
            statusText = status;
            bossText = bossLabel;
            bossHealthFill = healthFill;
        }

        private void Start()
        {
            RootboundLayers.ConfigureCollisionMatrix();
            VfxFactory.SetArtLibrary(artLibrary);
            player.Initialize(artLibrary);
            foreach (var anchor in rootAnchors) anchor.Initialize(artLibrary);
            player.GetComponent<RootPowerController>().Initialize(player, artLibrary);
            _health = player.GetComponent<HealthComponent>();
            _combat = player.GetComponent<PlayerCombat>();
            _health.Configure(10, 0.7f, player.GetComponentInChildren<SpriteRenderer>());
            _health.OnDamaged += HandlePlayerDamaged;
            _health.OnDied += HandlePlayerDied;
            _health.OnHealed += HandlePlayerHealed;
            _combat.Initialize(player, _health, WeaponType.LamaDiRovo);
            _combat.OnWeaponChanged += HandleWeaponChanged;
            _input = player.GetComponent<IPlayerInput>();
            followCamera.SetTarget(player.transform);
            followCamera.SetBounds(new Bounds(new Vector3(14f, 7.875f, 0f), new Vector3(28f, 15.75f, 1f)));
            SpawnBoss();
        }

        private void Update()
        {
            if ((_input != null && _input.RestartPressed) || player.Body.position.y < -6f)
            {
                ResetEncounter();
                return;
            }
            if (GetComponent<PrototypeRelicController>()?.BlocksGameplayInput == true) return;
            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            if ((keyboard != null && keyboard.bKey.wasPressedThisFrame) ||
                (gamepad != null && gamepad.dpad.left.wasPressedThisFrame))
            {
                SceneManager.LoadScene("MovementPrototype");
                return;
            }
            if (_boss != null && _boss.CurrentState != _displayedState) UpdateStatus();
            if (player.IsControlLocked) return;
            if (keyboard != null && keyboard.digit1Key.wasPressedThisFrame)
                _combat.SetWeapon(WeaponType.LamaDiRovo);
            else if (keyboard != null && keyboard.digit2Key.wasPressedThisFrame)
                _combat.SetWeapon(WeaponType.MartelloDiCorteccia);
            else if (keyboard != null && keyboard.digit3Key.wasPressedThisFrame)
                _combat.SetWeapon(WeaponType.FrustaDiLiana);
            else if (gamepad != null && gamepad.leftShoulder.wasPressedThisFrame)
                _combat.SetWeapon((WeaponType)(((int)_combat.CurrentWeapon + 1) % WeaponCatalog.All.Length));
        }

        public void ResetEncounter()
        {
            player.ResetMotion();
            _combat.ResetCombatState();
            _health.Configure(10, 0.7f, player.GetComponentInChildren<SpriteRenderer>());
            player.Body.position = _spawnPoint;
            player.Body.linearVelocity = Vector2.zero;
            player.transform.position = _spawnPoint;
            followCamera.SnapToTarget();
            SpawnBoss();
            GetComponent<PrototypeRewards>()?.ResetRewards();
        }

        private void SpawnBoss()
        {
            if (_boss != null)
            {
                UnsubscribeBoss();
                _boss.gameObject.SetActive(false);
                Destroy(_boss.gameObject);
            }
            ClearHazards();
            _victory = false;
            var obj = new GameObject("RootGuardian");
            obj.transform.position = new Vector3(22f, 2.1f, 0f);
            _boss = obj.AddComponent<RootGuardianBoss>();
            _boss.ConfigureArenaBounds(0f, 28f, 2f);
            _boss.InitializeEnemy(artLibrary, player.transform, RootGuardianBoss.DefaultBossMaxHp, 15, 12);
            _boss.OnBossHpChanged += HandleBossHpChanged;
            _boss.OnPhaseTwoEntered += HandlePhaseTwo;
            _boss.OnBossDefeated += HandleVictory;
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

        private void HandlePlayerDamaged(int damage, int current, int maximum)
        {
            player.TriggerHurtVisual();
            UpdateStatus();
        }

        private void HandlePlayerHealed(int amount, int current, int maximum) => UpdateStatus();

        private void HandlePlayerDied()
        {
            player.SetControlLocked(true);
            if (_boss != null)
            {
                _boss.enabled = false;
                _boss.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            }
            ClearHazards();
            UpdateStatus();
        }

        private void HandleBossHpChanged(int current, int maximum) => UpdateStatus();
        private void HandlePhaseTwo() => UpdateStatus();
        private void HandleWeaponChanged(WeaponType weapon) => UpdateStatus();

        private void HandleVictory()
        {
            _victory = true;
            ClearHazards();
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            bool phaseTwo = _boss != null && _boss.IsPhaseTwo;
            if (_boss != null) _displayedState = _boss.CurrentState;
            string action = _displayedState switch
            {
                RootGuardianBoss.BossState.Slam => "Schianto: allontanati dalle radici!",
                RootGuardianBoss.BossState.Eruption => "Eruzione: evita i segnali a terra!",
                RootGuardianBoss.BossState.SporeVolley => "Raffica: salta o interrompi con le radici!",
                RootGuardianBoss.BossState.Stagger => "Guardiano esposto: attacca!",
                _ => "Usa le radici durante il recupero."
            };
            if (statusText != null)
                statusText.text = $"Vita: {_health.CurrentHp} / {_health.MaxHp}\n{_combat.Weapon.DisplayName}\n" +
                    (_health.IsDead ? "Sei caduto. Premi R per riprovare." :
                    _victory ? "Guardiano sconfitto! R per riprovare." : action);
            if (bossText != null)
                bossText.text = "GUARDIANO DELLE RADICI" + (_victory ? " — SCONFITTO" :
                    $" — FASE {(phaseTwo ? 2 : 1)}   {_boss.HealthComp.CurrentHp} / {_boss.HealthComp.MaxHp}");
            if (bossHealthFill != null)
            {
                bossHealthFill.fillAmount = _victory || _boss == null ? 0f : _boss.HealthComp.Normalized;
                bossHealthFill.color = phaseTwo ? new Color(0.94f, 0.3f, 0.61f) : new Color(0.38f, 0.85f, 0.55f);
            }
        }

        private void UnsubscribeBoss()
        {
            _boss.OnBossHpChanged -= HandleBossHpChanged;
            _boss.OnPhaseTwoEntered -= HandlePhaseTwo;
            _boss.OnBossDefeated -= HandleVictory;
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.OnDamaged -= HandlePlayerDamaged;
                _health.OnDied -= HandlePlayerDied;
                _health.OnHealed -= HandlePlayerHealed;
            }
            if (_combat != null) _combat.OnWeaponChanged -= HandleWeaponChanged;
            if (_boss != null) UnsubscribeBoss();
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using Rootbound.Audio;
using Rootbound.Core;
using Rootbound.Player;
using Rootbound.Visuals;
using UnityEngine;

namespace Rootbound.Combat
{
    /// <summary>
    /// Calcolo puro dei danni di combattimento per verifiche deterministiche in EditMode.
    /// </summary>
    public static class CombatDamageCalculator
    {
        public static int CalculateDamage(
            int baseWeaponDamage,
            bool isCharged,
            float chargedMultiplier,
            bool isDashAttack,
            bool isPlungeAttack,
            bool isAirborne,
            int currentHp,
            int maxHp,
            PlayerStatsModifiers mods,
            float targetDamageMultiplier = 1f)
        {
            float dmg = baseWeaponDamage * Mathf.Max(0.1f, mods.damageMultiplier);
            if (isCharged) dmg *= chargedMultiplier;
            if (isDashAttack) dmg *= 1.3f;
            if (isPlungeAttack) dmg *= 1.45f;
            if (isAirborne || isPlungeAttack) dmg *= Mathf.Max(0.1f, mods.airDamageMultiplier);
            if (maxHp > 0 && currentHp <= maxHp * 0.5f) dmg *= Mathf.Max(0.1f, mods.lowHpDamageMultiplier);
            dmg *= Mathf.Max(0.1f, targetDamageMultiplier);
            return Mathf.Max(1, Mathf.RoundToInt(dmg));
        }
    }

    public interface IDamageableTarget
    {
        int TakePlayerHit(int damage, Vector2 knockbackDir, float knockbackForce, bool isHeavyHit, bool fromRootOrFinisher);
    }

    /// <summary>
    /// Sistema di combattimento del giocatore: combo 3 colpi, attacco caricato,
    /// attacco in salto/picchiata, dash attack e 3 armi intercambiabili.
    /// </summary>
    public sealed class PlayerCombat : MonoBehaviour
    {
        public static bool HitstopEnabled = true;

        [SerializeField] private float chargeThreshold = 0.45f;
        [SerializeField] private float comboWindow = 0.58f;

        private PlayerController2D _player;
        private HealthComponent _health;
        private IPlayerInput _input;
        private WeaponType _weaponType = WeaponType.LamaDiRovo;

        private float _cooldownTimer;
        private float _comboResetTimer;
        private int _comboStep;
        private float _chargeHoldTimer;
        private bool _isCharging;
        private bool _chargeReadySoundPlayed;
        private float _dashAttackWindow;
        private bool _isPlunging;
        private float _healingSapCooldown;

        private readonly Collider2D[] _hitBuffer = new Collider2D[20];
        private readonly HashSet<IDamageableTarget> _hitTargets = new HashSet<IDamageableTarget>();
        private Coroutine _hitstopRoutine;

        public WeaponType CurrentWeapon => _weaponType;
        public WeaponStats Weapon => WeaponCatalog.Get(_weaponType);
        public float ChargeProgressNormalized => _isCharging ? Mathf.Clamp01(_chargeHoldTimer / chargeThreshold) : 0f;
        public bool IsChargeReady => _isCharging && _chargeHoldTimer >= chargeThreshold;
        public int CurrentComboStep => _comboStep;

        public event Action<WeaponType> OnWeaponChanged;
        public event Action<int> OnComboFinisherLanded;

        public void Initialize(PlayerController2D player, HealthComponent health, WeaponType initialWeapon)
        {
            _player = player;
            _health = health;
            _input = GetComponent<IPlayerInput>();
            SetWeapon(initialWeapon);

            if (_player != null)
            {
                _player.OnDashed += HandleDashed;
                _player.OnLanded += HandleLanded;
            }
        }

        public void SetInputSource(IPlayerInput customInput)
        {
            _input = customInput;
        }

        public void ResetCombatState()
        {
            if (_hitstopRoutine != null) StopCoroutine(_hitstopRoutine);
            _hitstopRoutine = null;
            Time.timeScale = 1f;
            _cooldownTimer = _comboResetTimer = _chargeHoldTimer = 0f;
            _dashAttackWindow = _healingSapCooldown = 0f;
            _comboStep = 0;
            _isCharging = _isPlunging = _chargeReadySoundPlayed = false;
        }

        public void SetWeapon(WeaponType type)
        {
            _weaponType = type;
            _comboStep = 0;
            _comboResetTimer = _chargeHoldTimer = 0f;
            _isCharging = _chargeReadySoundPlayed = false;
            OnWeaponChanged?.Invoke(type);
        }

        private void HandleDashed()
        {
            _dashAttackWindow = 0.24f;
            _isPlunging = false;
        }

        private void HandleLanded()
        {
            if (_isPlunging)
            {
                _isPlunging = false;
                ExecutePlungeImpact();
            }
        }

        private void OnCollisionEnter2D(Collision2D collision) => HandlePlungeCollision(collision);
        private void OnCollisionStay2D(Collision2D collision) => HandlePlungeCollision(collision);

        private void HandlePlungeCollision(Collision2D collision)
        {
            if (!_isPlunging || collision.gameObject.layer != RootboundLayers.Enemy) return;
            _isPlunging = false;
            ExecutePlungeImpact();
        }

        private void Update()
        {
            if (_player == null) return;

            float dt = Time.deltaTime;
            _cooldownTimer = MovementMath.AdvanceTimer(_cooldownTimer, dt);
            _comboResetTimer = MovementMath.AdvanceTimer(_comboResetTimer, dt);
            _dashAttackWindow = MovementMath.AdvanceTimer(_dashAttackWindow, dt);
            _healingSapCooldown = MovementMath.AdvanceTimer(_healingSapCooldown, dt);

            if (_comboResetTimer <= 0f)
            {
                _comboStep = 0;
            }

            if (_health != null)
            {
                _health.SetExternalInvulnerable(_player.IsDashing);
                _health.SetDamageReduction(_player.Modifiers.incomingDamageReduction);
            }

            if (_input == null || _player.IsControlLocked)
            {
                _isCharging = false;
                _chargeHoldTimer = 0f;
                return;
            }

            // Picchiata aerea (Giu' + Attacco in aria)
            if (_input.AttackPressed && !_player.IsGrounded && _input.MoveY < -0.35f && !_isPlunging && _cooldownTimer <= 0f)
            {
                _isPlunging = true;
                _player.Body.linearVelocity = new Vector2(_player.Body.linearVelocity.x * 0.4f, -19f);
                _player.TriggerCombatAnimation(PlayerVisualState.Attack3, 0.35f);
                RetroAudioManager.Play(SoundEffectId.Slash);
                return;
            }

            if (_input.AttackPressed && _cooldownTimer <= 0f)
            {
                _isCharging = true;
                _chargeHoldTimer = 0f;
                _chargeReadySoundPlayed = false;
            }

            if (_isCharging && _input.AttackHeld)
            {
                _chargeHoldTimer += dt;
                if (_chargeHoldTimer >= 0.18f)
                {
                    _player.TriggerCombatAnimation(PlayerVisualState.Charge, 0.1f);
                }

                if (_chargeHoldTimer >= chargeThreshold && !_chargeReadySoundPlayed)
                {
                    _chargeReadySoundPlayed = true;
                    VfxFactory.SpawnDustBurst((Vector2)transform.position + Vector2.up * 0.7f, new Color(1f, 0.88f, 0.35f, 0.9f), 6);
                }
            }

            if (_isCharging && _input.AttackReleased)
            {
                bool charged = _chargeHoldTimer >= chargeThreshold;
                _isCharging = false;
                _chargeHoldTimer = 0f;
                ExecuteAttack(charged);
            }
        }

        public int ExecuteAttack(bool isCharged = false)
        {
            WeaponStats weapon = Weapon;
            int step = isCharged ? 2 : _comboStep;
            bool isDashAtk = _dashAttackWindow > 0f || _player.IsDashing;
            bool isAir = !_player.IsGrounded;

            _cooldownTimer = weapon.Cooldown * (isCharged ? 1.25f : 1f);
            _comboResetTimer = comboWindow;
            _comboStep = isCharged ? 0 : (_comboStep + 1) % 3;

            PlayerVisualState animState = step switch
            {
                1 => PlayerVisualState.Attack2,
                2 => PlayerVisualState.Attack3,
                _ => PlayerVisualState.Attack1
            };
            _player.TriggerCombatAnimation(animState, Mathf.Max(0.16f, weapon.Cooldown * 0.85f));

            Vector2 attackCenter = (Vector2)transform.position + new Vector2(_player.Facing * weapon.Reach * 0.75f, 0.7f);
            VfxFactory.SpawnSlashArc(attackCenter, _player.Facing, step, _weaponType, isCharged);
            RetroAudioManager.Play(isCharged || step == 2 ? SoundEffectId.HeavyHit : SoundEffectId.Slash);

            if (isDashAtk && _player.Body != null)
            {
                _player.Body.linearVelocity = new Vector2(_player.Facing * 11f, _player.Body.linearVelocity.y);
            }

            int baseDmg = weapon.ComboDamages[Mathf.Clamp(step, 0, 2)];
            int hits = PerformHitboxSweep(attackCenter, weapon.HitboxSize, baseDmg, isCharged, isDashAtk, false, isAir, !isCharged && step == 2);

            if (hits > 0 && (isCharged || step == 2))
            {
                CameraFollow2D.Instance?.Shake(isCharged ? 0.18f : 0.1f, 0.14f);
            }

            return hits;
        }

        private void ExecutePlungeImpact()
        {
            Vector2 center = (Vector2)transform.position + Vector2.up * 0.45f;
            VfxFactory.SpawnDustBurst(transform.position, new Color(0.55f, 1f, 0.72f, 0.95f), 10);
            VfxFactory.SpawnSlashArc(center, _player.Facing, 2, WeaponType.MartelloDiCorteccia, true);
            RetroAudioManager.Play(SoundEffectId.HeavyHit);
            CameraFollow2D.Instance?.Shake(0.16f, 0.14f);

            int baseDmg = Weapon.ComboDamages[2];
            PerformHitboxSweep(center, new Vector2(3.2f, 1.8f), baseDmg, false, false, true, true, false);
        }

        private int PerformHitboxSweep(
            Vector2 center,
            Vector2 size,
            int baseDmg,
            bool isCharged,
            bool isDashAttack,
            bool isPlunge,
            bool isAirborne,
            bool isFinisher)
        {
            _hitTargets.Clear();
            int count = Physics2D.OverlapBoxNonAlloc(center, size, 0f, _hitBuffer, RootboundLayers.EnemyMask);
            int landed = 0;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitBuffer[i];
                if (col == null) continue;

                var damageable = col.GetComponentInParent<IDamageableTarget>();
                if (damageable == null) continue;

                if (!_hitTargets.Add(damageable)) continue;

                float statusMult = 1f;
                if (col.TryGetComponent<StatusEffectComponent>(out var status) ||
                    (damageable is Component comp && comp.TryGetComponent(out status)))
                {
                    statusMult = status.IncomingDamageMultiplier;
                    if (_player.Modifiers.poisonOnHit)
                    {
                        status.ApplyPoison(4f, 3);
                    }
                    if (Weapon.SlowDuration > 0f)
                    {
                        status.ApplySlow(Weapon.SlowDuration, 0.55f);
                    }
                }

                int curHp = _health != null ? _health.CurrentHp : 10;
                int maxHp = _health != null ? _health.MaxHp : 10;
                int finalDamage = CombatDamageCalculator.CalculateDamage(
                    baseDmg,
                    isCharged,
                    Weapon.ChargedMultiplier,
                    isDashAttack,
                    isPlunge,
                    isAirborne,
                    curHp,
                    maxHp,
                    _player.Modifiers,
                    statusMult);

                Vector2 kbDir = new Vector2(_player.Facing, 0.25f);
                float kbForce = Weapon.Knockback * (isCharged ? 1.45f : 1f);
                int dealt = damageable.TakePlayerHit(finalDamage, kbDir, kbForce, isCharged || isPlunge || isFinisher, isFinisher);
                if (dealt > 0)
                {
                    landed++;
                    if (isAirborne && _player.Body != null && _player.Body.linearVelocity.y < 3f)
                    {
                        // Piccolo rimbalzo appagante sui colpi aerei
                        _player.Body.linearVelocity = new Vector2(_player.Body.linearVelocity.x, 5.5f);
                    }
                }
            }

            if (landed > 0)
            {
                TriggerHitstop(isCharged || isPlunge || isFinisher ? 0.06f : 0.035f);
                if (isFinisher && _player.Modifiers.healingSapOnCombo && _healingSapCooldown <= 0f && _health != null)
                {
                    _healingSapCooldown = 4f;
                    _health.Heal(1);
                }

                if (isFinisher)
                {
                    OnComboFinisherLanded?.Invoke(landed);
                }
            }

            return landed;
        }

        private void TriggerHitstop(float duration)
        {
            if (!HitstopEnabled || !Application.isPlaying || !gameObject.activeInHierarchy) return;
            if (_hitstopRoutine != null)
            {
                StopCoroutine(_hitstopRoutine);
                Time.timeScale = 1f;
            }
            _hitstopRoutine = StartCoroutine(HitstopRoutine(duration));
        }

        private IEnumerator HitstopRoutine(float duration)
        {
            Time.timeScale = 0.08f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = 1f;
            _hitstopRoutine = null;
        }

        private void OnDisable()
        {
            Time.timeScale = 1f;
            if (_player != null)
            {
                _player.OnDashed -= HandleDashed;
                _player.OnLanded -= HandleLanded;
            }
        }
    }
}

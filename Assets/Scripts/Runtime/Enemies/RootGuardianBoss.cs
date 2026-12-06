using System;
using Rootbound.Audio;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Visuals;
using UnityEngine;

namespace Rootbound.Enemies
{
    internal sealed class EruptingRootSpike : MonoBehaviour
    {
        private float _timer;
        private bool _activeHazard;
        private SpriteRenderer _sr;
        private Sprite[] _spikeFrames;
        private Sprite _warnSprite;
        private float _floorY;

        public static void SpawnAt(float x, float floorY, float warnTime, RootboundArtLibrary art)
        {
            var go = new GameObject("RootSpikeWarning");
            go.transform.position = new Vector3(x, floorY + 0.55f, 0f);

            var spike = go.AddComponent<EruptingRootSpike>();
            spike._floorY = floorY;
            spike._timer = warnTime;
            spike._warnSprite = art != null ? art.warnMarker : null;
            spike._spikeFrames = art != null ? art.bossSpikeFrames : null;

            spike._sr = go.AddComponent<SpriteRenderer>();
            spike._sr.sprite = spike._warnSprite;
            spike._sr.sortingLayerName = RootboundLayers.SortVfx;
            spike._sr.sortingOrder = 12;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            _timer -= Time.deltaTime;
            if (!_activeHazard)
            {
                float blink = 0.55f + 0.45f * Mathf.Sin(Time.time * 24f);
                if (_sr != null) _sr.color = new Color(1f, 0.35f, 0.55f, blink);

                if (_timer <= 0f)
                {
                    _activeHazard = true;
                    _timer = 0.65f;
                    transform.position = new Vector3(transform.position.x, _floorY, 0f);
                    if (_sr != null)
                    {
                        _sr.color = Color.white;
                        if (_spikeFrames != null && _spikeFrames.Length > 0)
                        {
                            _sr.sprite = _spikeFrames[_spikeFrames.Length - 1];
                        }
                    }
                    VfxFactory.SpawnDustBurst(new Vector2(transform.position.x, _floorY + 0.3f), new Color(0.95f, 0.3f, 0.72f, 0.9f), 6);
                }
                return;
            }

            Collider2D hit = Physics2D.OverlapBox(new Vector2(transform.position.x, _floorY + 0.9f), new Vector2(0.75f, 1.75f), 0f, 1 << RootboundLayers.Player);
            if (hit != null && hit.TryGetComponent<HealthComponent>(out var health))
            {
                int dealt = health.ApplyDamage(1, Vector2.up, 7f);
                if (dealt > 0) RetroAudioManager.Play(SoundEffectId.PlayerHurt);
            }

            if (_timer <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }

    /// <summary>
    /// Boss della Foresta Antica: Guardiano delle Radici.
    /// 2 fasi, 3 pattern leggibili con telegraph e finestra di Stagger esposta.
    /// </summary>
    public sealed class RootGuardianBoss : EnemyBase
    {
        public enum BossState { Intro, Stalk, Slam, Eruption, SporeVolley, Stagger }

        public const int DefaultBossMaxHp = 260;

        private BossState _state = BossState.Stalk;
        private float _stateTimer = 1.1f;
        private int _patternCycle;
        private int _attacksSinceStagger;
        private bool _phaseTwo;
        private bool _actionExecuted;
        private float _arenaMinX = -8f;
        private float _arenaMaxX = 18f;
        private float _floorY = 1f;

        public bool IsPhaseTwo => _phaseTwo;
        public BossState CurrentState => _state;
        public string DisplayName => "Guardiano delle Radici";
        public override bool IsRootTargetAvailable => base.IsRootTargetAvailable &&
            _state != BossState.Stagger && (Status == null || !Status.IsRootBound);

        public event Action<int, int> OnBossHpChanged;
        public event Action OnPhaseTwoEntered;
        public event Action OnBossDefeated;

        public void ConfigureArenaBounds(float minX, float maxX, float floorY)
        {
            _arenaMinX = minX;
            _arenaMaxX = maxX;
            _floorY = floorY;
        }

        protected override void OnSetupVisuals()
        {
            contactDamage = 1;
            Col.size = new Vector2(2.1f, 2.8f);
            Col.offset = new Vector2(0f, 1.4f);
            if (Art != null && Art.bossIdle != null)
            {
                Animator.PlayLoop(Art.bossIdle, 6f);
            }

            Health.OnDamaged += HandleHealthChanged;
            OnBossHpChanged?.Invoke(Health.CurrentHp, Health.MaxHp);
        }

        private void HandleHealthChanged(int dealt, int cur, int max)
        {
            OnBossHpChanged?.Invoke(cur, max);
            if (!_phaseTwo && ShouldEnterPhaseTwo(cur, max))
            {
                _phaseTwo = true;
                CameraFollow2D.Instance?.Shake(0.28f, 0.3f);
                VfxFactory.SpawnDustBurst(RootPoint, new Color(1f, 0.35f, 0.8f, 0.95f), 14);
                OnPhaseTwoEntered?.Invoke();
            }
        }

        public static bool ShouldEnterPhaseTwo(int currentHp, int maxHp)
        {
            return maxHp > 0 && currentHp > 0 && currentHp <= maxHp * 0.5f;
        }

        public override void ApplyRootBind(float duration)
        {
            if (!IsRootTargetAvailable) return;
            // Le radici aprono una finestra vulnerabile durante il recupero o la raffica.
            if (_state == BossState.Stalk || _state == BossState.SporeVolley)
            {
                EnterStagger(2.1f);
            }
            else if (Status != null)
            {
                Status.ApplyRootBind(0.8f);
            }
        }

        public override int TakePlayerHit(int damage, Vector2 knockbackDir, float knockbackForce, bool isHeavyHit, bool fromRootOrFinisher)
        {
            if (Health == null || Health.IsDead) return 0;
            float mult = _state == BossState.Stagger ? 1.4f : 1f;
            int total = Mathf.Max(1, Mathf.RoundToInt(damage * mult));
            // Il boss resiste a knockback eccessivo
            return Health.ApplyDamage(total, knockbackDir, knockbackForce * 0.15f, bypassInvuln: true);
        }

        protected override void TickBehavior(float dt)
        {
            _stateTimer -= dt;

            switch (_state)
            {
                case BossState.Stalk:
                    if (PlayerTarget != null)
                    {
                        float dx = PlayerTarget.position.x - transform.position.x;
                        FaceDirection(dx >= 0f ? 1 : -1);
                        float spd = (_phaseTwo ? 3.5f : 2.5f) * (Status != null ? Status.SpeedMultiplier : 1f);
                        if (Mathf.Abs(dx) > 2.4f)
                        {
                            Rb.linearVelocity = new Vector2(Facing * spd, Rb.linearVelocity.y);
                        }
                        else
                        {
                            Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                        }
                    }

                    if (_stateTimer <= 0f)
                    {
                        ChooseNextAttack();
                    }
                    break;

                case BossState.Slam:
                    if (!_actionExecuted && _stateTimer <= 0.45f)
                    {
                        _actionExecuted = true;
                        ExecuteSlam();
                    }
                    if (_stateTimer <= 0f)
                    {
                        FinishAttackStep();
                    }
                    break;

                case BossState.Eruption:
                    if (!_actionExecuted && _stateTimer <= 0.45f)
                    {
                        _actionExecuted = true;
                        ExecuteEruption();
                    }
                    if (_stateTimer <= 0f)
                    {
                        FinishAttackStep();
                    }
                    break;

                case BossState.SporeVolley:
                    if (!_actionExecuted && _stateTimer <= 0.4f)
                    {
                        _actionExecuted = true;
                        ExecuteSporeVolley();
                    }
                    if (_stateTimer <= 0f)
                    {
                        FinishAttackStep();
                    }
                    break;

                case BossState.Stagger:
                    Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                    if (_stateTimer <= 0f)
                    {
                        _state = BossState.Stalk;
                        _stateTimer = _phaseTwo ? 0.8f : 1.15f;
                        if (Art != null && Art.bossIdle != null) Animator.PlayLoop(Art.bossIdle, 6f);
                    }
                    break;
            }
        }

        private void ChooseNextAttack()
        {
            _actionExecuted = false;
            int mode = _patternCycle % 3;
            _patternCycle++;

            if (mode == 0)
            {
                _state = BossState.Slam;
                _stateTimer = 0.95f;
                Rb.linearVelocity = new Vector2(Facing * 2.2f, 9f);
                if (Art != null && Art.bossSlam != null) Animator.PlaySingle(Art.bossSlam);
            }
            else if (mode == 1)
            {
                _state = BossState.Eruption;
                _stateTimer = 0.9f;
                Rb.linearVelocity = Vector2.zero;
                if (Art != null && Art.bossSummon != null) Animator.PlaySingle(Art.bossSummon);
            }
            else
            {
                _state = BossState.SporeVolley;
                _stateTimer = 0.85f;
                Rb.linearVelocity = Vector2.zero;
                if (Art != null && Art.bossSummon != null) Animator.PlaySingle(Art.bossSummon);
            }
        }

        private void ExecuteSlam()
        {
            RetroAudioManager.Play(SoundEffectId.BossSlam);
            CameraFollow2D.Instance?.Shake(0.24f, 0.22f);
            VfxFactory.SpawnDustBurst(transform.position, new Color(0.9f, 0.5f, 0.8f, 0.9f), 12);

            for (int i = -1; i <= 1; i += 2)
            {
                float x1 = Mathf.Clamp(transform.position.x + i * 2.4f, _arenaMinX + 1f, _arenaMaxX - 1f);
                float x2 = Mathf.Clamp(transform.position.x + i * 4.8f, _arenaMinX + 1f, _arenaMaxX - 1f);
                EruptingRootSpike.SpawnAt(x1, _floorY, 0.35f, Art);
                if (_phaseTwo)
                {
                    EruptingRootSpike.SpawnAt(x2, _floorY, 0.55f, Art);
                }
            }
        }

        private void ExecuteEruption()
        {
            float baseX = PlayerTarget != null ? PlayerTarget.position.x : transform.position.x;
            int count = _phaseTwo ? 4 : 3;
            float spacing = 2.6f;
            float startX = baseX - (count - 1) * spacing * 0.5f;

            for (int i = 0; i < count; i++)
            {
                float sx = Mathf.Clamp(startX + i * spacing, _arenaMinX + 1f, _arenaMaxX - 1f);
                EruptingRootSpike.SpawnAt(sx, _floorY, 0.72f, Art);
            }
        }

        private void ExecuteSporeVolley()
        {
            Vector2 origin = RootPoint + Vector2.up * 0.5f;
            Vector2 baseDir = PlayerTarget != null
                ? ((Vector2)PlayerTarget.position + Vector2.up * 0.7f - origin).normalized
                : Vector2.left;

            int count = _phaseTwo ? 5 : 3;
            float spread = _phaseTwo ? 18f : 22f;
            float startAngle = -(count - 1) * spread * 0.5f;

            for (int i = 0; i < count; i++)
            {
                float ang = startAngle + i * spread;
                Vector2 dir = Quaternion.Euler(0f, 0f, ang) * baseDir;
                EnemyProjectile.Spawn(origin, dir * 6.4f, 1, Art != null ? Art.projectileSpore : null);
            }
        }

        private void FinishAttackStep()
        {
            _attacksSinceStagger++;
            if (_attacksSinceStagger >= 3)
            {
                _attacksSinceStagger = 0;
                EnterStagger(2.2f);
                return;
            }

            _state = BossState.Stalk;
            _stateTimer = _phaseTwo ? 0.75f : 1.05f;
            if (Art != null && Art.bossIdle != null) Animator.PlayLoop(Art.bossIdle, 6f);
        }

        private void EnterStagger(float duration)
        {
            _state = BossState.Stagger;
            _stateTimer = duration;
            Rb.linearVelocity = Vector2.zero;
            if (Art != null && Art.bossStun != null) Animator.PlaySingle(Art.bossStun);
            VfxFactory.SpawnDamageText(RootPoint + Vector2.up * 1.4f, "ESPOSTO!", new Color(0.55f, 1f, 0.85f), 1.15f);
        }

        protected override void HandleDied()
        {
            RetroAudioManager.Play(SoundEffectId.Victory);
            CameraFollow2D.Instance?.Shake(0.32f, 0.35f);
            OnBossHpChanged?.Invoke(0, Health.MaxHp);
            OnBossDefeated?.Invoke();
            base.HandleDied();
        }
    }
}

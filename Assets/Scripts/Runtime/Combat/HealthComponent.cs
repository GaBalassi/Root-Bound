using System;
using System.Collections;
using Rootbound.Visuals;
using UnityEngine;

namespace Rootbound.Combat
{
    /// <summary>
    /// Componente salute condiviso tra giocatore, nemici e boss con i-frames e feedback visivo.
    /// </summary>
    public sealed class HealthComponent : MonoBehaviour
    {
        [SerializeField] private int maxHp = 10;
        [SerializeField] private float invulnerableDuration = 0.65f;

        private int _currentHp;
        private float _invulnTimer;
        private int _damageReduction;
        private bool _externalInvulnerable;
        private SpriteRenderer _renderer;
        private Color _baseColor = Color.white;
        private Coroutine _flashRoutine;

        public int MaxHp => maxHp;
        public int CurrentHp => _currentHp;
        public bool IsDead => _currentHp <= 0;
        public bool IsInvulnerable => _externalInvulnerable || _invulnTimer > 0f;
        public float Normalized => maxHp > 0 ? Mathf.Clamp01((float)_currentHp / maxHp) : 0f;

        public event Action<int, int, int> OnDamaged;
        public event Action<int, int, int> OnHealed;
        public event Action OnDied;

        private void Awake()
        {
            if (_currentHp <= 0)
            {
                _currentHp = maxHp;
            }
            _renderer = GetComponentInChildren<SpriteRenderer>();
            if (_renderer != null) _baseColor = _renderer.color;
        }

        public void Configure(int maxHealth, float iFrameSeconds, SpriteRenderer renderer = null)
        {
            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _flashRoutine = null;
                if (_renderer != null) _renderer.color = _baseColor;
            }
            _invulnTimer = 0f;
            _externalInvulnerable = false;
            maxHp = Mathf.Max(1, maxHealth);
            _currentHp = maxHp;
            invulnerableDuration = Mathf.Max(0f, iFrameSeconds);
            if (renderer != null)
            {
                _renderer = renderer;
                _baseColor = renderer.color;
            }
        }

        public void SetMaxHp(int newMaxHp, bool healDifference = false)
        {
            int oldMax = maxHp;
            maxHp = Mathf.Max(1, newMaxHp);
            if (healDifference && maxHp > oldMax)
            {
                _currentHp = Mathf.Min(maxHp, _currentHp + (maxHp - oldMax));
            }
            else
            {
                _currentHp = Mathf.Clamp(_currentHp, 0, maxHp);
            }
            OnHealed?.Invoke(0, _currentHp, maxHp);
        }

        public void SetCurrentHp(int value)
        {
            _currentHp = Mathf.Clamp(value, 0, maxHp);
            OnHealed?.Invoke(0, _currentHp, maxHp);
        }

        public void SetDamageReduction(int reduction)
        {
            _damageReduction = Mathf.Max(0, reduction);
        }

        public void SetExternalInvulnerable(bool invuln)
        {
            _externalInvulnerable = invuln;
        }

        public void SetBaseColor(Color col)
        {
            _baseColor = col;
            if (_renderer != null) _renderer.color = col;
        }

        private void Update()
        {
            if (_invulnTimer > 0f)
            {
                _invulnTimer = Mathf.Max(0f, _invulnTimer - Time.deltaTime);
            }
        }

        public int ApplyDamage(int rawAmount, Vector2 knockbackDir, float knockbackForce, bool bypassInvuln = false, bool bypassReduction = false)
        {
            if (IsDead || rawAmount <= 0) return 0;
            if (!bypassInvuln && IsInvulnerable) return 0;

            int finalDamage = bypassReduction ? rawAmount : Mathf.Max(1, rawAmount - _damageReduction);
            _currentHp = Mathf.Max(0, _currentHp - finalDamage);

            if (!bypassInvuln && invulnerableDuration > 0f)
            {
                _invulnTimer = invulnerableDuration;
            }

            if (knockbackForce > 0.01f && TryGetComponent<Rigidbody2D>(out var rb))
            {
                Vector2 dir = knockbackDir.sqrMagnitude > 0.001f ? knockbackDir.normalized : Vector2.right;
                rb.linearVelocity = new Vector2(dir.x * knockbackForce, Mathf.Max(rb.linearVelocity.y, knockbackForce * 0.38f));
            }

            TriggerHitFlash();
            VfxFactory.SpawnDamageText((Vector2)transform.position + Vector2.up * 0.9f, finalDamage.ToString(), Color.white, 1f);

            OnDamaged?.Invoke(finalDamage, _currentHp, maxHp);
            if (_currentHp <= 0)
            {
                OnDied?.Invoke();
            }

            return finalDamage;
        }

        public int Heal(int amount)
        {
            if (IsDead || amount <= 0) return 0;
            int before = _currentHp;
            _currentHp = Mathf.Min(maxHp, _currentHp + amount);
            int healed = _currentHp - before;
            if (healed > 0)
            {
                VfxFactory.SpawnDamageText((Vector2)transform.position + Vector2.up * 1.1f, $"+{healed}", new Color(0.45f, 1f, 0.65f), 0.95f);
                OnHealed?.Invoke(healed, _currentHp, maxHp);
            }
            return healed;
        }

        private void TriggerHitFlash()
        {
            if (!Application.isPlaying || !gameObject.activeInHierarchy || _renderer == null) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            _renderer.color = new Color(1f, 0.35f, 0.35f, 1f);
            yield return new WaitForSeconds(0.09f);
            if (_renderer != null)
            {
                _renderer.color = _baseColor;
            }
            _flashRoutine = null;
        }
    }
}

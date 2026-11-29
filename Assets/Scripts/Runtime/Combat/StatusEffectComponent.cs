using Rootbound.Visuals;
using UnityEngine;

namespace Rootbound.Combat
{
    /// <summary>
    /// Gestisce gli stati alterati sui bersagli: Veleno (DoT), Rallentamento e Radici Avvolgenti.
    /// </summary>
    public sealed class StatusEffectComponent : MonoBehaviour
    {
        private HealthComponent _health;
        private SpriteRenderer _renderer;

        private float _poisonTimer;
        private float _poisonTickAccum;
        private int _poisonTickDamage = 3;

        private float _slowTimer;
        private float _slowFactor = 1f;

        private float _rootBindTimer;

        public bool IsPoisoned => _poisonTimer > 0f;
        public bool IsSlowed => _slowTimer > 0f;
        public bool IsRootBound => _rootBindTimer > 0f;
        public float SpeedMultiplier => IsRootBound ? 0f : (IsSlowed ? _slowFactor : 1f);
        public float IncomingDamageMultiplier => IsRootBound ? 1.25f : 1f;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _renderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void BindHealth(HealthComponent health, SpriteRenderer renderer = null)
        {
            _health = health;
            if (renderer != null) _renderer = renderer;
        }

        public void ApplyPoison(float duration = 4f, int tickDamage = 3)
        {
            _poisonTimer = Mathf.Max(_poisonTimer, duration);
            _poisonTickDamage = Mathf.Max(1, tickDamage);
        }

        public void ApplySlow(float duration, float factor = 0.55f)
        {
            _slowTimer = Mathf.Max(_slowTimer, duration);
            _slowFactor = Mathf.Clamp(factor, 0.25f, 1f);
        }

        public void ApplyRootBind(float duration)
        {
            _rootBindTimer = Mathf.Max(_rootBindTimer, duration);
            if (_health != null)
            {
                _health.SetBaseColor(new Color(0.55f, 1f, 0.72f, 1f));
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;

            if (_rootBindTimer > 0f)
            {
                _rootBindTimer = Mathf.Max(0f, _rootBindTimer - dt);
                if (_rootBindTimer <= 0f && _health != null)
                {
                    _health.SetBaseColor(Color.white);
                }
            }

            if (_slowTimer > 0f)
            {
                _slowTimer = Mathf.Max(0f, _slowTimer - dt);
            }

            if (_poisonTimer > 0f)
            {
                _poisonTimer = Mathf.Max(0f, _poisonTimer - dt);
                _poisonTickAccum += dt;
                if (_poisonTickAccum >= 0.75f)
                {
                    _poisonTickAccum -= 0.75f;
                    if (_health != null && !_health.IsDead)
                    {
                        _health.ApplyDamage(_poisonTickDamage, Vector2.zero, 0f, bypassInvuln: true, bypassReduction: true);
                        VfxFactory.SpawnDustBurst((Vector2)transform.position + Vector2.up * 0.6f, new Color(0.45f, 1f, 0.28f, 0.85f), 3);
                    }
                }
            }
        }
    }
}

using System;
using Rootbound.Audio;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Player;
using Rootbound.Visuals;
using UnityEngine;

namespace Rootbound.Enemies
{
    /// <summary>
    /// Classe base per tutti i nemici e boss della Foresta Antica.
    /// Implementa IDamageableTarget, IRootTarget e IRootBindable.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(HealthComponent))]
    public abstract class EnemyBase : MonoBehaviour, IDamageableTarget, IRootTarget, IRootBindable
    {
        public static event Action<EnemyBase, Vector2, int, int> OnAnyEnemyDefeated;

        [SerializeField] protected int contactDamage = 1;
        [SerializeField] protected int coinDrop = 2;
        [SerializeField] protected int seedDrop = 1;

        protected Rigidbody2D Rb;
        protected BoxCollider2D Col;
        protected HealthComponent Health;
        protected StatusEffectComponent Status;
        protected SpriteRenderer Renderer;
        protected SpriteSheetAnimator Animator;
        protected RootboundArtLibrary Art;
        protected Transform PlayerTarget;

        protected int Facing = -1;
        private float _stunTimer;
        private bool _defeatHandled;

        public Vector2 RootPoint => (Vector2)transform.position + Vector2.up * (Col != null ? Col.size.y * 0.55f : 0.7f);
        public RootTargetKind Kind => RootTargetKind.Enemy;
        public virtual bool IsRootTargetAvailable => Health != null && !Health.IsDead && gameObject.activeInHierarchy;
        public bool IsDead => Health != null && Health.IsDead;
        public HealthComponent HealthComp => Health;

        public virtual void InitializeEnemy(RootboundArtLibrary art, Transform playerTransform, int maxHp, int coins, int seeds)
        {
            Art = art;
            PlayerTarget = playerTransform;
            coinDrop = coins;
            seedDrop = seeds;

            gameObject.layer = RootboundLayers.Enemy;
            Rb = GetComponent<Rigidbody2D>();
            Col = GetComponent<BoxCollider2D>();
            Health = GetComponent<HealthComponent>();
            Status = GetComponent<StatusEffectComponent>();
            if (Status == null) Status = gameObject.AddComponent<StatusEffectComponent>();

            Renderer = GetComponentInChildren<SpriteRenderer>();
            if (Renderer == null) Renderer = gameObject.AddComponent<SpriteRenderer>();
            Renderer.sortingLayerName = RootboundLayers.SortEntities;
            Renderer.sortingOrder = 5;

            Animator = Renderer.GetComponent<SpriteSheetAnimator>();
            if (Animator == null) Animator = Renderer.gameObject.AddComponent<SpriteSheetAnimator>();

            Rb.freezeRotation = true;
            Rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Rb.gravityScale = 3f;

            Health.Configure(maxHp, 0.08f, Renderer);
            Health.OnDied += HandleDied;
            Status.BindHealth(Health, Renderer);

            OnSetupVisuals();
        }

        protected abstract void OnSetupVisuals();
        protected abstract void TickBehavior(float dt);

        protected virtual void Update()
        {
            if (Time.timeScale <= 0f || Health == null || Health.IsDead) return;

            if (PlayerTarget == null)
            {
                var p = FindAnyObjectByType<PlayerController2D>();
                if (p != null) PlayerTarget = p.transform;
            }

            if (_stunTimer > 0f)
            {
                _stunTimer = Mathf.Max(0f, _stunTimer - Time.deltaTime);
                return;
            }

            if (Status != null && Status.IsRootBound)
            {
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                return;
            }

            TickBehavior(Time.deltaTime);
            CheckPlayerContactDamage();
        }

        public virtual void ApplyRootBind(float duration)
        {
            if (Status != null)
            {
                Status.ApplyRootBind(duration);
            }
            OnInterruptedByRoot();
        }

        protected virtual void OnInterruptedByRoot() { }

        public virtual int TakePlayerHit(int damage, Vector2 knockbackDir, float knockbackForce, bool isHeavyHit, bool fromRootOrFinisher)
        {
            if (Health == null || Health.IsDead) return 0;

            int dealt = Health.ApplyDamage(damage, knockbackDir, knockbackForce, bypassInvuln: true);
            if (dealt > 0)
            {
                _stunTimer = isHeavyHit ? 0.22f : 0.1f;
                RetroAudioManager.Play(SoundEffectId.EnemyHit);
                VfxFactory.SpawnDustBurst(RootPoint, new Color(0.95f, 0.45f, 0.78f, 0.85f), 5);
            }
            return dealt;
        }

        protected void CheckPlayerContactDamage()
        {
            if (Col == null) return;
            Collider2D hit = Physics2D.OverlapBox(Col.bounds.center, Col.bounds.size * 1.05f, 0f, 1 << RootboundLayers.Player);
            if (hit != null && hit.TryGetComponent<HealthComponent>(out var playerHealth))
            {
                Vector2 dir = ((Vector2)hit.transform.position - (Vector2)transform.position).normalized;
                int dealt = playerHealth.ApplyDamage(contactDamage, dir, 6.5f);
                if (dealt > 0)
                {
                    RetroAudioManager.Play(SoundEffectId.PlayerHurt);
                    CameraFollow2D.Instance?.Shake(0.14f, 0.14f);
                }
            }
        }

        protected void FaceDirection(int dir)
        {
            if (dir == 0) return;
            Facing = dir > 0 ? 1 : -1;
            if (Renderer != null)
            {
                Renderer.flipX = Facing < 0;
            }
        }

        protected bool HasGroundAhead(float lookDistance = 0.65f)
        {
            if (Col == null) return true;
            Vector2 origin = new Vector2(Col.bounds.center.x + Facing * lookDistance, Col.bounds.min.y + 0.1f);
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 0.8f, RootboundLayers.SolidSurfaceMask);
            return hit.collider != null;
        }

        protected bool HasWallAhead(float lookDistance = 0.4f)
        {
            if (Col == null) return false;
            Vector2 origin = Col.bounds.center;
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.right * Facing, Col.bounds.extents.x + lookDistance, RootboundLayers.GroundMask);
            return hit.collider != null;
        }

        protected virtual void HandleDied()
        {
            if (_defeatHandled) return;
            _defeatHandled = true;
            RetroAudioManager.Play(SoundEffectId.EnemyDie);
            VfxFactory.SpawnDustBurst(RootPoint, new Color(0.85f, 0.3f, 0.65f, 0.9f), 10);
            OnAnyEnemyDefeated?.Invoke(this, RootPoint, coinDrop, seedDrop);
            Destroy(gameObject, 0.04f);
        }
    }
}

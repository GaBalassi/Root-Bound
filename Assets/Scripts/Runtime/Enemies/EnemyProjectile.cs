using Rootbound.Audio;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Visuals;
using UnityEngine;

namespace Rootbound.Enemies
{
    /// <summary>
    /// Proiettile nemico (spora corrotta) con collisione su giocatore e terreno.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class EnemyProjectile : MonoBehaviour
    {
        private Vector2 _velocity;
        private int _damage;
        private float _life = 3.2f;

        public static EnemyProjectile Spawn(Vector2 pos, Vector2 velocity, int damage, Sprite sprite)
        {
            var go = new GameObject("SporeProjectile");
            go.layer = RootboundLayers.Projectile;
            go.transform.position = pos;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.25f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = RootboundLayers.SortVfx;
            sr.sortingOrder = 8;

            var proj = go.AddComponent<EnemyProjectile>();
            proj._velocity = velocity;
            proj._damage = damage;
            return proj;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += (Vector3)(_velocity * dt);
            transform.Rotate(0f, 0f, 220f * dt);

            Collider2D playerHit = Physics2D.OverlapCircle(transform.position, 0.28f, 1 << RootboundLayers.Player);
            if (playerHit != null && playerHit.TryGetComponent<HealthComponent>(out var health))
            {
                int dealt = health.ApplyDamage(_damage, _velocity.normalized, 4.5f);
                if (dealt > 0)
                {
                    RetroAudioManager.Play(SoundEffectId.PlayerHurt);
                    CameraFollow2D.Instance?.Shake(0.12f, 0.12f);
                    Destroy(gameObject);
                    return;
                }
            }

            Collider2D groundHit = Physics2D.OverlapCircle(transform.position, 0.18f, RootboundLayers.GroundMask);
            if (groundHit != null)
            {
                VfxFactory.SpawnDustBurst(transform.position, new Color(0.85f, 0.3f, 0.72f, 0.8f), 4);
                Destroy(gameObject);
            }
        }
    }
}

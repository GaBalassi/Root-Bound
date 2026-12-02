using Rootbound.Core;
using UnityEngine;

namespace Rootbound.Enemies
{
    /// <summary>
    /// Pianta Carnivora stanziale: carica e spara spore corrotte verso il giocatore.
    /// </summary>
    public sealed class CarnivorousPlantEnemy : EnemyBase
    {
        private float _attackCooldown = 1.6f;
        private float _telegraphTimer;
        private bool _preparingShot;

        protected override void OnSetupVisuals()
        {
            Col.size = new Vector2(1.05f, 1.35f);
            Col.offset = new Vector2(0f, 0.68f);
            Rb.bodyType = RigidbodyType2D.Kinematic;
            if (Art != null && Art.plantFrames != null)
            {
                Animator.PlayLoop(Art.plantFrames, 5f);
            }
        }

        protected override void OnInterruptedByRoot()
        {
            _preparingShot = false;
            _telegraphTimer = 0f;
            _attackCooldown = 1.4f;
            if (Art != null && Art.plantFrames != null) Animator.PlayLoop(Art.plantFrames, 5f);
        }

        protected override void TickBehavior(float dt)
        {
            if (PlayerTarget == null) return;

            float dx = PlayerTarget.position.x - transform.position.x;
            FaceDirection(dx >= 0f ? 1 : -1);

            if (_preparingShot)
            {
                _telegraphTimer -= dt;
                if (_telegraphTimer <= 0f)
                {
                    _preparingShot = false;
                    _attackCooldown = 2.15f;
                    FireSpore();
                    if (Art != null && Art.plantFrames != null) Animator.PlayLoop(Art.plantFrames, 5f);
                }
                return;
            }

            _attackCooldown -= dt;
            if (_attackCooldown <= 0f && Vector2.Distance(transform.position, PlayerTarget.position) <= 10.5f)
            {
                _preparingShot = true;
                _telegraphTimer = 0.55f;
                if (Art != null && Art.plantSpit != null) Animator.PlaySingle(Art.plantSpit);
            }
        }

        private void FireSpore()
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(Facing * 0.45f, 1.05f);
            Vector2 targetPos = (Vector2)PlayerTarget.position + Vector2.up * 0.65f;
            Vector2 dir = (targetPos - origin).normalized;
            EnemyProjectile.Spawn(origin, dir * 6.8f, 1, Art != null ? Art.projectileSpore : null);
        }
    }
}

using UnityEngine;

namespace Rootbound.Enemies
{
    /// <summary>
    /// Rospo della Palude: alterna balzi aggressivi e sputi di spore tossiche dopo un chiaro telegraph.
    /// </summary>
    public sealed class SwampToadEnemy : EnemyBase
    {
        private float _actionCooldown = 1.1f;
        private float _telegraphTimer;
        private bool _preparingAction;
        private bool _pendingSpit;

        protected override void OnSetupVisuals()
        {
            Col.size = new Vector2(1.25f, 0.9f);
            Col.offset = new Vector2(0f, 0.45f);
            if (Art != null && Art.toadFrames != null)
            {
                Animator.PlayLoop(Art.toadFrames, 6f);
            }
        }

        protected override void OnInterruptedByRoot()
        {
            _preparingAction = false;
            _telegraphTimer = 0f;
            _actionCooldown = 0.9f;
            if (Art != null && Art.toadFrames != null) Animator.PlayLoop(Art.toadFrames, 6f);
        }

        protected override void TickBehavior(float dt)
        {
            float speedMult = (Status != null ? Status.SpeedMultiplier : 1f);

            if (_preparingAction)
            {
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                _telegraphTimer -= dt;
                if (_telegraphTimer <= 0f)
                {
                    _preparingAction = false;
                    _actionCooldown = 1.55f;
                    if (_pendingSpit)
                    {
                        FireToxinPair();
                    }
                    else
                    {
                        Rb.linearVelocity = new Vector2(Facing * 7.6f * speedMult, 10.2f);
                    }
                    if (Art != null && Art.toadFrames != null) Animator.PlayLoop(Art.toadFrames, 8f);
                }
                return;
            }

            _actionCooldown -= dt * speedMult;
            float distToPlayer = PlayerTarget != null ? Vector2.Distance(transform.position, PlayerTarget.position) : 99f;

            if (distToPlayer <= 10.2f && _actionCooldown <= 0f && Mathf.Abs(Rb.linearVelocity.y) < 0.25f)
            {
                FaceDirection(PlayerTarget.position.x >= transform.position.x ? 1 : -1);
                _preparingAction = true;
                _pendingSpit = distToPlayer > 5.4f;
                _telegraphTimer = 0.38f;
                if (Art != null && Art.toadTelegraph != null) Animator.PlaySingle(Art.toadTelegraph);
                return;
            }

            if (Mathf.Abs(Rb.linearVelocity.y) < 0.25f)
            {
                if (!HasGroundAhead(0.65f) || HasWallAhead(0.35f))
                {
                    FaceDirection(-Facing);
                }
                Rb.linearVelocity = new Vector2(Facing * 1.75f * speedMult, Rb.linearVelocity.y);
            }
        }

        private void FireToxinPair()
        {
            if (PlayerTarget == null) return;
            Vector2 origin = (Vector2)transform.position + new Vector2(Facing * 0.45f, 0.72f);
            Vector2 baseDir = ((Vector2)PlayerTarget.position + Vector2.up * 0.65f - origin).normalized;
            Vector2 loftDir = Quaternion.Euler(0f, 0f, Facing * 18f) * baseDir;
            Sprite sp = Art != null ? Art.projectileSpore : null;
            EnemyProjectile.Spawn(origin, baseDir * 6.8f, 1, sp);
            EnemyProjectile.Spawn(origin, loftDir * 6.0f, 1, sp);
        }
    }
}

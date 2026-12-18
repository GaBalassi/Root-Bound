using UnityEngine;

namespace Rootbound.Enemies
{
    /// <summary>
    /// Falena della Piaga: nemico volante che pattuglia sopra il giocatore lasciando cadere spore tossiche.
    /// </summary>
    public sealed class BlightMothEnemy : EnemyBase
    {
        private Vector2 _homePos;
        private bool _homeInitialized;
        private float _bobTime;
        private float _dropCooldown = 1.4f;

        protected override void OnSetupVisuals()
        {
            Col.size = new Vector2(1.05f, 0.85f);
            Col.offset = new Vector2(0f, 0.45f);
            Rb.gravityScale = 0f;
            _homePos = transform.position;
            _homeInitialized = true;
            _bobTime = Random.Range(0f, Mathf.PI * 2f);

            if (Art != null && Art.mothFrames != null)
            {
                Animator.PlayLoop(Art.mothFrames, 10f);
            }
        }

        protected override void OnInterruptedByRoot()
        {
            _dropCooldown = 1.6f;
            Rb.linearVelocity = Vector2.zero;
        }

        protected override void TickBehavior(float dt)
        {
            if (!_homeInitialized)
            {
                _homePos = transform.position;
                _homeInitialized = true;
            }

            float speedMult = (Status != null ? Status.SpeedMultiplier : 1f);
            _bobTime += dt * 3.4f;
            _dropCooldown -= dt * speedMult;

            float targetX = PlayerTarget != null && Vector2.Distance(transform.position, PlayerTarget.position) < 11.5f
                ? Mathf.Clamp(PlayerTarget.position.x, _homePos.x - 6.5f, _homePos.x + 6.5f)
                : _homePos.x + Mathf.Sin(_bobTime * 0.45f) * 3.2f;

            float targetY = _homePos.y + Mathf.Sin(_bobTime) * 0.55f;
            if (PlayerTarget != null && Vector2.Distance(transform.position, PlayerTarget.position) < 9.5f)
            {
                float desiredY = Mathf.Max(_homePos.y - 1.2f, PlayerTarget.position.y + 3.2f) + Mathf.Sin(_bobTime) * 0.45f;
                targetY = Mathf.Clamp(desiredY, 3.2f, 11.5f);
            }

            Vector2 toTarget = new Vector2(targetX - transform.position.x, targetY - transform.position.y);
            if (Mathf.Abs(toTarget.x) > 0.2f)
            {
                FaceDirection(toTarget.x > 0f ? 1 : -1);
            }

            Vector2 desiredVel = new Vector2(
                Mathf.Clamp(toTarget.x * 2.2f, -3.8f, 3.8f),
                Mathf.Clamp(toTarget.y * 2.8f, -3.0f, 3.0f)) * speedMult;
            Rb.linearVelocity = desiredVel;

            if (PlayerTarget != null && _dropCooldown <= 0f)
            {
                float dx = Mathf.Abs(PlayerTarget.position.x - transform.position.x);
                if (dx < 5.5f && Vector2.Distance(transform.position, PlayerTarget.position) < 9.5f)
                {
                    _dropCooldown = 2.0f;
                    Vector2 origin = (Vector2)transform.position + Vector2.down * 0.25f;
                    Vector2 dir = ((Vector2)PlayerTarget.position + Vector2.up * 0.5f - origin).normalized;
                    EnemyProjectile.Spawn(origin, dir * 5.6f, 1, Art != null ? Art.projectileSpore : null);
                }
            }
        }
    }
}

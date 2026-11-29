using UnityEngine;

namespace Rootbound.Enemies
{
    /// <summary>
    /// Slime di Muschio: pattuglia la Foresta Antica e balza verso il giocatore dopo un chiaro telegraph.
    /// </summary>
    public sealed class MossSlimeEnemy : EnemyBase
    {
        private float _hopCooldown = 1.1f;
        private float _telegraphTimer;
        private bool _preparingHop;

        protected override void OnSetupVisuals()
        {
            Col.size = new Vector2(1.05f, 0.8f);
            Col.offset = new Vector2(0f, 0.4f);
            if (Art != null && Art.slimeFrames != null)
            {
                Animator.PlayLoop(Art.slimeFrames, 6f);
            }
        }

        protected override void OnInterruptedByRoot()
        {
            _preparingHop = false;
            _telegraphTimer = 0f;
            _hopCooldown = 0.9f;
        }

        protected override void TickBehavior(float dt)
        {
            float speedMult = Status != null ? Status.SpeedMultiplier : 1f;

            if (_preparingHop)
            {
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                _telegraphTimer -= dt;
                if (_telegraphTimer <= 0f)
                {
                    _preparingHop = false;
                    _hopCooldown = 1.45f;
                    Rb.linearVelocity = new Vector2(Facing * 6.2f * speedMult, 8.6f);
                    if (Art != null && Art.slimeFrames != null) Animator.PlayLoop(Art.slimeFrames, 9f);
                }
                return;
            }

            _hopCooldown -= dt * speedMult;
            float distToPlayer = PlayerTarget != null ? Vector2.Distance(transform.position, PlayerTarget.position) : 99f;

            if (distToPlayer < 7.5f && _hopCooldown <= 0f && Mathf.Abs(Rb.linearVelocity.y) < 0.25f)
            {
                FaceDirection(PlayerTarget.position.x >= transform.position.x ? 1 : -1);
                _preparingHop = true;
                _telegraphTimer = 0.34f;
                if (Art != null && Art.slimeTelegraph != null) Animator.PlaySingle(Art.slimeTelegraph);
                return;
            }

            if (Mathf.Abs(Rb.linearVelocity.y) < 0.25f)
            {
                if (!HasGroundAhead(0.6f) || HasWallAhead(0.35f))
                {
                    FaceDirection(-Facing);
                }
                Rb.linearVelocity = new Vector2(Facing * 1.9f * speedMult, Rb.linearVelocity.y);
            }
        }
    }
}

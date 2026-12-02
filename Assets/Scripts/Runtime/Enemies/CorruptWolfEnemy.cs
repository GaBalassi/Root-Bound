using UnityEngine;

namespace Rootbound.Enemies
{
    /// <summary>
    /// Lupo Corrotto: pattuglia veloce, poi si accovaccia e scatta in carica orizzontale.
    /// </summary>
    public sealed class CorruptWolfEnemy : EnemyBase
    {
        private enum WolfState { Patrol, Telegraph, Lunge, Recover }

        private WolfState _state = WolfState.Patrol;
        private float _stateTimer;
        private float _lungeCooldown;

        protected override void OnSetupVisuals()
        {
            Col.size = new Vector2(1.45f, 1.0f);
            Col.offset = new Vector2(0f, 0.5f);
            if (Art != null && Art.wolfFrames != null)
            {
                Animator.PlayLoop(Art.wolfFrames, 8f);
            }
        }

        protected override void OnInterruptedByRoot()
        {
            _state = WolfState.Patrol;
            _lungeCooldown = 1.0f;
            if (Art != null && Art.wolfFrames != null) Animator.PlayLoop(Art.wolfFrames, 8f);
        }

        protected override void TickBehavior(float dt)
        {
            float speedMult = Status != null ? Status.SpeedMultiplier : 1f;
            _lungeCooldown = Mathf.Max(0f, _lungeCooldown - dt);

            switch (_state)
            {
                case WolfState.Patrol:
                    if (!HasGroundAhead(0.75f) || HasWallAhead(0.45f))
                    {
                        FaceDirection(-Facing);
                    }
                    Rb.linearVelocity = new Vector2(Facing * 3.6f * speedMult, Rb.linearVelocity.y);

                    if (PlayerTarget != null && _lungeCooldown <= 0f)
                    {
                        float dx = PlayerTarget.position.x - transform.position.x;
                        float dy = Mathf.Abs(PlayerTarget.position.y - transform.position.y);
                        if (Mathf.Abs(dx) < 8.5f && dy < 2.2f)
                        {
                            FaceDirection(dx >= 0f ? 1 : -1);
                            _state = WolfState.Telegraph;
                            _stateTimer = 0.4f;
                            if (Art != null && Art.wolfTelegraph != null) Animator.PlaySingle(Art.wolfTelegraph);
                        }
                    }
                    break;

                case WolfState.Telegraph:
                    Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                    {
                        _state = WolfState.Lunge;
                        _stateTimer = 0.34f;
                        if (Art != null && Art.wolfFrames != null) Animator.PlayLoop(Art.wolfFrames, 14f);
                    }
                    break;

                case WolfState.Lunge:
                    if (!HasGroundAhead(0.6f) || HasWallAhead(0.3f))
                    {
                        _state = WolfState.Recover;
                        _stateTimer = 0.45f;
                        Rb.linearVelocity = Vector2.zero;
                        break;
                    }
                    Rb.linearVelocity = new Vector2(Facing * 11.2f * speedMult, Rb.linearVelocity.y);
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                    {
                        _state = WolfState.Recover;
                        _stateTimer = 0.55f;
                    }
                    break;

                case WolfState.Recover:
                    Rb.linearVelocity = new Vector2(Mathf.MoveTowards(Rb.linearVelocity.x, 0f, 35f * dt), Rb.linearVelocity.y);
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                    {
                        _state = WolfState.Patrol;
                        _lungeCooldown = 1.25f;
                        if (Art != null && Art.wolfFrames != null) Animator.PlayLoop(Art.wolfFrames, 8f);
                    }
                    break;
            }
        }
    }
}

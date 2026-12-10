using Rootbound.Audio;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Visuals;
using UnityEngine;

namespace Rootbound.World
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class HazardSpikes : MonoBehaviour
    {
        public void Initialize(Vector2 size)
        {
            gameObject.layer = RootboundLayers.Hazard;
            var trigger = GetComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = size;
            trigger.offset = new Vector2(0f, size.y * 0.5f);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (Time.timeScale <= 0f || other.gameObject.layer != RootboundLayers.Player) return;
            if (!other.TryGetComponent<HealthComponent>(out var health)) return;

            float direction = other.bounds.center.x < transform.position.x ? -1f : 1f;
            int dealt = health.ApplyDamage(1, new Vector2(direction, 1.5f), 8.5f);
            if (dealt > 0)
            {
                RetroAudioManager.Play(SoundEffectId.PlayerHurt);
                CameraFollow2D.Instance?.Shake(0.14f, 0.14f);
            }
        }
    }
}

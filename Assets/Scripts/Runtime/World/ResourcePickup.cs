using System;
using Rootbound.Audio;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Player;
using Rootbound.Visuals;
using UnityEngine;

namespace Rootbound.World
{
    public enum PickupKind
    {
        Coin,
        Seed
    }

    /// <summary>
    /// Risorsa collezionabile (Moneta o Seme Magico) attratta dal giocatore vicino.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class ResourcePickup : MonoBehaviour
    {
        private PickupKind _kind;
        private int _amount;
        private Action<PickupKind, int> _onCollected;
        private Transform _player;
        private float _magnetDelay = 0.25f;
        private float _bobPhase;
        private bool _collected;

        public PickupKind Kind => _kind;
        public int Amount => _amount;

        public static ResourcePickup Spawn(Vector2 pos, PickupKind kind, int amount, RootboundArtLibrary art, Action<PickupKind, int> onCollected)
        {
            if (amount <= 0) return null;
            var go = new GameObject(kind == PickupKind.Seed ? "PickupSeed" : "PickupCoin");
            go.layer = RootboundLayers.Interactable;
            go.transform.position = pos + new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(0.2f, 0.7f));

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.55f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = art != null ? (kind == PickupKind.Seed ? art.seedIcon : art.coinIcon) : null;
            sr.sortingLayerName = RootboundLayers.SortProps;
            sr.sortingOrder = 10;

            var p = go.AddComponent<ResourcePickup>();
            p._kind = kind;
            p._amount = amount;
            p._onCollected = onCollected;
            p._bobPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            return p;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (_magnetDelay > 0f)
            {
                _magnetDelay -= Time.deltaTime;
                return;
            }

            if (_player == null)
            {
                var pc = FindAnyObjectByType<PlayerController2D>();
                if (pc != null) _player = pc.transform;
            }

            if (_player != null)
            {
                if (_player.TryGetComponent<HealthComponent>(out var health) && health.IsDead) return;
                Vector3 target = _player.position + Vector3.up * 0.6f;
                float dist = Vector3.Distance(transform.position, target);
                if (dist < 4.5f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, target, 10.5f * Time.deltaTime);
                }
                else
                {
                    transform.position += Vector3.up * (Mathf.Sin(Time.time * 4f + _bobPhase) * 0.22f * Time.deltaTime);
                }

                if (dist < 0.7f)
                {
                    Collect();
                }
            }
        }

        private void Collect()
        {
            if (_collected) return;
            _collected = true;
            gameObject.SetActive(false);
            RetroAudioManager.Play(SoundEffectId.Pickup);
            string seedLabel = _amount == 1 ? "Seme" : "Semi";
            string label = _kind == PickupKind.Seed ? $"+{_amount} {seedLabel}" : $"+{_amount}";
            Color col = _kind == PickupKind.Seed ? new Color(0.45f, 1f, 0.72f) : new Color(1f, 0.88f, 0.35f);
            VfxFactory.SpawnDamageText(transform.position, label, col, 0.9f);
            _onCollected?.Invoke(_kind, _amount);
            Destroy(gameObject);
        }
    }
}

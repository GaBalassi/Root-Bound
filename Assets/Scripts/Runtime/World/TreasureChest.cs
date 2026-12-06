using System;
using Rootbound.Audio;
using Rootbound.Core;
using Rootbound.Visuals;
using UnityEngine;

namespace Rootbound.World
{
    /// <summary>
    /// Forziere apribile una sola volta, con aspetto chiuso/aperto e ricompensa collezionabile.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class TreasureChest : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private RootboundArtLibrary _art;
        private bool _opened;
        private Action<TreasureChest> _onOpened;

        public bool IsOpened => _opened;
        public bool GrantsRelic { get; private set; }

        public void Initialize(RootboundArtLibrary art, bool grantsRelic, Action<TreasureChest> onOpened)
        {
            _art = art;
            GrantsRelic = grantsRelic;
            _onOpened = onOpened;
            gameObject.layer = RootboundLayers.Interactable;

            var col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.4f, 1.2f);
            col.offset = new Vector2(0f, 0.6f);

            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = art != null ? art.chestClosed : null;
            _sr.sortingLayerName = RootboundLayers.SortProps;
            _sr.sortingOrder = 4;
        }

        public bool TryOpen()
        {
            if (_opened || !gameObject.activeInHierarchy) return false;
            _opened = true;
            if (_sr != null && _art != null)
            {
                _sr.sprite = _art.chestOpen;
            }
            VfxFactory.SpawnLeafBurst((Vector2)transform.position + Vector2.up * 0.6f, 8);
            RetroAudioManager.Play(SoundEffectId.Relic);
            _onOpened?.Invoke(this);
            return true;
        }
    }

}

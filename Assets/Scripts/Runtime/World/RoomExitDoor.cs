using System;
using Rootbound.Core;
using UnityEngine;

namespace Rootbound.World
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class RoomExitDoor : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private RoomExitSpec _spec;
        private Action<RoomExitSpec> _onEnter;
        private bool _unlocked;
        private TextMesh _labelMesh;

        public bool IsUnlocked => _unlocked;
        public RoomExitSpec Spec => _spec;

        public void Initialize(RootboundArtLibrary art, RoomExitSpec spec, Action<RoomExitSpec> onEnter)
        {
            _spec = spec;
            _onEnter = onEnter;
            gameObject.layer = RootboundLayers.Interactable;

            var col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.8f, 2.5f);
            col.offset = new Vector2(0f, 1.25f);

            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            if (art != null)
            {
                _sr.sprite = spec.TargetType switch
                {
                    RoomType.Boss => art.doorBoss,
                    RoomType.Merchant => art.doorMerchant,
                    RoomType.EliteCombat => art.doorHard,
                    RoomType.SecretRoots => art.doorHard,
                    _ => art.doorEasy
                };
            }
            _sr.sortingLayerName = RootboundLayers.SortProps;
            _sr.sortingOrder = 3;

            var labelGo = new GameObject("DoorLabel");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 2.95f, 0f);
            labelGo.transform.localScale = Vector3.one * 0.055f;
            _labelMesh = labelGo.AddComponent<TextMesh>();
            _labelMesh.text = spec.Label;
            _labelMesh.fontSize = 36;
            _labelMesh.alignment = TextAlignment.Center;
            _labelMesh.anchor = TextAnchor.MiddleCenter;
            _labelMesh.color = new Color(0.95f, 0.95f, 0.8f, 0.95f);
            var mr = labelGo.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingLayerName = RootboundLayers.SortVfx;
                mr.sortingOrder = 15;
            }

            SetUnlocked(false);
        }

        public void SetUnlocked(bool unlocked)
        {
            _unlocked = unlocked;
            if (_sr != null)
            {
                _sr.color = unlocked ? Color.white : new Color(0.45f, 0.45f, 0.52f, 0.8f);
            }
            if (_labelMesh != null)
            {
                string name = _spec.TargetType switch
                {
                    RoomType.Parkour => "Chiome",
                    RoomType.EliteCombat => "Tana Corrotta",
                    RoomType.Merchant => "Mercante",
                    RoomType.SecretRoots => "Fossa delle Spine",
                    RoomType.PreBoss => "Bosco Profondo",
                    _ => "Guardiano"
                };
                _labelMesh.text = unlocked ? $"[E] {name}" : $"{name}\nChiusa";
                _labelMesh.color = unlocked ? new Color(0.55f, 1f, 0.72f, 1f) : new Color(0.7f, 0.65f, 0.68f, 0.75f);
            }
        }

        public void EnterDoor()
        {
            if (!_unlocked || !isActiveAndEnabled) return;
            _onEnter?.Invoke(_spec);
        }
    }

}

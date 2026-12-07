using System;
using Rootbound.Core;
using UnityEngine;

namespace Rootbound.World
{
    /// <summary>
    /// Stazione interattiva con prompt contestuale (NPC, Altare, Rastrelliera, Portale, Mercante).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class InteractableStation : MonoBehaviour
    {
        private Action _onInteract;
        public string Title { get; private set; }
        public string PromptText { get; private set; }

        public void Initialize(string title, string promptText, Action onInteract)
        {
            Title = title;
            PromptText = promptText;
            _onInteract = onInteract;
            gameObject.layer = RootboundLayers.Interactable;

            var col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.2f, 2.4f);
            col.offset = new Vector2(0f, 1.1f);
        }

        public void Interact()
        {
            _onInteract?.Invoke();
        }
    }

}

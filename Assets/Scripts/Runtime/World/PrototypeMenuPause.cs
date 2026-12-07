using System.Collections;
using Rootbound.Combat;
using Rootbound.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Rootbound.World
{
    public sealed class PrototypeMenuPause : MonoBehaviour
    {
        [SerializeField] private PlayerController2D player;
        private Object _owner;
        private bool _paused;
        private Coroutine _unlockRoutine;
        private int _closedFrame = -1;

        private bool PlayerAlive => player != null && player.TryGetComponent<HealthComponent>(out var health) && !health.IsDead;
        public bool BlocksGameplayInput => _paused || Time.frameCount == _closedFrame;
        public void Configure(PlayerController2D controller) => player = controller;
        public bool IsOwnedBy(Object owner) => _paused && _owner == owner;

        public bool TryOpen(Object owner)
        {
            if (owner == null || _paused || !PlayerAlive || player.IsControlLocked) return false;
            StopDeferredUnlock();
            player.GetComponent<PlayerCombat>().ResetCombatState();
            _owner = owner;
            _paused = true;
            player.SetControlLocked(true);
            Time.timeScale = 0f;
            return true;
        }

        public bool Transfer(Object currentOwner, Object nextOwner)
        {
            if (!IsOwnedBy(currentOwner) || nextOwner == null) return false;
            _owner = nextOwner;
            return true;
        }

        public void Close(Object owner, bool deferUnlock)
        {
            if (!IsOwnedBy(owner)) return;
            _owner = null;
            _paused = false;
            _closedFrame = Time.frameCount;
            Time.timeScale = 1f;
            EventSystem.current?.SetSelectedGameObject(null);
            StopDeferredUnlock();
            if (!PlayerAlive) return;
            if (deferUnlock)
            {
                player.SetControlLocked(true);
                _unlockRoutine = StartCoroutine(UnlockAfterInputFrame());
            }
            else player.SetControlLocked(false);
        }

        private IEnumerator UnlockAfterInputFrame()
        {
            yield return null;
            if (!_paused && PlayerAlive)
                player.SetControlLocked(false);
            _unlockRoutine = null;
        }

        private void StopDeferredUnlock()
        {
            if (_unlockRoutine == null) return;
            StopCoroutine(_unlockRoutine);
            _unlockRoutine = null;
        }

        private void OnDisable()
        {
            StopDeferredUnlock();
            if (!_paused) return;
            _paused = false;
            _owner = null;
            Time.timeScale = 1f;
            if (PlayerAlive) player.SetControlLocked(false);
        }
    }
}

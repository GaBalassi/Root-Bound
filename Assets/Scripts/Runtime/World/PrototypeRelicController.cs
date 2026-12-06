using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Rootbound.Audio;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Player;
using Rootbound.Roguelite;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Rootbound.World
{
    public sealed class PrototypeRelicController : MonoBehaviour
    {
        [SerializeField] private RootboundArtLibrary artLibrary;
        [SerializeField] private PlayerController2D player;
        [SerializeField] private GameObject draftPanel;
        [SerializeField] private Text relicStatus;
        [SerializeField] private Text[] choiceLabels;
        [SerializeField] private Image[] choiceIcons;
        [SerializeField] private Button[] choiceButtons;
        private readonly RelicInventory _inventory = new RelicInventory();
        private List<RelicDefinition> _choices = new List<RelicDefinition>();
        private HealthComponent _health;
        private PlayerCombat _combat;
        private Coroutine _unlockRoutine;
        private int _closedFrame = -1;

        public RelicInventory Inventory => _inventory;
        public IReadOnlyList<RelicDefinition> Choices => _choices;
        public bool IsOpen => _choices.Count > 0;
        public bool BlocksGameplayInput => IsOpen || Time.frameCount == _closedFrame;

        public void Configure(RootboundArtLibrary art, PlayerController2D controller, GameObject panel,
            Text status, Text[] labels, Image[] icons, Button[] buttons)
        {
            artLibrary = art;
            player = controller;
            draftPanel = panel;
            relicStatus = status;
            choiceLabels = labels;
            choiceIcons = icons;
            choiceButtons = buttons;
        }

        private void Start()
        {
            EnsureComponents();
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                int index = i;
                choiceButtons[i].onClick.AddListener(() => SelectChoice(index));
            }
            UpdateStatus();
        }

        private void EnsureComponents()
        {
            if (_health == null) _health = player.GetComponent<HealthComponent>();
            if (_combat == null) _combat = player.GetComponent<PlayerCombat>();
        }

        private void Update()
        {
            if (!IsOpen || Keyboard.current == null) return;
            var keyboard = Keyboard.current;
            if (keyboard.digit1Key.wasPressedThisFrame) SelectChoice(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) SelectChoice(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) SelectChoice(2);
        }

        public bool OpenDraft()
        {
            EnsureComponents();
            if (IsOpen || _health.IsDead || player.IsControlLocked) return false;
            _choices = _inventory.DrawChoices(3, null);
            if (_choices.Count == 0) return false;
            _combat.ResetCombatState();
            player.SetControlLocked(true);
            Time.timeScale = 0f;
            for (int i = 0; i < _choices.Count; i++)
            {
                var choice = _choices[i];
                choiceLabels[i].text = "<b>" + choice.DisplayName + "</b>\n\n" + choice.Description;
                choiceIcons[i].sprite = artLibrary.GetRelicIcon(choice.Type);
            }
            draftPanel.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(choiceButtons[0].gameObject);
            return true;
        }

        public bool SelectChoice(int index)
        {
            if (!IsOpen || index < 0 || index >= _choices.Count) return false;
            AddRelic(_choices[index].Type);
            RetroAudioManager.Play(SoundEffectId.Relic);
            CloseDraft(true);
            return true;
        }

        public void AddRelic(RelicType type)
        {
            EnsureComponents();
            _inventory.Add(type);
            ApplyStats(type == RelicType.CuoreDiQuercia);
            UpdateStatus();
        }

        private void ApplyStats(bool healDifference)
        {
            var modifiers = _inventory.ComputeModifiers();
            player.SetModifiers(modifiers);
            _health.SetDamageReduction(modifiers.incomingDamageReduction);
            _health.SetMaxHp(10 + modifiers.bonusMaxHp, healDifference);
        }

        public void ResetRelics()
        {
            EnsureComponents();
            StopDeferredUnlock();
            if (IsOpen) CloseDraft(false);
            _inventory.Clear();
            ApplyStats(false);
            UpdateStatus();
        }

        private void CloseDraft(bool deferUnlock)
        {
            StopDeferredUnlock();
            _choices.Clear();
            _closedFrame = Time.frameCount;
            Time.timeScale = 1f;
            EventSystem.current?.SetSelectedGameObject(null);
            if (draftPanel != null) draftPanel.SetActive(false);
            if (player == null || _health == null || _health.IsDead) return;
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
            if (!IsOpen && _health != null && !_health.IsDead) player.SetControlLocked(false);
            _unlockRoutine = null;
        }

        private void StopDeferredUnlock()
        {
            if (_unlockRoutine == null) return;
            StopCoroutine(_unlockRoutine);
            _unlockRoutine = null;
        }

        private void UpdateStatus()
        {
            if (relicStatus == null) return;
            relicStatus.text = "Reliquie: " + (_inventory.Owned.Count == 0 ? "nessuna" :
                string.Join(" · ", _inventory.Owned.Select(t => RelicCatalog.Get(t).DisplayName)));
        }

        private void OnDisable()
        {
            StopDeferredUnlock();
            if (IsOpen) CloseDraft(false);
        }
    }
}

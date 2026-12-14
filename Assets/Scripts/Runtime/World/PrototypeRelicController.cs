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
        private PrototypeMenuPause _pause;
        private int _openedFrame = -1;

        public RelicInventory Inventory => _inventory;
        public IReadOnlyList<RelicDefinition> Choices => _choices;
        public bool IsOpen => _choices.Count > 0;
        public bool BlocksGameplayInput => GetComponent<PrototypeMenuPause>().BlocksGameplayInput;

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
            if (_pause == null) _pause = GetComponent<PrototypeMenuPause>();
        }

        private void Update()
        {
            if (!IsOpen || Time.frameCount == _openedFrame || Keyboard.current == null) return;
            var keyboard = Keyboard.current;
            if (keyboard.digit1Key.wasPressedThisFrame) SelectChoice(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) SelectChoice(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) SelectChoice(2);
        }

        public bool OpenDraft()
        {
            EnsureComponents();
            if (IsOpen || !_pause.TryOpen(this)) return false;
            ShowDraft();
            return true;
        }

        public bool OpenPurchasedDraft(PrototypeMerchantController merchant)
        {
            EnsureComponents();
            if (IsOpen || !_pause.Transfer(merchant, this)) return false;
            ShowDraft();
            return true;
        }

        private void ShowDraft()
        {
            _choices = _inventory.DrawChoices(3, null);
            _openedFrame = Time.frameCount;
            for (int i = 0; i < _choices.Count; i++)
            {
                var choice = _choices[i];
                choiceLabels[i].text = "<b>" + choice.DisplayName + "</b>\n\n" + choice.Description;
                choiceIcons[i].sprite = artLibrary.GetRelicIcon(choice.Type);
            }
            draftPanel.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(choiceButtons[0].gameObject);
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
            var modifiers = _inventory.ComputeModifiers(GetComponent<ForestRunController>() != null ? MetaProgressionService.GetOrLoad() : null);
            player.SetModifiers(modifiers);
            _health.SetDamageReduction(modifiers.incomingDamageReduction);
            _health.SetMaxHp(10 + modifiers.bonusMaxHp, healDifference);
        }

        public void ResetRelics()
        {
            EnsureComponents();
            if (IsOpen) CloseDraft(false);
            _inventory.Clear();
            ApplyStats(false);
            UpdateStatus();
        }

        private void CloseDraft(bool deferUnlock)
        {
            _choices.Clear();
            if (draftPanel != null) draftPanel.SetActive(false);
            if (_pause != null) _pause.Close(this, deferUnlock);
        }

        private void UpdateStatus()
        {
            if (relicStatus == null) return;
            relicStatus.text = "Reliquie: " + (_inventory.Owned.Count == 0 ? "nessuna" :
                string.Join(" · ", _inventory.Owned.Select(t => RelicCatalog.Get(t).DisplayName)));
        }

        private void OnDisable()
        {
            if (IsOpen) CloseDraft(false);
        }
    }
}

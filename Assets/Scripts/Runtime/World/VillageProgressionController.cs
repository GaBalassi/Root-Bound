using System.Linq;
using Rootbound.Player;
using Rootbound.Roguelite;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Rootbound.World
{
    [DefaultExecutionOrder(30)]
    public sealed class VillageProgressionController : MonoBehaviour
    {
        [SerializeField] private InteractableStation altar;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text balance;
        [SerializeField] private Text feedback;
        [SerializeField] private Text summary;
        [SerializeField] private Text[] labels;
        [SerializeField] private Button[] buttons;
        private PrototypeMenuPause _pause;
        public bool IsOpen => panel != null && panel.activeSelf;
        public InteractableStation Altar => altar;

        public void Configure(InteractableStation station, GameObject menu, Text balanceText, Text feedbackText,
            Text summaryText, Text[] buttonLabels, Button[] menuButtons)
        {
            altar = station;
            panel = menu;
            balance = balanceText;
            feedback = feedbackText;
            summary = summaryText;
            labels = buttonLabels;
            buttons = menuButtons;
        }

        private void Start()
        {
            _pause = GetComponent<PrototypeMenuPause>();
            altar.Initialize("Altare dei Semi", "[E / D-pad su] Potenziamenti permanenti", Open);
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i].onClick.AddListener(() =>
                {
                    if (index == 4) Close(true);
                    else TryBuy((MetaUpgradeType)index);
                });
            }
            panel.SetActive(false);
            UpdateSummary();
        }

        private void Update()
        {
            UpdateSummary();
            if (!IsOpen) return;
            var keyboard = Keyboard.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame))
            {
                Close(true);
                return;
            }
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) TryBuy(MetaUpgradeType.Vitality);
            else if (keyboard.digit2Key.wasPressedThisFrame) TryBuy(MetaUpgradeType.Strength);
            else if (keyboard.digit3Key.wasPressedThisFrame) TryBuy(MetaUpgradeType.Agility);
            else if (keyboard.digit4Key.wasPressedThisFrame) TryBuy(MetaUpgradeType.Harvest);
            else if (keyboard.digit5Key.wasPressedThisFrame) Close(true);
        }

        private void Open()
        {
            if (!_pause.TryOpen(this)) return;
            feedback.text = "I potenziamenti restano attivi nelle prossime spedizioni.";
            panel.SetActive(true);
            UpdateMenu();
            EventSystem.current.SetSelectedGameObject(buttons.First(b => b.interactable).gameObject);
        }

        public bool TryBuy(MetaUpgradeType type)
        {
            if (!IsOpen || !_pause.IsOwnedBy(this)) return false;
            if (!MetaProgressionService.TryBuyUpgrade(type))
            {
                feedback.text = MetaProgressionService.GetUpgradeLevel(type) >= MetaProgressionService.GetUpgradeMaxLevel(type)
                    ? "Potenziamento già al massimo." : "Non hai abbastanza Semi Magici.";
                return false;
            }
            GetComponent<VillageController>().RefreshPermanentStats();
            feedback.text = "Potenziamento acquistato e salvato.";
            UpdateMenu();
            UpdateSummary();
            return true;
        }

        private void UpdateMenu()
        {
            string[] names = { "Vitalità", "Forza", "Agilità", "Raccolta" };
            string[] effects = { "+2 HP massimi per livello", "+15% danni per livello", "-15% ricarica di dash e radici per livello", "+25% Monete e Semi dai nemici per livello" };
            int seeds = MetaProgressionService.GetOrLoad().seeds;
            balance.text = $"Semi Magici permanenti: {seeds}";
            for (int i = 0; i < 4; i++)
            {
                var type = (MetaUpgradeType)i;
                int level = MetaProgressionService.GetUpgradeLevel(type);
                int max = MetaProgressionService.GetUpgradeMaxLevel(type);
                int cost = MetaProgressionService.GetUpgradeCost(type);
                string price = level >= max ? "MASSIMO" : $"{cost} Semi";
                labels[i].text = $"{i + 1} · {names[i]} — livello {level}/{max} — {price}\n{effects[i]}";
                buttons[i].interactable = level < max && seeds >= cost;
            }
            buttons[4].interactable = true;
            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected != null && selected.TryGetComponent<Button>(out var button) && !button.interactable)
                EventSystem.current.SetSelectedGameObject(buttons.First(b => b.interactable).gameObject);
        }

        private void UpdateSummary()
        {
            var data = MetaProgressionService.GetOrLoad();
            summary.text = $"Semi permanenti: {data.seeds}    Run: {data.totalRuns}    Miglior stanza: {data.bestStage}/5    Guardiani sconfitti: {data.bossDefeatedCount}";
        }

        public void Close(bool deferUnlock)
        {
            if (!IsOpen) return;
            panel.SetActive(false);
            if (_pause != null) _pause.Close(this, deferUnlock);
        }

        private void OnDisable() => Close(false);
    }
}

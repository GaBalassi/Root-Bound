using System;
using System.Linq;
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
    [DefaultExecutionOrder(30)]
    public sealed class VillageWeaponController : MonoBehaviour
    {
        [SerializeField] private InteractableStation rack;
        [SerializeField] private PlayerController2D player;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text balance;
        [SerializeField] private Text feedback;
        [SerializeField] private Text[] labels;
        [SerializeField] private Button[] buttons;
        private PrototypeMenuPause _pause;
        public bool IsOpen => panel != null && panel.activeSelf;
        public InteractableStation Rack => rack;

        public void Configure(InteractableStation station, PlayerController2D hero, GameObject menu,
            Text balanceText, Text feedbackText, Text[] buttonLabels, Button[] menuButtons)
        {
            rack = station;
            player = hero;
            panel = menu;
            balance = balanceText;
            feedback = feedbackText;
            labels = buttonLabels;
            buttons = menuButtons;
        }

        private void Start()
        {
            _pause = GetComponent<PrototypeMenuPause>();
            rack.Initialize("Rastrelliera delle Armi", "[E / D-pad su] Sblocca o equipaggia un'arma", Open);
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i].onClick.AddListener(() =>
                {
                    if (index == WeaponCatalog.All.Length) Close(true);
                    else TrySelect(WeaponCatalog.All[index].Type);
                });
            }
            panel.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen) return;
            var keyboard = Keyboard.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame))
            {
                Close(true);
                return;
            }
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) TrySelect(WeaponType.LamaDiRovo);
            else if (keyboard.digit2Key.wasPressedThisFrame) TrySelect(WeaponType.MartelloDiCorteccia);
            else if (keyboard.digit3Key.wasPressedThisFrame) TrySelect(WeaponType.FrustaDiLiana);
            else if (keyboard.digit4Key.wasPressedThisFrame) Close(true);
        }

        private void Open()
        {
            if (!_pause.TryOpen(this)) return;
            feedback.text = "Lo sblocco è permanente. L'arma scelta sarà equipaggiata nella prossima run.";
            panel.SetActive(true);
            UpdateMenu();
            int selected = Array.FindIndex(WeaponCatalog.All, w => w.Type == MetaProgressionService.GetSelectedWeapon());
            EventSystem.current.SetSelectedGameObject(buttons[Math.Max(0, selected)].gameObject);
        }

        public bool TrySelect(WeaponType weapon)
        {
            if (!IsOpen || !_pause.IsOwnedBy(this) || !Enum.IsDefined(typeof(WeaponType), weapon)) return false;
            bool owned = MetaProgressionService.IsWeaponUnlocked(weapon);
            if (!MetaProgressionService.TryUnlockOrEquipWeapon(weapon))
            {
                feedback.text = "Non hai abbastanza Semi Magici.";
                return false;
            }
            player.GetComponent<PlayerCombat>().SetWeapon(weapon);
            feedback.text = (owned ? "Arma equipaggiata: " : "Arma sbloccata ed equipaggiata: ") + WeaponCatalog.Get(weapon).DisplayName + ".";
            UpdateMenu();
            return true;
        }

        private void UpdateMenu()
        {
            var data = MetaProgressionService.GetOrLoad();
            balance.text = $"Semi Magici permanenti: {data.seeds}";
            for (int i = 0; i < WeaponCatalog.All.Length; i++)
            {
                var weapon = WeaponCatalog.All[i];
                bool owned = MetaProgressionService.IsWeaponUnlocked(weapon.Type);
                string state = MetaProgressionService.GetSelectedWeapon() == weapon.Type ? "EQUIPAGGIATA" :
                    owned ? "Equipaggia · gratis" : $"Sblocca · {weapon.UnlockCostSeeds} Semi";
                labels[i].text = $"{i + 1} · {weapon.DisplayName} — {state}\n{weapon.Description}";
                buttons[i].interactable = owned || data.seeds >= weapon.UnlockCostSeeds;
            }
            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected != null && selected.TryGetComponent<Button>(out var button) && !button.interactable)
                EventSystem.current.SetSelectedGameObject(buttons.First(b => b.interactable).gameObject);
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

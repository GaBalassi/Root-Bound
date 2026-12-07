using System.Linq;
using Rootbound.Audio;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Player;
using Rootbound.Visuals;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Rootbound.World
{
    public sealed class PrototypeMerchantController : MonoBehaviour
    {
        public const int HealPrice = 6;
        public const int RelicPrice = 12;
        public const int SeedsPrice = 10;
        [SerializeField] private RootboundArtLibrary artLibrary;
        [SerializeField] private PlayerController2D player;
        [SerializeField] private InteractableStation station;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private Text balanceText;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button[] buttons;
        private PrototypeRewards _wallet;
        private PrototypeMenuPause _pause;
        private PrototypeRelicController _relics;
        private HealthComponent _health;

        public bool IsOpen { get; private set; }
        public InteractableStation Station => station;

        public void Configure(RootboundArtLibrary art, PlayerController2D controller, InteractableStation merchant,
            GameObject panel, Text balance, Text feedback, Button[] shopButtons)
        {
            artLibrary = art;
            player = controller;
            station = merchant;
            shopPanel = panel;
            balanceText = balance;
            feedbackText = feedback;
            buttons = shopButtons;
        }

        private void EnsureComponents()
        {
            if (_wallet == null) _wallet = GetComponent<PrototypeRewards>();
            if (_pause == null) _pause = GetComponent<PrototypeMenuPause>();
            if (_relics == null) _relics = GetComponent<PrototypeRelicController>();
            if (_health == null) _health = player.GetComponent<HealthComponent>();
        }

        private void Start()
        {
            EnsureComponents();
            station.Initialize("Mercante della Foresta", "[E / D-pad su] Parla con il mercante", () => OpenShop());
            station.GetComponent<SpriteSheetAnimator>().PlayLoop(artLibrary.merchantNpcFrames, 5f);
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i].onClick.AddListener(() =>
                {
                    if (index == 3) CloseShop();
                    else TryBuy(index);
                });
            }
        }

        private void Update()
        {
            if (!IsOpen) return;
            var keyboard = Keyboard.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame))
            {
                CloseShop();
                return;
            }
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) TryBuy(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) TryBuy(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) TryBuy(2);
            else if (keyboard.digit4Key.wasPressedThisFrame) CloseShop();
        }

        public bool OpenShop()
        {
            EnsureComponents();
            if (IsOpen || !_pause.TryOpen(this)) return false;
            IsOpen = true;
            feedbackText.text = "Benvenuto! Scegli ciò che ti serve per la prova.";
            UpdateShopUi();
            shopPanel.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(buttons.First(b => b.interactable).gameObject);
            return true;
        }

        public bool TryBuy(int itemIndex)
        {
            EnsureComponents();
            if (!IsOpen || !_pause.IsOwnedBy(this) || _health.IsDead || itemIndex < 0 || itemIndex > 2) return false;
            int price = itemIndex == 0 ? HealPrice : itemIndex == 1 ? RelicPrice : SeedsPrice;
            if (_wallet.Coins < price)
            {
                feedbackText.text = $"Servono {price} monete per questo acquisto.";
                return false;
            }
            if (itemIndex == 0 && _health.CurrentHp >= _health.MaxHp)
            {
                feedbackText.text = "La tua vita è già al massimo.";
                return false;
            }
            if (itemIndex == 1)
            {
                if (!_relics.OpenPurchasedDraft(this)) return false;
                _wallet.TrySpendCoins(price);
                IsOpen = false;
                shopPanel.SetActive(false);
                return true;
            }
            if (!_wallet.TrySpendCoins(price)) return false;
            if (itemIndex == 0)
            {
                int healed = _health.Heal(4);
                feedbackText.text = $"Hai recuperato {healed} HP.";
            }
            else
            {
                _wallet.AddSeeds(4);
                feedbackText.text = "Hai ottenuto 4 Semi Magici.";
            }
            RetroAudioManager.Play(SoundEffectId.Pickup);
            UpdateShopUi();
            return true;
        }

        private void UpdateShopUi()
        {
            balanceText.text = $"Monete: {_wallet.Coins}    Semi Magici: {_wallet.Seeds}    Vita: {_health.CurrentHp} / {_health.MaxHp}";
            buttons[0].interactable = _wallet.Coins >= HealPrice && _health.CurrentHp < _health.MaxHp;
            buttons[1].interactable = _wallet.Coins >= RelicPrice;
            buttons[2].interactable = _wallet.Coins >= SeedsPrice;
            buttons[3].interactable = true;
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected != null && selected.TryGetComponent<Button>(out var button) && !button.interactable)
                EventSystem.current.SetSelectedGameObject(buttons.First(b => b.interactable).gameObject);
        }

        public void CloseShop()
        {
            if (!IsOpen) return;
            IsOpen = false;
            shopPanel.SetActive(false);
            _pause.Close(this, true);
        }

        public void ResetShop()
        {
            EnsureComponents();
            if (IsOpen)
            {
                IsOpen = false;
                _pause.Close(this, false);
            }
            if (shopPanel != null) shopPanel.SetActive(false);
        }

        private void OnDisable()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (shopPanel != null) shopPanel.SetActive(false);
            if (_pause != null) _pause.Close(this, false);
        }
    }
}

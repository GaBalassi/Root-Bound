using System.Collections.Generic;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Enemies;
using Rootbound.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Rootbound.World
{
    public sealed class PrototypeRewards : MonoBehaviour
    {
        [SerializeField] private RootboundArtLibrary artLibrary;
        [SerializeField] private PlayerController2D player;
        [SerializeField] private Text currencyText;
        [SerializeField] private Text interactionPrompt;
        [SerializeField] private Vector2[] coinPositions = new Vector2[0];
        [SerializeField] private Vector2[] seedPositions = new Vector2[0];
        [SerializeField] private Vector2[] chestPositions = new Vector2[0];
        [SerializeField] private bool[] relicChestFlags = new bool[0];
        [SerializeField] private InteractableStation merchantStation;
        [SerializeField] private bool roomMode;
        private readonly List<TreasureChest> _chests = new List<TreasureChest>();
        private IPlayerInput _input;

        public int Coins { get; private set; }
        public int Seeds { get; private set; }
        public IReadOnlyList<TreasureChest> Chests => _chests;
        public TreasureChest NearestChest { get; private set; }
        public void ConfigureMerchant(InteractableStation station) => merchantStation = station;
        public void ConfigureRoomMode() => roomMode = true;

        public void SetRoomContent(IReadOnlyList<TreasureChest> chests, InteractableStation merchant)
        {
            _chests.Clear();
            _chests.AddRange(chests);
            merchantStation = merchant;
            NearestChest = null;
            interactionPrompt.text = string.Empty;
        }

        public bool TrySpendCoins(int amount)
        {
            if (amount <= 0 || Coins < amount) return false;
            Coins -= amount;
            UpdateCurrency();
            return true;
        }

        public void AddSeeds(int amount)
        {
            if (amount <= 0) return;
            Seeds += amount;
            UpdateCurrency();
        }

        public void Configure(RootboundArtLibrary art, PlayerController2D controller, Text status,
            Vector2[] coins, Vector2[] seeds, Text prompt, Vector2[] chests, bool[] relicFlags)
        {
            artLibrary = art;
            player = controller;
            currencyText = status;
            coinPositions = coins;
            seedPositions = seeds;
            interactionPrompt = prompt;
            chestPositions = chests;
            relicChestFlags = relicFlags;
        }

        private void OnEnable() => EnemyBase.OnAnyEnemyDefeated += HandleEnemyDefeated;
        private void OnDisable() => EnemyBase.OnAnyEnemyDefeated -= HandleEnemyDefeated;
        private void Start()
        {
            _input = player.GetComponent<IPlayerInput>();
            if (!roomMode) ResetRewards();
            else UpdateCurrency();
        }

        private void Update()
        {
            NearestChest = null;
            bool nearMerchant = false;
            if (player != null && !player.IsControlLocked && !player.GetComponent<HealthComponent>().IsDead)
            {
                float nearestDistance = 2.2f * 2.2f;
                foreach (var chest in _chests)
                {
                    if (chest == null || chest.IsOpened || !chest.gameObject.activeInHierarchy) continue;
                    float distance = ((Vector2)chest.transform.position - (Vector2)player.transform.position).sqrMagnitude;
                    if (distance > nearestDistance) continue;
                    nearestDistance = distance;
                    NearestChest = chest;
                }
                nearMerchant = merchantStation != null && merchantStation.gameObject.activeInHierarchy &&
                    Vector2.Distance(player.transform.position, merchantStation.transform.position) <= 2.6f;
                if (NearestChest != null && _input != null && _input.InteractPressed)
                {
                    NearestChest.TryOpen();
                    NearestChest = null;
                }
                else if (nearMerchant && _input != null && _input.InteractPressed)
                {
                    merchantStation.Interact();
                    nearMerchant = false;
                }
            }
            if (interactionPrompt != null)
                interactionPrompt.text = NearestChest != null ?
                    (NearestChest.GrantsRelic ? "[E / D-pad su] Apri forziere delle reliquie" : "[E / D-pad su] Apri forziere") :
                    nearMerchant ? merchantStation.PromptText : string.Empty;
        }

        public void ResetRewards()
        {
            GetComponent<PrototypeMerchantController>()?.ResetShop();
            GetComponent<PrototypeRelicController>()?.ResetRelics();
            foreach (var chest in _chests)
            {
                if (chest == null) continue;
                chest.gameObject.SetActive(false);
                Destroy(chest.gameObject);
            }
            _chests.Clear();
            NearestChest = null;
            if (interactionPrompt != null) interactionPrompt.text = string.Empty;
            ClearRoomPickups();
            Coins = Seeds = 0;
            foreach (var position in coinPositions)
                ResourcePickup.Spawn(position, PickupKind.Coin, 1, artLibrary, HandlePickup);
            foreach (var position in seedPositions)
                ResourcePickup.Spawn(position, PickupKind.Seed, 1, artLibrary, HandlePickup);
            foreach (var position in chestPositions)
            {
                var obj = new GameObject("TreasureChest_" + (_chests.Count + 1));
                obj.transform.position = position;
                var chest = obj.AddComponent<TreasureChest>();
                bool grantsRelic = _chests.Count < relicChestFlags.Length && relicChestFlags[_chests.Count];
                chest.Initialize(artLibrary, grantsRelic, HandleChestOpened);
                _chests.Add(chest);
            }
            UpdateCurrency();
        }

        public void ClearRoomPickups()
        {
            foreach (var pickup in FindObjectsByType<ResourcePickup>(FindObjectsSortMode.None))
            {
                if (pickup.gameObject.scene != gameObject.scene) continue;
                pickup.gameObject.SetActive(false);
                Destroy(pickup.gameObject);
            }
        }

        public void HandleChestOpened(TreasureChest chest)
        {
            Vector2 position = (Vector2)chest.transform.position + Vector2.up * 0.7f;
            for (int i = 0; i < 3; i++)
                ResourcePickup.Spawn(position, PickupKind.Coin, 1, artLibrary, HandlePickup);
            for (int i = 0; i < 2; i++)
                ResourcePickup.Spawn(position, PickupKind.Seed, 1, artLibrary, HandlePickup);
            if (chest.GrantsRelic) GetComponent<PrototypeRelicController>()?.OpenDraft();
        }

        private void HandleEnemyDefeated(EnemyBase enemy, Vector2 position, int coins, int seeds)
        {
            if (enemy == null || enemy.gameObject.scene != gameObject.scene ||
                player == null || player.GetComponent<HealthComponent>().IsDead) return;
            float multiplier = Mathf.Max(0f, player.Modifiers.currencyMultiplier);
            int coinDrops = Mathf.Max(0, Mathf.RoundToInt(coins * multiplier));
            int seedDrops = Mathf.Max(0, Mathf.RoundToInt(seeds * multiplier));
            for (int i = 0; i < coinDrops; i++)
                ResourcePickup.Spawn(position, PickupKind.Coin, 1, artLibrary, HandlePickup);
            for (int i = 0; i < seedDrops; i++)
                ResourcePickup.Spawn(position, PickupKind.Seed, 1, artLibrary, HandlePickup);
        }

        private void HandlePickup(PickupKind kind, int amount)
        {
            if (kind == PickupKind.Coin) Coins += amount;
            else Seeds += amount;
            UpdateCurrency();
        }

        private void UpdateCurrency()
        {
            if (currencyText != null) currencyText.text = $"Monete: {Coins}    Semi Magici: {Seeds}";
        }
    }
}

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
        [SerializeField] private Vector2[] coinPositions = new Vector2[0];
        [SerializeField] private Vector2[] seedPositions = new Vector2[0];

        public int Coins { get; private set; }
        public int Seeds { get; private set; }

        public void Configure(RootboundArtLibrary art, PlayerController2D controller, Text status,
            Vector2[] coins, Vector2[] seeds)
        {
            artLibrary = art;
            player = controller;
            currencyText = status;
            coinPositions = coins;
            seedPositions = seeds;
        }

        private void OnEnable() => EnemyBase.OnAnyEnemyDefeated += HandleEnemyDefeated;
        private void OnDisable() => EnemyBase.OnAnyEnemyDefeated -= HandleEnemyDefeated;
        private void Start() => ResetRewards();

        public void ResetRewards()
        {
            foreach (var pickup in FindObjectsByType<ResourcePickup>(FindObjectsSortMode.None))
            {
                if (pickup.gameObject.scene != gameObject.scene) continue;
                pickup.gameObject.SetActive(false);
                Destroy(pickup.gameObject);
            }
            Coins = Seeds = 0;
            foreach (var position in coinPositions)
                ResourcePickup.Spawn(position, PickupKind.Coin, 1, artLibrary, HandlePickup);
            foreach (var position in seedPositions)
                ResourcePickup.Spawn(position, PickupKind.Seed, 1, artLibrary, HandlePickup);
            UpdateCurrency();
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

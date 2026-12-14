using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Enemies;
using Rootbound.Player;
using Rootbound.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Rootbound.Tests
{
    [ProgressIsolation]
    public sealed class MerchantTests
    {
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private Mouse _mouse;
        private InputSettings.BackgroundBehavior _backgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;
#endif
        private PrototypeMerchantController Merchant => Object.FindAnyObjectByType<PrototypeMerchantController>();
        private PrototypeRewards Wallet => Object.FindAnyObjectByType<PrototypeRewards>();
        private PrototypeRelicController Relics => Object.FindAnyObjectByType<PrototypeRelicController>();
        private PlayerController2D Player => Object.FindAnyObjectByType<PlayerController2D>();
        private HealthComponent Health => Player.GetComponent<HealthComponent>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _backgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _editorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            PlayerCombat.HitstopEnabled = false;
            SceneManager.LoadScene("MovementPrototype");
            yield return null;
            yield return new WaitForSeconds(0.35f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(_keyboard);
            if (_gamepad != null) InputSystem.RemoveDevice(_gamepad);
            if (_mouse != null) InputSystem.RemoveDevice(_mouse);
            _gamepad = null;
            _mouse = null;
            InputSystem.settings.backgroundBehavior = _backgroundBehavior;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorBehavior;
#endif
            var oldScene = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("EmptyMerchantTestScene"));
            yield return SceneManager.UnloadSceneAsync(oldScene);
            var audio = GameObject.Find("RootboundAudioManager");
            if (audio != null) Object.Destroy(audio);
            Time.timeScale = 1f;
            PlayerCombat.HitstopEnabled = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator MerchantRequiresNearbyInteractionAndEscapeRestoresGameplay()
        {
            Assert.IsNotNull(Merchant.Station.GetComponent<SpriteRenderer>().sprite);
            yield return Press(Key.E);
            Assert.IsFalse(Merchant.IsOpen);
            yield return Approach();
            StringAssert.Contains("mercante", GameObject.Find("InteractionPrompt").GetComponent<Text>().text);
            yield return Press(Key.E);
            Assert.IsTrue(Merchant.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(Player.IsControlLocked);
            Vector2 point = Player.Body.position;
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.AreEqual(point, Player.Body.position);
            Assert.IsFalse(Merchant.OpenShop());
            yield return Press(Key.Escape);
            yield return null;
            Assert.IsFalse(Merchant.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Player.IsControlLocked);
        }

        [UnityTest]
        public IEnumerator HealingCostsSixClampsToMaximumAndFullHealthCostsNothing()
        {
            yield return Fund(24);
            Health.SetCurrentHp(4);
            yield return Approach();
            yield return MovementPrototypeSceneTests.CaptureScene("merchant-world.png");
            yield return Press(Key.E);
            yield return MovementPrototypeSceneTests.CaptureScene("merchant-shop.png");
            yield return Press(Key.Digit1);
            Assert.AreEqual(8, Health.CurrentHp);
            Assert.AreEqual(18, Wallet.Coins);
            StringAssert.Contains("8 / 10", GameObject.Find("CombatStatus").GetComponent<Text>().text);
            yield return Press(Key.Digit1);
            Assert.AreEqual(10, Health.CurrentHp);
            Assert.AreEqual(12, Wallet.Coins);
            Assert.IsFalse(Merchant.TryBuy(0));
            Assert.AreEqual(12, Wallet.Coins);
            Assert.IsFalse(GameObject.Find("MerchantOption_1").GetComponent<Button>().interactable);
            yield return Press(Key.Digit4);
        }

        [UnityTest]
        public IEnumerator InvalidOrUnaffordablePurchasesNeverChangeBalancesOrHealth()
        {
            Health.SetCurrentHp(5);
            yield return Approach();
            yield return Press(Key.E);
            foreach (int index in new[] { -1, 0, 1, 2, 8 }) Assert.IsFalse(Merchant.TryBuy(index));
            Assert.AreEqual(0, Wallet.Coins);
            Assert.AreEqual(0, Wallet.Seeds);
            Assert.AreEqual(5, Health.CurrentHp);
            Assert.IsEmpty(Relics.Inventory.Owned);
            Assert.IsTrue(Merchant.IsOpen);
            Assert.IsFalse(Wallet.TrySpendCoins(-1));
            Assert.IsFalse(Wallet.TrySpendCoins(0));
            Assert.IsFalse(Wallet.TrySpendCoins(1));
            Wallet.AddSeeds(-3);
            Assert.AreEqual(0, Wallet.Coins);
            Assert.AreEqual(0, Wallet.Seeds);
        }

        [UnityTest]
        public IEnumerator SeedBagsCostTenEachAndStopWhenMoneyRunsOut()
        {
            yield return Fund(24);
            yield return Approach();
            yield return Press(Key.E);
            yield return Press(Key.Digit3);
            Assert.AreEqual(14, Wallet.Coins);
            Assert.AreEqual(4, Wallet.Seeds);
            Assert.IsTrue(Merchant.TryBuy(2));
            Assert.AreEqual(4, Wallet.Coins);
            Assert.AreEqual(8, Wallet.Seeds);
            Assert.IsFalse(Merchant.TryBuy(2));
            Assert.AreEqual(4, Wallet.Coins);
            Assert.AreEqual(8, Wallet.Seeds);
            StringAssert.Contains("Semi Magici: 8", GameObject.Find("MerchantBalance").GetComponent<Text>().text);
            yield return Press(Key.Digit4);
            Assert.AreEqual(WeaponType.LamaDiRovo, Player.GetComponent<PlayerCombat>().CurrentWeapon);
        }

        [UnityTest]
        public IEnumerator PaidDraftKeepsThePauseAndDoesNotConsumeThePurchaseKeyAsAChoice()
        {
            yield return Fund(24);
            Relics.AddRelic(RelicType.SpinaVelenosa);
            yield return Approach();
            yield return Press(Key.E);
            yield return Press(Key.Digit2);
            Assert.IsFalse(Merchant.IsOpen);
            Assert.IsTrue(Relics.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(12, Wallet.Coins);
            Assert.AreEqual(1, Relics.Inventory.Owned.Count);
            Assert.AreEqual(3, Relics.Choices.Count);
            Assert.IsFalse(Relics.Choices.Any(c => c.Type == RelicType.SpinaVelenosa));
            var chosen = Relics.Choices[2].Type;
            yield return Press(Key.Digit3);
            yield return null;
            Assert.AreEqual(2, Relics.Inventory.Owned.Count);
            Assert.IsTrue(Relics.Inventory.Has(chosen));
            Assert.AreEqual(12, Wallet.Coins);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Player.IsControlLocked);
            Assert.AreEqual(WeaponType.LamaDiRovo, Player.GetComponent<PlayerCombat>().CurrentWeapon);
        }

        [UnityTest]
        public IEnumerator GamepadCanBuyARelicAndCancelTheShopWithoutJumpingOrDashing()
        {
            yield return Fund(12);
            yield return Approach();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return Pad(GamepadButton.DpadUp);
            Assert.IsTrue(Merchant.IsOpen);
            Assert.AreEqual("MerchantOption_2", EventSystem.current.currentSelectedGameObject.name);
            yield return Pad(GamepadButton.South);
            Assert.IsTrue(Relics.IsOpen);
            Assert.IsEmpty(Relics.Inventory.Owned);
            Assert.AreEqual(0, Wallet.Coins);
            float startY = Player.Body.position.y;
            yield return Pad(GamepadButton.South);
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(1, Relics.Inventory.Owned.Count);
            Assert.AreEqual(startY, Player.Body.position.y, 0.15f);
            yield return Pad(GamepadButton.DpadUp);
            Assert.IsTrue(Merchant.IsOpen);
            yield return Pad(GamepadButton.East);
            yield return new WaitForSeconds(0.15f);
            Assert.IsFalse(Merchant.IsOpen);
            Assert.IsFalse(Player.IsDashing);
            Assert.IsFalse(Player.IsControlLocked);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator MouseButtonsBuyHealingAndCloseTheShop()
        {
            yield return Fund(24);
            Health.SetCurrentHp(5);
            yield return Approach();
            yield return Press(Key.E);
            _mouse = InputSystem.AddDevice<Mouse>();
            yield return Click(1);
            Assert.AreEqual(9, Health.CurrentHp);
            Assert.AreEqual(18, Wallet.Coins);
            yield return Click(4);
            yield return null;
            Assert.IsFalse(Merchant.IsOpen);
            Assert.IsFalse(Player.IsControlLocked);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator RestartFromShopOrPaidDraftClearsPurchasesAndAllMenuStates()
        {
            yield return Fund(24);
            Relics.AddRelic(RelicType.CuoreDiQuercia);
            yield return Approach();
            yield return Press(Key.E);
            yield return Press(Key.Digit3);
            Assert.AreEqual(4, Wallet.Seeds);
            yield return Press(Key.R);
            Assert.IsFalse(Merchant.IsOpen);
            Assert.IsFalse(Relics.IsOpen);
            Assert.AreEqual(0, Wallet.Coins);
            Assert.AreEqual(0, Wallet.Seeds);
            Assert.IsEmpty(Relics.Inventory.Owned);
            Assert.AreEqual(10, Health.MaxHp);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Player.IsControlLocked);
            yield return Fund(24);
            yield return Approach();
            yield return Press(Key.E);
            yield return Press(Key.Digit2);
            Assert.IsTrue(Relics.IsOpen);
            yield return Press(Key.R);
            Assert.IsFalse(Merchant.IsOpen || Relics.IsOpen);
            Assert.AreEqual(0, Wallet.Coins);
            Assert.IsEmpty(Relics.Inventory.Owned);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Player.IsControlLocked);
        }

        [UnityTest]
        public IEnumerator ChangingSceneDuringShoppingRestoresTimeAndDoesNotCarryTheWallet()
        {
            yield return Approach();
            yield return Press(Key.E);
            Assert.IsTrue(Merchant.IsOpen);
            SceneManager.LoadScene("BossPrototype");
            yield return null;
            yield return null;
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Player.IsControlLocked);
            Assert.IsNull(Merchant);
            Assert.AreEqual(0, Wallet.Coins);
            Assert.IsEmpty(Relics.Inventory.Owned);
        }

        [UnityTest]
        public IEnumerator DeadOrLockedPlayerCannotTradeAndRestartRestoresInteraction()
        {
            yield return Approach();
            Player.SetControlLocked(true);
            Assert.IsFalse(Merchant.OpenShop());
            yield return Press(Key.E);
            Assert.IsFalse(Merchant.IsOpen);
            Player.SetControlLocked(false);
            Health.ApplyDamage(10, Vector2.zero, 0f, true);
            yield return Press(Key.E);
            Assert.IsFalse(Merchant.IsOpen);
            Assert.IsFalse(Merchant.OpenShop());
            yield return Press(Key.R);
            yield return Approach();
            yield return Press(Key.E);
            Assert.IsTrue(Merchant.IsOpen);
        }

        private IEnumerator Fund(int coins)
        {
            Assert.AreEqual(1f, Time.timeScale);
            var reward = new GameObject("MerchantTestReward");
            reward.transform.position = Player.Body.position + Vector2.right * 3f;
            var enemy = reward.AddComponent<MossSlimeEnemy>();
            enemy.InitializeEnemy(null, Player.transform, 1, coins, 0);
            enemy.TakePlayerHit(1000, Vector2.zero, 0f, false, false);
            yield return new WaitForSeconds(0.9f);
            Assert.AreEqual(coins, Wallet.Coins);
        }

        private IEnumerator Approach()
        {
            Vector2 point = (Vector2)Merchant.Station.transform.position + new Vector2(-1.5f, 0.05f);
            Player.Body.position = point;
            Player.transform.position = point;
            Player.Body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.15f);
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator Pad(GamepadButton button)
        {
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(button));
            yield return null;
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null;
        }

        private IEnumerator Click(int option)
        {
            var rect = GameObject.Find("MerchantOption_" + option).GetComponent<RectTransform>();
            var canvas = rect.GetComponentInParent<Canvas>();
            Canvas.ForceUpdateCanvases();
            Vector2 point = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point, buttons = 1 });
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            yield return null;
        }
    }
}

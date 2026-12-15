using System.Linq;
using System.Collections.Generic;
using Rootbound.Combat;
using Rootbound.Core;
using Rootbound.Player;
using Rootbound.Roguelite;
using Rootbound.Visuals;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Rootbound.World
{
    public sealed class VillageController : MonoBehaviour
    {
        [SerializeField] private RootboundArtLibrary artLibrary;
        [SerializeField] private PlayerController2D player;
        [SerializeField] private CameraFollow2D followCamera;
        [SerializeField] private InteractableStation elder;
        [SerializeField] private InteractableStation portal;
        [SerializeField] private Text contextPrompt;
        [SerializeField] private GameObject dialoguePanel;
        [SerializeField] private Button closeButton;
        private PlayerInputReader _input;
        private PrototypeMenuPause _pause;
        private HealthComponent _health;
        private PlayerCombat _combat;
        private readonly List<InteractableStation> _stations = new List<InteractableStation>();
        private readonly Vector2 _spawnPoint = new Vector2(3f, 2.1f);
        public bool IsDialogueOpen => dialoguePanel != null && dialoguePanel.activeSelf;
        public InteractableStation Elder => elder;
        public InteractableStation Portal => portal;

        public void Configure(RootboundArtLibrary art, PlayerController2D controller, CameraFollow2D camera,
            InteractableStation elderStation, InteractableStation portalStation, Text prompt, GameObject dialogue, Button close)
        {
            artLibrary = art;
            player = controller;
            followCamera = camera;
            elder = elderStation;
            portal = portalStation;
            contextPrompt = prompt;
            dialoguePanel = dialogue;
            closeButton = close;
        }

        private void Start()
        {
            RootboundLayers.ConfigureCollisionMatrix();
            VfxFactory.SetArtLibrary(artLibrary);
            _input = player.GetComponent<PlayerInputReader>();
            _pause = GetComponent<PrototypeMenuPause>();
            _health = player.GetComponent<HealthComponent>();
            _combat = player.GetComponent<PlayerCombat>();
            player.Initialize(artLibrary);
            player.GetComponent<RootPowerController>().Initialize(player, artLibrary);
            RefreshPermanentStats();
            _combat.Initialize(player, _health, MetaProgressionService.GetSelectedWeapon());
            elder.Initialize("Anziano della Foresta", "[E / D-pad su] Parla con l'Anziano", OpenElderDialogue);
            portal.Initialize("Portale della Foresta Antica", "[E / D-pad su] Entra nella Foresta Antica", EnterForest);
            elder.GetComponent<SpriteSheetAnimator>().PlayLoop(artLibrary.elderNpcFrames, 4f);
            portal.GetComponent<SpriteSheetAnimator>().PlayLoop(artLibrary.portalFrames, 7f);
            _stations.AddRange(FindObjectsByType<InteractableStation>(FindObjectsSortMode.None));
            foreach (var anchor in FindObjectsByType<RootAnchor>(FindObjectsSortMode.None)) anchor.Initialize(artLibrary);
            closeButton.onClick.AddListener(() => CloseDialogue(true));
            dialoguePanel.SetActive(false);
            followCamera.SetTarget(player.transform);
            followCamera.SetBounds(new Bounds(new Vector3(16f, 8f, 0f), new Vector3(32f, 16f, 10f)));
        }

        private void Update()
        {
            if (_input.RestartPressed || player.Body.position.y < -6f)
            {
                GetComponent<VillageProgressionController>()?.Close(false);
                GetComponent<VillageWeaponController>()?.Close(false);
                ResetPosition();
                return;
            }
            if (IsDialogueOpen)
            {
                if (_input.PausePressed || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame))
                    CloseDialogue(true);
                return;
            }
            if (_pause.BlocksGameplayInput)
            {
                contextPrompt.text = string.Empty;
                return;
            }
            if ((Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame))
            {
                SceneManager.LoadScene("MainMenu");
                return;
            }
            var nearest = _stations.Where(s => s != null && s.gameObject.activeInHierarchy)
                .OrderBy(s => Vector2.Distance(player.transform.position + Vector3.up * 0.7f, s.transform.position)).FirstOrDefault();
            if (nearest != null && Vector2.Distance(player.transform.position + Vector3.up * 0.7f, nearest.transform.position) > 2.6f)
                nearest = null;
            contextPrompt.text = nearest != null ? nearest.PromptText : string.Empty;
            if (_input.InteractPressed && nearest != null && !player.IsControlLocked) nearest.Interact();
        }

        private void OpenElderDialogue()
        {
            if (!_pause.TryOpen(this)) return;
            dialoguePanel.SetActive(true);
            contextPrompt.text = string.Empty;
            EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
        }

        private void CloseDialogue(bool deferUnlock)
        {
            dialoguePanel.SetActive(false);
            _pause.Close(this, deferUnlock);
        }

        private void EnterForest()
        {
            if (_pause.BlocksGameplayInput || player.IsControlLocked) return;
            SceneManager.LoadScene("ForestRun");
        }

        private void ResetPosition()
        {
            if (IsDialogueOpen) CloseDialogue(false);
            _combat.ResetCombatState();
            player.ResetMotion();
            RefreshPermanentStats();
            player.Body.position = _spawnPoint;
            player.transform.position = _spawnPoint;
            followCamera.SnapToTarget();
        }

        private void OnDisable()
        {
            if (IsDialogueOpen && _pause != null) CloseDialogue(false);
        }

        public void RefreshPermanentStats()
        {
            var modifiers = new RelicInventory().ComputeModifiers(MetaProgressionService.GetOrLoad());
            player.SetModifiers(modifiers);
            _health.Configure(10 + modifiers.bonusMaxHp, 0.7f, player.GetComponentInChildren<SpriteRenderer>());
        }
    }
}

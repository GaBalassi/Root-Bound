using System;
using Rootbound.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Rootbound.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private RootboundArtLibrary artLibrary;
        private Font _font;
        private GameObject _home;
        private GameObject _controls;
        private Button _commandsButton;
        private Button _closeButton;
        private bool _loadingScene;
        public bool IsControlsOpen => _controls != null && _controls.activeSelf;
        public void Configure(RootboundArtLibrary art) => artLibrary = art;

        private void Start()
        {
            Time.timeScale = 1f;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildMenuUi();
        }

        private void Update()
        {
            if (!IsControlsOpen) return;
            if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame))
                CloseControls();
        }

        private void BuildMenuUi()
        {
            var root = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 1f;
            canvas.sortingLayerName = RootboundLayers.SortForeground;
            canvas.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            CreateText(root.transform, "ROOTBOUND", 72, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(900f, 100f)).color = new Color(0.55f, 1f, 0.72f);
            CreateText(root.transform, "Action-platformer roguelite 2D · Foresta Antica", 22,
                new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(900f, 44f));
            CreateText(root.transform, "Cinque stanze, percorsi alternativi e il Guardiano delle Radici", 18,
                new Vector2(0.5f, 1f), new Vector2(0f, -215f), new Vector2(1000f, 34f)).color = new Color(1f, 0.88f, 0.45f);

            _home = Panel("MenuHome", root.transform, new Vector2(480f, 406f), new Vector2(0f, -70f));
            var run = CreateButton(_home.transform, "Avvia Nuova Run", new Vector2(0f, 132f), () => LoadScene("ForestRun"));
            var training = CreateButton(_home.transform, "Allenamento", new Vector2(0f, 66f), () => LoadScene("MovementPrototype"));
            var village = CreateButton(_home.transform, "Villaggio della Radura", Vector2.zero, () => LoadScene("Village"));
            _commandsButton = CreateButton(_home.transform, "Comandi", new Vector2(0f, -66f), OpenControls);
            var quit = CreateButton(_home.transform, "Esci", new Vector2(0f, -132f), QuitGame);
            var buttons = new[] { run, training, village, _commandsButton, quit };
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = buttons[(i + buttons.Length - 1) % buttons.Length],
                    selectOnDown = buttons[(i + 1) % buttons.Length]
                };
            CreateText(root.transform, "Mouse · Frecce o D-pad · Invio / tasto Sud per confermare", 17,
                new Vector2(0.5f, 0f), new Vector2(0f, 55f), new Vector2(1100f, 36f));
            BuildControls(root.transform);
            EventSystem.current.firstSelectedGameObject = run.gameObject;
            EventSystem.current.SetSelectedGameObject(run.gameObject);
        }

        private void BuildControls(Transform root)
        {
            _controls = Panel("ControlsPanel", root, Vector2.zero, Vector2.zero);
            var rect = _controls.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _controls.GetComponent<Image>().color = new Color(0.02f, 0.06f, 0.05f, 0.98f);
            CreateText(_controls.transform, "COMANDI DI GIOCO", 32, new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(1000f, 50f));
            CreateText(_controls.transform, "TASTIERA E MOUSE", 23, Vector2.one * 0.5f, new Vector2(-280f, 180f), new Vector2(510f, 40f));
            CreateText(_controls.transform, "GAMEPAD", 23, Vector2.one * 0.5f, new Vector2(280f, 180f), new Vector2(510f, 40f));
            string keyboard = "Movimento: A / D o frecce\nSalto e doppio salto: Spazio / W\nWall jump: salta contro una parete\nDash: Shift / tasto destro\nAttacco: J / Z / clic sinistro\nCarica: tieni premuto l'attacco\nPicchiata: Giù + attacco in aria\nRadici: Q / F / tasto centrale\nInteragisci: E\nVillaggio dalla foresta: V\nArma: 1 / 2 / 3 (sbloccate nella foresta)\nRicomincia: R";
            string gamepad = "Movimento: stick sinistro\nSalto e doppio salto: tasto Sud\nWall jump: muoviti verso il muro e salta\nDash: tasto Est\nAttacco: tasto Ovest\nCarica: tieni premuto l'attacco\nPicchiata: Giù + attacco in aria\nRadici: tasto Nord / RB\nInteragisci: D-pad su\nVillaggio dalla foresta: Select\nArma: LB\nCarte reliquia: D-pad e tasto Sud";
            CreateText(_controls.transform, keyboard, 19, Vector2.one * 0.5f, new Vector2(-280f, 0f), new Vector2(510f, 330f)).alignment = TextAnchor.MiddleLeft;
            CreateText(_controls.transform, gamepad, 19, Vector2.one * 0.5f, new Vector2(280f, 0f), new Vector2(510f, 330f)).alignment = TextAnchor.MiddleLeft;
            CreateText(_controls.transform, "Allenamento: N / Start entra nella foresta · B / D-pad sinistra cambia arena o torna all'allenamento\nNell'allenamento: M / Select torna al menu · Reliquie: 1 / 2 / 3 o clic sulla carta", 17,
                Vector2.one * 0.5f, new Vector2(0f, -205f), new Vector2(1160f, 60f));
            _closeButton = CreateButton(_controls.transform, "Chiudi", new Vector2(0f, -275f), CloseControls);
            _closeButton.navigation = new Navigation { mode = Navigation.Mode.None };
            _controls.SetActive(false);
        }

        private void OpenControls()
        {
            if (_loadingScene || IsControlsOpen) return;
            _home.SetActive(false);
            _controls.SetActive(true);
            EventSystem.current.SetSelectedGameObject(_closeButton.gameObject);
        }

        private void CloseControls()
        {
            if (!IsControlsOpen) return;
            _controls.SetActive(false);
            _home.SetActive(true);
            EventSystem.current.SetSelectedGameObject(_commandsButton.gameObject);
        }

        private void LoadScene(string name)
        {
            if (_loadingScene || IsControlsOpen) return;
            _loadingScene = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(name);
        }

        private void QuitGame()
        {
            if (_loadingScene || IsControlsOpen) return;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private GameObject Panel(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = new Color(0.02f, 0.08f, 0.06f, 0.94f);
            return go;
        }

        private Text CreateText(Transform parent, string value, int size, Vector2 anchor, Vector2 position, Vector2 dimensions)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            var text = go.GetComponent<Text>();
            text.font = _font;
            text.text = value;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.92f, 0.96f, 0.88f);
            text.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.02f, 0.04f, 0.03f, 0.95f);
            outline.effectDistance = new Vector2(1f, -1f);
            return text;
        }

        private Button CreateButton(Transform parent, string label, Vector2 position, Action action)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(340f, 52f);
            var image = go.GetComponent<Image>();
            image.color = Color.white;
            if (artLibrary != null && artLibrary.uiPanel != null)
            {
                image.sprite = artLibrary.uiPanel;
                image.type = Image.Type.Sliced;
            }
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(0.16f, 0.38f, 0.26f);
            colors.highlightedColor = colors.selectedColor = new Color(0.30f, 0.63f, 0.40f);
            colors.pressedColor = new Color(0.10f, 0.27f, 0.18f);
            button.colors = colors;
            button.onClick.AddListener(() => action());
            CreateText(go.transform, label, 22, Vector2.one * 0.5f, Vector2.zero, rect.sizeDelta);
            return button;
        }
    }
}

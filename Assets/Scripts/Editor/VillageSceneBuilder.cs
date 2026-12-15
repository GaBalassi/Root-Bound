using Rootbound.Core;
using Rootbound.Visuals;
using Rootbound.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Rootbound.Editor
{
    public static class VillageSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Village.unity";

        [MenuItem("Rootbound/Build Village")]
        public static void Build()
        {
            var art = AssetDatabase.LoadAssetAtPath<RootboundArtLibrary>(RootboundArtLibraryBuilder.AssetPath);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = MovementPrototypeSceneBuilder.CreateCamera(6.5f);
            camera.backgroundColor = new Color(0.18f, 0.32f, 0.45f);
            var world = new GameObject("VillageWorld").transform;
            var sky = MovementPrototypeSceneBuilder.CreateSprite("VillageSky", art.skyVillage,
                new Vector3(16f, 8f, 0f), RootboundLayers.SortBackground, world);
            sky.transform.localScale = new Vector3(32f / art.skyVillage.bounds.size.x, 16f / art.skyVillage.bounds.size.y, 1f);
            MovementPrototypeSceneBuilder.CreateBlock("VillageGround", new Rect(0f, 0f, 32f, 2f), art.villageGroundTile, world);
            MovementPrototypeSceneBuilder.CreateBlock("LeftWall", new Rect(-1f, 0f, 1f, 16f), art.stoneWallTile, world);
            MovementPrototypeSceneBuilder.CreateBlock("RightWall", new Rect(32f, 0f, 1f, 16f), art.stoneWallTile, world);
            MovementPrototypeSceneBuilder.CreatePlatform("VillageBridge", new Rect(10f, 5.2f, 8f, 0.7f), art.bridgeTile, world);
            foreach (float x in new[] { 4.5f, 20.5f, 29.5f })
            {
                var tree = MovementPrototypeSceneBuilder.CreateSprite("VillageTree", art.treeBgProp,
                    new Vector3(x, 2f, 0f), RootboundLayers.SortMidground, world);
                tree.transform.localScale = Vector3.one * 1.65f;
            }
            foreach (float x in new[] { 9.5f, 15f, 20.5f })
            {
                var obj = new GameObject("PracticeRootAnchor");
                obj.transform.SetParent(world, false);
                obj.transform.position = new Vector3(x, 8.2f, 0f);
                obj.AddComponent<RootAnchor>().Initialize(art);
            }
            var elder = CreateStation("VillageElder", art.elderNpcFrames[0], new Vector2(8f, 2f), world);
            var portal = CreateStation("VillagePortal", art.portalFrames[0], new Vector2(27f, 2f), world);
            MovementPrototypeSceneBuilder.CreateSprite("VillageSign", art.signpost, new Vector3(24f, 2f, 0f), RootboundLayers.SortProps, world);
            var player = MovementPrototypeSceneBuilder.CreatePlayer(art, new Vector2(3f, 2.1f));
            var canvas = new GameObject("VillageHud", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var ui = canvas.GetComponent<Canvas>();
            ui.renderMode = RenderMode.ScreenSpaceCamera;
            ui.worldCamera = camera;
            ui.planeDistance = 1f;
            ui.sortingLayerName = RootboundLayers.SortForeground;
            ui.sortingOrder = 100;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            var title = Text("VillageTitle", canvas.transform, new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(760f, 90f), 23);
            title.rectTransform.pivot = new Vector2(0f, 1f);
            title.alignment = TextAnchor.UpperLeft;
            title.text = "VILLAGGIO DELLA RADURA\nRifugio sicuro · Anziano e portale della Foresta Antica";
            var controls = Text("VillageControls", canvas.transform, Vector2.one, new Vector2(-20f, -20f), new Vector2(420f, 150f), 19);
            controls.rectTransform.pivot = Vector2.one;
            controls.alignment = TextAnchor.UpperRight;
            controls.text = "A / D · Spazio · Shift · Q / F\nE / D-pad su: interagisci\nR: torna all'inizio · M / Select: menu";
            var prompt = Text("VillagePrompt", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(1200f, 48f), 23);
            var panel = new GameObject("ElderDialogue", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas.transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.02f, 0.06f, 0.05f, 0.97f);
            Text("ElderTitle", panel.transform, Vector2.one * 0.5f, new Vector2(0f, 220f), new Vector2(1000f, 50f), 32).text = "ANZIANO DELLA FORESTA";
            var body = Text("ElderText", panel.transform, Vector2.one * 0.5f, new Vector2(0f, 25f), new Vector2(920f, 280f), 24);
            body.alignment = TextAnchor.MiddleLeft;
            body.text = "Benvenuto nella Radura, piccolo Guardiano.\n\nLa Foresta Antica nasconde percorsi diversi e il Guardiano delle Radici.\nUsa le radici per agganciare i boccioli verdi, fermare i nemici e attivare i totem.\n\nIl portale sulla destra conduce a una nuova spedizione. Avvicinati e premi E o D-pad su.";
            var close = new GameObject("CloseElderDialogue", typeof(RectTransform), typeof(Image), typeof(Button));
            close.transform.SetParent(panel.transform, false);
            var closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = closeRect.anchorMax = Vector2.one * 0.5f;
            closeRect.anchoredPosition = new Vector2(0f, -215f);
            closeRect.sizeDelta = new Vector2(340f, 52f);
            close.GetComponent<Image>().color = new Color(0.16f, 0.38f, 0.26f);
            var closeButton = close.GetComponent<Button>();
            closeButton.navigation = new Navigation { mode = Navigation.Mode.None };
            Text("Label", close.transform, Vector2.one * 0.5f, Vector2.zero, closeRect.sizeDelta, 22).text = "Chiudi";
            Text("ElderCloseHint", panel.transform, Vector2.one * 0.5f, new Vector2(0f, -280f), new Vector2(1000f, 36f), 18).text = "Esc o tasto Est per chiudere · Invio o tasto Sud per confermare";
            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();
            var controllerObject = new GameObject("VillageController");
            controllerObject.AddComponent<PrototypeMenuPause>().Configure(player);
            controllerObject.AddComponent<VillageController>().Configure(art, player, camera.GetComponent<CameraFollow2D>(), elder, portal, prompt, panel, closeButton);
            VillageProgressionUiBuilder.Configure(controllerObject, art, world, canvas.transform);
            VillageWeaponUiBuilder.Configure(controllerObject, art, world, canvas.transform, player);
            panel.SetActive(false);
            EditorSceneManager.SaveScene(scene, ScenePath);
            ForestRunSceneBuilder.RegisterScenes();
            AssetDatabase.SaveAssets();
        }

        private static InteractableStation CreateStation(string name, Sprite sprite, Vector2 position, Transform parent)
        {
            var renderer = MovementPrototypeSceneBuilder.CreateSprite(name, sprite, position, RootboundLayers.SortProps, parent);
            renderer.sortingOrder = 5;
            renderer.gameObject.AddComponent<SpriteSheetAnimator>();
            return renderer.gameObject.AddComponent<InteractableStation>();
        }

        private static UnityEngine.UI.Text Text(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int fontSize)
        {
            var text = PrototypeRelicUiBuilder.Text(name, parent, anchor, position, size, fontSize);
            text.gameObject.AddComponent<Outline>().effectColor = new Color(0.02f, 0.04f, 0.03f);
            return text;
        }
    }
}

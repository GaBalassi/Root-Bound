using System.IO;
using Rootbound.Core;
using Rootbound.Visuals;
using Rootbound.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Rootbound.Editor
{
    public static class BossPrototypeSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/BossPrototype.unity";

        [MenuItem("Rootbound/Build Boss Prototype")]
        public static void Build()
        {
            var art = AssetDatabase.LoadAssetAtPath<RootboundArtLibrary>(RootboundArtLibraryBuilder.AssetPath);
            if (art == null || art.bossIdle.Length == 0 || art.bossIdle[0] == null)
                throw new System.InvalidOperationException("Libreria grafica del Guardiano non disponibile.");
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = MovementPrototypeSceneBuilder.CreateCamera(7.875f);
            var terrain = new GameObject("BossArena").transform;
            MovementPrototypeSceneBuilder.CreateBlock("Ground", new Rect(0f, 0f, 28f, 2f), art.dirtTiles[0], terrain);
            MovementPrototypeSceneBuilder.CreateBlock("LeftBoundary", new Rect(-1f, 0f, 1f, 16f), art.stoneWallTile, terrain);
            MovementPrototypeSceneBuilder.CreateBlock("RightBoundary", new Rect(28f, 0f, 1f, 16f), art.stoneWallTile, terrain);
            MovementPrototypeSceneBuilder.CreatePlatform("LeftPlatform", new Rect(6f, 5f, 4f, 0.4f), art.woodPlatformTile, terrain);
            MovementPrototypeSceneBuilder.CreatePlatform("RightPlatform", new Rect(18f, 5f, 4f, 0.4f), art.woodPlatformTile, terrain);
            for (int x = 0; x < 28; x++)
                MovementPrototypeSceneBuilder.CreateSprite("Grass", art.grassTopTiles[x % art.grassTopTiles.Length],
                    new Vector3(x + 0.5f, 1.9f, 0f), RootboundLayers.SortTiles, terrain).sortingOrder = 1;

            var anchors = new RootAnchor[2];
            for (int i = 0; i < anchors.Length; i++)
            {
                var anchor = new GameObject("ArenaAnchor_" + (i + 1));
                anchor.transform.SetParent(terrain, false);
                anchor.transform.position = new Vector3(i == 0 ? 8f : 20f, 8f, 0f);
                anchors[i] = anchor.AddComponent<RootAnchor>();
                anchors[i].Initialize(art);
            }
            var player = MovementPrototypeSceneBuilder.CreatePlayer(art, new Vector2(4f, 2.1f));
            var canvas = new GameObject("BossInterface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var ui = canvas.GetComponent<Canvas>();
            ui.renderMode = RenderMode.ScreenSpaceCamera;
            ui.worldCamera = camera;
            ui.planeDistance = 1f;
            ui.sortingLayerName = RootboundLayers.SortForeground;
            ui.sortingOrder = 100;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);

            var controls = CreateText("Controls", canvas.transform, new Vector2(20f, -20f), new Vector2(710f, 132f));
            controls.text = "ROOTBOUND — Arena del Guardiano\nA / D: muovi · Spazio: salta · Shift: dash · J: attacca\nQ / F: radici · 1 / 2 / 3 o LB: arma\nR: riprova · B o D-pad sinistra: torna all'allenamento";
            var status = CreateText("CombatStatus", canvas.transform, new Vector2(-20f, -20f), new Vector2(520f, 120f), true);
            var bossLabel = CreateText("BossStatus", canvas.transform, new Vector2(240f, -154f), new Vector2(800f, 32f));
            bossLabel.alignment = TextAnchor.MiddleCenter;
            var bar = new GameObject("BossHealthBar", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(canvas.transform, false);
            var rect = bar.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -190f);
            rect.sizeDelta = new Vector2(760f, 18f);
            bar.GetComponent<Image>().color = new Color(0.12f, 0.08f, 0.13f);
            var fill = new GameObject("BossHealthFill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(bar.transform, false);
            var fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            var image = fill.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = 0;
            image.raycastTarget = false;
            var controller = new GameObject("BossPrototype").AddComponent<BossPrototypeController>();
            controller.Configure(art, player, camera.GetComponent<CameraFollow2D>(), anchors, status, bossLabel, image);
            MovementPrototypeSceneBuilder.ConfigureRewards(controller.gameObject, art, player, canvas.transform, false);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MovementPrototypeSceneBuilder.ScenePath, true),
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
        }

        private static Text CreateText(string name, Transform parent, Vector2 position, Vector2 size, bool right = false)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(right ? 1f : 0f, 1f);
            rect.pivot = new Vector2(right ? 1f : 0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = obj.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 20;
            text.color = new Color(0.85f, 1f, 0.87f);
            text.alignment = right ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
            text.raycastTarget = false;
            return text;
        }
    }
}

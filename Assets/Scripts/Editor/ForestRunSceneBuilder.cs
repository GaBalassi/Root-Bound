using System.Collections.Generic;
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
    public static class ForestRunSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/ForestRun.unity";

        [MenuItem("Rootbound/Build Forest Run")]
        public static void Build()
        {
            var art = AssetDatabase.LoadAssetAtPath<RootboundArtLibrary>(RootboundArtLibraryBuilder.AssetPath);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = MovementPrototypeSceneBuilder.CreateCamera(6.5f);
            var player = MovementPrototypeSceneBuilder.CreatePlayer(art, new Vector2(3f, 2.1f));
            var canvas = new GameObject("ForestHud", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var ui = canvas.GetComponent<Canvas>();
            ui.renderMode = RenderMode.ScreenSpaceCamera;
            ui.worldCamera = camera;
            ui.planeDistance = 1f;
            ui.sortingLayerName = RootboundLayers.SortForeground;
            ui.sortingOrder = 100;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            var status = PrototypeRelicUiBuilder.Text("ForestStatus", canvas.transform, new Vector2(0f, 1f),
                new Vector2(20f, -20f), new Vector2(880f, 150f), 21);
            status.rectTransform.pivot = new Vector2(0f, 1f);
            status.alignment = TextAnchor.UpperLeft;
            status.gameObject.AddComponent<Outline>().effectColor = new Color(0.01f, 0.04f, 0.03f);
            var help = PrototypeRelicUiBuilder.Text("ForestControls", canvas.transform, Vector2.one,
                new Vector2(-20f, -20f), new Vector2(360f, 160f), 18);
            help.rectTransform.pivot = Vector2.one;
            help.alignment = TextAnchor.UpperRight;
            help.text = "A / D · Spazio · Shift · Q / F\nJ: attacco · 1 / 2 / 3: armi sbloccate\nE / D-pad su: interagisci\nR: nuova run · B: allenamento\nLB: arma · D-pad sinistra: esci\nV / Select: villaggio";
            help.gameObject.AddComponent<Outline>().effectColor = new Color(0.01f, 0.04f, 0.03f);
            var obj = new GameObject("ForestRun");
            var controller = obj.AddComponent<ForestRunController>();
            var rooms = obj.AddComponent<RoomBuilder>();
            MovementPrototypeSceneBuilder.ConfigureRewards(obj, art, player, canvas.transform, false, true);
            var prompt = GameObject.Find("InteractionPrompt").GetComponent<Text>();
            controller.Configure(art, player, rooms, camera.GetComponent<CameraFollow2D>(), status, prompt);
            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterScenes();
            AssetDatabase.SaveAssets();
        }

        internal static void RegisterScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            if (File.Exists(MainMenuSceneBuilder.ScenePath)) scenes.Add(new EditorBuildSettingsScene(MainMenuSceneBuilder.ScenePath, true));
            scenes.Add(new EditorBuildSettingsScene(MovementPrototypeSceneBuilder.ScenePath, true));
            scenes.Add(new EditorBuildSettingsScene(BossPrototypeSceneBuilder.ScenePath, true));
            if (File.Exists(ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            if (File.Exists(VillageSceneBuilder.ScenePath)) scenes.Add(new EditorBuildSettingsScene(VillageSceneBuilder.ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

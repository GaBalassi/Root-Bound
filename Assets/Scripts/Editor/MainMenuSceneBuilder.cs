using Rootbound.Core;
using Rootbound.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Rootbound.Editor
{
    public static class MainMenuSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/MainMenu.unity";

        [MenuItem("Rootbound/Build Main Menu")]
        public static void Build()
        {
            var art = AssetDatabase.LoadAssetAtPath<RootboundArtLibrary>(RootboundArtLibraryBuilder.AssetPath);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = MovementPrototypeSceneBuilder.CreateCamera(5.625f);
            camera.transform.position = new Vector3(0f, 0f, -10f);
            var background = new GameObject("MenuForest").transform;
            MovementPrototypeSceneBuilder.CreateBlock("MenuGround", new Rect(-12f, -6f, 24f, 1.2f), art.dirtTiles[0], background);
            for (int i = 0; i < 7; i++)
            {
                var tree = MovementPrototypeSceneBuilder.CreateSprite("MenuTree", art.treeBgProp,
                    new Vector3(-10f + i * 3.3f, -4.8f, 0f), RootboundLayers.SortMidground, background);
                tree.transform.localScale = Vector3.one * (1.7f + i % 2 * 0.3f);
                tree.color = new Color(0.45f, 0.65f, 0.50f);
            }
            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();
            new GameObject("MainMenu").AddComponent<MainMenuController>().Configure(art);
            EditorSceneManager.SaveScene(scene, ScenePath);
            ForestRunSceneBuilder.RegisterScenes();
            AssetDatabase.SaveAssets();
        }
    }
}

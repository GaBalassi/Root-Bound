using Rootbound.Core;
using Rootbound.World;
using UnityEngine;
using UnityEngine.UI;

namespace Rootbound.Editor
{
    internal static class VillageProgressionUiBuilder
    {
        internal static void Configure(GameObject controller, RootboundArtLibrary art, Transform world, Transform canvas)
        {
            var altarSprite = MovementPrototypeSceneBuilder.CreateSprite("SeedsAltar", art.altarSeeds,
                new Vector3(16f, 2f, 0f), RootboundLayers.SortProps, world);
            altarSprite.sortingOrder = 5;
            var altar = altarSprite.gameObject.AddComponent<InteractableStation>();
            var summary = PrototypeRelicUiBuilder.Text("PermanentProgress", canvas, Vector2.zero,
                new Vector2(20f, 82f), new Vector2(1240f, 36f), 19);
            summary.rectTransform.pivot = Vector2.zero;
            summary.alignment = TextAnchor.MiddleLeft;
            summary.gameObject.AddComponent<Outline>().effectColor = new Color(0.02f, 0.04f, 0.03f);
            var panel = new GameObject("PermanentUpgrades", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas, false);
            var full = panel.GetComponent<RectTransform>();
            full.anchorMin = Vector2.zero;
            full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.02f, 0.06f, 0.05f, 0.98f);
            PrototypeRelicUiBuilder.Text("Title", panel.transform, Vector2.one * 0.5f,
                new Vector2(0f, 255f), new Vector2(1100f, 50f), 32).text = "ALTARE DEI SEMI";
            var balance = PrototypeRelicUiBuilder.Text("UpgradeBalance", panel.transform, Vector2.one * 0.5f,
                new Vector2(0f, 203f), new Vector2(1000f, 40f), 23);
            var labels = new Text[4];
            var buttons = new Button[5];
            for (int i = 0; i < 5; i++)
            {
                var obj = new GameObject("UpgradeOption_" + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button));
                obj.transform.SetParent(panel.transform, false);
                var rect = obj.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
                rect.anchoredPosition = new Vector2(0f, i == 4 ? -270f : 120f - i * 87f);
                rect.sizeDelta = new Vector2(i == 4 ? 400f : 940f, i == 4 ? 52f : 74f);
                obj.GetComponent<Image>().color = Color.white;
                buttons[i] = obj.GetComponent<Button>();
                buttons[i].targetGraphic = obj.GetComponent<Image>();
                var colors = buttons[i].colors;
                colors.normalColor = new Color(0.12f, 0.29f, 0.21f);
                colors.highlightedColor = colors.selectedColor = new Color(0.25f, 0.53f, 0.35f);
                colors.disabledColor = new Color(0.07f, 0.12f, 0.09f);
                buttons[i].colors = colors;
                buttons[i].navigation = new Navigation { mode = Navigation.Mode.Vertical };
                var label = PrototypeRelicUiBuilder.Text("Label", obj.transform, Vector2.one * 0.5f,
                    Vector2.zero, rect.sizeDelta - new Vector2(20f, 8f), 20);
                if (i < 4) labels[i] = label;
                else label.text = "5 · Torna al villaggio";
            }
            var feedback = PrototypeRelicUiBuilder.Text("UpgradeFeedback", panel.transform, Vector2.one * 0.5f,
                new Vector2(0f, -205f), new Vector2(1100f, 40f), 19);
            PrototypeRelicUiBuilder.Text("Help", panel.transform, Vector2.one * 0.5f,
                new Vector2(0f, -320f), new Vector2(1100f, 30f), 17)
                .text = "1 / 2 / 3 / 4 per acquistare · clic · D-pad e tasto Sud · Esc o tasto Est per uscire";
            controller.AddComponent<VillageProgressionController>().Configure(altar, panel, balance, feedback, summary, labels, buttons);
            panel.SetActive(false);
        }
    }
}

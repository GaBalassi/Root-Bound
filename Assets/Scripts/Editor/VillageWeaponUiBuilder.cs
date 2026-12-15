using Rootbound.Core;
using Rootbound.Player;
using Rootbound.World;
using UnityEngine;
using UnityEngine.UI;

namespace Rootbound.Editor
{
    internal static class VillageWeaponUiBuilder
    {
        internal static void Configure(GameObject controller, RootboundArtLibrary art, Transform world, Transform canvas, PlayerController2D player)
        {
            var sprite = MovementPrototypeSceneBuilder.CreateSprite("WeaponRack", art.weaponRack,
                new Vector3(21.5f, 2f, 0f), RootboundLayers.SortProps, world);
            sprite.sortingOrder = 5;
            var rack = sprite.gameObject.AddComponent<InteractableStation>();
            var panel = new GameObject("VillageWeapons", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas, false);
            var full = panel.GetComponent<RectTransform>();
            full.anchorMin = Vector2.zero;
            full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.02f, 0.06f, 0.05f, 0.98f);
            PrototypeRelicUiBuilder.Text("Title", panel.transform, Vector2.one * 0.5f,
                new Vector2(0f, 255f), new Vector2(1100f, 50f), 32).text = "RASTRELLIERA DELLE ARMI";
            var balance = PrototypeRelicUiBuilder.Text("WeaponBalance", panel.transform, Vector2.one * 0.5f,
                new Vector2(0f, 203f), new Vector2(1000f, 40f), 23);
            var labels = new Text[3];
            var buttons = new Button[4];
            for (int i = 0; i < buttons.Length; i++)
            {
                var obj = new GameObject("WeaponOption_" + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button));
                obj.transform.SetParent(panel.transform, false);
                var rect = obj.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
                rect.anchoredPosition = new Vector2(0f, i == 3 ? -250f : 105f - i * 105f);
                rect.sizeDelta = new Vector2(i == 3 ? 400f : 1060f, i == 3 ? 52f : 88f);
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
                if (i < 3) labels[i] = label;
                else label.text = "4 · Torna al villaggio";
            }
            var feedback = PrototypeRelicUiBuilder.Text("WeaponFeedback", panel.transform, Vector2.one * 0.5f,
                new Vector2(0f, -190f), new Vector2(1160f, 55f), 19);
            PrototypeRelicUiBuilder.Text("Help", panel.transform, Vector2.one * 0.5f,
                new Vector2(0f, -315f), new Vector2(1100f, 30f), 17)
                .text = "1 / 2 / 3 per scegliere · clic · D-pad e tasto Sud · Esc o tasto Est per uscire";
            controller.AddComponent<VillageWeaponController>().Configure(rack, player, panel, balance, feedback, labels, buttons);
            panel.SetActive(false);
        }
    }
}

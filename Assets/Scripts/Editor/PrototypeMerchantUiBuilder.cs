using Rootbound.Core;
using Rootbound.Player;
using Rootbound.Visuals;
using Rootbound.World;
using UnityEngine;
using UnityEngine.UI;

namespace Rootbound.Editor
{
    internal static class PrototypeMerchantUiBuilder
    {
        internal static InteractableStation Configure(GameObject controller, RootboundArtLibrary art,
            PlayerController2D player, Transform canvas)
        {
            var merchant = new GameObject("TrainingMerchant");
            merchant.transform.position = new Vector3(31f, 2f, 0f);
            merchant.layer = RootboundLayers.Interactable;
            var renderer = merchant.AddComponent<SpriteRenderer>();
            renderer.sprite = art.merchantNpcFrames[0];
            renderer.sortingLayerName = RootboundLayers.SortProps;
            renderer.sortingOrder = 5;
            merchant.AddComponent<SpriteSheetAnimator>();
            var station = merchant.AddComponent<InteractableStation>();
            var collider = merchant.GetComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(2.2f, 2.4f);
            collider.offset = new Vector2(0f, 1.1f);

            var panel = new GameObject("MerchantShop", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas, false);
            var full = panel.GetComponent<RectTransform>();
            full.anchorMin = Vector2.zero;
            full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.015f, 0.04f, 0.03f, 0.96f);
            PrototypeRelicUiBuilder.Text("Title", panel.transform, Vector2.one * 0.5f,
                new Vector2(0f, 232f), new Vector2(1000f, 50f), 30).text = "MERCANTE DELLA FORESTA";
            var balance = PrototypeRelicUiBuilder.Text("MerchantBalance", panel.transform, Vector2.one * 0.5f,
                new Vector2(0f, 178f), new Vector2(1000f, 40f), 22);
            string[] labels =
            {
                $"1 · Cura +4 HP — {PrototypeMerchantController.HealPrice} monete",
                $"2 · Reliquia a scelta fra tre carte — {PrototypeMerchantController.RelicPrice} monete",
                $"3 · Sacchetto di Semi Magici (+4) — {PrototypeMerchantController.SeedsPrice} monete",
                "4 · Torna al percorso"
            };
            var buttons = new Button[4];
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = new GameObject("MerchantOption_" + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button));
                button.transform.SetParent(panel.transform, false);
                var rect = button.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
                rect.anchoredPosition = new Vector2(0f, 100f - i * 64f);
                rect.sizeDelta = new Vector2(720f, 52f);
                button.GetComponent<Image>().color = Color.white;
                buttons[i] = button.GetComponent<Button>();
                buttons[i].targetGraphic = button.GetComponent<Image>();
                var colors = buttons[i].colors;
                colors.normalColor = new Color(0.10f, 0.25f, 0.19f);
                colors.highlightedColor = colors.selectedColor = new Color(0.22f, 0.48f, 0.32f);
                colors.disabledColor = new Color(0.08f, 0.11f, 0.10f);
                colors.pressedColor = new Color(0.10f, 0.36f, 0.20f);
                buttons[i].colors = colors;
                buttons[i].navigation = new Navigation { mode = Navigation.Mode.Vertical };
                PrototypeRelicUiBuilder.Text("Label", button.transform, Vector2.one * 0.5f,
                    Vector2.zero, new Vector2(700f, 50f), 21).text = labels[i];
            }
            var feedback = PrototypeRelicUiBuilder.Text("MerchantFeedback", panel.transform, Vector2.one * 0.5f,
                new Vector2(0f, -166f), new Vector2(1000f, 60f), 20);
            PrototypeRelicUiBuilder.Text("Help", panel.transform, Vector2.one * 0.5f,
                new Vector2(0f, -230f), new Vector2(1000f, 50f), 17)
                .text = "1 / 2 / 3 / 4 · clic · D-pad su/giù e A\nEsc o B sul gamepad per uscire · R per ricominciare";
            controller.AddComponent<PrototypeMerchantController>().Configure(art, player, station, panel, balance, feedback, buttons);
            panel.SetActive(false);
            return station;
        }
    }
}

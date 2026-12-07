using Rootbound.Core;
using Rootbound.Player;
using Rootbound.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Rootbound.Editor
{
    internal static class PrototypeRelicUiBuilder
    {
        internal static void Configure(GameObject controller, RootboundArtLibrary art,
            PlayerController2D player, Transform canvas)
        {
            controller.AddComponent<PrototypeMenuPause>().Configure(player);
            if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            var status = Text("RelicStatus", canvas, new Vector2(0f, 0f), new Vector2(20f, 76f), new Vector2(1240f, 40f), 18);
            status.rectTransform.pivot = Vector2.zero;
            status.alignment = TextAnchor.MiddleLeft;
            status.gameObject.AddComponent<Outline>().effectColor = new Color(0.02f, 0.06f, 0.04f);

            var backdrop = new GameObject("RelicDraft", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(canvas, false);
            var full = backdrop.GetComponent<RectTransform>();
            full.anchorMin = Vector2.zero;
            full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(0.015f, 0.04f, 0.03f, 0.96f);
            Text("Title", backdrop.transform, Vector2.one * 0.5f, new Vector2(0f, 210f), new Vector2(1000f, 50f), 30)
                .text = "SCEGLI UNA RELIQUIA";
            Text("Help", backdrop.transform, Vector2.one * 0.5f, new Vector2(0f, 166f), new Vector2(1000f, 35f), 18)
                .text = "1 / 2 / 3 · clic su una carta · D-pad e A sul gamepad";

            var labels = new Text[3];
            var icons = new Image[3];
            var buttons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                var card = new GameObject("RelicCard_" + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button));
                card.transform.SetParent(backdrop.transform, false);
                var rect = card.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
                rect.anchoredPosition = new Vector2((i - 1) * 308f, -10f);
                rect.sizeDelta = new Vector2(284f, 286f);
                card.GetComponent<Image>().color = Color.white;
                buttons[i] = card.GetComponent<Button>();
                buttons[i].targetGraphic = card.GetComponent<Image>();
                var colors = buttons[i].colors;
                colors.normalColor = new Color(0.10f, 0.23f, 0.18f);
                colors.highlightedColor = colors.selectedColor = new Color(0.22f, 0.48f, 0.32f);
                colors.pressedColor = new Color(0.10f, 0.36f, 0.20f);
                buttons[i].colors = colors;
                var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                icon.transform.SetParent(card.transform, false);
                var iconRect = icon.GetComponent<RectTransform>();
                iconRect.anchorMin = iconRect.anchorMax = Vector2.one * 0.5f;
                iconRect.anchoredPosition = new Vector2(0f, 88f);
                iconRect.sizeDelta = new Vector2(58f, 58f);
                icons[i] = icon.GetComponent<Image>();
                icons[i].preserveAspect = true;
                icons[i].raycastTarget = false;
                labels[i] = Text("Description", card.transform, Vector2.one * 0.5f,
                    new Vector2(0f, -24f), new Vector2(254f, 150f), 18);
                labels[i].alignment = TextAnchor.UpperCenter;
                Text("Choose", card.transform, Vector2.one * 0.5f, new Vector2(0f, -119f), new Vector2(240f, 30f), 19)
                    .text = (i + 1) + " · SCEGLI";
            }
            for (int i = 0; i < 3; i++)
                buttons[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = buttons[(i + 2) % 3],
                    selectOnRight = buttons[(i + 1) % 3]
                };
            Text("RestartHint", backdrop.transform, Vector2.one * 0.5f, new Vector2(0f, -198f), new Vector2(950f, 40f), 18)
                .text = "La prova è in pausa durante la scelta. R per ricominciare.";
            controller.AddComponent<PrototypeRelicController>().Configure(art, player, backdrop, status, labels, icons, buttons);
            backdrop.SetActive(false);
        }

        internal static Text Text(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int fontSize)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = obj.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.85f, 1f, 0.87f);
            text.raycastTarget = false;
            return text;
        }
    }
}

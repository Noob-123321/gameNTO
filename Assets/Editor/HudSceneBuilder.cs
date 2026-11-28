using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Glubina.EditorTools
{
    /// <summary>
    /// Р Р°Р·РѕРІР°СЏ Р°РІС‚РѕСЂСЃРєР°СЏ СЃР±РѕСЂРєР° HUD РІ СЃС†РµРЅРµ asd. РЎРєСЂРёРїС‚ СЂРµРґР°РєС‚РѕСЂРЅС‹Р№: РІ Р±РёР»Рґ РЅРµ РїРѕРїР°РґР°РµС‚,
    /// РІ СЂР°РЅС‚Р°Р№РјРµ РЅРёС‡РµРіРѕ РЅРµ СЃРѕР·РґР°С‘С‚. Р—Р°РїСѓСЃРє: Tools/Glubina/Rebuild HUD In Scene.
    /// </summary>
    public static class HudSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/asd.unity";
        private const string RootName = "HUD_Canvas";

        private static readonly Color Accent = new Color(0.66f, 0.85f, 0.45f);
        private static readonly Color Dim = new Color(0.78f, 0.81f, 0.83f);
        private static readonly Color Faint = new Color(0.6f, 0.63f, 0.66f);
        private static readonly Color Warn = new Color(0.95f, 0.72f, 0.25f);

        [MenuItem("Tools/Glubina/Rebuild HUD In Scene")]
        public static void Rebuild()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // РЎС‚Р°СЂСѓСЋ РєРѕСЂР·РёРЅСѓ СѓР±РёСЂР°РµРј С†РµР»РёРєРѕРј, С‡С‚РѕР±С‹ РЅРµ РїР»РѕРґРёС‚СЊ РґСѓР±Р»Рё.
            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // ---- РљРѕСЂРµРЅСЊ ----
            var root = new GameObject(RootName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // ---- РЎС‚СЂРѕРєР° Р·Р°РґР°С‡Рё: РїСЂР°РІС‹Р№ РІРµСЂС… ----
            var objective = NewRect(root.transform, "Objective", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -24f), new Vector2(520f, 64f), new Vector2(1f, 1f));
            objective.gameObject.AddComponent<CanvasGroup>();
            var objLine = NewImage(objective, "Divider", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -1f), new Vector2(520f, 1f), new Vector2(0f, 1f), WithAlpha(Accent, 0.55f));
            objLine.raycastTarget = false;
            NewText(objective, "ObjectiveLabel", "", 20, TextAnchor.UpperLeft,
                new Vector2(0f, -14f), new Vector2(520f, 48f), Dim, font);

            // ---- РЎС‚СЂРѕРєР° РЅР°РІРµРґРµРЅРёСЏ: РЅРёР· РїРѕ С†РµРЅС‚СЂСѓ ----
            var hover = NewText(root.transform, "HoverLabel", "", 18, TextAnchor.LowerCenter,
                new Vector2(0f, 26f), new Vector2(980f, 54f), Dim, font);
            var hrt = hover.rectTransform;
            hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0f);
            hrt.pivot = new Vector2(0.5f, 0f);
            hrt.anchoredPosition = new Vector2(0f, 26f);
            hover.horizontalOverflow = HorizontalWrapMode.Wrap;
            hover.verticalOverflow = VerticalWrapMode.Overflow;
            hover.gameObject.SetActive(false);

            // ---- Р›РѕРі: Р»РµРІС‹Р№ РЅРёР·, СЃРµРјСЊ РіРѕС‚РѕРІС‹С… СЃС‚СЂРѕРє ----
            var log = NewRect(root.transform, "Log", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(24f, 24f), new Vector2(520f, 220f), new Vector2(0f, 0f));
            for (int i = 0; i < 7; i++)
            {
                var line = NewText(log, "LogLine" + i, "", 19, TextAnchor.UpperLeft,
                    new Vector2(8f, -10f), new Vector2(492f, 24f), Dim, font);
                line.gameObject.SetActive(false);
            }

            // ---- РџР°РЅРµР»СЊ РїРѕРјРѕС‰РЅРёРєР°: РїСЂР°РІС‹Р№ РЅРёР· ----
            var assistant = NewRect(root.transform, "Assistant", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 26f), new Vector2(520f, 132f), new Vector2(1f, 0f));
            var asLine = NewImage(assistant, "Divider", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(520f, 1f), new Vector2(0f, 1f), WithAlpha(Accent, 0.55f));
            asLine.raycastTarget = false;
            NewText(assistant, "Title", "Р‘РћР Рў-Р‘РћРў В· РљРћРќРўР РћР›Р¬ Р¦РРљР›Рђ", 15, TextAnchor.UpperLeft,
                new Vector2(0f, -12f), new Vector2(520f, 20f), Accent, font);
            NewText(assistant, "Text", "РџСЂРѕРІРµСЂСЏСЋ СЃРёСЃС‚РµРјС‹ РѕС‚СЃРµРєР°...", 18, TextAnchor.UpperLeft,
                new Vector2(0f, -38f), new Vector2(520f, 58f), Dim, font);
            NewFlatButton(assistant, "HintButton", "РџРѕРґСЃРєР°Р·Р°С‚СЊ", new Vector2(0f, -104f), new Vector2(160f, 28f), font);

            // ---- РћР±СѓС‡РµРЅРёРµ: С†РµРЅС‚СЂ, РІС‹РєР»СЋС‡РµРЅРѕ РґРѕ СЃС‚Р°СЂС‚Р° ----
            var tutorial = NewImageRect(root.transform, "Tutorial", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 320f), new Vector2(0.5f, 0.5f), new Color(0.04f, 0.05f, 0.06f, 0.95f));
            tutorial.raycastTarget = true;
            NewText(tutorial.rectTransform, "Title", "РљРђРљ РР“Р РђРўР¬", 26, TextAnchor.UpperLeft,
                new Vector2(28f, -20f), new Vector2(500f, 32f), Accent, font);
            var body = NewText(tutorial.rectTransform, "Body",
                "РњС‹С€СЊ. РљСЂР°Р№ СЌРєСЂР°РЅР° вЂ” РѕСЃРјРѕС‚СЂРµС‚СЊСЃСЏ, РєР»РёРє РїРѕ РїСЂРµРґРјРµС‚Сѓ вЂ” РґРµР№СЃС‚РІРёРµ.\n\n" +
                "РљРёСЃР»РѕСЂРѕРґ СѓС…РѕРґРёС‚ РІСЃРµРіРґР°. Р’РµРЅС‚РёР»СЊ РґР°С‘С‚ РІРѕР·РґСѓС…, РЅРѕ СЃР°Р¶Р°РµС‚ РґР°РІР»РµРЅРёРµ.\n" +
                "Р РµР°РєС‚РѕСЂ РЅРµ Р·Р°РїСѓСЃС‚РёС‚СЃСЏ, РїРѕРєР° РґР°РІР»РµРЅРёРµ РјР°Р»Рѕ.\n" +
                "Р”РѕРєСѓРјРµРЅС‚С‹ вЂ” С†РёС„СЂС‹ РєРѕРґР°. РЎРµР№С„, С€Р»СЋР·, РІС‹С…РѕРґ.\n" +
                "РќР° С‰РёС‚РєРµ Р»Р°РјРїС‹: РіРѕСЂСЏС‚ РІСЃРµ вЂ” Р·Р°РїР°СЃ РїРѕР»РЅС‹Р№, РіР°СЃРЅСѓС‚ РїРѕ РѕРґРЅРѕР№ вЂ” РєРѕРЅС‡Р°РµС‚СЃСЏ.",
                20, TextAnchor.UpperLeft, new Vector2(28f, -58f), new Vector2(804f, 210f), Dim, font);
            body.lineSpacing = 1.12f;
            var footer = NewText(tutorial.rectTransform, "Footer", "Р©РµР»С‡РѕРє вЂ” РЅР°С‡Р°С‚СЊ. РџРѕРґСЃРєР°Р·РєСѓ РґР°СЃС‚ РїРѕРјРѕС‰РЅРёРє РІ РѕС‚СЃРµРєРµ.",
                17, TextAnchor.MiddleCenter, new Vector2(0f, 14f), new Vector2(804f, 24f), Faint, font);
            footer.rectTransform.anchorMin = footer.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            footer.rectTransform.pivot = new Vector2(0.5f, 0f);
            footer.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            tutorial.gameObject.SetActive(false);

            // ---- Р—Р°С‚РµРјРЅРµРЅРёРµ Рё Р·Р°РјРѕРє ----
            var shade = NewImageRect(root.transform, "KeypadShade", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), new Color(0.02f, 0.03f, 0.04f, 0.62f));
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.offsetMin = Vector2.zero;
            shade.rectTransform.offsetMax = Vector2.zero;
            shade.raycastTarget = true;
            shade.gameObject.SetActive(false);

            var keypad = NewRect(root.transform, "Keypad", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(420f, 600f), new Vector2(0.5f, 0.5f));
            var kdLine = NewImage(keypad, "Divider", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(300f, 1f), new Vector2(0.5f, 1f), WithAlpha(Accent, 0.5f));
            kdLine.raycastTarget = false;
            NewText(keypad, "Title", "РљРѕРґРѕРІС‹Р№ Р·Р°РјРѕРє", 19, TextAnchor.UpperCenter,
                new Vector2(0f, -18f), new Vector2(390f, 26f), Dim, font);
            var disp = NewText(keypad, "Display", "", 56, TextAnchor.UpperCenter,
                new Vector2(0f, -54f), new Vector2(390f, 76f), Accent, font);
            disp.rectTransform.anchorMin = disp.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            disp.rectTransform.pivot = new Vector2(0.5f, 1f);
            disp.rectTransform.anchoredPosition = new Vector2(0f, -54f);

            // РЎР»РѕС‚С‹ РїРѕРґ С†РёС„СЂС‹ РєРѕРґР°: С‚СЂРё С‚РѕРЅРєРёРµ Р»РёРЅРёРё.
            float slotWidth = 54f, gap = 22f;
            float totalWidth = 3 * slotWidth + 2 * gap;
            for (int i = 0; i < 3; i++)
            {
                var slot = NewImage(keypad, "Slot_" + i, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(-totalWidth * 0.5f + slotWidth * 0.5f + i * (slotWidth + gap), -136f),
                    new Vector2(slotWidth, 2f), new Vector2(0.5f, 1f), WithAlpha(Accent, 0.45f));
                slot.raycastTarget = false;
            }

            NewText(keypad, "Hint", "Р¦РёС„СЂС‹ вЂ” РІ РЅР°Р№РґРµРЅРЅС‹С… РґРѕРєСѓРјРµРЅС‚Р°С…", 15, TextAnchor.UpperCenter,
                new Vector2(0f, -152f), new Vector2(390f, 22f), Faint, font);

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "OK" };
            for (int i = 0; i < keys.Length; i++)
            {
                int col = i % 3, row = i / 3;
                NewKeyButton(keypad, "Key_" + keys[i], keys[i],
                    new Vector2(-130f + col * 130f, -196f - row * 88f), font);
            }
            NewFlatButton(keypad, "CloseButton", "Р—Р°РєСЂС‹С‚СЊ", new Vector2(130f, -572f), new Vector2(180f, 30f), font,
                TextAnchor.MiddleLeft);
            keypad.gameObject.SetActive(false);

            // ---- Р¤РёРЅР°Р» ----
            var ending = NewImageRect(root.transform, "Ending", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), new Color(0.02f, 0.03f, 0.04f, 0.92f));
            ending.rectTransform.anchorMin = Vector2.zero;
            ending.rectTransform.anchorMax = Vector2.one;
            ending.rectTransform.offsetMin = Vector2.zero;
            ending.rectTransform.offsetMax = Vector2.zero;
            ending.raycastTarget = true;

            var box = NewRect(ending.rectTransform, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(800f, 400f), new Vector2(0.5f, 0.5f));
            var eLine = NewImage(box, "Divider", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(320f, 1f), new Vector2(0.5f, 1f), WithAlpha(Accent, 0.55f));
            eLine.raycastTarget = false;
            var title = NewText(box, "Title", "Р’С‹ РІС‹Р±СЂР°Р»РёСЃСЊ", 40, TextAnchor.UpperCenter,
                new Vector2(0f, -36f), new Vector2(740f, 54f), Accent, font);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -36f);
            var ebody = NewText(box, "Body", "", 21, TextAnchor.UpperCenter,
                new Vector2(0f, -104f), new Vector2(720f, 150f), Dim, font);
            ebody.rectTransform.anchorMin = new Vector2(0f, 1f);
            ebody.rectTransform.anchorMax = new Vector2(1f, 1f);
            ebody.rectTransform.pivot = new Vector2(0.5f, 1f);
            ebody.rectTransform.anchoredPosition = new Vector2(0f, -104f);
            ebody.lineSpacing = 1.15f;
            NewFlatButton(box, "RestartButton", "РќР°С‡Р°С‚СЊ Р·Р°РЅРѕРІРѕ", new Vector2(310f, -288f), new Vector2(200f, 30f), font);
            ending.gameObject.SetActive(false);

            // ---- РџРѕРґРїРёСЃСЊ РґРµРјРѕ Рё РІСЃРїС‹С€РєР° ----
            var demo = NewText(root.transform, "DemoCaption", "", 26, TextAnchor.LowerCenter,
                new Vector2(0f, 96f), new Vector2(1200f, 40f), new Color(1f, 0.94f, 0.7f), font);
            demo.rectTransform.anchorMin = new Vector2(0f, 0f);
            demo.rectTransform.anchorMax = new Vector2(1f, 0f);
            demo.rectTransform.pivot = new Vector2(0.5f, 0f);
            demo.rectTransform.anchoredPosition = new Vector2(0f, 96f);
            demo.gameObject.SetActive(false);

            var flash = NewImageRect(root.transform, "Flash", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), new Color(0f, 0f, 0f, 0f));
            flash.rectTransform.anchorMin = Vector2.zero;
            flash.rectTransform.anchorMax = Vector2.one;
            flash.rectTransform.offsetMin = Vector2.zero;
            flash.rectTransform.offsetMax = Vector2.zero;
            flash.raycastTarget = false;
            flash.gameObject.SetActive(false);

            // EventSystem: РєР»РёРєРё РјС‹С€СЊСЋ РґРѕР»Р¶РЅС‹ РґРѕС…РѕРґРёС‚СЊ РґРѕ РєРЅРѕРїРѕРє.
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem),
                    typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[HUD] РРµСЂР°СЂС…РёСЏ " + RootName + " СЃРѕР±СЂР°РЅР° РІ СЃС†РµРЅРµ asd Рё СЃРѕС…СЂР°РЅРµРЅР°.");
        }

        // ---------- РїРѕРјРѕС‰РЅРёРєРё ----------

        private static RectTransform NewRect(Transform parent, string name, Vector2 aMin, Vector2 aMax,
            Vector2 pos, Vector2 size, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Image NewImageRect(Transform parent, string name, Vector2 aMin, Vector2 aMax,
            Vector2 pos, Vector2 size, Vector2 pivot, Color color)
        {
            var rt = NewRect(parent, name, aMin, aMax, pos, size, pivot);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private static Image NewImage(Transform parent, string name, Vector2 aMin, Vector2 aMax,
            Vector2 pos, Vector2 size, Vector2 pivot, Color color)
        {
            var rt = NewRect(parent, name, aMin, aMax, pos, size, pivot);
            return rt.gameObject.AddComponent<Image>();
        }

        private static Text NewText(Transform parent, string name, string text, int size, TextAnchor anchor,
            Vector2 pos, Vector2 size2, Color color, Font font)
        {
            var rt = NewRect(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size2, new Vector2(0f, 1f));
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        private static Button NewFlatButton(Transform parent, string name, string label, Vector2 pos,
            Vector2 size, Font font, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var rt = NewRect(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size, new Vector2(0f, 1f));
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0f);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0f);
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.06f);
            colors.pressedColor = new Color(1f, 1f, 1f, 0.12f);
            colors.selectedColor = new Color(1f, 1f, 1f, 0f);
            colors.fadeDuration = 0.08f;
            b.colors = colors;

            var underline = NewImage(rt, "Underline", new Vector2(0f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(0f, 1f), new Vector2(0.5f, 0f), WithAlpha(Accent, 0.5f));
            underline.raycastTarget = false;

            var t = NewText(rt, "Text", label, 18, anchor, Vector2.zero, size, Accent, font);
            var trt = t.rectTransform;
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.offsetMin = new Vector2(0f, 2f);
            trt.offsetMax = Vector2.zero;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return b;
        }

        private static Button NewKeyButton(Transform parent, string name, string label, Vector2 pos, Font font)
        {
            var rt = NewRect(parent, name, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos,
                new Vector2(112f, 68f), new Vector2(0.5f, 1f));
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.03f);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.78f, 0.92f, 0.7f);
            colors.pressedColor = new Color(0.62f, 0.8f, 0.55f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            b.colors = colors;

            Color edge = new Color(0.75f, 0.79f, 0.8f, 0.28f);
            var e1 = NewImage(rt, "EdgeTop", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), edge);
            var e2 = NewImage(rt, "EdgeBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), edge);
            var e3 = NewImage(rt, "EdgeLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), edge);
            var e4 = NewImage(rt, "EdgeRight", new Vector2(1f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), edge);
            e1.raycastTarget = e2.raycastTarget = e3.raycastTarget = e4.raycastTarget = false;

            var t = NewText(rt, "Text", label, label.Length > 1 ? 20 : 34, TextAnchor.MiddleCenter,
                Vector2.zero, new Vector2(112f, 68f), label.Length > 1 ? Dim : Color.white, font);
            var trt = t.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = Vector2.zero;
            return b;
        }

        private static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Glubina.EditorTools
{
    /// <summary>
    /// Р Р°Р·РѕРІР°СЏ Р°РІС‚РѕСЂСЃРєР°СЏ СЃР±РѕСЂРєР° РјРµРЅСЋ РІ СЃС†РµРЅРµ Menu. РЎРєСЂРёРїС‚ СЂРµРґР°РєС‚РѕСЂРЅС‹Р№, РІ СЂР°РЅС‚Р°Р№РјРµ РЅРµ СЂР°Р±РѕС‚Р°РµС‚.
    /// Р—Р°РїСѓСЃРє: Tools/Glubina/Rebuild Menu In Scene.
    /// </summary>
    public static class MenuSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Menu.unity";
        private const string RootName = "Menu_Canvas";

        [MenuItem("Tools/Glubina/Rebuild Menu In Scene")]
        public static void Rebuild()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            var root = new GameObject(RootName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Р—Р°РіРѕР»РѕРІРѕРє РёРіСЂС‹.
            var title = NewRect(root.transform, "Title", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 130f), new Vector2(1200f, 220f), new Vector2(0.5f, 0.5f));
            var titleText = title.gameObject.AddComponent<Text>();
            titleText.font = font;
            titleText.text = "Р“Р»СѓР±РёРЅР°";
            titleText.fontSize = 110;
            titleText.fontStyle = FontStyle.Bold;
            titleText.color = new Color(0.92f, 0.95f, 1f);
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            titleText.verticalOverflow = VerticalWrapMode.Overflow;
            titleText.raycastTarget = false;
            var sh = title.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.7f);
            sh.effectDistance = new Vector2(2f, -2f);

            NewMenuButton(root.transform, "PlayButton", "РРіСЂР°С‚СЊ", new Vector2(0f, -30f), font);
            NewMenuButton(root.transform, "QuitButton", "Р’С‹Р№С‚Рё", new Vector2(0f, -140f), font);

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                // РњРѕРґСѓР»СЊ РІРІРѕРґР° РЅР°Р·РЅР°С‡Р°РµС‚СЃСЏ РІ РёРЅСЃРїРµРєС‚РѕСЂРµ СЃС†РµРЅС‹; Р·РґРµСЃСЊ С‚РѕР»СЊРєРѕ СЃР°Рј EventSystem.
                new GameObject("EventSystem", typeof(EventSystem));
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Menu] РРµСЂР°СЂС…РёСЏ " + RootName + " СЃРѕР±СЂР°РЅР° Рё СЃРѕС…СЂР°РЅРµРЅР°.");
        }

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

        private static void NewMenuButton(Transform parent, string name, string label, Vector2 pos, Font font)
        {
            var rt = NewRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos, new Vector2(460f, 88f), new Vector2(0.5f, 0.5f));

            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0.13f, 0.15f, 0.18f, 0.95f);

            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.72f, 0.78f, 0.85f);
            colors.pressedColor = new Color(0.5f, 0.56f, 0.62f);
            colors.selectedColor = Color.white;
            b.colors = colors;

            var t = NewRect(rt, "Text", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            t.offsetMin = Vector2.zero;
            t.offsetMax = Vector2.zero;
            var text = t.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = label;
            text.fontSize = 38;
            text.color = new Color(0.92f, 0.95f, 1f);
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
        }
    }
}


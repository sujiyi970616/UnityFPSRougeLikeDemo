using UnityEngine;
using UnityEngine.UI;
using FPSRougeLike.Core;

namespace FPSRougeLike.Application
{
    /// <summary>
    /// 通用 UI 构建器 —— 提供菜单/HUD 的代码生成工具方法。
    /// 从原 GameLoopManager 提取。
    /// </summary>
    public static class UIBuilder
    {
        private static Font _cachedFont;

        public static Font GetFont()
        {
            if (_cachedFont == null)
                _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return _cachedFont;
        }

        /// <summary>创建 ScreenSpaceOverlay Canvas。</summary>
        public static Canvas CreateOverlayCanvas(string name = "MenuCanvas", int sortingOrder = 100)
        {
            var go = new GameObject(name);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = sortingOrder;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        /// <summary>创建 Text 元素。</summary>
        public static Text MakeText(GameObject parent, string text, int size, Color color, Vector2 anchor,
            Vector2? pivot = null, Vector2? sizeDelta = null, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent.transform, false);
            var txt = go.AddComponent<Text>();
            txt.text = text;
            txt.font = GetFont();
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = alignment;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.sizeDelta = sizeDelta ?? new Vector2(600f, 80f);
            rt.anchoredPosition = Vector2.zero;
            return txt;
        }

        /// <summary>创建 Button 元素。</summary>
        public static Button MakeButton(GameObject parent, string text, Vector2 anchor,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Btn_" + text);
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.2f, 0.2f, 0.35f, 1f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(320f, 60f);
            rt.anchoredPosition = Vector2.zero;

            var colors = btn.colors;
            colors.normalColor = new Color(0.2f, 0.2f, 0.35f);
            colors.highlightedColor = new Color(0.3f, 0.3f, 0.5f);
            colors.pressedColor = new Color(0.15f, 0.15f, 0.25f);
            btn.colors = colors;

            var label = new GameObject("Label");
            label.transform.SetParent(go.transform, false);
            var ltxt = label.AddComponent<Text>();
            ltxt.text = text;
            ltxt.font = GetFont();
            ltxt.fontSize = 28;
            ltxt.color = Color.white;
            ltxt.alignment = TextAnchor.MiddleCenter;
            var lrt = label.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.sizeDelta = Vector2.zero;

            return btn;
        }

        /// <summary>创建带标签的滑动条。</summary>
        public static void MakeSlider(GameObject parent, string label, float value, float min, float max,
            Vector2 anchor, System.Action<float> onChanged)
        {
            var font = GetFont();

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(parent.transform, false);
            var ltxt = labelGo.AddComponent<Text>();
            ltxt.text = $"{label}: {value:F2}";
            ltxt.font = font; ltxt.fontSize = 24; ltxt.color = Color.white;
            ltxt.alignment = TextAnchor.MiddleCenter;
            var lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = lrt.anchorMax = anchor;
            lrt.pivot = new Vector2(0.5f, 0.5f);
            lrt.sizeDelta = new Vector2(500f, 30f);

            var bgGo = new GameObject("SliderBG");
            bgGo.transform.SetParent(parent.transform, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.2f, 0.2f, 0.3f);
            var bgrt = bgGo.GetComponent<RectTransform>();
            bgrt.anchorMin = bgrt.anchorMax = anchor;
            bgrt.pivot = new Vector2(0.5f, 0.5f);
            bgrt.sizeDelta = new Vector2(400f, 20f);
            bgrt.anchoredPosition = new Vector2(0f, -35f);

            var fillGo = new GameObject("SliderFill");
            fillGo.transform.SetParent(bgGo.transform, false);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = new Color(0.3f, 0.5f, 1f);
            var frt = fillGo.GetComponent<RectTransform>();
            frt.pivot = new Vector2(0f, 0.5f);
            frt.anchorMin = new Vector2(0f, 0.5f); frt.anchorMax = new Vector2(0f, 0.5f);
            frt.sizeDelta = new Vector2(0f, 16f);
            frt.anchoredPosition = Vector2.zero;

            float t = Mathf.InverseLerp(min, max, value);
            frt.sizeDelta = new Vector2(t * 400f, 16f);

            var sliderCtrl = bgGo.AddComponent<UI.SliderDrag>();
            sliderCtrl.Setup(min, max, value, t2 => {
                frt.sizeDelta = new Vector2(t2 * 400f, 16f);
                ltxt.text = $"{label}: {Mathf.Lerp(min, max, t2):F2}";
                onChanged?.Invoke(Mathf.Lerp(min, max, t2));
            });
        }

        /// <summary>创建 HUD 文本元素。</summary>
        public static Text MakeHUDText(GameObject parent, string name, string text, int fontSize, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 sz, Vector2? pos = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor;
            rt.pivot = pivot; rt.sizeDelta = sz;
            rt.anchoredPosition = pos ?? Vector2.zero;
            var txt = go.AddComponent<Text>();
            txt.text = text; txt.font = GetFont(); txt.fontSize = fontSize;
            txt.color = color; txt.alignment = TextAnchor.MiddleLeft;
            return txt;
        }

        /// <summary>创建 UI Image 元素。</summary>
        public static Image MakeImage(GameObject parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.pivot = pivot; rt.sizeDelta = size; rt.anchoredPosition = pos;
            return go.AddComponent<Image>();
        }
    }
}

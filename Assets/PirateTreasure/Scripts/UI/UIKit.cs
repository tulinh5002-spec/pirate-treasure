using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PirateTreasure
{
    // Bộ hàm dựng giao diện bằng code (khung gỗ, giấy da, nút, chữ, thanh trượt, ô nhập).
    public static class UI
    {
        public static readonly Color Gold = new Color32(255, 214, 107, 255);
        public static readonly Color Ink = new Color32(70, 45, 25, 255);
        public static readonly Color Cream = new Color32(255, 246, 225, 255);
        public static readonly Color Red = new Color32(230, 70, 60, 255);
        public static readonly Color Green = new Color32(110, 220, 120, 255);
        public static readonly Color Dark = new Color32(0, 0, 0, 170);

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // đặt vị trí: anchor (0..1), pivot, vị trí (px) và kích thước (px) trên màn 1920x1080
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size; return rt;
        }

        public static RectTransform Fill(this RectTransform rt, float inset = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset); return rt;
        }

        public static Image Img(Transform parent, string sprite, float border = 0, Color? color = null, string name = "Image")
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite == null ? Res.WhiteSprite() : Res.Sprite(sprite, 100f, null, border);
            if (border > 0) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.5f; }   // khung hiện to gấp đôi cho rõ nét pixel
            img.color = color ?? Color.white;
            img.raycastTarget = false;
            return img;
        }

        public static Image Panel(Transform parent, string kind, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var img = Img(parent, "UI/" + kind, kind == "panel_dark" ? 16 : 24, null, kind);
            img.rectTransform.Place(anchor, pivot, pos, size);
            img.raycastTarget = true;
            return img;
        }

        public static Image Shade(Transform parent, Color c)
        {
            var img = Img(parent, null, 0, c, "Shade");
            img.rectTransform.Fill(); img.raycastTarget = true;
            return img;
        }

        public static Image Background(Transform parent, string sprite)
        {
            var img = Img(parent, "UI/" + sprite, 0, null, "Background");
            img.rectTransform.Fill(); img.raycastTarget = true; img.preserveAspect = false;
            return img;
        }

        public static Text Txt(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool title = false, bool outline = true)
        {
            var rt = Rect("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = title ? Res.Title : Res.Body; t.fontSize = size; t.color = color; t.alignment = align; t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; t.supportRichText = true; t.lineSpacing = 1.05f;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.12f, 0.07f, 0.03f, 0.95f); o.effectDistance = new Vector2(2, -2);
            }
            return t;
        }

        public static Text Label(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 boxSize, TextAnchor align = TextAnchor.MiddleCenter, bool title = false, bool outline = true)
        {
            var t = Txt(parent, text, size, color, align, title, outline);
            t.rectTransform.Place(anchor, pivot, pos, boxSize);
            return t;
        }

        public static Button Btn(Transform parent, string label, bool primary, Action onClick, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize = 30)
        {
            var img = Img(parent, primary ? "UI/btn_gold" : "UI/btn_wood", 16, null, "Button: " + label);
            img.rectTransform.Place(anchor, pivot, pos, size);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors; cb.highlightedColor = new Color(1f, 1f, 0.85f); cb.pressedColor = new Color(0.8f, 0.75f, 0.65f); cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.8f); b.colors = cb;
            var t = Txt(img.transform, label, fontSize, primary ? Ink : Cream, TextAnchor.MiddleCenter, false, !primary);
            t.rectTransform.Fill(4);
            b.onClick.AddListener(() => { Audio.Play(Sfx.Click); onClick?.Invoke(); });
            img.gameObject.AddComponent<ButtonFx>();
            return b;
        }

        public static void SetLabel(this Button b, string text) { var t = b.GetComponentInChildren<Text>(); if (t != null) t.text = text; }

        public static Slider SliderCtl(Transform parent, float value, Action<float> onChange, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var root = Rect("Slider", parent).Place(anchor, pivot, pos, size);
            var bg = Img(root, "UI/bar_frame", 10, null, "Background"); bg.rectTransform.Fill();
            var fillArea = Rect("Fill Area", root).Fill(6);
            var fill = Img(fillArea, null, 0, Gold, "Fill"); fill.rectTransform.Fill();
            var handleArea = Rect("Handle Slide Area", root).Fill(); handleArea.offsetMin = new Vector2(12, 0); handleArea.offsetMax = new Vector2(-12, 0);
            var handle = Img(handleArea, "UI/icon_coin", 0, null, "Handle"); handle.rectTransform.sizeDelta = new Vector2(size.y + 14, 0);
            handle.raycastTarget = true;
            var s = root.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight; s.minValue = 0; s.maxValue = 1; s.value = value;
            s.onValueChanged.AddListener(v => onChange?.Invoke(v));
            return s;
        }

        public static InputField Input(Transform parent, string placeholder, bool password, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var img = Img(parent, "UI/panel_dark", 16, null, "Input");
            img.rectTransform.Place(anchor, pivot, pos, size); img.raycastTarget = true;
            var text = Txt(img.transform, "", 30, Cream, TextAnchor.MiddleLeft, false, false); text.rectTransform.Fill(); text.rectTransform.offsetMin = new Vector2(20, 4); text.rectTransform.offsetMax = new Vector2(-20, -4);
            text.supportRichText = false; text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var ph = Txt(img.transform, placeholder, 28, new Color(1, 1, 1, 0.4f), TextAnchor.MiddleLeft, false, false); ph.rectTransform.Fill(); ph.rectTransform.offsetMin = new Vector2(20, 4); ph.rectTransform.offsetMax = new Vector2(-20, -4);
            var f = img.gameObject.AddComponent<InputField>();
            f.textComponent = text; f.placeholder = ph; f.targetGraphic = img;
            f.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            f.characterLimit = 20;
            return f;
        }

        public static Image Icon(Transform parent, string icon, Vector2 anchor, Vector2 pivot, Vector2 pos, float size)
        {
            var i = Img(parent, "UI/icon_" + icon, 0, null, "Icon_" + icon);
            i.preserveAspect = true; i.rectTransform.Place(anchor, pivot, pos, new Vector2(size, size));
            return i;
        }

        public static Image SpriteImg(Transform parent, Sprite s, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = Rect("Sprite", parent).Place(anchor, pivot, pos, size);
            var i = rt.gameObject.AddComponent<Image>(); i.sprite = s; i.preserveAspect = true; i.raycastTarget = false;
            return i;
        }

        public static readonly Vector2 C = new Vector2(0.5f, 0.5f), TL = new Vector2(0, 1), TR = new Vector2(1, 1), BL = new Vector2(0, 0), BR = new Vector2(1, 0), T = new Vector2(0.5f, 1), B = new Vector2(0.5f, 0), L = new Vector2(0, 0.5f), R = new Vector2(1, 0.5f);
    }

    // Nút phóng to nhẹ khi rê chuột
    public class ButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        float target = 1f;
        public void OnPointerEnter(PointerEventData e) { var b = GetComponent<Button>(); if (b == null || b.interactable) target = 1.06f; }
        public void OnPointerExit(PointerEventData e) { target = 1f; }
        void Update() { float s = Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * 1.5f); transform.localScale = new Vector3(s, s, 1); }
    }

    // Hình nhân vật chạy animation trên giao diện (màn chọn nhân vật, menu)
    public class UiCharacter : MonoBehaviour
    {
        public string sheet; public int row = 2; public int frames = 9; public float fps = 8f; Image img; float t;
        void Awake() { img = GetComponent<Image>(); }
        void Update()
        {
            if (string.IsNullOrEmpty(sheet) || img == null) return;
            t += Time.unscaledDeltaTime;
            var f = CharacterSprite.Frames(sheet);
            int col = frames <= 1 ? 0 : 1 + (int)(t * fps) % (frames - 1);
            var s = f[row * 13 + col]; if (s != null) img.sprite = s;
        }
    }

    // Chữ nhấp nháy ("Press any key")
    public class Blink : MonoBehaviour
    {
        Graphic g; void Awake() { g = GetComponent<Graphic>(); }
        void Update() { if (g != null) { var c = g.color; c.a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.5f)); g.color = c; } }
    }
}

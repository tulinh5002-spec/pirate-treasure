using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PirateTreasure
{
    // Điều khiển cảm ứng cho điện thoại: cần ảo bên trái, các nút bên phải. Trên máy tính thì không hiện.
    public static class TouchInput
    {
        public static bool ForceMobile;   // bật để thử giao diện điện thoại trên máy tính
        public static bool Mobile => ForceMobile || UnityEngine.Device.Application.isMobilePlatform;
        public static bool ForceWeb;      // bật để thử giao diện của bản web trong Unity
        public static bool Web => ForceWeb || Application.platform == RuntimePlatform.WebGLPlayer;

        // iPad mở bằng Safari tự nhận là máy tính: thấy có chạm màn hình thì chuyển sang giao diện cảm ứng
        public static void DetectTouch()
        {
            if (!Mobile && Web && Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) ForceMobile = true;
        }

        public static TouchStick Stick;
        public static TouchButton Sword, Gun, Shove, Run, Use, Potion;
        static Image shoveOff, runOff;   // lớp tối phủ lên nút khi không đủ thể lực

        public static Vector2 Move => Stick != null ? Stick.Value : Vector2.zero;
        public static bool Sprint => Held(Run);   // giữ nút CHẠY
        public static bool Tapped => Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
        public static bool Held(TouchButton b) => b != null && b.IsHeld;
        public static bool Take(TouchButton b) => b != null && b.TakePress();

        public static void Clear()
        {
            if (Stick != null) Stick.Release();
            foreach (var b in new[] { Sword, Gun, Shove, Run, Use, Potion }) if (b != null) b.Release();
        }

        // chừa tai thỏ và thanh vuốt của iPhone
        public static void FitSafeArea(RectTransform rt)
        {
            if (!Mobile) return;
            var a = UnityEngine.Device.Screen.safeArea; float w = UnityEngine.Device.Screen.width, h = UnityEngine.Device.Screen.height;
            if (w <= 0 || h <= 0) return;
            rt.anchorMin = new Vector2(a.xMin / w, a.yMin / h); rt.anchorMax = new Vector2(a.xMax / w, a.yMax / h);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        public static void BuildStick(RectTransform root)
        {
            var zone = UI.Img(root, null, 0, new Color(0, 0, 0, 0), "StickZone"); zone.raycastTarget = true;
            var z = zone.rectTransform; z.anchorMin = Vector2.zero; z.anchorMax = new Vector2(0.45f, 0.68f); z.offsetMin = z.offsetMax = Vector2.zero;
            Stick = zone.gameObject.AddComponent<TouchStick>();
            Stick.Ring = UI.Img(z, "UI/ring", 0, new Color(1, 1, 1, 0.45f), "Ring").rectTransform; Stick.Ring.Place(UI.BL, UI.C, TouchStick.Home, new Vector2(260, 260));
            Stick.Knob = UI.Img(Stick.Ring, "UI/slot_sel", 12, new Color(1, 1, 1, 0.75f), "Knob").rectTransform; Stick.Knob.Place(UI.C, UI.C, Vector2.zero, new Vector2(110, 110));
        }

        public static void BuildButtons(RectTransform root, out Image swordCd, out Image gunCd)
        {
            Sword = Make(root, "sword", null, new Vector2(-36, 36), 200, out swordCd);
            Gun = Make(root, "pistol", null, new Vector2(-260, 36), 168, out gunCd);
            Shove = Make(root, "push", null, new Vector2(-36, 254), 116, out shoveOff);
            Run = Make(root, "run", null, new Vector2(-172, 254), 116, out runOff);
            foreach (var b in new[] { Shove, Run }) b.GetComponent<Image>().raycastPadding = Vector4.one * -9;   // icon nhỏ nhưng vùng bấm rộng hơn một chút
            Use = Make(root, null, Loc.Get("use"), new Vector2(-306, 230), 168, out _); Use.gameObject.SetActive(false);
            Potion = Make(root, "potion", null, new Vector2(-452, 36), 140, out var pcd); pcd.enabled = false;
        }

        public static void ShowStamina(bool canPush, bool canRun)
        {
            if (shoveOff != null) shoveOff.fillAmount = canPush ? 0f : 1f;
            if (runOff != null) runOff.fillAmount = canRun ? 0f : 1f;
        }

        public static void ShowUse(bool on) { if (Use != null && Use.gameObject.activeSelf != on) { Use.gameObject.SetActive(on); Use.Release(); } }

        static TouchButton Make(RectTransform root, string icon, string label, Vector2 pos, float size, out Image cd)
        {
            var s = UI.Img(root, label != null && icon == null && label == Loc.Get("use") ? "UI/slot_sel" : "UI/slot", 12, new Color(1, 1, 1, 0.85f), "Touch"); s.raycastTarget = true;
            s.rectTransform.Place(UI.BR, UI.BR, pos, new Vector2(size, size));
            if (icon != null) UI.Icon(s.transform, icon, UI.C, UI.C, Vector2.zero, size * 0.6f);
            else UI.Label(s.transform, label, 38, UI.Gold, UI.C, UI.C, Vector2.zero, new Vector2(size, 60));
            cd = null;
            if (icon != null) { cd = UI.Img(s.transform, null, 0, new Color(0, 0, 0, 0.55f), "Cooldown"); cd.rectTransform.Fill(8); cd.type = Image.Type.Filled; cd.fillMethod = Image.FillMethod.Vertical; cd.fillOrigin = 1; }
            return s.gameObject.AddComponent<TouchButton>();
        }
    }

    // Cần ảo: chạm đâu trong vùng bên trái thì tâm cần nằm ở đó
    public class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public static readonly Vector2 Home = new Vector2(230, 210);
        const float Reach = 105f, Dead = 0.18f;
        public RectTransform Ring, Knob;
        public Vector2 Value { get; private set; }
        Vector2 center; int finger = int.MinValue;

        Vector2 Local(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var p);
            return p - rt.rect.min;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (finger != int.MinValue) return;
            finger = e.pointerId; center = Local(e); Ring.anchoredPosition = center;
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != finger) return;
            var pull = (Local(e) - center) / Reach; var d = Vector2.ClampMagnitude(pull, 1f);
            Knob.anchoredPosition = d * Reach;
            Value = pull.magnitude < Dead ? Vector2.zero : d.normalized;
        }

        public void OnPointerUp(PointerEventData e) { if (e.pointerId == finger) Release(); }
        void OnDisable() { Release(); }

        public void Release()
        {
            finger = int.MinValue; Value = Vector2.zero;
            if (Knob != null) Knob.anchoredPosition = Vector2.zero;
            if (Ring != null) Ring.anchoredPosition = Home;
        }
    }

    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool IsHeld { get; private set; }
        float pressedAt = -9f;
        public void OnPointerDown(PointerEventData e) { IsHeld = true; pressedAt = Time.unscaledTime; transform.localScale = Vector3.one * 0.92f; }
        public void OnPointerUp(PointerEventData e) { IsHeld = false; transform.localScale = Vector3.one; }
        // mỗi lần bấm chỉ dùng một lần, bấm sớm một chút vẫn nhận
        public bool TakePress() { bool ok = Time.unscaledTime - pressedAt < 0.25f; if (ok) pressedAt = -9f; return ok; }
        public void Release() { IsHeld = false; pressedAt = -9f; transform.localScale = Vector3.one; }
        void OnDisable() { Release(); }
    }
}

using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace PirateTreasure.EditorTools
{
    // Khi đang chơi, giữ khung Game ở mức zoom hiện đủ hình (không bị cắt mép), kể cả khi kéo đổi cỡ khung.
    // Unity không có API công khai cho việc này nên phải gọi qua reflection.
    [InitializeOnLoad]
    public static class PirateTreasureGameView
    {
        const string Menu = "Pirate Treasure/Giữ game vừa khung Game", Key = "PirateTreasure.FitGameView";
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static readonly System.Type type = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        static readonly PropertyInfo minScale = type?.GetProperty("minScale", Any);
        static readonly FieldInfo zoomArea = type?.GetField("m_ZoomArea", Any);
        static readonly PropertyInfo areaScale = zoomArea?.FieldType.GetProperty("scale", Any);
        static readonly MethodInfo snapZoom = type?.GetMethod("SnapZoom", Any, null, new[] { typeof(float) }, null);
        static bool enabled = EditorPrefs.GetBool(Key, true);
        static double next;

        static PirateTreasureGameView()
        {
            if (minScale == null || areaScale == null || snapZoom == null)
            {
                Debug.LogWarning("Pirate Treasure: bản Unity này không cho tự chỉnh zoom khung Game. Hãy kéo thanh Scale trên khung Game về nhỏ nhất.");
                return;
            }
            EditorApplication.update += Fit;
        }

        [MenuItem(Menu, false, 4)]
        static void Toggle() { enabled = !enabled; EditorPrefs.SetBool(Key, enabled); }

        [MenuItem(Menu, true)]
        static bool ToggleCheck() { UnityEditor.Menu.SetChecked(Menu, enabled); return true; }

        static void Fit()
        {
            if (!enabled || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 0.2;
            foreach (EditorWindow w in Resources.FindObjectsOfTypeAll(type))
            {
                var area = zoomArea.GetValue(w);
                if (area == null) continue;
                float min = (float)minScale.GetValue(w), now = Mathf.Abs(((Vector2)areaScale.GetValue(area)).y);
                if (min <= 0 || Mathf.Abs(now - min) < 0.005f) continue;
                snapZoom.Invoke(w, new object[] { min });
                w.Repaint();
            }
        }
    }
}

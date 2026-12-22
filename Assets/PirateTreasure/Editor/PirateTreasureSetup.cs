using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateTreasure.EditorTools
{
    // Tự chỉnh thiết lập ảnh khi nhập vào Unity (pixel sắc nét, không nén, không thu nhỏ map 2560 px).
    public class PirateTreasureImporter : AssetPostprocessor
    {
        public const string Root = "Assets/PirateTreasure/Resources/PT/";

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/PirateTreasure/Resources/PT/")) return;
            Apply((TextureImporter)assetImporter, assetPath);
        }

        public static void Apply(TextureImporter ti, string path)
        {
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 4096;
            ti.isReadable = path.EndsWith("_mask.png");
        }
    }

    public static class PirateTreasureSetup
    {
        const string ScenePath = "Assets/PirateTreasure/Scenes/PirateTreasure.unity";

        [MenuItem("Pirate Treasure/1. Setup Project (chạy 1 lần)", false, 1)]
        static void Setup()
        {
            // 1. thiết lập lại toàn bộ ảnh
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PirateTreasure/Resources/PT" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti == null) continue;
                PirateTreasureImporter.Apply(ti, p);
                ti.SaveAndReimport(); n++;
            }
            // 2. tạo scene chứa GameRoot
            Directory.CreateDirectory("Assets/PirateTreasure/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 6.2f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();
            new GameObject("Game").AddComponent<GameRoot>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            // 3. đưa scene vào danh sách build (đứng đầu)
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes) if (s.path != ScenePath) list.Add(new EditorBuildSettingsScene(s.path, false));
            EditorBuildSettings.scenes = list.ToArray();
            EditorUtility.DisplayDialog("Pirate Treasure",
                "Đã thiết lập xong!\n\n• Chỉnh lại " + n + " ảnh\n• Tạo scene " + ScenePath + "\n• Thêm scene vào Build Profiles\n\nBấm Play để chơi.", "OK");
        }

        [MenuItem("Pirate Treasure/2. Mở scene game", false, 2)]
        static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { EditorUtility.DisplayDialog("Pirate Treasure", "Chưa có scene. Hãy chạy mục 1. Setup Project trước.", "OK"); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Pirate Treasure/Xóa dữ liệu lưu (tài khoản, tiến độ, cài đặt)", false, 20)]
        static void ResetSave()
        {
            if (EditorUtility.DisplayDialog("Pirate Treasure", "Xóa toàn bộ tài khoản, tiến độ và cài đặt đã lưu trên máy này?", "Xóa", "Hủy"))
            { PlayerPrefs.DeleteAll(); PlayerPrefs.Save(); }
        }

        [MenuItem("Pirate Treasure/Mở khóa cả 4 màn (để kiểm tra)", false, 21)]
        static void UnlockAll()
        {
            {
                var p = new Profile();
                string s = PlayerPrefs.GetString("pt_profile__guest", "");
                if (!string.IsNullOrEmpty(s)) JsonUtility.FromJsonOverwrite(s, p);   // giữ điểm và sao cũ
                p.unlocked = 4;
                PlayerPrefs.SetString("pt_profile__guest", JsonUtility.ToJson(p));
            }
            string last = PlayerPrefs.GetString("pt_last_user", "");
            if (!string.IsNullOrEmpty(last))
            {
                var p = new Profile();
                string s = PlayerPrefs.GetString("pt_profile_" + last.ToLowerInvariant(), "");
                if (!string.IsNullOrEmpty(s)) JsonUtility.FromJsonOverwrite(s, p);
                p.unlocked = 4;
                PlayerPrefs.SetString("pt_profile_" + last.ToLowerInvariant(), JsonUtility.ToJson(p));
            }
            if (Application.isPlaying) Session.Profile.unlocked = 4;   // đang chơi thì có tác dụng ngay
            PlayerPrefs.Save();
            EditorUtility.DisplayDialog("Pirate Treasure", "Đã mở khóa cả 4 màn cho tài khoản khách và tài khoản đăng nhập gần nhất.", "OK");
        }
    }
}

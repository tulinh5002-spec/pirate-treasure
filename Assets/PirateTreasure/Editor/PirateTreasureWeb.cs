using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace PirateTreasure.EditorTools
{
    // Xuất bản web vào thư mục Web/game và nén thành Web/game.zip (xem Web/HUONG_DAN_BAN_WEB.md)
    public static class PirateTreasureWeb
    {
        const string Scene = "Assets/PirateTreasure/Scenes/PirateTreasure.unity", Out = "Web/game", Zip = "Web/game.zip";

        [MenuItem("Pirate Treasure/3. Xuất bản web", false, 3)]
        static void Menu()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog("Pirate Treasure", "Chưa cài Web Build Support.\n\nMở Unity Hub > Installs > bánh răng ở bản Unity này > Add modules > Web Build Support, cài xong mở lại Unity.", "OK");
                return;
            }
            if (Build()) EditorUtility.RevealInFinder(Zip);
            else EditorUtility.DisplayDialog("Pirate Treasure", "Xuất bị lỗi, xem tab Console.", "OK");
        }

        public static bool Build()
        {
            Configure();
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = Out, target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL });
            if (r.summary.result != BuildResult.Succeeded) return false;
            if (File.Exists(Zip)) File.Delete(Zip);
            ZipFile.CreateFromDirectory(Out, Zip);
            return true;
        }

        public static void Configure()
        {
            PlayerSettings.WebGL.template = "PROJECT:PirateTreasure";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;   // chạy được trên mọi trang lưu trữ, không cần cấu hình máy chủ
            PlayerSettings.WebGL.dataCaching = true;             // lần sau mở nhanh hơn
            PlayerSettings.runInBackground = false;
            AssetDatabase.SaveAssets();
        }
    }
}

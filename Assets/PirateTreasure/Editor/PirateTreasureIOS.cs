using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace PirateTreasure.EditorTools
{
    // Xuất project Xcode cho iPhone rồi nén lại thành iPhone/xcode.zip (xem iPhone/HUONG_DAN_CAI_IPHONE.md)
    public static class PirateTreasureIOS
    {
        const string Scene = "Assets/PirateTreasure/Scenes/PirateTreasure.unity", Out = "Build/iPhone", Zip = "iPhone/xcode.zip";

        [MenuItem("Pirate Treasure/4. Xuất bản iPhone", false, 4)]
        static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS, BuildTarget.iOS))
            {
                EditorUtility.DisplayDialog("Pirate Treasure", "Chưa cài iOS Build Support.\n\nMở Unity Hub > Installs > bánh răng ở bản Unity này > Add modules > iOS Build Support, cài xong mở lại Unity.", "OK");
                return;
            }
            Configure();
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = Out, target = BuildTarget.iOS, targetGroup = BuildTargetGroup.iOS });
            if (r.summary.result != BuildResult.Succeeded) { EditorUtility.DisplayDialog("Pirate Treasure", "Xuất bị lỗi, xem tab Console.", "OK"); return; }
            Directory.CreateDirectory("iPhone");
            if (File.Exists(Zip)) File.Delete(Zip);
            ZipFile.CreateFromDirectory(Out, Zip);
            EditorUtility.RevealInFinder(Zip);
        }

        public static void Configure()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.piratetreasure.game");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.statusBarHidden = true;
            AssetDatabase.SaveAssets();
        }
    }
}

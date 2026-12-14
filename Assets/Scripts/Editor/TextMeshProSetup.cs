using System.IO;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Imports the TextMesh Pro "Essential Resources" (default font, shaders, settings) that
    /// every TMP text needs. Unity normally prompts for this the first time TMP is used;
    /// doing it from a menu (or the command line) keeps project setup fully scripted.
    /// </summary>
    public static class TextMeshProSetup
    {
        private const string EssentialsFolder = "Assets/TextMesh Pro";
        private const string EssentialsPackageName = "TMP Essential Resources.unitypackage";

        public static bool IsImported => AssetDatabase.IsValidFolder(EssentialsFolder);

        [MenuItem("Tools/Slot Game/1. Import TextMesh Pro Essentials", priority = 0)]
        public static void ImportEssentials()
        {
            if (IsImported)
            {
                Debug.Log("[TextMeshProSetup] TextMesh Pro essentials are already imported.");
                return;
            }

            string packagePath = FindEssentialsPackage();
            if (packagePath == null)
            {
                Debug.LogError("[TextMeshProSetup] Could not find " + EssentialsPackageName +
                               ". Use Window > TextMeshPro > Import TMP Essential Resources instead.");
                return;
            }

            // Note: package import is asynchronous in the editor. For batch mode, pass the
            // path printed below to Unity's -importPackage command-line argument instead.
            Debug.Log("[TextMeshProSetup] Importing " + packagePath);
            AssetDatabase.ImportPackage(packagePath, false);
        }

        /// <summary>Finds the essentials .unitypackage inside the uGUI (Unity 6) or TextMeshPro package.</summary>
        public static string FindEssentialsPackage()
        {
            foreach (string packageName in new[] { "com.unity.ugui", "com.unity.textmeshpro" })
            {
                PackageInfo info = PackageInfo.FindForAssetPath("Packages/" + packageName);
                if (info == null || string.IsNullOrEmpty(info.resolvedPath) || !Directory.Exists(info.resolvedPath))
                {
                    continue;
                }

                string[] matches = Directory.GetFiles(info.resolvedPath, EssentialsPackageName, SearchOption.AllDirectories);
                if (matches.Length > 0)
                {
                    return matches[0];
                }
            }

            return null;
        }
    }
}

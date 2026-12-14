using UnityEditor;

namespace SlotGame.EditorTools
{
    internal static class AssetFolders
    {
        /// <summary>
        /// Creates a folder (and any missing parents) through the AssetDatabase, which
        /// <see cref="AssetDatabase.CreateAsset"/> requires. A folder created with System.IO
        /// is not known to the AssetDatabase until the next refresh.
        /// </summary>
        public static void Ensure(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            int lastSlash = path.LastIndexOf('/');
            string parent = path.Substring(0, lastSlash);
            Ensure(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(lastSlash + 1));
        }
    }
}

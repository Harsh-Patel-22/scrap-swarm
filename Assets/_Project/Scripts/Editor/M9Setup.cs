using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ScrapSwarm.Editor
{
    /// <summary>
    /// Milestone M9 setup: the Web (itch.io) player settings from the spec, in code so they're reviewable and
    /// repeatable, plus a one-off cleanup that deletes the Kenney art and audio the game doesn't use.
    /// Switching the active platform to Web is left to the Build Profiles window: it reimports every asset.
    /// </summary>
    public static class M9Setup
    {
        // itch.io's embed size for the game page (spec M9). The page can still go fullscreen.
        private const int EmbedWidth = 1280;
        private const int EmbedHeight = 720;

        private static readonly string[] KenneyFolders =
        {
            "Assets/_Project/Art/Kenney",
            "Assets/_Project/Audio/Kenney",
        };

        [MenuItem("Scrap Swarm/Setup/11. Build M9 (Web player settings)")]
        private static void BuildM9()
        {
            // Gzip is smaller than no compression and faster to build than Brotli. itch.io doesn't send the
            // Content-Encoding header Unity's loader expects, so Decompression Fallback makes the loader
            // unzip the files in JavaScript instead of failing to start.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;

            PlayerSettings.defaultWebScreenWidth = EmbedWidth;
            PlayerSettings.defaultWebScreenHeight = EmbedHeight;

            // Our own page template (Assets/WebGLTemplates/ScrapSwarm): the canvas fills the frame with no footer bar,
            // plus a small loading bar. Unity's Default template adds a footer that itch.io's 720 px frame cut in half;
            // Minimal has no footer but keeps a fixed-size canvas in fullscreen and shows nothing while loading.
            // The save auto-sync stays in a .jspre plugin (Assets/Plugins/WebGL), so it works with any template.
            PlayerSettings.WebGL.template = "PROJECT:ScrapSwarm";

            // Browser caching of the data file makes a second visit load much faster.
            PlayerSettings.WebGL.dataCaching = true;

            // Only exceptions the game throws itself are caught; full support makes the build bigger and slower.
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] M9 Web settings applied: Gzip with Decompression Fallback, " + EmbedWidth + "x" + EmbedHeight +
                      ", ScrapSwarm template, data caching on.");
        }

        [MenuItem("Scrap Swarm/Setup/12. Delete unused Kenney art and audio")]
        private static void DeleteUnusedKenneyAssets()
        {
            List<string> unused = FindUnusedKenneyAssets(out long bytes);
            if (unused.Count == 0)
            {
                Debug.Log("[Setup] No unused Kenney assets found.");
                return;
            }

            Debug.Log("[Setup] Unused Kenney assets (" + unused.Count + "):\n" + string.Join("\n", unused));

            string message = unused.Count + " Kenney files (" + (bytes / (1024f * 1024f)).ToString("0.0") + " MB) aren't used by any " +
                             "build scene or Resources asset. The full list is in the Console.\n\n" +
                             "License files are kept. Git can bring anything back. Setup menus 1 to 10 load some assets by " +
                             "path, so they may not run cleanly after this.";
            if (!EditorUtility.DisplayDialog("Delete unused Kenney assets", message, "Delete", "Cancel"))
            {
                return;
            }

            var failed = new List<string>();
            AssetDatabase.DeleteAssets(unused.ToArray(), failed);
            int emptyFolders = DeleteEmptyFolders();
            AssetDatabase.Refresh();

            Debug.Log("[Setup] Deleted " + (unused.Count - failed.Count) + " unused Kenney files and " + emptyFolders + " empty folders." +
                      (failed.Count > 0 ? " Could not delete:\n" + string.Join("\n", failed) : ""));
        }

        /// <summary>
        /// "Used" means reachable from what a build contains: the enabled build scenes and every asset in a
        /// Resources folder (TMP settings, the ads settings). Prefabs and ScriptableObjects are pulled in through
        /// the scenes. Nothing in the game loads assets by path at runtime, so this covers everything a build ships.
        /// </summary>
        private static List<string> FindUnusedKenneyAssets(out long bytes)
        {
            var roots = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    roots.Add(scene.path);
                }
            }

            foreach (string path in AssetDatabase.GetAllAssetPaths())
            {
                if (path.StartsWith("Assets/") && path.Contains("/Resources/") && !AssetDatabase.IsValidFolder(path))
                {
                    roots.Add(path);
                }
            }

            var used = new HashSet<string>(AssetDatabase.GetDependencies(roots.ToArray(), true));

            var unused = new List<string>();
            bytes = 0;
            foreach (string guid in AssetDatabase.FindAssets(string.Empty, KenneyFolders))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(path) || used.Contains(path) || unused.Contains(path))
                {
                    continue;
                }

                // The CC0 license files stay with each pack, as the spec asks.
                if (Path.GetFileName(path).StartsWith("license", System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                unused.Add(path);
                bytes += new FileInfo(path).Length;
            }

            unused.Sort();
            return unused;
        }

        private static int DeleteEmptyFolders()
        {
            int deleted = 0;
            foreach (string folder in KenneyFolders)
            {
                deleted += DeleteEmptyFoldersUnder(folder);
            }

            return deleted;
        }

        // Depth first, so a folder whose only contents were empty subfolders is removed too.
        private static int DeleteEmptyFoldersUnder(string folder)
        {
            int deleted = 0;
            foreach (string sub in AssetDatabase.GetSubFolders(folder))
            {
                deleted += DeleteEmptyFoldersUnder(sub);
            }

            bool hasFiles = Directory.GetFiles(folder).Length > 0; // .meta files of deleted assets are already gone
            bool hasFolders = Directory.GetDirectories(folder).Length > 0;
            if (!hasFiles && !hasFolders && AssetDatabase.DeleteAsset(folder))
            {
                deleted++;
            }

            return deleted;
        }
    }
}

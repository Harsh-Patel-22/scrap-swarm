using System.Collections.Generic;
using System.IO;
using ScrapSwarm.Core;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ScrapSwarm.Editor
{
    /// <summary>
    /// One-off project setup (milestone M0), done in code so it is repeatable and reviewable.
    /// Scenes are created through the Editor API rather than hand-written YAML.
    /// Both menu items are safe to run more than once.
    /// </summary>
    public static class ProjectSetupMenu
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";

        // Cinemachine is the only package the spec needs that the Universal 2D template lacks.
        private static readonly string[] PackagesToAdd = { "com.unity.cinemachine" };

        // The template's tutorial framework only existed for the Welcome folder, which M0 deletes.
        private static readonly string[] PackagesToRemove = { "com.unity.learn.iet-framework" };

        private static AddAndRemoveRequest _packageRequest;

        // ---------- Packages ----------

        [MenuItem("Scrap Swarm/Setup/1. Install Packages")]
        private static void InstallPackages()
        {
            if (_packageRequest != null && !_packageRequest.IsCompleted)
            {
                Debug.Log("[Setup] Package install already running.");
                return;
            }

            Debug.Log("[Setup] Adding " + string.Join(", ", PackagesToAdd) +
                      "; removing " + string.Join(", ", PackagesToRemove) + " ...");
            _packageRequest = Client.AddAndRemove(PackagesToAdd, PackagesToRemove);

            // The request is asynchronous: poll it on the Editor loop instead of blocking (blocking would deadlock).
            EditorApplication.update += PollPackageRequest;
        }

        private static void PollPackageRequest()
        {
            if (!_packageRequest.IsCompleted)
            {
                return;
            }

            EditorApplication.update -= PollPackageRequest;

            if (_packageRequest.Status == StatusCode.Success)
            {
                Debug.Log("[Setup] Packages updated. Unity will recompile now.");
            }
            else
            {
                Debug.LogError("[Setup] Package install failed: " + _packageRequest.Error?.message);
            }
        }

        // ---------- Scenes ----------

        [MenuItem("Scrap Swarm/Setup/2. Create Scenes")]
        private static void CreateScenes()
        {
            // Creating a scene replaces the open one, so give the developer a chance to save first.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Directory.CreateDirectory(ScenesFolder);

            CreateSceneIfMissing(SceneNames.Boot, BuildBootScene);
            CreateSceneIfMissing(SceneNames.MainMenu, () => CreateCamera(new Color(0.05f, 0.06f, 0.10f)));
            CreateSceneIfMissing(SceneNames.Game, () => CreateCamera(new Color(0.02f, 0.02f, 0.05f)));

            SetBuildScenes();

            EditorSceneManager.OpenScene(ScenePath(SceneNames.Boot));
            Debug.Log("[Setup] Scenes ready: " + string.Join(", ", SceneNames.BuildOrder) + " (in Build Profiles, Boot first).");
        }

        private static void CreateSceneIfMissing(string sceneName, System.Action populate)
        {
            string path = ScenePath(sceneName);
            if (File.Exists(path))
            {
                // Never overwrite: the scene may already hold work done in later milestones.
                Debug.Log("[Setup] " + path + " already exists, skipped.");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            populate();
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("[Setup] Created " + path);
        }

        private static void BuildBootScene()
        {
            // A camera avoids a "no cameras rendering" frame while Boot hands over to the menu.
            CreateCamera(Color.black);

            var bootstrap = new GameObject("Bootstrap");
            bootstrap.AddComponent<Bootstrap>();
        }

        private static void CreateCamera(Color background)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f); // 2D: camera sits in front of the z = 0 plane

            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;

            go.AddComponent<AudioListener>();
        }

        private static void SetBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string sceneName in SceneNames.BuildOrder)
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath(sceneName), true));
            }

            // Replaces the list, which also drops the template's deleted SampleScene.
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static string ScenePath(string sceneName) => ScenesFolder + "/" + sceneName + ".unity";
    }
}

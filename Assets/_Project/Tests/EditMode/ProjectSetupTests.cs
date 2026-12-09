using System.IO;
using NUnit.Framework;
using ScrapSwarm.Core;
using UnityEditor;

namespace ScrapSwarm.Tests
{
    /// <summary>
    /// M0 smoke tests: prove the test assembly compiles against the runtime assembly, and catch the
    /// classic "game boots into the wrong scene" mistake before a build does.
    /// </summary>
    public class ProjectSetupTests
    {
        [Test]
        public void BuildScenes_StartWithBootThenMenuThenGame()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;

            Assert.That(scenes.Length, Is.EqualTo(SceneNames.BuildOrder.Length), "Run Scrap Swarm/Setup/2. Create Scenes.");
            for (int i = 0; i < SceneNames.BuildOrder.Length; i++)
            {
                string expectedName = SceneNames.BuildOrder[i];
                Assert.That(Path.GetFileNameWithoutExtension(scenes[i].path), Is.EqualTo(expectedName));
                Assert.That(scenes[i].enabled, Is.True, expectedName + " is disabled in the build list.");
            }
        }

        [Test]
        public void BuildScenes_AllExistOnDisk()
        {
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                Assert.That(File.Exists(scene.path), Is.True, "Missing scene file: " + scene.path);
            }
        }
    }
}

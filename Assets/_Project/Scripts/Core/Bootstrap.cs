using UnityEngine;
using UnityEngine.SceneManagement;

namespace ScrapSwarm.Core
{
    /// <summary>
    /// Lives in the Boot scene, the first scene of a build. It creates the services (save now; audio, ads and
    /// analytics in later milestones) so every other scene can rely on them, then hands over to the main menu.
    /// </summary>
    public class Bootstrap : MonoBehaviour
    {
        private void Awake()
        {
            // Mobile defaults to 30 fps; the game targets 60. Web is left alone because the browser paces frames.
            if (Application.isMobilePlatform)
            {
                Application.targetFrameRate = 60;
            }

            // Loads the save once and creates the persistent [Services] object.
            Services.Initialize();
        }

        private void Start()
        {
            // Loaded in Start rather than Awake so every Awake in the Boot scene has finished first.
            SceneManager.LoadScene(SceneNames.MainMenu);
        }
    }
}

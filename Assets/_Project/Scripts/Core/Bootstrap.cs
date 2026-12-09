using UnityEngine;
using UnityEngine.SceneManagement;

namespace ScrapSwarm.Core
{
    /// <summary>
    /// Lives in the Boot scene. It becomes the persistent service root, then hands over to the main menu.
    /// Services (save, audio, ads, analytics) are added here in later milestones, so every other scene
    /// can rely on them already existing.
    /// </summary>
    public class Bootstrap : MonoBehaviour
    {
        private void Awake()
        {
            // Keep this object across scene loads so the services it will own are created exactly once.
            DontDestroyOnLoad(gameObject);

            // Mobile defaults to 30 fps; the game targets 60. Web is left alone because the browser paces frames.
            if (Application.isMobilePlatform)
            {
                Application.targetFrameRate = 60;
            }
        }

        private void Start()
        {
            // Loaded in Start rather than Awake so every Awake in the Boot scene has finished first.
            SceneManager.LoadScene(SceneNames.MainMenu);
        }
    }
}

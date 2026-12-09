using System.Collections;
using ScrapSwarm.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Temporary M1 run flow: reload the scene a moment after the player dies.
    /// M4 replaces this with the GameStateMachine's Dead and GameOver states.
    /// </summary>
    public class RestartOnPlayerDeath : MonoBehaviour
    {
        [SerializeField] private float delay = 2f;

        private void OnEnable() => GameEvents.OnPlayerDied += HandlePlayerDied;

        private void OnDisable() => GameEvents.OnPlayerDied -= HandlePlayerDied;

        private void HandlePlayerDied() => StartCoroutine(RestartAfterDelay());

        private IEnumerator RestartAfterDelay()
        {
            // Realtime, so the restart still happens if something has paused time.
            yield return new WaitForSecondsRealtime(delay);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}

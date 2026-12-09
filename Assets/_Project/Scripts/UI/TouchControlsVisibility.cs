using UnityEngine;
using UnityEngine.InputSystem;

namespace ScrapSwarm.UI
{
    /// <summary>Shows the on-screen controls only where there's a touchscreen (phones, and web on phones).</summary>
    public class TouchControlsVisibility : MonoBehaviour
    {
        [Tooltip("Show the touch controls in the Editor as well, to test the stick with the mouse.")]
        [SerializeField] private bool showInEditor;

        private void Awake()
        {
            bool hasTouch = Touchscreen.current != null || Application.isMobilePlatform;
            gameObject.SetActive(hasTouch || (Application.isEditor && showInEditor));
        }
    }
}

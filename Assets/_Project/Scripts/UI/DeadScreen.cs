using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// The revive offer after the player dies (spec 6): "Revive? (watch ad)" or "Give up". It only reports the
    /// choice; the GameFlow shows it only when a revive is possible, so the Revive button never sits there disabled.
    /// </summary>
    public class DeadScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button reviveButton;
        [SerializeField] private Button giveUpButton;

        private Action onRevive;
        private Action onGiveUp;

        private void Awake()
        {
            reviveButton.onClick.AddListener(() => onRevive?.Invoke());
            giveUpButton.onClick.AddListener(() => onGiveUp?.Invoke());
            panel.SetActive(false);
        }

        public void Bind(Action revive, Action giveUp)
        {
            onRevive = revive;
            onGiveUp = giveUp;
        }

        public void Show()
        {
            panel.SetActive(true);
            Select(reviveButton.gameObject); // so keyboard and gamepad work without a mouse
        }

        public void Hide()
        {
            panel.SetActive(false);
            Select(null);
        }

        private static void Select(GameObject target)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(target);
            }
        }
    }
}

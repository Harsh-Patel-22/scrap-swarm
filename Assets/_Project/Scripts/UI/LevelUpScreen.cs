using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// The pause-and-pick screen. It only displays cards and reports clicks; RunProgression decides
    /// what the cards are and what picking one does. Runs while Time.timeScale is 0, so it only uses unscaled time.
    /// </summary>
    public class LevelUpScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private LevelUpCardView[] cards;
        [SerializeField] private Button rerollButton;
        [SerializeField] private TMP_Text rerollLabel;

        [Tooltip("Seconds (unscaled) before cards accept input, so a button held during play doesn't pick one by accident.")]
        [SerializeField] private float inputDelay = 0.35f;

        private Action<int> onPick;
        private Action onReroll;
        private float shownAt;

        public int CardCount => cards.Length;

        private void Awake()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i; // each listener needs its own copy of the index
                cards[i].Button.onClick.AddListener(() => HandlePick(index));
            }

            rerollButton.onClick.AddListener(HandleReroll);
            panel.SetActive(false);
        }

        /// <summary>Called once by the owner to receive pick and reroll clicks.</summary>
        public void Bind(Action<int> pick, Action reroll)
        {
            onPick = pick;
            onReroll = reroll;
        }

        public void Show(IReadOnlyList<CardContent> content, int rerollsLeft)
        {
            panel.SetActive(true);
            shownAt = Time.unscaledTime;

            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].Show(content[i]);
            }

            // The spec hides the reroll button when there are no rerolls, instead of showing it disabled.
            rerollButton.gameObject.SetActive(rerollsLeft > 0);
            rerollLabel.text = "Reroll (" + rerollsLeft + ")";

            // Select the first card so keyboard and gamepad can pick without a mouse.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(cards[0].Button.gameObject);
            }
        }

        public void Hide()
        {
            panel.SetActive(false);

            // Drop the selection: Space and gamepad South also mean Vent in play, and must not reach a hidden card.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private bool AcceptingInput => Time.unscaledTime - shownAt >= inputDelay;

        private void HandlePick(int index)
        {
            if (AcceptingInput)
            {
                onPick?.Invoke(index);
            }
        }

        private void HandleReroll()
        {
            if (AcceptingInput)
            {
                onReroll?.Invoke();
            }
        }
    }
}

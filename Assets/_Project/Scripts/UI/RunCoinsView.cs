using ScrapSwarm.Core;
using TMPro;
using UnityEngine;

namespace ScrapSwarm.UI
{
    /// <summary>The HUD coin counter: coins this run would bank if it ended now.</summary>
    public class RunCoinsView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        private readonly NumberText text = new NumberText();

        private void OnEnable() => GameEvents.OnRunCoinsChanged += Show;

        private void OnDisable() => GameEvents.OnRunCoinsChanged -= Show;

        private void Show(int coins) => text.Write(label, coins);
    }
}

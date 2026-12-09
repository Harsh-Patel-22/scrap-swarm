using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>Everything one level-up card shows. Built by RunProgression, so the view stays dumb.</summary>
    public readonly struct CardContent
    {
        public readonly string Title;
        public readonly string LevelText;
        public readonly string Description;
        public readonly Sprite Icon;
        public readonly Color RarityColor;

        public CardContent(string title, string levelText, string description, Sprite icon, Color rarityColor)
        {
            Title = title;
            LevelText = levelText;
            Description = description;
            Icon = icon;
            RarityColor = rarityColor;
        }
    }

    /// <summary>One clickable card on the level-up screen.</summary>
    public class LevelUpCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private Image rarityStripe;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text level;
        [SerializeField] private TMP_Text description;

        public Button Button => button;

        public void Show(in CardContent content)
        {
            title.text = content.Title;
            level.text = content.LevelText;
            description.text = content.Description;

            icon.sprite = content.Icon;
            icon.enabled = content.Icon != null;
            icon.preserveAspect = true;

            rarityStripe.color = content.RarityColor;
            title.color = content.RarityColor;
        }
    }
}

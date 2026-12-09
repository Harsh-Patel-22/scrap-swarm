using ScrapSwarm.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>One row of the shop: icon, name, effect, level pips, price and Buy button. Display only.</summary>
    public class ShopItemRow : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [SerializeField] private Image[] pips;
        [SerializeField] private TMP_Text costLabel;
        [SerializeField] private Button buyButton;
        [SerializeField] private Color pipOn = new Color(1f, 0.82f, 0.25f);
        [SerializeField] private Color pipOff = new Color(1f, 1f, 1f, 0.15f);

        public Button BuyButton => buyButton;

        // A few string builds per purchase, never per frame.
        public void Show(ShopItemData item, int level, int cost, bool canBuy)
        {
            icon.sprite = item.icon;
            title.text = item.displayName;
            description.text = item.description;

            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].gameObject.SetActive(i < item.maxLevel); // the Reroll Chip shows 3 pips, the rest 5
                pips[i].color = i < level ? pipOn : pipOff;
            }

            costLabel.text = level >= item.maxLevel ? "MAX" : cost.ToString();

            // Spec 6: disabled (not hidden) when the player can't afford it, so the price stays visible as a goal.
            buyButton.interactable = canBuy;
        }
    }
}

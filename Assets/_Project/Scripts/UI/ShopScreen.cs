using System;
using ScrapSwarm.Core;
using ScrapSwarm.Data;
using ScrapSwarm.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// The permanent shop (main menu). ShopModel decides prices and whether a purchase is allowed; this screen
    /// shows the rows, handles the Buy clicks and saves after every purchase (spec 4.10).
    /// </summary>
    public class ShopScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private ShopCatalog catalog;
        [SerializeField] private ShopItemRow[] rows;
        [SerializeField] private TMP_Text coinsLabel;
        [SerializeField] private Button backButton;

        private ShopModel model;
        private Action onClosed;

        private void Awake()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i; // each listener needs its own copy of the index
                rows[i].BuyButton.onClick.AddListener(() => Buy(index));
            }

            backButton.onClick.AddListener(Close);
            panel.SetActive(false);
        }

        public void Open(Action closed)
        {
            onClosed = closed;
            model = new ShopModel(Services.Save.Data);
            panel.SetActive(true);
            Refresh();
            Select(backButton.gameObject);
        }

        public void Close()
        {
            panel.SetActive(false);
            onClosed?.Invoke();
        }

        private void Buy(int index)
        {
            ShopItemData item = catalog.items[index];
            if (!model.TryBuy(item.id, item.maxLevel))
            {
                return;
            }

            Services.Save.Save();
            Refresh();

            // A maxed or now-unaffordable Buy button is disabled; move the selection so a gamepad isn't stranded.
            if (!rows[index].BuyButton.interactable)
            {
                Select(backButton.gameObject);
            }
        }

        private void Refresh()
        {
            coinsLabel.text = model.Coins + " coins";

            int count = Mathf.Min(rows.Length, catalog.items.Length);
            for (int i = 0; i < count; i++)
            {
                ShopItemData item = catalog.items[i];
                rows[i].Show(item, model.GetLevel(item.id), model.NextCost(item.id), model.CanBuy(item.id, item.maxLevel));
            }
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

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class InventorySlot : MonoBehaviour , IPointerClickHandler
{
    
    public ItemSO itemSO;
    public int quantity;

    public Image itemImage;
    public TMP_Text quantityText;

    public InventoryManager inventoryManager;
    private ShopManager activeShop;

    public void Start()
    {
        inventoryManager = GetComponentInParent<InventoryManager>();
    }


    private void OnEnable()
    {
        ShopKeeper.OnShopStateChanged += HandleShopStateChanged;
    }

    private void OnDisable()
    {
        ShopKeeper.OnShopStateChanged -= HandleShopStateChanged;
    }

    private void HandleShopStateChanged(ShopManager shopManager, bool isOpen)
    {
        activeShop = isOpen ? shopManager : null;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (GameplayModal.IsBlockingInventory) return;
        if(itemSO != null && !itemSO.isQuestItem && quantity > 0)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                if(activeShop != null)
                {
                    var soldItem = itemSO;
                    if (activeShop.SellItem(itemSO))
                    {
                        quantity--;
                        UpdateUI();
                        inventoryManager.NotifyChanged(soldItem);
                    }
                }
                else
                {
                    if (itemSO.currentHealth > 0 &&
                    StatsManager.Instance.currentHealth >= StatsManager.Instance.maxHealth)
                    {
                        return;
                    }
                    inventoryManager.UseItem(this);
                }

                
            } else if (eventData.button == PointerEventData.InputButton.Right)
            {
                inventoryManager.DropItem(this);
             }
        }
    }

    public void UpdateUI()
    {
        if(quantity <= 0)
        {
            itemSO = null;
        }

        if (itemSO != null)
        {
            if (itemImage == null || quantityText == null) return;
            itemImage.sprite = itemSO.icon;
            itemImage.gameObject.SetActive(true);
            quantityText.text = quantity.ToString();
        }
        else
        {
            if (itemImage == null || quantityText == null) return;
            itemImage.gameObject.SetActive(false);
            quantityText.text = "";
        }
    }


}

using UnityEngine;
using System.Collections.Generic;

public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance { get; private set; }
    public CanvasGroup CanvasGroup => GetComponent<CanvasGroup>();
    [SerializeField] private ShopSlot[] shopSlots;
    [SerializeField] private InventoryManager inventoryManager;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => Instance = null;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(transform.root.gameObject);
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    private InventoryManager Inventory
    {
        get
        {
            if (InventoryManager.Instance != null) inventoryManager = InventoryManager.Instance;
            return inventoryManager;
        }
    }

    public void PopulateShopItem(List<ShopItems> shopItems)
    {
        if (shopSlots == null) return;
        shopItems ??= new List<ShopItems>();
        for(int i = 0; i < shopItems.Count && i < shopSlots.Length; i++)
        {
            ShopItems shopItem = shopItems[i];
            shopSlots[i].Initialize(shopItem.itemSO, shopItem.price);
            shopSlots[i].gameObject.SetActive(true);
        }

        for (int i = shopItems.Count; i < shopSlots.Length; i++)
        {
            shopSlots[i].gameObject.SetActive(false);
        }
    }

    public void TryBuyItem(ItemSO itemSO, int price)
    {
        var inventory = Inventory;
        if (itemSO == null || itemSO.isQuestItem || price < 0 || inventory == null || inventory.gold < price) return;
        if (!inventory.TryAddItem(itemSO, 1)) return;
        inventory.gold -= price;
        inventory.NotifyChanged(itemSO);
    }

    public bool SellItem(ItemSO itemSO)
    {
        var inventory = Inventory;
        if (itemSO == null || itemSO.isQuestItem || inventory == null || !inventory.HasItem(itemSO) || shopSlots == null) return false;

        foreach (var slot in shopSlots)
        {
            if (slot != null && slot.gameObject.activeSelf && slot.itemSO == itemSO)
            {
                inventory.gold += slot.price;
                inventory.NotifyChanged(itemSO);
                return true;
            }
        }
        return false;
    }
}

[System.Serializable]
public class ShopItems
{
    public ItemSO itemSO;
    public int price;
}

using System;
using UnityEngine;
using TMPro;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;
    public InventorySlot[] itemSlots;
    public UseItem useItem;
    public int gold;
    public TMP_Text goldText;
    public GameObject lootPrefab;
    public Transform player;

    public static event Action<int> OnExperienceGained;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (itemSlots != null)
        {
            foreach (InventorySlot slot in itemSlots)
            {
                if (slot == null) continue;
                slot.UpdateUI();
                if (slot.itemSO != null && slot.quantity > 0)
                    GameManager.Instance?.DialogueHistory?.RecordItem(slot.itemSO);
            }
        }

        if (goldText != null) goldText.text = gold.ToString();
    }

    private void OnEnable()
    {
        Loot.OnItemLooted += AddItem;
    }

    private void OnDisable()
    {
        Loot.OnItemLooted -= AddItem;
    }

    public void AddItem(ItemSO itemSO, int quantity)
    {
        AddItemToInventory(itemSO, quantity);
        QuestEvents.OnQuestProgressChanged?.Invoke();
    }

    // Quest pickups stay in their chest when the bag is full, instead of becoming
    // overflow loot that can disappear during a scene change.
    public bool TryAddItem(ItemSO itemSO, int quantity)
    {
        if (itemSO == null || quantity <= 0) return false;
        if (!itemSO.isGold && !itemSO.isEXP)
        {
            int space = 0;
            if (itemSlots != null)
                foreach (var slot in itemSlots)
                    if (slot != null)
                        space += slot.itemSO == null ? itemSO.stackSize :
                            slot.itemSO == itemSO ? Mathf.Max(0, itemSO.stackSize - slot.quantity) : 0;
            if (space < quantity) return false;
        }
        AddItem(itemSO, quantity);
        return true;
    }

    private void AddItemToInventory(ItemSO itemSO, int quantity)
    {
        if (itemSO == null || quantity <= 0) return;

        if (itemSO.isGold)
        {
            gold += quantity;
            GameManager.Instance?.DialogueHistory?.RecordItem(itemSO);
            if (goldText != null) goldText.text = gold.ToString();
            return;
        }

        if (itemSO.isEXP)
        {
            OnExperienceGained?.Invoke(quantity);
            return;
        }

        if (itemSlots == null) return;

        foreach (InventorySlot slot in itemSlots)
        {
            if (slot == null || slot.itemSO != itemSO || slot.quantity >= itemSO.stackSize)
                continue;

            int added = Mathf.Min(itemSO.stackSize - slot.quantity, quantity);
            slot.quantity += added;
            quantity -= added;
            if (added > 0) GameManager.Instance?.DialogueHistory?.RecordItem(itemSO);
            slot.UpdateUI();
            if (quantity <= 0) return;
        }

        foreach (InventorySlot slot in itemSlots)
        {
            if (slot == null || slot.itemSO != null) continue;

            int added = Mathf.Min(itemSO.stackSize, quantity);
            slot.itemSO = itemSO;
            slot.quantity = added;
            quantity -= added;
            if (added > 0) GameManager.Instance?.DialogueHistory?.RecordItem(itemSO);
            slot.UpdateUI();
            if (quantity <= 0) return;
        }

        if (quantity > 0) DropLoot(itemSO, quantity);
    }

    public void RemoveItem(ItemSO itemSO, int quantity)
    {
        if (itemSO == null || quantity <= 0) return;

        if (itemSO.isGold)
        {
            gold = Mathf.Max(0, gold - quantity);
            if (goldText != null) goldText.text = gold.ToString();
            QuestEvents.OnQuestProgressChanged?.Invoke();
            return;
        }

        if (itemSlots == null) return;

        for (int i = 0; i < itemSlots.Length && quantity > 0; i++)
        {
            InventorySlot slot = itemSlots[i];
            if (slot == null || slot.itemSO != itemSO || slot.quantity <= 0)
                continue;

            int removed = Mathf.Min(slot.quantity, quantity);
            slot.quantity -= removed;
            quantity -= removed;

            if (slot.quantity <= 0)
            {
                slot.quantity = 0;
                slot.itemSO = null;
            }

            slot.UpdateUI();
        }
        QuestEvents.OnQuestProgressChanged?.Invoke();
    }

    public void DropItem(InventorySlot slot)
    {
        if (slot == null || slot.itemSO == null || slot.itemSO.isQuestItem || slot.quantity <= 0) return;
        DropLoot(slot.itemSO, 1);
        slot.quantity--;
        if (slot.quantity <= 0)
        {
            slot.itemSO = null;
        }
        slot.UpdateUI();
        QuestEvents.OnQuestProgressChanged?.Invoke();
    }

    private void DropLoot(ItemSO itemSO, int quantity)
    {
        Loot loot = Instantiate(lootPrefab, player.position, Quaternion.identity).GetComponent<Loot>();
        loot.Initialize(itemSO, quantity);
    }

    public void UseItem(InventorySlot slot)
    {
        if (slot != null && slot.itemSO != null && !slot.itemSO.isQuestItem && slot.quantity > 0)
        {
            useItem.ApplyItemEffects(slot.itemSO);

            slot.quantity--;
            if (slot.quantity <= 0)
            {
                slot.itemSO = null;
            }
            slot.UpdateUI();
            QuestEvents.OnQuestProgressChanged?.Invoke();
        }
    }

    public bool HasItem(ItemSO itemSO)
    {
        if (itemSO == null) return false;
        if (itemSO.isGold) return gold > 0;
        if (itemSlots == null) return false;

        foreach (InventorySlot slot in itemSlots)
            if (slot != null && slot.itemSO == itemSO && slot.quantity > 0)
                return true;

        return false;
    }

    public int GetItemQuantity(ItemSO itemSO)
    {
        if (itemSO == null) return 0;
        if (itemSO.isGold) return gold;
        if (itemSlots == null) return 0;
        int total = 0;
        foreach (var slot in itemSlots)
        {
            if (slot != null && slot.itemSO == itemSO)
            {
                total += slot.quantity;
            }
        }
        return total;
    }
}

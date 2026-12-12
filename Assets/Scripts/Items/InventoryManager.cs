using System;
using System.Collections.Generic;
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
    public static event Action<ItemSO> OnInventoryChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        Instance = null;
        OnExperienceGained = null;
        OnInventoryChanged = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(transform.root.gameObject);
    }
    private void OnDestroy() { if (Instance == this) Instance = null; }
    private void Start()
    {
        if (itemSlots != null)
            foreach (var slot in itemSlots)
            {
                if (slot == null) continue;
                slot.inventoryManager = this;
                slot.UpdateUI();
                if (slot.itemSO != null && slot.quantity > 0)
                    GameManager.Instance?.DialogueHistory?.RecordItem(slot.itemSO);
            }
        RefreshGold();
    }
    private void RefreshGold() { if (goldText != null) goldText.text = gold.ToString(); }
    public void NotifyChanged(ItemSO item)
    {
        RefreshGold();
        OnInventoryChanged?.Invoke(item);
    }

    public int GetItemQuantity(ItemSO item)
    {
        if (item == null) return 0;
        if (item.isGold) return gold;
        int total = 0;
        if (itemSlots != null)
            foreach (var slot in itemSlots)
                if (slot != null && slot.itemSO == item && slot.quantity > 0) total += slot.quantity;
        return total;
    }
    public bool HasItem(ItemSO item) => GetItemQuantity(item) > 0;

    // Work against a copy first. No items, gold or quest state change until the whole exchange fits.
    public bool TryExchange(List<QuestObjective> costs, List<QuestReward> rewards, Action commitQuest, out string reason)
    {
        reason = "";
        int length = itemSlots?.Length ?? 0;
        var items = new ItemSO[length];
        var amounts = new int[length];
        for (int i = 0; i < length; i++)
            if (itemSlots[i] != null && itemSlots[i].quantity > 0)
            { items[i] = itemSlots[i].itemSO; amounts[i] = itemSlots[i].quantity; }
        int nextGold = gold;
        var changed = new HashSet<ItemSO>();
        int exp = 0;
        if (costs != null)
            foreach (var cost in costs)
            {
                var item = cost?.targetItem;
                if (item == null || cost.requiredAmount <= 0) continue;
                int remaining = cost.requiredAmount;
                if (item.isGold)
                {
                    if (nextGold < remaining) { reason = "Không đủ vàng."; return false; }
                    nextGold -= remaining;
                    remaining = 0;
                }
                else
                    for (int i = 0; i < length && remaining > 0; i++)
                    {
                        if (items[i] != item) continue;
                        int take = Mathf.Min(remaining, amounts[i]);
                        amounts[i] -= take;
                        remaining -= take;
                        if (amounts[i] == 0) items[i] = null;
                    }
                if (remaining > 0) { reason = "Không đủ " + item.itemName + "."; return false; }
                changed.Add(item);
            }
        if (rewards != null)
            foreach (var reward in rewards)
            {
                var item = reward?.itemSO;
                if (item == null || reward.quantity <= 0) continue;
                if (item.isGold) nextGold += reward.quantity;
                else if (item.isEXP) exp += reward.quantity;
                else if (!Allocate(items, amounts, item, reward.quantity))
                { reason = "Túi đầy. Hãy dọn chỗ cho vật phẩm thưởng."; return false; }
                changed.Add(item);
            }

        for (int i = 0; i < length; i++)
        {
            if (itemSlots[i] == null) continue;
            itemSlots[i].itemSO = items[i];
            itemSlots[i].quantity = amounts[i];
            itemSlots[i].UpdateUI();
        }
        gold = nextGold;
        commitQuest?.Invoke();
        foreach (var item in changed)
        {
            GameManager.Instance?.DialogueHistory?.RecordItem(item);
            NotifyChanged(item);
        }
        if (exp > 0) OnExperienceGained?.Invoke(exp);
        return true;
    }

    private bool Allocate(ItemSO[] items, int[] amounts, ItemSO item, int quantity)
    {
        int stack = Mathf.Max(1, item.stackSize);
        for (int i = 0; i < items.Length && quantity > 0; i++)
        {
            if (itemSlots[i] == null || items[i] != item) continue;
            int add = Mathf.Min(Mathf.Max(0, stack - amounts[i]), quantity);
            amounts[i] += add;
            quantity -= add;
        }
        for (int i = 0; i < items.Length && quantity > 0; i++)
        {
            if (itemSlots[i] == null || items[i] != null) continue;
            int add = Mathf.Min(stack, quantity);
            items[i] = item;
            amounts[i] = add;
            quantity -= add;
        }
        return quantity == 0;
    }

    public bool TryAddItem(ItemSO item, int quantity)
    {
        if (item == null || quantity <= 0) return false;
        return TryExchange(null, new List<QuestReward> { new() { itemSO = item, quantity = quantity } }, null, out _);
    }

    public void AddItem(ItemSO item, int quantity)
    {
        if (item == null || quantity <= 0) return;
        if (TryAddItem(item, quantity)) return;
        // Legacy grants keep their overflow in the world. Pickup itself never removes a full-bag item.
        DropLoot(item, quantity);
        QuestEvents.OnNotice?.Invoke("Túi đầy. Vật phẩm vẫn ở dưới đất.");
    }

    public void RemoveItem(ItemSO item, int quantity)
    {
        if (item == null || quantity <= 0) return;
        if (item.isGold) gold = Mathf.Max(0, gold - quantity);
        else if (itemSlots != null)
            foreach (var slot in itemSlots)
            {
                if (quantity <= 0) break;
                if (slot == null || slot.itemSO != item) continue;
                int take = Mathf.Min(slot.quantity, quantity);
                slot.quantity -= take;
                quantity -= take;
                slot.UpdateUI();
            }
        NotifyChanged(item);
    }

    public void DropItem(InventorySlot slot)
    {
        if (slot == null || slot.itemSO == null || slot.itemSO.isQuestItem || slot.quantity <= 0 || GameplayModal.IsBlockingInventory) return;
        var item = slot.itemSO;
        if (!DropLoot(item, 1)) return;
        slot.quantity--;
        slot.UpdateUI();
        NotifyChanged(item);
    }

    private bool DropLoot(ItemSO item, int quantity)
    {
        if (lootPrefab == null) return false;
        if (player == null) player = FindFirstObjectByType<PlayerHealth>()?.transform;
        if (player == null) return false;
        var loot = Instantiate(lootPrefab, player.position, Quaternion.identity).GetComponent<Loot>();
        loot.Initialize(item, quantity);
        QuestManager.Instance?.RecordDrop(loot);
        return true;
    }

    public void UseItem(InventorySlot slot)
    {
        if (slot == null || slot.itemSO == null || slot.itemSO.isQuestItem || slot.quantity <= 0 || GameplayModal.IsBlockingInventory) return;
        var item = slot.itemSO;
        if (useItem != null) useItem.ApplyItemEffects(item);
        slot.quantity--;
        slot.UpdateUI();
        NotifyChanged(item);
    }
}

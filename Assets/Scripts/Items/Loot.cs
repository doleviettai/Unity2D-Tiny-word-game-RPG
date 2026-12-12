using System;
using UnityEngine;

public class Loot : MonoBehaviour
{
    public ItemSO itemSO;
    public SpriteRenderer sr;
    public Animator anim;
    public bool canBePickedUp = true;
    public int quantity;
    public string pointId;
    [NonSerialized] public string dropId;
    private bool pickedUp;
    private float nextFullNotice;
    public bool IsAvailable => !pickedUp && itemSO != null && quantity > 0;
    public static event Action<ItemSO, int> OnItemLooted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => OnItemLooted = null;

    private void OnValidate() { if (itemSO != null && sr != null) sr.sprite = itemSO.icon; }
    public void Initialize(ItemSO item, int amount)
    {
        itemSO = item;
        quantity = amount;
        canBePickedUp = false;
        pickedUp = false;
        if (sr != null && item != null) sr.sprite = item.icon;
        if (item != null) name = item.itemName;
    }

    private void OnTriggerEnter2D(Collider2D other) => TryPickup(other);
    private void OnTriggerStay2D(Collider2D other) => TryPickup(other);
    public bool TryPickup(Collider2D other)
    {
        if (!IsAvailable || !canBePickedUp || GameplayModal.IsOpen ||
            !(other.CompareTag("Player") || other.transform.root.CompareTag("Player"))) return false;
        var inventory = InventoryManager.Instance;
        if (inventory == null) return false;
        pickedUp = true; // Guard re-entry, multiple player colliders and event callbacks.
        if (!inventory.TryAddItem(itemSO, quantity))
        {
            pickedUp = false;
            if (Time.unscaledTime >= nextFullNotice)
            {
                nextFullNotice = Time.unscaledTime + 2;
                QuestEvents.OnNotice?.Invoke("Túi đầy. Nấm và vật phẩm vẫn ở dưới đất.");
            }
            return false;
        }
        canBePickedUp = false;
        if (!string.IsNullOrEmpty(pointId)) QuestManager.Instance?.SetPointAvailable(pointId, false);
        QuestManager.Instance?.RemoveDrop(dropId);
        if (anim != null) anim.Play("LootPickup");
        OnItemLooted?.Invoke(itemSO, quantity);
        Destroy(gameObject, .5f);
        return true;
    }
    private void OnTriggerExit2D(Collider2D other)
    {
        if ((other.CompareTag("Player") || other.transform.root.CompareTag("Player")) && !pickedUp)
            canBePickedUp = true;
    }
}

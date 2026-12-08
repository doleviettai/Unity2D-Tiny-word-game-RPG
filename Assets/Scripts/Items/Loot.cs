using System;
using UnityEngine;

public class Loot : MonoBehaviour
{
    public ItemSO itemSO;
    public SpriteRenderer sr;
    public Animator anim;


    public bool canBePickedUp = true;
    public int quantity;
    private bool pickedUp;
    public static event Action<ItemSO, int> OnItemLooted;

    private void OnValidate()
    {
        if(itemSO == null)
        {
            return;
        }
        if (sr != null) sr.sprite = itemSO.icon;
        this.name = itemSO.itemName;
    }

    public void Initialize(ItemSO itemSO , int quantity) 
    {
        this.itemSO = itemSO;
        this.quantity = quantity;
        canBePickedUp = false;
        pickedUp = false;
        UpdateAppearance();
    }

    private void UpdateAppearance()
    {
        
        if (sr != null) sr.sprite = itemSO.icon;
        this.name = itemSO.itemName;
        
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (pickedUp || !canBePickedUp || !collision.CompareTag("Player")) return;
        if (itemSO == null || quantity <= 0)
        {
            Debug.LogWarning($"Loot {name} has no item or a non-positive quantity.", this);
            return;
        }
        if (OnItemLooted == null)
        {
            Debug.LogWarning("No InventoryManager is listening for loot pickups.", this);
            return;
        }

        pickedUp = true;
        canBePickedUp = false;
        if (anim != null) anim.Play("LootPickup");
        OnItemLooted.Invoke(itemSO, quantity);
        Destroy(gameObject, 0.5f);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") && !pickedUp)
            canBePickedUp = true;

    }
}

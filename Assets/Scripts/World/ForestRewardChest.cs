using UnityEngine;

// Open on approach, then use the project's normal Loot pipeline for the reward.
public class ForestRewardChest : MonoBehaviour
{
    public Sprite openSprite;
    public GameObject lootPrefab;
    public ItemSO gold;
    public int quantity = 100;
    public bool IsOpen { get; private set; }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsOpen || !other.CompareTag("Player")) return;
        if (lootPrefab == null || gold == null) return;
        IsOpen = true;
        GetComponent<SpriteRenderer>().sprite = openSprite;
        var reward = Instantiate(lootPrefab, other.transform.position, Quaternion.identity).GetComponent<Loot>();
        reward.Initialize(gold, quantity);
        reward.canBePickedUp = true;
        // Preserve the normal pickup animation and event; let the next physics step collect it.
    }
}

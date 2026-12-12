using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class QuestSupplyChest : MonoBehaviour
{
    public QuestSO quest;
    public ItemSO supplyItem;
    public Sprite closedSprite;
    public Sprite openSprite;
    public bool IsOpen { get; private set; }

    private void OnEnable()
    {
        QuestEvents.OnQuestProgressChanged += RefreshAppearance;
        RefreshAppearance();
    }

    private void Start() => RefreshAppearance();
    private void OnDisable() => QuestEvents.OnQuestProgressChanged -= RefreshAppearance;

    private void RefreshAppearance()
    {
        var manager = QuestManager.Instance;
        IsOpen = manager != null && (manager.GetHasCompletedQuest(quest) ||
            (InventoryManager.Instance != null && InventoryManager.Instance.HasItem(supplyItem)));
        GetComponent<SpriteRenderer>().sprite = IsOpen ? openSprite : closedSprite;
    }

    private void OnTriggerEnter2D(Collider2D other) => TryCollect(other);
    private void OnTriggerStay2D(Collider2D other) => TryCollect(other);

    private void TryCollect(Collider2D other)
    {
        if (IsOpen || !other.CompareTag("Player")) return;
        var manager = QuestManager.Instance;
        if (manager == null || !manager.IsQuestAccepted(quest) || supplyItem == null || InventoryManager.Instance == null) return;
        if (InventoryManager.Instance.TryAddItem(supplyItem, 1)) RefreshAppearance();
    }
}

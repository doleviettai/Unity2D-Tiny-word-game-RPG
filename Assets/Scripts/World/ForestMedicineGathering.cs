using System.Collections.Generic;
using UnityEngine;

public class ForestMedicineGathering : MonoBehaviour
{
    public QuestSO quest;
    public ItemSO mushroom;
    public GameObject lootPrefab;
    public float regrowDelay = 10;
    public float playerClearance = 1.5f;
    [System.Serializable]
    public class Point
    {
        public string id;
        public Vector2 position;
        [System.NonSerialized] public Loot loot;
    }
    public List<Point> points = new();
    private float replenishAt = -1;
    private bool initialized;

    private void Start() => Update();
    private void Update()
    {
        var manager = QuestManager.Instance;
        var inventory = InventoryManager.Instance;
        if (manager == null || inventory == null || quest == null || lootPrefab == null) return;
        if (!initialized)
        {
            initialized = true;
            if (!manager.GetHasCompletedQuest(quest))
                foreach (var point in points)
                    if (manager.IsPointAvailable(point.id)) Spawn(point);
        }
        if (!manager.IsQuestAccepted(quest) || manager.GetHasCompletedQuest(quest)) return;
        int total = inventory.GetItemQuantity(mushroom) + CountWorldMushrooms();
        if (total >= 3) { replenishAt = -1; return; }
        if (replenishAt < 0) replenishAt = Time.time + regrowDelay;
        if (Time.time < replenishAt) return;
        var player = FindFirstObjectByType<PlayerHealth>();
        int missing = 3 - total;
        foreach (var point in points)
        {
            if (missing <= 0) break;
            if (point.loot != null && point.loot.IsAvailable) continue;
            if (player != null && Vector2.Distance(player.transform.position, point.position) < playerClearance) continue;
            manager.SetPointAvailable(point.id, true);
            Spawn(point);
            missing--;
        }
        replenishAt = missing > 0 ? Time.time + 1 : -1;
    }
    public int CountWorldMushrooms()
    {
        int count = 0;
        foreach (var loot in FindObjectsByType<Loot>(FindObjectsSortMode.None))
            if (loot.gameObject.scene == gameObject.scene && loot.itemSO == mushroom && loot.IsAvailable)
                count += loot.quantity;
        return count;
    }
    private void Spawn(Point point)
    {
        if (point.loot != null && point.loot.IsAvailable) return;
        if (point.loot != null) Destroy(point.loot.gameObject);
        var obj = Instantiate(lootPrefab, point.position, Quaternion.identity, transform);
        point.loot = obj.GetComponent<Loot>();
        point.loot.Initialize(mushroom, 1);
        point.loot.pointId = point.id;
        point.loot.canBePickedUp = true;
        var sort = obj.GetComponent<ForestDepthSort>() ?? obj.AddComponent<ForestDepthSort>();
        sort.target = point.loot.sr;
        sort.feetOffset = -.3f;
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }
    private readonly Dictionary<QuestSO, Dictionary<QuestObjective, int>> questProgress = new();
    private readonly HashSet<QuestSO> completedQuests = new();
    private readonly Dictionary<QuestSO, HashSet<ActorSO>> confirmations = new();
    private readonly Dictionary<QuestSO, HashSet<string>> defeatedEnemyTargets = new();
    private readonly Dictionary<string, bool> gatheringPoints = new();
    private readonly Dictionary<string, DroppedItem> droppedItems = new();
    private bool exchanging;

    private class DroppedItem
    {
        public string scene;
        public ItemSO item;
        public int quantity;
        public Vector3 position;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => Instance = null;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(transform.root.gameObject);
    }

    private void OnEnable()
    {
        if (Instance != this) return;
        QuestEvents.IsQuestComplete += IsQuestComplete;
        InventoryManager.OnInventoryChanged += InventoryChanged;
        SceneManager.sceneLoaded += SceneLoaded;
    }

    private void OnDisable()
    {
        QuestEvents.IsQuestComplete -= IsQuestComplete;
        InventoryManager.OnInventoryChanged -= InventoryChanged;
        SceneManager.sceneLoaded -= SceneLoaded;
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }
    public bool IsQuestAccepted(QuestSO quest) => quest != null && questProgress.ContainsKey(quest);
    public bool GetHasCompletedQuest(QuestSO quest) => quest != null && completedQuests.Contains(quest);
    public List<QuestSO> GetActiveQuests() => new(questProgress.Keys);
    public List<QuestSO> GetTrackedQuests()
    {
        var quests = GetActiveQuests();
        quests.AddRange(completedQuests);
        return quests;
    }

    public bool ArePrimaryObjectivesComplete(QuestSO quest)
    {
        if (!IsQuestAccepted(quest)) return false;
        foreach (var objective in quest.objectives)
            if (!objective.requiresQuestConfirmation && GetCurrentAmount(quest, objective) < objective.requiredAmount)
                return false;
        return true;
    }

    public bool IsQuestConfirmed(QuestSO quest)
    {
        if (!IsQuestAccepted(quest)) return false;
        bool hasConfirmation = false;
        foreach (var objective in quest.objectives)
        {
            if (!objective.requiresQuestConfirmation) continue;
            hasConfirmation = true;
            if (!HasConfirmed(quest, objective.targetNPC)) return false;
        }
        return hasConfirmation;
    }

    // Keep existing map 2 callers on the same confirmation state as map 3.
    public bool ConfirmQuest(QuestSO quest, ActorSO actor) => Confirm(quest, actor);

    public void AcceptQuest(QuestSO quest)
    {
        if (quest == null || IsQuestAccepted(quest) || GetHasCompletedQuest(quest)) return;
        questProgress.Add(quest, new());
        Refresh(quest);
        QuestEvents.OnQuestAccepted?.Invoke(quest);
        QuestEvents.OnNotice?.Invoke("Đã nhận: " + quest.questName);
        QuestEvents.OnProgressChanged?.Invoke();
    }

    private void Refresh(QuestSO quest)
    {
        if (quest?.objectives == null) return;
        foreach (var objective in quest.objectives) UpdateObjectiveProgress(quest, objective);
    }

    public bool IsQuestComplete(QuestSO quest)
    {
        if (!IsQuestAccepted(quest)) return false;
        Refresh(quest);
        if (quest.objectives == null) return true;
        foreach (var objective in quest.objectives)
            if (objective != null && GetCurrentAmount(quest, objective) < objective.requiredAmount) return false;
        return true;
    }

    public bool HasConfirmed(QuestSO quest, ActorSO actor = null)
    {
        if (quest == null || !confirmations.TryGetValue(quest, out var actors)) return false;
        return actor == null ? actors.Count > 0 : actors.Contains(actor);
    }

    // Confirmation deliberately excludes confirmation objectives, avoiding a circular requirement.
    public bool CanConfirm(QuestSO quest, ActorSO actor)
    {
        if (!IsQuestAccepted(quest) || actor == null || HasConfirmed(quest, actor)) return false;
        bool matches = false;
        foreach (var objective in quest.objectives)
        {
            if (objective.requiresQuestConfirmation)
            {
                if (objective.targetNPC == actor) matches = true;
            }
            else if (GetCurrentAmount(quest, objective) < objective.requiredAmount) return false;
        }
        return matches;
    }

    public bool Confirm(QuestSO quest, ActorSO actor)
    {
        if (!CanConfirm(quest, actor)) return false;
        if (!confirmations.TryGetValue(quest, out var actors)) confirmations.Add(quest, actors = new());
        actors.Add(actor);
        Refresh(quest);
        QuestEvents.OnNotice?.Invoke("Đã xác nhận: " + quest.questName + ". Hãy mang đủ vật phẩm về bảng nhiệm vụ.");
        QuestEvents.OnProgressChanged?.Invoke();
        return true;
    }

    public bool CompleteQuest(QuestSO quest, QuestBoard board = null) => TryCompleteQuest(quest, board, out _);

    public bool IsEnemyMemberDefeated(QuestSO quest, string enemyGroupId, string uniqueMemberId)
    {
        if (string.IsNullOrEmpty(enemyGroupId) || string.IsNullOrEmpty(uniqueMemberId)) return false;
        string key = enemyGroupId + ":" + uniqueMemberId;
        if (quest != null)
            return (IsQuestAccepted(quest) || GetHasCompletedQuest(quest)) &&
                defeatedEnemyTargets.TryGetValue(quest, out var questMembers) && questMembers.Contains(key);
        foreach (var tracked in GetTrackedQuests())
            if (defeatedEnemyTargets.TryGetValue(tracked, out var trackedMembers) && trackedMembers.Contains(key)) return true;
        return false;
    }

    public bool RecordEnemyDefeated(QuestSO quest, string enemyGroupId, string uniqueMemberId)
    {
        if (string.IsNullOrEmpty(enemyGroupId) || string.IsNullOrEmpty(uniqueMemberId)) return false;
        string key = enemyGroupId + ":" + uniqueMemberId;
        bool changed = false;
        foreach (var activeQuest in GetActiveQuests())
        {
            if (quest != null && activeQuest != quest) continue;
            if (activeQuest.objectives == null || !activeQuest.objectives.Exists(o => o != null && o.targetEnemyId == enemyGroupId)) continue;
            if (!defeatedEnemyTargets.TryGetValue(activeQuest, out var members))
                defeatedEnemyTargets.Add(activeQuest, members = new HashSet<string>());
            if (!members.Add(key)) continue;
            Refresh(activeQuest);
            changed = true;
        }
        if (changed) QuestEvents.OnProgressChanged?.Invoke();
        return changed;
    }

    public bool TryCompleteQuest(QuestSO quest, QuestBoard board, out string reason)
    {
        reason = "";
        if (exchanging || !IsQuestComplete(quest)) { reason = "Nhiệm vụ chưa đủ điều kiện nhận thưởng."; return false; }
        if (quest.RequiresBoard &&
            (board == null || !board.CanTurnIn(quest)))
        {
            reason = "Hãy nhận thưởng tại bảng nhiệm vụ trong làng.";
            return false;
        }
        var inventory = InventoryManager.Instance;
        if (inventory == null) { reason = "Chưa tìm thấy túi đồ."; return false; }
        exchanging = true;
        bool success;
        try
        {
            // Board quests reserve space for the whole reward. Legacy NPC quests
            // keep their original overflow-loot behavior (e.g. Green Hills).
            success = inventory.TryExchange(quest.objectives, quest.RequiresBoard ? quest.rewards : null, () =>
            {
                questProgress.Remove(quest);
                completedQuests.Add(quest);
            }, out reason);
            if (success && !quest.RequiresBoard && quest.rewards != null)
                foreach (var reward in quest.rewards)
                {
                    if (reward?.itemSO == null || reward.quantity <= 0) continue;
                    int remaining = reward.quantity;
                    int batch = reward.itemSO.isGold || reward.itemSO.isEXP ? remaining : Mathf.Max(1, reward.itemSO.stackSize);
                    while (remaining > 0)
                    {
                        int amount = Mathf.Min(remaining, batch);
                        inventory.AddItem(reward.itemSO, amount);
                        remaining -= amount;
                    }
                }
        }
        finally { exchanging = false; }
        if (!success) { QuestEvents.OnNotice?.Invoke(reason); return false; }
        QuestEvents.OnNotice?.Invoke("Đã nhận thưởng: " + quest.questName);
        QuestEvents.OnProgressChanged?.Invoke();
        return true;
    }

    public void UpdateObjectiveProgress(QuestSO quest, QuestObjective objective)
    {
        if (objective == null || !IsQuestAccepted(quest)) return;
        int amount = 0;
        if (objective.requiresQuestConfirmation)
            amount = HasConfirmed(quest, objective.targetNPC) ? objective.requiredAmount : 0;
        else if (objective.targetItem != null)
            amount = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemQuantity(objective.targetItem) : 0;
        else if (objective.HasEnemyTarget && defeatedEnemyTargets.TryGetValue(quest, out var members))
        {
            string prefix = objective.targetEnemyId + ":";
            foreach (var member in members)
                if (member.StartsWith(prefix, System.StringComparison.Ordinal)) amount++;
            amount = Mathf.Min(amount, objective.requiredAmount);
        }
        else if (objective.targetLocation != null)
            amount = GameManager.Instance?.LocationHistory?.HasVisitedLocation(objective.targetLocation) == true ? objective.requiredAmount : 0;
        else if (objective.targetNPC != null)
            amount = GameManager.Instance?.DialogueHistory?.HasSpokenWith(objective.targetNPC) == true ? objective.requiredAmount : 0;
        questProgress[quest][objective] = amount;
    }

    public int GetCurrentAmount(QuestSO quest, QuestObjective objective)
    {
        if (objective == null) return 0;
        if (GetHasCompletedQuest(quest)) return objective.requiredAmount;
        UpdateObjectiveProgress(quest, objective);
        return quest != null && questProgress.TryGetValue(quest, out var progress) &&
            progress.TryGetValue(objective, out int amount) ? amount : 0;
    }

    public string GetProgressText(QuestSO quest, QuestObjective objective)
    {
        int amount = GetCurrentAmount(quest, objective);
        if (objective.HasEnemyTarget)
            return amount >= objective.requiredAmount ? "Hoàn thành" : $"{amount}/{objective.requiredAmount}";
        if (objective.targetItem != null) return amount + "/" + objective.requiredAmount;
        return amount >= objective.requiredAmount ? "Hoàn thành" : "Đang làm";
    }

    public string GetStatusText(QuestSO quest)
    {
        if (GetHasCompletedQuest(quest)) return "Đã nhận thưởng";
        if (IsQuestComplete(quest)) return "Đủ điều kiện nhận thưởng";
        return IsQuestAccepted(quest) ? "Đang làm" : "Chưa nhận";
    }

    public string GetGuidance(QuestSO quest)
    {
        if (GetHasCompletedQuest(quest) || !IsQuestAccepted(quest)) return string.Empty;
        if (IsQuestComplete(quest)) return quest.RequiresBoard
            ? "Về QuestBoard trong làng để trả nhiệm vụ và nhận thưởng." : "Đã đủ điều kiện trả nhiệm vụ.";
        if (ArePrimaryObjectivesComplete(quest) && !IsQuestConfirmed(quest) && !string.IsNullOrEmpty(quest.confirmationHint))
            return quest.confirmationHint;
        foreach (var objective in quest.objectives)
            if (GetCurrentAmount(quest, objective) < objective.requiredAmount)
                return "Tiếp theo: " + objective.description + ".";
        return string.Empty;
    }

    private void InventoryChanged(ItemSO item)
    {
        foreach (var quest in GetActiveQuests())
        {
            if (quest.objectives == null) continue;
            foreach (var objective in quest.objectives)
            {
                if (objective.targetItem != item) continue;
                int before = questProgress[quest].TryGetValue(objective, out int previous) ? previous : 0;
                UpdateObjectiveProgress(quest, objective);
                int after = GetCurrentAmount(quest, objective);
                if (after > before)
                    QuestEvents.OnNotice?.Invoke(item.itemName + ": " + after + "/" + objective.requiredAmount +
                        (after >= objective.requiredAmount ? HasConfirmed(quest) ? " — Đã đủ, hãy về bảng nhiệm vụ." : " — Đã đủ, hãy gặp người xác nhận." : ""));
            }
        }
        QuestEvents.OnProgressChanged?.Invoke();
    }

    public bool IsPointAvailable(string id)
    {
        if (!gatheringPoints.ContainsKey(id)) gatheringPoints.Add(id, true);
        return gatheringPoints[id];
    }
    public void SetPointAvailable(string id, bool available) => gatheringPoints[id] = available;

    public void RecordDrop(Loot loot)
    {
        loot.dropId = System.Guid.NewGuid().ToString("N");
        droppedItems[loot.dropId] = new DroppedItem {
            scene = loot.gameObject.scene.name, item = loot.itemSO,
            quantity = loot.quantity, position = loot.transform.position
        };
    }
    public void RemoveDrop(string id) { if (!string.IsNullOrEmpty(id)) droppedItems.Remove(id); }

    private void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (InventoryManager.Instance?.lootPrefab == null) return;
        foreach (var entry in droppedItems)
        {
            var data = entry.Value;
            if (data.scene != scene.name) continue;
            var obj = Instantiate(InventoryManager.Instance.lootPrefab, data.position, Quaternion.identity);
            var loot = obj.GetComponent<Loot>();
            loot.Initialize(data.item, data.quantity);
            loot.dropId = entry.Key;
            loot.canBePickedUp = true;
        }
        QuestEvents.OnProgressChanged?.Invoke();
    }
}

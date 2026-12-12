using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }
    private readonly Dictionary<QuestSO, Dictionary<QuestObjective, int>> questProgress = new();
    private readonly Dictionary<QuestSO, HashSet<string>> defeatedEnemyTargets = new();
    private readonly List<QuestSO> completedQuests = new();

    private void Awake()
    {
        // GameManager preserves QuestCanvas and removes scene copies of its UI.
        if (Instance != null && Instance != this) { enabled = false; return; }
        Instance = this;
    }

    private void OnEnable() => QuestEvents.IsQuestComplete += IsQuestComplete;
    private void OnDisable() => QuestEvents.IsQuestComplete -= IsQuestComplete;
    private void OnDestroy() { if (Instance == this) Instance = null; }

    public bool IsQuestAccepted(QuestSO questSO) => questSO != null && questProgress.ContainsKey(questSO);
    public List<QuestSO> GetActiveQuests() => new(questProgress.Keys);

    public List<QuestSO> GetTrackedQuests()
    {
        var quests = GetActiveQuests();
        quests.AddRange(completedQuests);
        return quests;
    }

    public void AcceptQuest(QuestSO questSO)
    {
        if (questSO == null || IsQuestAccepted(questSO) || GetHasCompletedQuest(questSO)) return;
        questProgress.Add(questSO, new Dictionary<QuestObjective, int>());
        foreach (var objective in questSO.objectives) UpdateObjectiveProgress(questSO, objective);
        QuestEvents.OnQuestAccepted?.Invoke(questSO);
        QuestEvents.OnQuestProgressChanged?.Invoke();
    }

    public bool IsQuestComplete(QuestSO questSO)
    {
        if (!IsQuestAccepted(questSO)) return false;
        foreach (var objective in questSO.objectives)
            if (GetCurrentAmount(questSO, objective) < objective.requiredAmount) return false;
        return true;
    }

    public bool ArePrimaryObjectivesComplete(QuestSO questSO)
    {
        if (!IsQuestAccepted(questSO)) return false;
        foreach (var objective in questSO.objectives)
            if (!objective.requiresQuestConfirmation &&
                GetCurrentAmount(questSO, objective) < objective.requiredAmount) return false;
        return true;
    }

    public bool IsQuestConfirmed(QuestSO questSO)
    {
        if (!IsQuestAccepted(questSO)) return false;
        bool hasConfirmation = false;
        foreach (var objective in questSO.objectives)
        {
            if (!objective.requiresQuestConfirmation) continue;
            hasConfirmation = true;
            if (GetCurrentAmount(questSO, objective) < objective.requiredAmount) return false;
        }
        return hasConfirmation;
    }

    public bool ConfirmQuest(QuestSO questSO, ActorSO actor)
    {
        if (actor == null || !ArePrimaryObjectivesComplete(questSO)) return false;
        bool changed = false;
        foreach (var objective in questSO.objectives)
        {
            if (!objective.requiresQuestConfirmation || objective.targetNPC != actor) continue;
            questProgress[questSO][objective] = objective.requiredAmount;
            changed = true;
        }
        if (changed) QuestEvents.OnQuestProgressChanged?.Invoke();
        return changed;
    }

    public bool CompleteQuest(QuestSO questSO, QuestBoard board = null)
    {
        if (!IsQuestComplete(questSO) || InventoryManager.Instance == null) return false;
        if (questSO.boardOnly && (board == null || !board.CanAccessQuest(questSO))) return false;

        // Close the transaction before inventory events refresh the UI.
        questProgress.Remove(questSO);
        completedQuests.Add(questSO);
        foreach (var objective in questSO.objectives)
            if (objective.targetItem != null && objective.requiredAmount > 0)
                InventoryManager.Instance.RemoveItem(objective.targetItem, objective.requiredAmount);
        foreach (var reward in questSO.rewards)
            if (reward.itemSO != null && reward.quantity > 0)
                InventoryManager.Instance.AddItem(reward.itemSO, reward.quantity);
        QuestEvents.OnQuestProgressChanged?.Invoke();
        return true;
    }

    public bool GetHasCompletedQuest(QuestSO questSO) => questSO != null && completedQuests.Contains(questSO);

    public bool IsEnemyMemberDefeated(QuestSO questSO, string enemyGroupId, string uniqueMemberId)
    {
        if (string.IsNullOrEmpty(enemyGroupId) || string.IsNullOrEmpty(uniqueMemberId)) return false;
        string key = enemyGroupId + ":" + uniqueMemberId;
        if (questSO != null)
        {
            return (IsQuestAccepted(questSO) || GetHasCompletedQuest(questSO)) &&
                   defeatedEnemyTargets.TryGetValue(questSO, out var set) && set.Contains(key);
        }

        foreach (var tracked in GetTrackedQuests())
            if (defeatedEnemyTargets.TryGetValue(tracked, out var set) && set.Contains(key))
                return true;
        return false;
    }

    public bool RecordEnemyDefeated(QuestSO questSO, string enemyGroupId, string uniqueMemberId)
    {
        if (string.IsNullOrEmpty(enemyGroupId)) return false;
        string member = string.IsNullOrEmpty(uniqueMemberId) ? System.Guid.NewGuid().ToString("N") : uniqueMemberId;
        string key = enemyGroupId + ":" + member;
        bool changed = false;

        foreach (var activeQuest in GetActiveQuests())
        {
            if (questSO != null && activeQuest != questSO) continue;
            bool hasMatchingObjective = false;
            foreach (var objective in activeQuest.objectives)
            {
                if (objective != null && objective.targetEnemyId == enemyGroupId)
                {
                    hasMatchingObjective = true;
                    break;
                }
            }
            if (!hasMatchingObjective) continue;

            if (!defeatedEnemyTargets.TryGetValue(activeQuest, out var set))
            {
                set = new HashSet<string>();
                defeatedEnemyTargets[activeQuest] = set;
            }

            if (set.Add(key))
            {
                foreach (var objective in activeQuest.objectives)
                    if (objective != null && objective.targetEnemyId == enemyGroupId)
                        UpdateObjectiveProgress(activeQuest, objective);
                changed = true;
            }
        }

        if (changed) QuestEvents.OnQuestProgressChanged?.Invoke();
        return changed;
    }

    public void UpdateObjectiveProgress(QuestSO questSO, QuestObjective objective)
    {
        if (!IsQuestAccepted(questSO) || objective == null) return;
        var progress = questProgress[questSO];
        // Confirmation belongs to this quest, never casual NPC talk history.
        if (objective.requiresQuestConfirmation)
        {
            if (!progress.ContainsKey(objective)) progress[objective] = 0;
            return;
        }
        int amount = 0;
        if (objective.targetItem != null)
            amount = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemQuantity(objective.targetItem) : 0;
        else if (objective.HasEnemyTarget)
        {
            int defeated = 0;
            if (defeatedEnemyTargets.TryGetValue(questSO, out var set))
            {
                string prefix = objective.targetEnemyId + ":";
                foreach (string entry in set)
                    if (entry.StartsWith(prefix, System.StringComparison.Ordinal))
                        defeated++;
            }
            amount = Mathf.Min(defeated, objective.requiredAmount);
        }
        else if (objective.targetLocation != null &&
                 (GameManager.Instance?.LocationHistory?.HasVisitedLocation(objective.targetLocation) ?? false))
            amount = objective.requiredAmount;
        else if (objective.targetNPC != null &&
                 (GameManager.Instance?.DialogueHistory?.HasSpokenWith(objective.targetNPC) ?? false))
            amount = objective.requiredAmount;
        progress[objective] = amount;
    }

    public int GetCurrentAmount(QuestSO questSO, QuestObjective objective)
    {
        if (GetHasCompletedQuest(questSO)) return objective.requiredAmount;
        UpdateObjectiveProgress(questSO, objective);
        return IsQuestAccepted(questSO) && questProgress[questSO].TryGetValue(objective, out int amount) ? amount : 0;
    }

    public string GetProgressText(QuestSO questSO, QuestObjective objective)
    {
        int amount = GetCurrentAmount(questSO, objective);
        if (amount >= objective.requiredAmount) return "Hoàn thành";
        return (objective.targetItem != null || objective.HasEnemyTarget)
            ? $"{amount}/{objective.requiredAmount}"
            : "Đang làm";
    }

    public string GetStatusText(QuestSO questSO)
    {
        if (GetHasCompletedQuest(questSO)) return "Đã nhận thưởng";
        if (IsQuestComplete(questSO)) return "Đủ điều kiện nhận thưởng";
        return IsQuestAccepted(questSO) ? "Đang làm" : "Chưa nhận";
    }

    public string GetGuidance(QuestSO questSO)
    {
        if (GetHasCompletedQuest(questSO)) return "Đã nhận thưởng.";
        if (!IsQuestAccepted(questSO)) return string.Empty;
        if (IsQuestComplete(questSO))
            return questSO.boardOnly ? "Về QuestBoard trong làng để trả nhiệm vụ và nhận thưởng." : "Đã đủ điều kiện trả nhiệm vụ.";
        if (ArePrimaryObjectivesComplete(questSO) && !string.IsNullOrEmpty(questSO.confirmationHint))
            return questSO.confirmationHint;
        foreach (var objective in questSO.objectives)
            if (GetCurrentAmount(questSO, objective) < objective.requiredAmount) return "Tiếp theo: " + objective.description + ".";
        return string.Empty;
    }
}

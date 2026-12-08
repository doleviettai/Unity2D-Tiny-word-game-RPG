using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class QuestManager : MonoBehaviour
{
    // [SerializeField] private QuestManager questManager;
    // public void HandleQuestClicked(QuestSO questSO){
    //     Debug.Log($"===Clicked Quest: {questSO.questName}===");
    //     foreach (var objective in questSO.objectives){
    //         Debug.Log($"Objective: {objective.description} => {questManager.GetProgressText(questSO, objective)}")
    //     }
    // }
    private Dictionary<QuestSO, Dictionary<QuestObjective, int>> questProgress = new();

    public void UpdateObjectiveProgress(QuestSO questSO, QuestObjective objective){
        if (!questProgress.ContainsKey(questSO)){
            questProgress[questSO] = new Dictionary<QuestObjective, int >();

            var progressDictionary = questProgress[questSO];
            int newAmount = 0;

            if (objective.targetItem != null){
                newAmount = InventoryManager.Instance.GetItemQuantity(objective.targetItem);
            }
            else if (objective.targetLocation != null && GameManager.Instance.LocationHistory.HasVisitedLocation(objective.targetLocation))
            {
                newAmount = objective.requiredAmount;
            }
            else if (objective.targetNPC != null && GameManager.Instance.DialogueHistory.HasSpokenWith(objective.targetNPC))
                {
                    newAmount = objective.requiredAmount;
                }
            progressDictionary[objective] = newAmount;
        }
    }

    public string GetProgressText(QuestSO questSO, QuestObjective objective){
        int currentAmount = 0;
        if (currentAmount >= objective.requiredAmount)
        return "complete";
        else if (objective.targetItem != null)
        return $"{currentAmount}/{objective.requiredAmount}";
        else
        return "in progress";
    }

    public int GetCurrentAmount(QuestSO questSO, QuestObjective objective){
        if(questProgress.TryGetValue(questSO, out var objectiveDictionary)){
            if (objectiveDictionary.TryGetValue(objective, out int amount))
                return amount;
        }
        return 0;
    }
}

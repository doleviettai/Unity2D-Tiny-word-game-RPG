using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DialogueSO", menuName = "Dialogue/DialogueNode")]
public class DialogueSO : ScriptableObject
{
    public DialogueLine[] lines;
    public DialogueOption[] options;
    [Header("Per-quest condition (optional; does not use global NPC history)")]
    public QuestDialogueCondition questCondition;
    public QuestSO confirmQuestOnEnd;

    [Header("Conditional Requirements")]
    public ActorSO[] requiredNPCs;
    public LocationSO[] requiredLocations;
    public ItemSO[] requiredItems;

    [Header("Completed Quest Requirements (Optional)")]
    public QuestSO[] requiredCompletedQuests;

    [Header("Quest Offer (Optional)")]
    public QuestSO offerQuestOnEnd;

    [Header("Quest Turn-In (Optional)")]
    public QuestSO turnInQuestOnEnd;

    [Header("Conversation Flow")]
    public bool removeAfterPlay;
    public List<DialogueSO> removeTheseOnPlay = new List<DialogueSO>();

    public bool HasRequirements =>
        (questCondition != null && questCondition.quest != null) || HasAny(requiredNPCs) || HasAny(requiredLocations) || HasAny(requiredItems) || HasAny(requiredCompletedQuests);

    public int GatePriority
    {
        get
        {
            if (questCondition != null && questCondition.quest != null) return 500;
            if (HasAny(requiredCompletedQuests)) return 400 + Count(requiredCompletedQuests);
            if (HasAny(requiredItems)) return 300 + Count(requiredItems);
            if (HasAny(requiredLocations)) return 200 + Count(requiredLocations);
            if (HasAny(requiredNPCs)) return 100 + Count(requiredNPCs);
            return 0;
        }
    }

    public bool IsConditionMet()
    {
        return GetMissingRequirements() == string.Empty;
    }

    public string GetMissingRequirements()
    {
        var missing = new List<string>();
        if (questCondition != null && questCondition.quest != null && !questCondition.Matches())
            missing.Add("Quest dialogue condition");
        GameManager game = GameManager.Instance;

        if (requiredCompletedQuests != null)
        {
            foreach (QuestSO quest in requiredCompletedQuests)
            {
                if (quest != null)
                {
                    bool isComplete = QuestEvents.IsQuestComplete != null && QuestEvents.IsQuestComplete(quest);
                    if (!isComplete)
                        missing.Add(quest.questName);
                }
            }
        }

        if (requiredNPCs != null)
            foreach (ActorSO actor in requiredNPCs)
                if (actor != null &&
                    (game == null || game.DialogueHistory == null ||
                     !game.DialogueHistory.HasSpokenWith(actor)))
                    missing.Add(actor.actorName);

        if (requiredLocations != null)
            foreach (LocationSO location in requiredLocations)
                if (location != null &&
                    (game == null || game.LocationHistory == null ||
                     !game.LocationHistory.HasVisitedLocation(location)))
                    missing.Add(location.displayName);

        if (requiredItems != null)
            foreach (ItemSO item in requiredItems)
            {
                if (item == null)
                {
                    missing.Add("Unassigned item");
                    continue;
                }

                bool inInventory = InventoryManager.Instance != null &&
                                   InventoryManager.Instance.HasItem(item);
                bool previouslyCollected = game != null && game.DialogueHistory != null &&
                                           game.DialogueHistory.HasCollectedItem(item);
                if (!inInventory && !previouslyCollected)
                    missing.Add(item.itemName);
            }

        return string.Join(", ", missing);
    }

    private static bool HasAny<T>(T[] values) where T : UnityEngine.Object
    {
        return Count(values) > 0;
    }

    private static int Count<T>(T[] values) where T : UnityEngine.Object
    {
        if (values == null) return 0;
        int count = 0;
        foreach (T value in values)
            if (value != null) count++;
        return count;
    }
}

[System.Serializable]
public class DialogueLine
{
    public ActorSO speaker;
    [TextArea(3, 5)] public string text;
}

[System.Serializable]
public class DialogueOption
{
    public string optionText;
    public DialogueSO nextDialogue;
}

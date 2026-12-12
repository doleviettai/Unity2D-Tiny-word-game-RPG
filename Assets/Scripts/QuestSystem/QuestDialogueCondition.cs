using UnityEngine;

public enum QuestDialogueState { Paid, NotAccepted, ConfirmedMissingItems, ConfirmedReady, CanConfirm, AcceptedMissingItems }

[System.Serializable]
public class QuestDialogueCondition
{
    public QuestSO quest;
    public ActorSO actor;
    public QuestDialogueState state;
    public bool Matches()
    {
        var manager = QuestManager.Instance;
        if (manager == null || quest == null) return false;
        bool paid = manager.GetHasCompletedQuest(quest);
        bool accepted = manager.IsQuestAccepted(quest);
        bool confirmed = manager.HasConfirmed(quest, actor);
        bool items = true;
        foreach (var objective in quest.objectives)
            if (!objective.requiresQuestConfirmation && manager.GetCurrentAmount(quest, objective) < objective.requiredAmount)
                items = false;
        return state switch
        {
            QuestDialogueState.Paid => paid,
            QuestDialogueState.NotAccepted => !paid && !accepted,
            QuestDialogueState.ConfirmedMissingItems => accepted && confirmed && !items,
            QuestDialogueState.ConfirmedReady => accepted && confirmed && items,
            QuestDialogueState.CanConfirm => accepted && !confirmed && manager.CanConfirm(quest, actor),
            QuestDialogueState.AcceptedMissingItems => accepted && !confirmed && !items,
            _ => false
        };
    }
}

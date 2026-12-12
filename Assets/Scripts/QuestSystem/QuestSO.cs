using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "QuestSO", menuName = "QuestSO")]
public class QuestSO : ScriptableObject
{
    public string questName;
    [TextArea] public string questDescription;
    public int questLevel;
    public List<QuestObjective> objectives;
    public List<QuestReward> rewards;
    public bool boardOnly;
    [TextArea] public string confirmationHint;
}

[System.Serializable]
public class QuestObjective
{
    public string description;
    [SerializeField] private Object target;
    public ItemSO targetItem => target as ItemSO;
    public ActorSO targetNPC => target as ActorSO;
    public LocationSO targetLocation => target as LocationSO;
    public string targetEnemyId;
    public bool HasEnemyTarget => !string.IsNullOrEmpty(targetEnemyId);
    public bool requiresQuestConfirmation;

    public int requiredAmount;
    public int currentAmount;
}

[System.Serializable]
public class QuestReward
{
    public ItemSO itemSO;
    public int quantity;
}

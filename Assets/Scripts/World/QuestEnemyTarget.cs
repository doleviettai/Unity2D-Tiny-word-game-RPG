using UnityEngine;

public class QuestEnemyTarget : MonoBehaviour
{
    public QuestSO quest;
    public string enemyGroupId;
    public string uniqueMemberId;
    private bool reported;

    private void OnEnable()
    {
        QuestEvents.OnQuestProgressChanged += SyncVisibility;
        SyncVisibility();
    }

    private void Start() => SyncVisibility();

    private void OnDisable() => QuestEvents.OnQuestProgressChanged -= SyncVisibility;

    private void SyncVisibility()
    {
        var manager = QuestManager.Instance;
        if (manager != null && manager.IsEnemyMemberDefeated(quest, enemyGroupId, uniqueMemberId))
            gameObject.SetActive(false);
    }

    public void NotifyDefeated()
    {
        if (reported) return;
        reported = true;
        QuestManager.Instance?.RecordEnemyDefeated(quest, enemyGroupId, uniqueMemberId);
    }
}

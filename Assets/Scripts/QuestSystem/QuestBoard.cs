using System.Collections.Generic;
using UnityEngine;

public class QuestBoard : MonoBehaviour
{
    [SerializeField] private QuestSO questToOffer;
    [SerializeField] private QuestSO questToTurnIn;
    [SerializeField] private List<QuestSO> quests = new();
    private readonly HashSet<Collider2D> playersInRange = new();

    public List<QuestSO> GetQuests()
    {
        var result = new List<QuestSO>();
        foreach (var quest in quests)
            if (quest != null && !result.Contains(quest)) result.Add(quest);
        if (questToOffer != null && !result.Contains(questToOffer)) result.Add(questToOffer);
        if (questToTurnIn != null && !result.Contains(questToTurnIn)) result.Add(questToTurnIn);
        return result;
    }

    public bool CanAccessQuest(QuestSO quest)
    {
        return isActiveAndEnabled && playersInRange.Count > 0 && GetQuests().Contains(quest);
    }

    private void Update()
    {
        if (playersInRange.Count > 0 && Input.GetButtonDown("Interact") &&
            !(GameManager.Instance?.Dialogue?.isDialogueActive ?? false)) Interact();
    }

    public void Interact()
    {
        if (!isActiveAndEnabled || playersInRange.Count == 0) return;
        QuestEvents.OnQuestBoardRequested?.Invoke(this);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") || collision.transform.root.CompareTag("Player"))
            playersInRange.Add(collision);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (playersInRange.Remove(collision) && playersInRange.Count == 0)
            QuestEvents.OnQuestBoardClosed?.Invoke(this);
    }

    private void OnDisable()
    {
        playersInRange.Clear();
        QuestEvents.OnQuestBoardClosed?.Invoke(this);
    }
}

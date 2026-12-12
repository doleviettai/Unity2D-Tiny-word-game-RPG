using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class QuestBoard : MonoBehaviour
{
    [SerializeField] private QuestSO questToOffer;
    [SerializeField] private QuestSO questToTurnIn;
    [FormerlySerializedAs("quests")]
    [SerializeField] private List<QuestSO> additionalQuests = new();
    private readonly HashSet<Collider2D> players = new();
    public bool PlayerInRange => players.Count > 0;
    public List<QuestSO> GetQuests()
    {
        var quests = new List<QuestSO>();
        void Add(QuestSO quest) { if (quest != null && !quests.Contains(quest)) quests.Add(quest); }
        Add(questToOffer); Add(questToTurnIn);
        foreach (var quest in additionalQuests) Add(quest);
        return quests;
    }
    public bool CanAccessQuest(QuestSO quest) => isActiveAndEnabled && PlayerInRange && GetQuests().Contains(quest);
    public bool CanTurnIn(QuestSO quest)
    {
        if (!CanAccessQuest(quest)) return false;
        string scene = !string.IsNullOrEmpty(quest.turnInScene) ? quest.turnInScene : quest.boardOnly ? "SampleScene" : null;
        return string.IsNullOrEmpty(scene) || (gameObject.scene.name == scene && SceneManager.GetActiveScene().name == scene);
    }

    private void Update()
    {
        if (PlayerInRange && GameplayModal.CanInteract && Input.GetButtonDown("Interact"))
            Open();
    }
    public void Open()
    {
        if (!isActiveAndEnabled || !PlayerInRange || !GameplayModal.CanInteract) return;
        QuestEvents.OnBoardRequested?.Invoke(this);
    }
    public void Interact() => Open();
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") || other.transform.root.CompareTag("Player")) players.Add(other);
    }
    private void OnTriggerExit2D(Collider2D other) => players.Remove(other);
    private void OnDisable() => players.Clear();
}

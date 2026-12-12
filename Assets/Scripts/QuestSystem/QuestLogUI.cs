using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class QuestLogUI : MonoBehaviour
{
    [SerializeField] private QuestManager questManager;
    [SerializeField] private TMP_Text questNameText;
    [SerializeField] private TMP_Text questDescriptionText;
    [SerializeField] private QuestObjectiveSlot[] objectiveSlots;
    [SerializeField] private QuestRewardSlot[] rewardSlots;
    [SerializeField] private QuestSO noAvailableQuestSO;
    [SerializeField] private QuestLogSlot[] questSlots;
    [Header("Canvas Groups")]
    [SerializeField] private CanvasGroup questCanvas;
    [SerializeField] private CanvasGroup acceptCanvasGroup;
    [SerializeField] private CanvasGroup declineCanvasGroup;
    [SerializeField] private CanvasGroup completeCanvasGroup;

    private QuestSO questSO;
    private QuestBoard activeBoard;
    private QuestSO dialogueOffer;
    private QuestSO dialogueTurnIn;

    private void Start()
    {
        RefreshCurrentQuestView();
        SetCanvasState(questCanvas, false);
        SetButtonLabel(acceptCanvasGroup, "Nhận nhiệm vụ");
        SetButtonLabel(declineCanvasGroup, "Từ chối");
        SetButtonLabel(completeCanvasGroup, "Nhận thưởng");
    }

    private void OnEnable()
    {
        QuestEvents.OnQuestOfferRequested += ShowQuestOffer;
        QuestEvents.OnQuestTurnInRequested += ShowQuestTurnIn;
        QuestEvents.OnQuestBoardRequested += ShowQuestBoard;
        QuestEvents.OnQuestBoardClosed += CloseQuestBoard;
        QuestEvents.OnQuestProgressChanged += RefreshProgress;
    }

    private void OnDisable()
    {
        QuestEvents.OnQuestOfferRequested -= ShowQuestOffer;
        QuestEvents.OnQuestTurnInRequested -= ShowQuestTurnIn;
        QuestEvents.OnQuestBoardRequested -= ShowQuestBoard;
        QuestEvents.OnQuestBoardClosed -= CloseQuestBoard;
        QuestEvents.OnQuestProgressChanged -= RefreshProgress;
    }

    public void ShowQuestBoard(QuestBoard board)
    {
        if (board == null) return;
        var available = board.GetQuests();
        if (available.Count == 0 || !board.CanAccessQuest(available[0])) return;
        activeBoard = board;
        dialogueOffer = dialogueTurnIn = null;
        RefreshQuestList();
        // Ready quests are selected first; all entries remain selectable.
        var selected = available.Find(q => questManager.IsQuestComplete(q));
        if (selected == null) selected = available.Find(q => !questManager.GetHasCompletedQuest(q));
        HandleQuestClicked(selected != null ? selected : available[0]);
        SetCanvasState(questCanvas, true);
    }

    private void CloseQuestBoard(QuestBoard board)
    {
        if (activeBoard != board) return;
        activeBoard = null;
        RefreshProgress();
    }

    public void ShowQuestOffer(QuestSO incomingQuestSO)
    {
        if (incomingQuestSO == null || incomingQuestSO.boardOnly) return;
        activeBoard = null;
        dialogueTurnIn = null;
        dialogueOffer = incomingQuestSO;
        HandleQuestClicked(incomingQuestSO);
        SetCanvasState(questCanvas, true);
    }

    public void ShowQuestTurnIn(QuestSO incomingQuestSO)
    {
        if (incomingQuestSO == null || incomingQuestSO.boardOnly) return;
        activeBoard = null;
        dialogueOffer = null;
        dialogueTurnIn = incomingQuestSO;
        HandleQuestClicked(incomingQuestSO);
        SetCanvasState(questCanvas, true);
    }

    public void OnAcceptQuestClicked()
    {
        if (!CanAccept()) return;
        questManager.AcceptQuest(questSO);
        RefreshProgress();
    }

    public void OnDeclineQuestClicked()
    {
        activeBoard = null;
        dialogueOffer = dialogueTurnIn = null;
        RefreshButtons();
        SetCanvasState(questCanvas, false);
    }

    public void OnCompleteQuestClicked()
    {
        if (!CanTurnIn()) return;
        questManager.CompleteQuest(questSO, activeBoard);
        dialogueTurnIn = null;
        RefreshProgress();
    }

    public void RefreshCurrentQuestView()
    {
        activeBoard = null;
        dialogueOffer = dialogueTurnIn = null;
        RefreshQuestList();
        var tracked = questManager.GetTrackedQuests();
        if (questSO == null || !tracked.Contains(questSO))
            questSO = tracked.Count > 0 ? tracked[0] : noAvailableQuestSO;
        HandleQuestClicked(questSO);
    }

    private void RefreshProgress()
    {
        if (questManager == null) return;
        RefreshQuestList();
        if (questSO != null) HandleQuestClicked(questSO);
        else RefreshButtons();
    }

    public void HandleQuestClicked(QuestSO selected)
    {
        if (selected == null) return;
        questSO = selected;
        questNameText.text = selected.questName;
        string guidance = questManager.GetGuidance(selected);
        questDescriptionText.text = selected.questDescription +
            (string.IsNullOrEmpty(guidance) ? string.Empty : "\n\n" + guidance);
        DisplayObjectives();
        DisplayRewards();
        RefreshButtons();
    }

    private bool AtBoard() => activeBoard != null && activeBoard.CanAccessQuest(questSO);
    private bool CanAccept() => questSO != null && questSO != noAvailableQuestSO &&
        !questManager.IsQuestAccepted(questSO) && !questManager.GetHasCompletedQuest(questSO) &&
        (AtBoard() || (!questSO.boardOnly && dialogueOffer == questSO));
    private bool CanTurnIn() => questSO != null && questManager.IsQuestComplete(questSO) &&
        (AtBoard() || (!questSO.boardOnly && dialogueTurnIn == questSO));

    private void RefreshButtons()
    {
        bool accept = CanAccept();
        SetCanvasState(acceptCanvasGroup, accept);
        SetCanvasState(declineCanvasGroup, accept);
        SetCanvasState(completeCanvasGroup, CanTurnIn());
    }

    private void DisplayObjectives()
    {
        for (int i = 0; i < objectiveSlots.Length; i++)
        {
            bool visible = questSO.objectives != null && i < questSO.objectives.Count;
            objectiveSlots[i].gameObject.SetActive(visible);
            if (!visible) continue;
            var objective = questSO.objectives[i];
            objectiveSlots[i].RefreshObjectives(objective.description,
                questManager.GetProgressText(questSO, objective),
                questManager.GetCurrentAmount(questSO, objective) >= objective.requiredAmount);
        }
    }

    private void DisplayRewards()
    {
        for (int i = 0; i < rewardSlots.Length; i++)
        {
            bool visible = questSO.rewards != null && i < questSO.rewards.Count && questSO.rewards[i].itemSO != null;
            rewardSlots[i].gameObject.SetActive(visible);
            if (visible) rewardSlots[i].DisplayReward(questSO.rewards[i].itemSO.icon, questSO.rewards[i].quantity);
        }
    }

    public void RefreshQuestList()
    {
        var quests = activeBoard != null ? activeBoard.GetQuests() : new List<QuestSO>();
        foreach (var tracked in questManager.GetTrackedQuests())
            if (!quests.Contains(tracked)) quests.Add(tracked);
        for (int i = 0; i < questSlots.Length; i++)
        {
            if (i < quests.Count) questSlots[i].SetQuest(quests[i]);
            else questSlots[i].ClearSlot();
        }
    }

    private static void SetButtonLabel(CanvasGroup group, string text)
    {
        if (group == null) return;
        var label = group.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.text = text;
    }

    private static void SetCanvasState(CanvasGroup group, bool activate)
    {
        if (group == null) return;
        group.alpha = activate ? 1 : 0;
        group.blocksRaycasts = activate;
        group.interactable = activate;
    }
}

using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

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
    private QuestBoard board;
    private List<QuestSO> boardQuests;
    private bool legacyTurnIn;

    public QuestSO SelectedQuest => questSO;
    public bool IsVisible => questCanvas != null && questCanvas.alpha > .5f;
    public bool IsRewardVisible => completeCanvasGroup != null && completeCanvasGroup.interactable;

    private void Start() { Close(); RefreshQuestList(); }
    private void OnEnable()
    {
        QuestEvents.OnQuestOfferRequested += ShowQuestOffer;
        QuestEvents.OnQuestTurnInRequested += ShowQuestTurnIn;
        QuestEvents.OnBoardRequested += ShowBoard;
        QuestEvents.OnProgressChanged += Refresh;
    }
    private void OnDisable()
    {
        QuestEvents.OnQuestOfferRequested -= ShowQuestOffer;
        QuestEvents.OnQuestTurnInRequested -= ShowQuestTurnIn;
        QuestEvents.OnBoardRequested -= ShowBoard;
        QuestEvents.OnProgressChanged -= Refresh;
        Close();
    }
    private QuestManager Manager => QuestManager.Instance != null ? QuestManager.Instance : questManager;
    private void Update()
    {
        if (IsVisible && !GameplayModal.Owns(this))
        {
            if (!GameplayModal.TryOpen(this, Close)) { SetCanvasState(questCanvas, false); return; }
        }
        else if (!IsVisible && GameplayModal.Owns(this)) GameplayModal.Release(this);
        if (IsVisible && boardQuests != null && (board == null || !board.PlayerInRange)) Close();
        if (IsVisible && legacyTurnIn && questSO != null && Manager != null && !Manager.IsQuestComplete(questSO)) Refresh();
    }
    public void ShowBoard(QuestBoard source)
    {
        if (source == null || !GameplayModal.TryOpen(this, Close)) return;
        board = source;
        legacyTurnIn = false;
        boardQuests = source.GetQuests();
        SetCanvasState(questCanvas, true);
        RefreshQuestList();
        HandleQuestClicked(boardQuests.Count > 0 ? boardQuests[0] : noAvailableQuestSO);
    }
    public void ShowQuestOffer(QuestSO incoming)
    {
        if (incoming == null || !GameplayModal.TryOpen(this, Close)) return;
        board = null; boardQuests = null; legacyTurnIn = false;
        SetCanvasState(questCanvas, true);
        HandleQuestClicked(incoming);
    }
    public void ShowQuestTurnIn(QuestSO incoming)
    {
        if (incoming == null || !GameplayModal.TryOpen(this, Close)) return;
        board = null; boardQuests = null; legacyTurnIn = string.IsNullOrEmpty(incoming.turnInScene);
        SetCanvasState(questCanvas, true);
        HandleQuestClicked(incoming);
    }
    public void RefreshCurrentQuestView()
    {
        board = null; boardQuests = null; legacyTurnIn = false;
        RefreshQuestList();
        var active = Manager?.GetActiveQuests();
        HandleQuestClicked(questSO != null && Manager != null && Manager.IsQuestAccepted(questSO)
            ? questSO : active != null && active.Count > 0 ? active[0] : noAvailableQuestSO);
    }
    public void OnAcceptQuestClicked()
    {
        if (Manager == null || questSO == null || questSO == noAvailableQuestSO) return;
        if (board != null && !board.PlayerInRange) return;
        Manager.AcceptQuest(questSO);
        Refresh();
    }
    public void OnDeclineQuestClicked() => Close();
    public void OnCompleteQuestClicked()
    {
        if (Manager == null || questSO == null || (!legacyTurnIn && (board == null || !board.CanTurnIn(questSO)))) return;
        if (!Manager.TryCompleteQuest(questSO, board, out string reason))
            QuestEvents.OnNotice?.Invoke(reason);
        Refresh();
    }
    public void Close()
    {
        SetCanvasState(questCanvas, false);
        SetCanvasState(acceptCanvasGroup, false);
        SetCanvasState(declineCanvasGroup, false);
        SetCanvasState(completeCanvasGroup, false);
        board = null; boardQuests = null; legacyTurnIn = false;
        GameplayModal.Release(this);
    }
    private void Refresh()
    {
        RefreshQuestList();
        if (questSO != null) HandleQuestClicked(questSO);
    }
    public void HandleQuestClicked(QuestSO selected)
    {
        if (selected == null) return;
        legacyTurnIn = legacyTurnIn && string.IsNullOrEmpty(selected.turnInScene);
        questSO = selected;
        var manager = Manager;
        if (questNameText != null) questNameText.text = selected.questName;
        bool accepted = manager != null && manager.IsQuestAccepted(selected);
        bool paid = manager != null && manager.GetHasCompletedQuest(selected);
        bool ready = accepted && manager.IsQuestComplete(selected);
        string status = selected == noAvailableQuestSO ? "" :
            paid ? "Đã nhận thưởng" : ready ? "Đủ điều kiện nhận thưởng — Về bảng nhiệm vụ ở làng." :
            accepted && manager.HasConfirmed(selected) ? "Đã xác nhận — Giữ đủ vật phẩm và về bảng nhiệm vụ." :
            accepted ? "Đang làm" : "Chưa nhận";
        if (questDescriptionText != null) questDescriptionText.text = selected.questDescription + "\n\n" + status;
        bool real = selected != noAvailableQuestSO;
        bool canOffer = real && !accepted && !paid && (boardQuests != null || !legacyTurnIn);
        SetCanvasState(acceptCanvasGroup, canOffer);
        SetCanvasState(declineCanvasGroup, canOffer);
        SetCanvasState(completeCanvasGroup, real && ready &&
            (legacyTurnIn || (board != null && board.CanTurnIn(selected))));
        if (objectiveSlots != null)
            for (int i = 0; i < objectiveSlots.Length; i++)
            {
                if (objectiveSlots[i] == null) continue;
                bool show = selected.objectives != null && i < selected.objectives.Count;
                objectiveSlots[i].gameObject.SetActive(show);
                if (!show) continue;
                var objective = selected.objectives[i];
                string progress = paid ? "Hoàn thành" : manager != null ? manager.GetProgressText(selected, objective) : "Đang làm";
                objectiveSlots[i].RefreshObjectives(objective.description, progress,
                    paid || (accepted && manager.GetCurrentAmount(selected, objective) >= objective.requiredAmount));
            }
        if (rewardSlots != null)
            for (int i = 0; i < rewardSlots.Length; i++)
            {
                if (rewardSlots[i] == null) continue;
                bool show = selected.rewards != null && i < selected.rewards.Count && selected.rewards[i].itemSO != null;
                rewardSlots[i].gameObject.SetActive(show);
                if (show) rewardSlots[i].DisplayReward(selected.rewards[i].itemSO.icon, selected.rewards[i].quantity);
            }
    }
    public void RefreshQuestList()
    {
        var quests = boardQuests ?? Manager?.GetActiveQuests() ?? new List<QuestSO>();
        if (questSlots == null) return;
        for (int i = 0; i < questSlots.Length; i++)
        {
            if (questSlots[i] == null) continue;
            if (i < quests.Count) questSlots[i].SetQuest(quests[i]);
            else questSlots[i].ClearSlot();
        }
    }
    private static void SetCanvasState(CanvasGroup group, bool visible)
    {
        if (group == null) return;
        group.alpha = visible ? 1 : 0;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}

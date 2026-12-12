using System;

public static class QuestEvents
{
    public static Action<QuestSO> OnQuestOfferRequested;
    public static Action<QuestSO> OnQuestTurnInRequested;
    public static Action<QuestSO> OnQuestAccepted;
    public static Action OnQuestProgressChanged;
    public static Action<QuestBoard> OnQuestBoardRequested;
    public static Action<QuestBoard> OnQuestBoardClosed;
    public static Func<QuestSO, bool> IsQuestComplete;
}

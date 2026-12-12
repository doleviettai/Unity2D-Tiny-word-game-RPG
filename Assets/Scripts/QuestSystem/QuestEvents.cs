using System;
using UnityEngine;

public static class QuestEvents
{
    public static Action<QuestSO> OnQuestOfferRequested;
    public static Action<QuestSO> OnQuestTurnInRequested;
    public static Action<QuestSO> OnQuestAccepted;
    public static Action<QuestBoard> OnBoardRequested;
    public static Action OnProgressChanged;
    public static Action<string> OnNotice;
    public static Func<QuestSO, bool> IsQuestComplete;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        OnQuestOfferRequested = null;
        OnQuestTurnInRequested = null;
        OnQuestAccepted = null;
        OnBoardRequested = null;
        OnProgressChanged = null;
        OnNotice = null;
        IsQuestComplete = null;
    }
}

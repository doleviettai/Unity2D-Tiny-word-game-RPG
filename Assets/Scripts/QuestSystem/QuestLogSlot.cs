using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class QuestLogSlot : MonoBehaviour
{
    [SerializeField] private TMP_Text questNameText;
    [SerializeField] private TMP_Text questDescriptionText;
    [SerializeField] private TMP_Text questLevelText;
    public QuestSO currentQuest;

    public QuestLogUI questLogUI;

    private void OnValidate()
    {
        if (currentQuest != null)
        {
            if (questNameText != null) questNameText.text = currentQuest.questName;
            if (questLevelText != null) questLevelText.text = "Cấp " + currentQuest.questLevel.ToString();
        }
    }

    public void SetQuest(QuestSO questSO)
    {
        currentQuest = questSO;
        if (questSO == null || questNameText == null || questLevelText == null) return;

        questNameText.text = questSO.questName;
        questLevelText.text = "Cấp " + questSO.questLevel.ToString();
        if (QuestManager.Instance != null)
        {
            if (questDescriptionText != null)
                questDescriptionText.text = QuestManager.Instance.GetStatusText(questSO);
            else if (QuestManager.Instance.GetHasCompletedQuest(questSO))
                questLevelText.text = "Đã nhận thưởng";
        }
        gameObject.SetActive(true);
    }

    public void ClearSlot()
    {
        currentQuest = null;
        gameObject.SetActive(false);
    }

    public void OnSlotClicked()
    {
        if (questLogUI == null || currentQuest == null) return;
        questLogUI.HandleQuestClicked(currentQuest);
    }
}

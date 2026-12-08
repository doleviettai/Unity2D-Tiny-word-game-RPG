using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
public class QuestLogSlot : MonoBehaviour
{
    [SerializeField] private TMP_Text questNameText;
    [SerializeField] private TMP_Text questDescriptionText;
    [SerializeField] private TMP_Text questLevelText;
    public QuestSO currentQuest;
    
    public QuestLogUI questLogUI;

    private void OnValidate(){
        if (currentQuest != null)
            SetQuest(currentQuest);
    }

    public void SetQuest(QuestSO questSO){
        currentQuest = questSO;
        if (questSO == null || questNameText == null || questLevelText == null) return;

        questNameText.text = questSO.questName;
        questLevelText.text = "Lv. " + questSO.questLevel.ToString();
    }

    public void OnSlotClicked(){
        if (questLogUI == null || currentQuest == null) return;
        questLogUI.HandleQuestClicked(currentQuest);
    }
}

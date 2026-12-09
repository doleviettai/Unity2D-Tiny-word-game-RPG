using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class QuestRewardSlot : MonoBehaviour
{
    [SerializeField] private Image rewardImage;
    [SerializeField] private TMP_Text rewardQuantityText;

    public void DisplayReward(Sprite sprite, int quantity)
    {
        rewardImage.sprite = sprite;
        rewardQuantityText.text = quantity.ToString();
    }
}
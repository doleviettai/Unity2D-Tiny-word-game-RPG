using UnityEngine;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    //public int currentHealth;
    //public int maxHealth;

    public TMP_Text healthText;
    public Animator healthTextAnim;

    private void Start()
    {
        healthText.text = $"Máu: {StatsManager.Instance.currentHealth}/{StatsManager.Instance.maxHealth}";
    }

    public void ChangeHealth(int amount)
    {
        if (amount < 0 && GameplayModal.IsOpen) return;
        StatsManager.Instance.UpdateHealth(amount);
        if (healthTextAnim != null) healthTextAnim.Play("TextUpdate");
        healthText.text = $"Máu: {StatsManager.Instance.currentHealth}/{StatsManager.Instance.maxHealth}";
        if(StatsManager.Instance.currentHealth <= 0)
        {
            gameObject.SetActive(false);
            if (GameManager.Instance != null && QuestManager.Instance != null &&
                QuestManager.Instance.GetActiveQuests().Exists(q => !string.IsNullOrEmpty(q.turnInScene)))
                GameManager.Instance.RecoverQuestPlayer(this);
        }
    }
}

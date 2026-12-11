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
        StatsManager.Instance.UpdateHealth(amount);
        if (healthTextAnim != null) healthTextAnim.Play("TextUpdate");
        healthText.text = $"Máu: {StatsManager.Instance.currentHealth}/{StatsManager.Instance.maxHealth}";
        if(StatsManager.Instance.currentHealth <= 0)
        {
            gameObject.SetActive(false);
        }
    }
}

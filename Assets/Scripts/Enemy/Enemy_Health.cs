using UnityEngine;

public class Enemy_Health : MonoBehaviour
{
    public int expReward = 3;

    public delegate void MonsterDefeated(int exp);
    public static event MonsterDefeated OnMonsterDefeated;
    public int currentHealth;
    public int maxHealth;
    private bool isDefeated;
    public bool IsDefeated => isDefeated;

    private void Start()
    {
        currentHealth = maxHealth;
    }

    public void ChangeHealth(int amount)
    {
        if (isDefeated) return;

        currentHealth += amount;
        if (currentHealth > maxHealth)
        {
            currentHealth = maxHealth;
        }
        else if (currentHealth <= 0)
        {
            isDefeated = true;
            GetComponent<QuestEnemyTarget>()?.NotifyDefeated();
            OnMonsterDefeated?.Invoke(expReward);
            Destroy(gameObject);
        }
    }
}

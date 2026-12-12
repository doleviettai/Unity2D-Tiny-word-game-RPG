using UnityEngine;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    public TMP_Text healthText;
    public Animator healthTextAnim;
    private StatsManager stats;
    public bool IsDead { get; private set; }
    private void OnEnable() => BindStats();

    private void Start()
    {
        BindStats();
        RefreshHealth();
    }

    public void ChangeHealth(int amount)
    {
        if (IsDead) return;
        if (amount < 0 && GameplayModal.IsOpen) return;
        BindStats();
        if (stats == null) return;
        stats.UpdateHealth(amount);
        if (healthTextAnim != null && healthTextAnim.isActiveAndEnabled) healthTextAnim.Play("TextUpdate");
        RefreshHealth();
    }

    private void BindStats()
    {
        if (stats == StatsManager.Instance) return;
        if (stats != null) stats.OnStatsChanged -= RefreshHealth;
        stats = StatsManager.Instance;
        if (stats != null) stats.OnStatsChanged += RefreshHealth;
    }

    private void RefreshHealth()
    {
        if (stats == null) return;
        if (healthText != null) healthText.text = $"Máu: {stats.currentHealth}/{stats.maxHealth}";
        if (stats.currentHealth <= 0 && !IsDead)
        {
            IsDead = true;
            var body = GetComponent<Rigidbody2D>();
            if (body != null) body.linearVelocity = Vector2.zero;
            GameManager.Instance?.ShowGameOver();
        }
    }

    private void OnDisable()
    {
        if (stats != null) stats.OnStatsChanged -= RefreshHealth;
        stats = null;
    }
}

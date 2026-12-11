using System;
using UnityEngine;
using TMPro;

public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance;
    public StatsUI statsUI;
    public TMP_Text healthText;

    public event Action OnStatsChanged;


    [Header("Combat Stats")]
    public int damage;
    public float weaponRange;
    public float knockbackForce;
    public float knockbackTime;
    public float stunTime;

    [Header("Movement Stats")]
    public int speed;

    [Header("Health Stats")]
    public int maxHealth;
    public int currentHealth;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void UpdateMaxHealth(int amount)
    {
        maxHealth = Mathf.Max(1, maxHealth + amount);
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        RefreshStats();
    }

    public void UpdateHealth(int amount)
    {
        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);
        RefreshStats();
    }

    public void UpdateSpeed(int amount)
    {
        speed += amount;
        RefreshStats();
    }

    public void UpdateDamage(int amount)
    {
        damage += amount;
        RefreshStats();
    }

    private void Start()
    {
        RefreshStats();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void RefreshStats()
    {
        if (healthText != null)
            healthText.text = $"Máu: {currentHealth}/{maxHealth}";

        OnStatsChanged?.Invoke();
    }
}

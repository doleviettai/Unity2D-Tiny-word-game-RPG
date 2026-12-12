using System.Globalization;
using TMPro;
using UnityEngine;

public class StatsUI : MonoBehaviour
{
    public GameObject[] statsSlots;
    public CanvasGroup statsCanvas;

    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");
    private TMP_Text[] labels;
    private StatsManager stats;
    private ExpManager experience;
    private Player_Combat combat;
    private float nextRefresh;

    private void OnEnable()
    {
        UpdateAllStats();
    }

    private void Start()
    {
        UpdateAllStats();
    }

    private void OnDisable()
    {
        if (stats != null) stats.OnStatsChanged -= UpdateAllStats;
        if (experience != null) experience.OnProgressChanged -= UpdateAllStats;
        stats = null;
        experience = null;
    }

    private void Update()
    {
        if (GameplayModal.IsOpen) return;
        if (!Input.GetButtonDown("ToggleStats") || statsCanvas == null) return;

        UIManager menus = GetComponentInParent<UIManager>();
        if (menus != null)
        {
            menus.ToggleMenu(statsCanvas);
            return;
        }

        bool show = statsCanvas.alpha < 0.5f;
        statsCanvas.alpha = show ? 1f : 0f;
        statsCanvas.interactable = show;
        statsCanvas.blocksRaycasts = show;
        if (show) UpdateAllStats();
    }

    private void LateUpdate()
    {
        // Public combat fields can also be adjusted directly in the Inspector.
        if (statsCanvas == null || statsCanvas.alpha < 0.5f || Time.unscaledTime < nextRefresh)
            return;

        nextRefresh = Time.unscaledTime + 0.2f;
        UpdateAllStats();
    }

    public void UpdateDamage() => UpdateAllStats();
    public void UpdateSpeed() => UpdateAllStats();

    public void UpdateAllStats()
    {
        BindSources();
        CacheLabels();
        if (stats == null) return;

        SetRow(0, "Sát thương", stats.damage.ToString(Vietnamese));
        SetRow(1, "Tốc độ di chuyển", Format(stats.speed) + " đv/giây");
        SetRow(2, "Máu", $"{stats.currentHealth}/{stats.maxHealth}");
        SetRow(3, "Tầm đánh", Format(stats.weaponRange) + " đv");
        SetRow(4, "Lực đẩy lùi", Format(stats.knockbackForce));
        SetRow(5, "Thời gian đẩy lùi", Format(stats.knockbackTime) + " giây");
        SetRow(6, "Thời gian choáng", Format(stats.stunTime) + " giây");
        SetRow(7, "Hồi chiêu chém", combat != null ? Format(combat.cooldown) + " giây" : "Chưa có");
        SetRow(8, "Cấp độ", experience != null ? experience.level.ToString(Vietnamese) : "—");
        SetRow(9, "Kinh nghiệm", experience != null ? $"{experience.currentExp}/{experience.expToLevel}" : "—");
    }

    private void BindSources()
    {
        if (stats != StatsManager.Instance)
        {
            if (stats != null) stats.OnStatsChanged -= UpdateAllStats;
            stats = StatsManager.Instance;
            if (stats != null) stats.OnStatsChanged += UpdateAllStats;
        }

        if (experience == null)
        {
            experience = FindFirstObjectByType<ExpManager>();
            if (experience != null) experience.OnProgressChanged += UpdateAllStats;
        }

        if (combat == null)
            combat = FindFirstObjectByType<Player_Combat>(FindObjectsInactive.Include);
    }

    private void CacheLabels()
    {
        if (statsSlots == null) return;
        if (labels != null && labels.Length == statsSlots.Length) return;

        labels = new TMP_Text[statsSlots.Length];
        for (int i = 0; i < statsSlots.Length; i++)
            if (statsSlots[i] != null)
                labels[i] = statsSlots[i].GetComponentInChildren<TMP_Text>(true);
    }

    private void SetRow(int index, string name, string value)
    {
        if (labels == null || index >= labels.Length || labels[index] == null) return;
        labels[index].text = $"{name}<pos=560><b>{value}</b>";
    }

    private static string Format(float value) => value.ToString("0.##", Vietnamese);
}

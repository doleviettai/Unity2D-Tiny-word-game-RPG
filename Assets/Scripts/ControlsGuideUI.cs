using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(-50)]
public class ControlsGuideUI : MonoBehaviour
{
    public static ControlsGuideUI Instance { get; private set; }
    [SerializeField] private CanvasGroup guidePanel;
    [SerializeField] private Button helpButton;
    [SerializeField] private CanvasGroup hudGroup;

    public bool IsOpen => guidePanel != null && guidePanel.alpha > .5f && GameplayModal.Owns(this);
    private bool CanOpen => isActiveAndEnabled && GameplayModal.CanInteract && Time.timeScale > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => Instance = null;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SetVisible(false);
    }

    private void Update()
    {
        if (helpButton != null) helpButton.interactable = CanOpen;
        if (hudGroup != null)
        {
            hudGroup.alpha = GameplayModal.IsOpen ? 0 : 1;
            hudGroup.interactable = CanOpen;
            hudGroup.blocksRaycasts = CanOpen;
        }
        if (GameplayModal.Owns(this) && (guidePanel == null || guidePanel.alpha < .5f)) Close();
        if (Input.GetKeyDown(KeyCode.H)) Toggle();
    }

    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        if (guidePanel == null || !CanOpen || !GameplayModal.TryOpen(this, Close)) return;
        SetVisible(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void Close()
    {
        SetVisible(false);
        GameplayModal.Release(this);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void SetVisible(bool visible)
    {
        if (guidePanel == null) return;
        guidePanel.alpha = visible ? 1 : 0;
        guidePanel.interactable = visible;
        guidePanel.blocksRaycasts = visible;
    }

    private void OnDisable() => Close();
    private void OnDestroy() { if (Instance == this) Instance = null; }
}

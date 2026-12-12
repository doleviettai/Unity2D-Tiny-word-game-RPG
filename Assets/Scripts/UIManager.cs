using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class UIManager : MonoBehaviour
{
    [Header("Canvas Groups")]
    [SerializeField] private CanvasGroup menuBar;
    [SerializeField] private CanvasGroup statsMenu;
    [SerializeField] private CanvasGroup skillsMenu;
    [SerializeField] private CanvasGroup questsMenu;

    [Header("Menu Toggle")]
    [SerializeField] private Image menuToggleImage;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private Sprite closeSprite;

    private bool isMenuActive;

    private void Start()
    {
        SetMenuState(menuBar, false);
        if (menuToggleImage != null && openSprite != null)
        {
            menuToggleImage.sprite = openSprite;
        }
    }

    public void ToggleMainMenu()
    {
        if (GameplayModal.IsOpen) { GameplayModal.CloseCurrent(); return; }
        isMenuActive = !isMenuActive;

        SetMenuState(menuBar, isMenuActive);
        SetMenuState(statsMenu, false);
        SetMenuState(skillsMenu, false);
        SetMenuState(questsMenu, false);

        if (menuToggleImage != null)
        {
            menuToggleImage.sprite = isMenuActive ? closeSprite : openSprite;
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void ToggleMenu(CanvasGroup target)
    {
        if (GameplayModal.IsOpen) { GameplayModal.CloseCurrent(); return; }
        bool shouldOpen = target != null && target.alpha < 0.5f;

        SetMenuState(statsMenu, false);
        SetMenuState(skillsMenu, false);
        SetMenuState(questsMenu, false);

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        if (!shouldOpen)
            return;

        if (target == questsMenu)
        {
            QuestLogUI logUI = target.GetComponentInChildren<QuestLogUI>();
            if (logUI != null) logUI.RefreshCurrentQuestView();
        }
        else if (target == statsMenu)
        {
            StatsUI statsUI = target.GetComponentInChildren<StatsUI>();
            if (statsUI != null) statsUI.UpdateAllStats();
        }

        SetMenuState(target, true);
    }

    private void SetMenuState(CanvasGroup group, bool isActive)
    {
        if (group == null) return;
        group.alpha = isActive ? 1f : 0f;
        group.interactable = isActive;
        group.blocksRaycasts = isActive;
    }
}

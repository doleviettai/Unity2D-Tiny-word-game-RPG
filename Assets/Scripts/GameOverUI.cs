using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverUI : MonoBehaviour
{
    public static GameOverUI Instance { get; private set; }
    [SerializeField] private CanvasGroup panel;
    [SerializeField] private Button restartButton;
    [SerializeField] private TMP_Text message;
    private GameManager session;
    public bool IsOpen { get; private set; }
    public bool IsRestarting { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => Instance = null;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SetVisible(false);
    }

    public void Show(GameManager currentSession)
    {
        if (IsOpen || panel == null) return;
        if (!GameplayModal.TryOpen(this, null, allowDismiss: false, force: true)) return;
        session = currentSession;
        IsOpen = true;
        restartButton.interactable = true;
        message.text = "Bạn đã hết máu.\nChơi lại để bắt đầu phiên mới tại làng.\nVàng, túi đồ, kỹ năng và nhiệm vụ sẽ về trạng thái ban đầu.";
        SetVisible(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void Restart()
    {
        if (!IsOpen || IsRestarting || session == null) return;
        IsRestarting = true;
        restartButton.interactable = false;
        message.text = "Đang bắt đầu lại...";
        StartCoroutine(RestartSession());
    }

    private IEnumerator RestartSession()
    {
        var roots = session.GetSessionRoots();
        foreach (var root in roots)
            if (root != null && root != gameObject) Destroy(root);
        // Wait for old singletons and event subscriptions to be disposed before
        // the village creates its fresh player, inventory, quests and camera.
        yield return null;
        SceneManager.LoadScene("SampleScene", LoadSceneMode.Single);
        yield return null;
        session = null;
        IsOpen = false;
        IsRestarting = false;
        SetVisible(false);
        GameplayModal.Release(this);
        Time.timeScale = 1;
        restartButton.interactable = true;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void SetVisible(bool visible)
    {
        if (panel == null) return;
        panel.alpha = visible ? 1 : 0;
        panel.interactable = visible;
        panel.blocksRaycasts = visible;
    }

    private void OnDisable() { if (GameplayModal.Owns(this)) GameplayModal.Release(this); }
    private void OnDestroy() { if (Instance == this) Instance = null; }
}

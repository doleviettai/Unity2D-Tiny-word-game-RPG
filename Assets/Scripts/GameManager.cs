using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Persistent Objects")]
    public GameObject[] persistentObject;

    [Header("NPC Services")]
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private DialogueHistoryTracker dialogueHistory;
    [SerializeField] private LocationHistoryTracker locationHistory;

    public DialogueManager Dialogue => dialogueManager;
    public DialogueHistoryTracker DialogueHistory => dialogueHistory;
    public LocationHistoryTracker LocationHistory => locationHistory;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => Instance = null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            CleanUpAndDestroy();
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        MarkPersistentObjects();
        ResolveNpcServices();
        if (GetComponent<GameplayModal>() == null) gameObject.AddComponent<GameplayModal>();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ResolveNpcServices();
    }

    private void ResolveNpcServices()
    {
        DialogueManager foundDialogue = DialogueManager.Instance != null ? DialogueManager.Instance : FindFirstObjectByType<DialogueManager>(FindObjectsInactive.Include);
        if (dialogueManager == null && foundDialogue != null)
        {
            if (!foundDialogue.gameObject.activeSelf)
                foundDialogue.gameObject.SetActive(true);
            dialogueManager = foundDialogue;
        }

        DialogueHistoryTracker foundDialogueHistory =
            FindFirstObjectByType<DialogueHistoryTracker>();
        if (foundDialogueHistory != null) dialogueHistory = foundDialogueHistory;
        if (dialogueHistory == null)
            dialogueHistory = gameObject.AddComponent<DialogueHistoryTracker>();

        LocationHistoryTracker foundLocationHistory =
            FindFirstObjectByType<LocationHistoryTracker>();
        if (foundLocationHistory != null) locationHistory = foundLocationHistory;
        if (locationHistory == null)
            locationHistory = gameObject.AddComponent<LocationHistoryTracker>();
    }

    private void MarkPersistentObjects()
    {
        if (persistentObject == null) return;
        foreach (GameObject obj in persistentObject)
            if (obj != null) DontDestroyOnLoad(obj);
    }

    public void RecoverQuestPlayer(PlayerHealth player)
    {
        StartCoroutine(Recover(player));
    }

    private System.Collections.IEnumerator Recover(PlayerHealth player)
    {
        GameplayModal.CloseCurrent();
        QuestEvents.OnNotice?.Invoke("Bạn bị hạ. Đang trở lại lối vào, tiến độ nhiệm vụ được giữ.");
        yield return new WaitForSecondsRealtime(1);
        if (player == null) yield break;
        Vector2 safe = SceneManager.GetActiveScene().name switch
        {
            "SampleScene3" => new(8, -5.5f),
            "SampleScene2" => new(28, 15),
            "SampleScene4" => new(-12, 6.5f),
            "SampleScene5" => new(8, 18.5f),
            _ => new(8, 12)
        };
        player.transform.position = safe;
        var body = player.GetComponent<Rigidbody2D>();
        if (body != null) { body.position = safe; body.linearVelocity = Vector2.zero; }
        StatsManager.Instance?.UpdateHealth(StatsManager.Instance.maxHealth);
        player.gameObject.SetActive(true);
        Physics2D.SyncTransforms();
    }

    private void CleanUpAndDestroy()
    {
        if (persistentObject != null)
            foreach (GameObject obj in persistentObject)
                if (obj != null) Destroy(obj);

        Destroy(gameObject);
    }
}

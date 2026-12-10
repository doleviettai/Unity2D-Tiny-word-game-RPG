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
        DialogueManager foundDialogue = FindFirstObjectByType<DialogueManager>(FindObjectsInactive.Include);
        if (foundDialogue != null)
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

    private void CleanUpAndDestroy()
    {
        if (persistentObject != null)
            foreach (GameObject obj in persistentObject)
                if (obj != null) Destroy(obj);

        Destroy(gameObject);
    }
}

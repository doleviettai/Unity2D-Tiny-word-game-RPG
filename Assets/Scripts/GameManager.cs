using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Persistent Objects")]
    public GameObject[] persistentObject;
    [SerializeField] private GameObject controlsGuidePrefab;
    [SerializeField] private GameObject gameOverPrefab;
    public bool IsGameOver { get; private set; }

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
        if (controlsGuidePrefab != null && ControlsGuideUI.Instance == null) Instantiate(controlsGuidePrefab);
        if (gameOverPrefab != null && GameOverUI.Instance == null) Instantiate(gameOverPrefab);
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

    public void ShowGameOver()
    {
        if (IsGameOver) return;
        IsGameOver = true;
        if (GameOverUI.Instance == null && gameOverPrefab != null) Instantiate(gameOverPrefab);
        if (GameOverUI.Instance != null) GameOverUI.Instance.Show(this);
        else Debug.LogError("Game Over UI prefab is missing.", this);
    }

    // Explicitly collect game-owned persistent roots so replay resets the entire
    // session without deleting engine/package objects in DontDestroyOnLoad.
    public GameObject[] GetSessionRoots()
    {
        var roots = new HashSet<GameObject>();
        void AddRoot(GameObject target)
        {
            if (target != null) roots.Add(target.transform.root.gameObject);
        }
        AddRoot(gameObject);
        if (persistentObject != null) foreach (var target in persistentObject) AddRoot(target);
        foreach (var service in new Component[] { InventoryManager.Instance, QuestManager.Instance, DialogueManager.Instance,
            ShopManager.Instance, ControlsGuideUI.Instance, StatsManager.Instance, dialogueHistory, locationHistory })
            if (service != null) AddRoot(service.gameObject);
        foreach (var history in FindObjectsByType<DialogueHistoryTracker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (history.gameObject.scene == gameObject.scene) AddRoot(history.gameObject);
        var result = new GameObject[roots.Count]; roots.CopyTo(result); return result;
    }

    private void CleanUpAndDestroy()
    {
        if (persistentObject != null)
            foreach (GameObject obj in persistentObject)
                if (obj != null) Destroy(obj);

        Destroy(gameObject);
    }
}

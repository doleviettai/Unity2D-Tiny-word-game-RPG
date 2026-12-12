using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Owns only temporary input/pause/cursor state; existing Canvas and managers still own their UI.
public class GameplayModal : MonoBehaviour
{
    private static UnityEngine.Object owner;
    private static Action close;
    private static float previousScale;
    private static bool previousCursor;
    private static CursorLockMode previousLock;
    private static int closedFrame = -1;
    private static int openedFrame = -1;
    private static CanvasGroup inventoryGroup;
    private static float inventoryAlpha;
    private static bool inventoryInteractable, inventoryRaycasts;
    private static bool blocksInventory = true;
    private static bool dismissible = true;
    public static bool IsOpen => owner != null;
    public static bool IsBlockingInventory => IsOpen && blocksInventory;
    public static bool CanInteract => !IsOpen && Time.frameCount > closedFrame;
    public static bool Owns(UnityEngine.Object candidate) => owner == candidate;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        owner = null; close = null; closedFrame = -1; openedFrame = -1; inventoryGroup = null;
        blocksInventory = true;
        dismissible = true;
        Time.timeScale = 1;
    }
    private void OnEnable() => SceneManager.sceneLoaded += SceneLoaded;
    private void OnDisable() { SceneManager.sceneLoaded -= SceneLoaded; CloseCurrent(); }

    public static bool TryOpen(UnityEngine.Object candidate, Action closeAction, bool blockInventoryInteraction = true,
        bool allowDismiss = true, bool force = false)
    {
        if (Owns(candidate)) return true;
        if (force)
        {
            CloseCurrent(force: true);
            if (Time.timeScale <= 0) Time.timeScale = 1;
        }
        if (Time.timeScale <= 0 && !IsOpen) return false;
        if (candidate == null || IsOpen) return false;
        owner = candidate;
        blocksInventory = blockInventoryInteraction;
        dismissible = allowDismiss;
        openedFrame = Time.frameCount;
        close = closeAction;
        previousScale = Time.timeScale;
        previousCursor = Cursor.visible;
        previousLock = Cursor.lockState;
        Time.timeScale = 0;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        var inventory = InventoryManager.Instance;
        if (inventory != null && blocksInventory)
        {
            inventoryGroup = inventory.GetComponent<CanvasGroup>();
            if (inventoryGroup == null) inventoryGroup = inventory.gameObject.AddComponent<CanvasGroup>();
            inventoryAlpha = inventoryGroup.alpha;
            inventoryInteractable = inventoryGroup.interactable;
            inventoryRaycasts = inventoryGroup.blocksRaycasts;
            inventoryGroup.alpha = 0;
            inventoryGroup.interactable = false;
            inventoryGroup.blocksRaycasts = false;
        }
        foreach (var movement in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
            if (movement.rb != null) movement.rb.linearVelocity = Vector2.zero;
        return true;
    }

    public static void Release(UnityEngine.Object candidate)
    {
        if (!Owns(candidate)) return;
        owner = null; close = null; closedFrame = Time.frameCount;
        Time.timeScale = previousScale;
        Cursor.visible = previousCursor;
        Cursor.lockState = previousLock;
        if (inventoryGroup != null)
        {
            inventoryGroup.alpha = inventoryAlpha;
            inventoryGroup.interactable = inventoryInteractable;
            inventoryGroup.blocksRaycasts = inventoryRaycasts;
        }
        inventoryGroup = null;
        blocksInventory = true;
        dismissible = true;
    }

    public static void CloseCurrent(bool force = false)
    {
        if (!force && !dismissible) return;
        var candidate = owner;
        var callback = close;
        callback?.Invoke();
        if (candidate != null) Release(candidate);
    }
    private void SceneLoaded(Scene scene, LoadSceneMode mode) => CloseCurrent();
    private void Update()
    {
        if (IsOpen && Time.frameCount > openedFrame && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.L))) CloseCurrent();
    }
}

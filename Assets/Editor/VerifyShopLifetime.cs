using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class VerifyShopLifetime
{
    private const string Key = "VerifyShopLifetime.Running";
    private static IEnumerator steps;
    private static readonly List<string> errors = new();
    private static StringBuilder report;
    private static double deadline;
    private static int lastFrame;
    private static Rigidbody2D player;
    private static ShopManager manager;
    private static InventoryManager inventory;
    private static bool capturedPreview;

    static VerifyShopLifetime()
    {
        EditorApplication.playModeStateChanged += PlayState;
        if (SessionState.GetBool(Key, false)) Attach();
    }

    [MenuItem("Tools/Shop/Verify Shop Lifetime")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Save scene edits before running the shop regression.");
        SessionState.SetString(Key + ".scene", SceneManager.GetActiveScene().path);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene4.unity");
        SessionState.SetBool(Key, true);
        Attach();
        EditorApplication.isPlaying = true;
    }

    public static void RunBatch()
    {
        double ready = EditorApplication.timeSinceStartup + 8;
        void StartWhenReady()
        {
            if (EditorApplication.timeSinceStartup < ready || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= StartWhenReady;
            Run();
        }
        EditorApplication.update += StartWhenReady;
    }

    private static void Attach()
    {
        steps = Test(); report = new StringBuilder(); errors.Clear(); lastFrame = -1;
        capturedPreview = false;
        deadline = EditorApplication.timeSinceStartup + 100;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
    }

    private static void Log(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message + "\n" + stack);
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        try
        {
            Require(EditorApplication.timeSinceStartup < deadline, "Shop regression timed out.");
            if (!steps.MoveNext()) Finish(true);
        }
        catch (Exception error) { report.AppendLine("FAIL: " + error); Finish(false); }
    }

    private static IEnumerator Wait(float seconds)
    {
        double end = EditorApplication.timeSinceStartup + seconds;
        while (EditorApplication.timeSinceStartup < end) yield return null;
    }

    private static IEnumerator Test()
    {
        Application.runInBackground = true;
        var wait = Wait(2); while (wait.MoveNext()) yield return null;
        player = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>().GetComponent<Rigidbody2D>();
        player.GetComponent<PlayerMovement>().enabled = false;
        manager = ShopManager.Instance; inventory = InventoryManager.Instance;
        Require(manager != null && inventory != null, "Shop/inventory services missing.");
        // Start outside the hub so all hub shopkeepers initially reference scene copies.
        foreach (string destination in new[] { "SampleScene", "SampleScene2", "SampleScene", "SampleScene3", "SampleScene", "SampleScene4", "SampleScene" })
        {
            Move(new(90, 90));
            SceneManager.LoadScene(destination);
            wait = Wait(1); while (wait.MoveNext()) yield return null;
            foreach (var enemy in UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None)) enemy.enabled = false;
            Require(ShopManager.Instance == manager && InventoryManager.Instance == inventory && manager.CanvasGroup != null,
                "Scene load replaced/destroyed persistent shop or inventory.");
            Require(UnityEngine.Object.FindObjectsByType<ShopManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 1,
                "Duplicate shop manager survived a scene load.");
            if (destination != "SampleScene") continue;
            var keepers = Keepers();
            Require(keepers.Length == 2, "Expected ShopKeeper and ShopKeeper (Blue) in hub.");
            foreach (var keeper in keepers)
            {
                var check = CheckShop(keeper, keepers.First(k => k != keeper));
                while (check.MoveNext()) yield return null;
            }
            report.AppendLine("PASS: both hub shopkeepers rebind the persistent view/camera, keep separate catalogs/prices and buy/sell after scene load.");
        }

        var owner = Keepers()[0];
        Move(owner.GetComponent<Collider2D>().bounds.center);
        yield return null;
        Require(owner.TryOpenShop(), "Shop failed to reopen for lifecycle checks.");
        // Destroy just the view component while open, reproducing stale UI access.
        UnityEngine.Object.Destroy(owner.shopCanvasGroup);
        yield return null;
        yield return null;
        Require(!owner.IsShopOpen && ShopKeeper.currentShopKeeper == null && !GameplayModal.IsOpen && Time.timeScale == 1,
            "Losing the shop view left gameplay paused or the owner active.");
        Require(!owner.TryOpenShop() && Time.timeScale == 1, "Missing shop view paused gameplay.");
        var replacement = manager.gameObject.AddComponent<CanvasGroup>();
        replacement.alpha = 0; replacement.interactable = false; replacement.blocksRaycasts = false;
        yield return null;
        Require(owner.TryOpenShop() && owner.shopCanvasGroup == replacement, "Recreated view was not rebound.");
        owner.gameObject.SetActive(false);
        Require(!GameplayModal.IsOpen && ShopKeeper.currentShopKeeper == null && Time.timeScale == 1,
            "Disabling an open shopkeeper did not release shop/pause.");
        owner.gameObject.SetActive(true);
        Move(new(90, 90)); yield return null;
        Move(owner.GetComponent<Collider2D>().bounds.center); yield return null;
        Require(owner.TryOpenShop(), "Re-enabled shopkeeper cannot reopen.");
        SceneManager.LoadScene("SampleScene2");
        wait = Wait(1); while (wait.MoveNext()) yield return null;
        Require(ShopKeeper.currentShopKeeper == null && !GameplayModal.IsOpen && Time.timeScale == 1 && manager.CanvasGroup.alpha == 0,
            "Unloading the scene with an open shop left stale state/pause.");
        report.AppendLine("PASS: destroyed view, missing view, rebuilt view, disabled shopkeeper and scene unload all close safely and restore pause/owner state.");
        var dockKeeper = GameObject.Find("Dock Keeper - Shipment Confirmation").GetComponent<NPC_Talk>();
        var greeting = dockKeeper.conversations.First(d => !d.HasRequirements);
        GameManager.Instance.Dialogue.StartDialogue(greeting, dockKeeper);
        Require(GameManager.Instance.Dialogue.isDialogueActive && GameplayModal.IsBlockingInventory &&
            inventory.GetComponent<CanvasGroup>() != null && inventory.GetComponent<CanvasGroup>().alpha == 0,
            "Dialogue no longer locks/hides inventory after using a shop.");
        GameManager.Instance.Dialogue.CancelDialogue();
        Require(!GameplayModal.IsOpen && Time.timeScale == 1 && inventory.GetComponent<CanvasGroup>().alpha == 1,
            "Dialogue did not restore inventory/control after using a shop.");
        report.AppendLine("PASS: dialogue still hides/locks inventory and restores gameplay correctly after shop use.");
        Require(errors.Count == 0, "Shop errors: " + string.Join("\n", errors));
        report.AppendLine("PASS: no MissingReferenceException, NullReferenceException or other console errors.");
    }

    private static IEnumerator CheckShop(ShopKeeper keeper, ShopKeeper other)
    {
        foreach (var slot in inventory.itemSlots) { slot.itemSO = null; slot.quantity = 0; slot.UpdateUI(); }
        inventory.gold = 1000;
        Move(keeper.GetComponent<Collider2D>().bounds.center);
        yield return null;
        Time.timeScale = .75f;
        Require(keeper.TryOpenShop(), "Shop did not open: " + keeper.name);
        Require(keeper.shopManager == manager && keeper.shopCanvasGroup == manager.CanvasGroup && keeper.IsShopOpen,
            "Shopkeeper kept destroyed scene UI references.");
        Require(GameplayModal.Owns(keeper) && !GameplayModal.IsBlockingInventory && Time.timeScale == 0,
            "Shop did not pause gameplay while keeping inventory available for selling.");
        var questUI = UnityEngine.Object.FindFirstObjectByType<QuestLogUI>();
        questUI.ShowQuestOffer(AssetDatabase.LoadAssetAtPath<QuestSO>("Assets/Scripts/QuestSystem/Quest_LikeTheVideo.asset"));
        Require(!questUI.IsVisible && GameplayModal.Owns(keeper), "Quest window overlapped the shop.");
        Require(!other.TryOpenShop(), "Second shopkeeper stole the open shop.");
        other.CloseShop();
        Require(keeper.IsShopOpen && manager.CanvasGroup.alpha == 1 && Time.timeScale == 0,
            "Non-owner shopkeeper closed another shop.");
        var camera = Field<Camera>(keeper, "shopkeeperCam");
        Require(camera != null && camera.gameObject.activeSelf && Vector3.Distance(camera.transform.position,
            keeper.transform.position + Field<Vector3>(keeper, "cameraOffset")) < .01f, "Portrait camera was not rebound/repositioned.");
        var toggles = manager.GetComponentInChildren<ShopButtonToggles>(true);
        Require(toggles != null, "Category buttons missing.");
        toggles.OpenWeaponsShop(); CheckCatalog(keeper, "shopWealpons");
        toggles.OpenArmorShop(); CheckCatalog(keeper, "shopArmour");
        toggles.OpenItemShop(); CheckCatalog(keeper, "shopItems");
        if (!capturedPreview)
        {
            capturedPreview = true;
            ScreenCapture.CaptureScreenshot("Logs/shop-close-button.png");
            yield return null;
        }
        var stock = Field<List<ShopItems>>(keeper, "shopItems")[0];
        var first = Field<ShopSlot[]>(manager, "shopSlots")[0];
        first.OnPointerEnter(new PointerEventData(EventSystem.current));
        first.OnPointerExit(new PointerEventData(EventSystem.current));
        first.OnBuyButtonClicked();
        Require(inventory.GetItemQuantity(stock.itemSO) == 1 && inventory.gold == 1000 - stock.price, "Buy used stale inventory or wrong price.");
        var bought = inventory.itemSlots.Single(s => s.itemSO == stock.itemSO);
        bought.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
        Require(inventory.GetItemQuantity(stock.itemSO) == 0 && inventory.gold == 1000, "Inventory click did not sell through current shop.");

        var steak = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Steak.asset");
        inventory.AddItem(steak, 1);
        inventory.itemSlots.Single(s => s.itemSO == steak).OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
        Require(inventory.GetItemQuantity(steak) == 1 && inventory.gold == 1000, "Rejected sale consumed an item.");
        var cargo = AssetDatabase.LoadAssetAtPath<ItemSO>(BuildLostShipmentQuest.SupplyPath);
        inventory.AddItem(cargo, 1);
        inventory.itemSlots.Single(s => s.itemSO == cargo).OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
        Require(inventory.GetItemQuantity(cargo) == 1 && inventory.gold == 1000, "Shop sold quest cargo.");
        var filler = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Femur.asset");
        foreach (var slot in inventory.itemSlots) { slot.itemSO = filler; slot.quantity = 1; slot.UpdateUI(); }
        first.OnBuyButtonClicked();
        Require(inventory.GetItemQuantity(stock.itemSO) == 0 && inventory.gold == 1000, "Full bag was charged for a rejected purchase.");
        var closeTransform = manager.transform.Find("ShopPanel/CloseShopButton");
        Require(closeTransform != null, "Shop close button is missing.");
        var close = closeTransform.GetComponent<Button>();
        Require(close != null && close.interactable && close.gameObject.activeInHierarchy, "Shop close button is not interactable.");
        Canvas.ForceUpdateCanvases();
        var corners = new Vector3[4];
        ((RectTransform)closeTransform).GetWorldCorners(corners);
        Require(corners[0].x >= 0 && corners[0].y >= 0 && corners[2].x <= Screen.width && corners[2].y <= Screen.height,
            "Shop close button is outside the visible screen.");
        var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left,
            position = RectTransformUtility.WorldToScreenPoint(null, closeTransform.position) };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(click, hits);
        Require(hits.Count > 0 && (hits[0].gameObject == close.gameObject || hits[0].gameObject.transform.IsChildOf(closeTransform)),
            "Another UI element blocks the shop close button.");
        ExecuteEvents.Execute(close.gameObject, click, ExecuteEvents.pointerClickHandler);
        Require(!keeper.IsShopOpen && ShopKeeper.currentShopKeeper == null && manager.CanvasGroup.alpha == 0 && !camera.gameObject.activeSelf &&
            !GameplayModal.IsOpen && Mathf.Approximately(Time.timeScale, .75f), "Closing shop did not restore view/camera/pause.");
        Time.timeScale = 1;
        yield return null;
    }

    private static void CheckCatalog(ShopKeeper keeper, string field)
    {
        var stock = Field<List<ShopItems>>(keeper, field);
        var slots = Field<ShopSlot[]>(manager, "shopSlots");
        for (int i = 0; i < stock.Count; i++)
            Require(slots[i].gameObject.activeSelf && slots[i].itemSO == stock[i].itemSO && slots[i].price == stock[i].price,
                "Category lost keeper-specific items/prices: " + field);
    }

    private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name,
        BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    private static ShopKeeper[] Keepers() => UnityEngine.Object.FindObjectsByType<ShopKeeper>(FindObjectsSortMode.None)
        .OrderBy(k => k.name, StringComparer.Ordinal).ToArray();
    private static void Move(Vector2 position)
    {
        player.position = position; player.transform.position = position; player.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
        var previous = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        for (int i = 0; i < 4; i++) Physics2D.Simulate(.02f);
        Physics2D.simulationMode = previous;
    }
    private static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static void Finish(bool pass)
    {
        GameplayModal.CloseCurrent();
        EditorApplication.update -= Tick; Application.logMessageReceived -= Log;
        report.AppendLine((pass ? "PASS" : "FAIL") + ": shop lifecycle and trading regression.");
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/shop-lifetime-test.txt", report + "\n" + string.Join("\n", errors));
        SessionState.SetBool(Key, false); SessionState.SetInt(Key + ".exit", pass ? 0 : 1);
        EditorApplication.isPlaying = false;
    }
    private static void PlayState(PlayModeStateChange state)
    {
        int exit = SessionState.GetInt(Key + ".exit", -1);
        if (state != PlayModeStateChange.EnteredEditMode || exit < 0) return;
        SessionState.EraseInt(Key + ".exit");
        if (Application.isBatchMode) EditorApplication.Exit(exit);
        else
        {
            string scene = SessionState.GetString(Key + ".scene", "");
            if (!string.IsNullOrEmpty(scene)) EditorSceneManager.OpenScene(scene);
        }
    }
}

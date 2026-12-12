using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
public static class VerifyForestMedicine
{
    const string Key = "ForestMedicine.Verify";
    static IEnumerator steps;
    static StringBuilder report;
    static readonly List<string> errors = new();
    static double deadline;
    static bool starting;
    static int lastFrame = -1;
    static Rigidbody2D body;
    static QuestSO quest;
    static InventoryManager inventory;
    static QuestManager manager;
    static ItemSO mushroom, steak, filler;
    static QuestBoard board;
    static QuestLogUI ui;
    static NPC_Talk herbalist;
    static string originalScene;

    static VerifyForestMedicine()
    {
        if (SessionState.GetBool(Key, false)) Attach();
    }

    public static void RunBatch()
    {
        // Let editor startup indexing finish before the Play Mode check starts.
        double ready = EditorApplication.timeSinceStartup + 8;
        void StartWhenReady()
        {
            if (EditorApplication.timeSinceStartup < ready || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= StartWhenReady;
            Run();
        }
        EditorApplication.update += StartWhenReady;
    }

    [MenuItem("Tools/Quests/Verify Forest Medicine Quest")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first.");
        originalScene = SceneManager.GetActiveScene().path;
        SessionState.SetString(Key + ".scene", originalScene);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene3.unity");
        SessionState.SetBool(Key, true);
        Attach();
        EditorApplication.isPlaying = true;
    }
    static void Attach()
    {
        report = new StringBuilder(); errors.Clear(); steps = null; starting = false; lastFrame = -1;
        deadline = EditorApplication.timeSinceStartup + 240;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged -= PlayState; EditorApplication.playModeStateChanged += PlayState;
        Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
    }
    static void Log(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message + "\n" + stack);
    }
    static void PlayState(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingPlayMode || !SessionState.GetBool(Key, false)) return;
        SessionState.SetBool(Key, false); EditorApplication.update -= Tick; Application.logMessageReceived -= Log;
        Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/forest-medicine-verification.txt", "INTERRUPTED: Play Mode stopped during verification.\n" + report);
    }
    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Pass(string text) { report.AppendLine("PASS: " + text); Debug.Log("FOREST_MEDICINE TEST PASS: " + text); }
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        Application.runInBackground = true;
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        try
        {
            Require(EditorApplication.timeSinceStartup < deadline, "Test timeout.");
            if (!starting)
            {
                starting = true; steps = Test();
            }
            if (!steps.MoveNext()) Finish(true);
        }
        catch (Exception error) { report.AppendLine("FAIL: " + error); Finish(false); }
    }
    static IEnumerator Wait(float seconds)
    {
        double end = EditorApplication.timeSinceStartup + seconds;
        while (EditorApplication.timeSinceStartup < end) yield return null;
    }
    static void DisableInput()
    {
        body = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>(FindObjectsInactive.Include).GetComponent<Rigidbody2D>();
        body.GetComponent<PlayerMovement>().enabled = false;
        foreach (var enemy in UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None))
            enemy.enabled = false;
    }
    static void Move(Vector2 position)
    {
        body.position = position; body.transform.position = position; body.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
    }
    static void ClearBag()
    {
        foreach (var slot in inventory.itemSlots) { slot.itemSO = null; slot.quantity = 0; slot.UpdateUI(); }
        inventory.NotifyChanged(mushroom);
    }
    static void FillBag(int mushrooms, bool allSlots)
    {
        ClearBag();
        int left = mushrooms;
        foreach (var slot in inventory.itemSlots)
        {
            if (left > 0) { slot.itemSO = mushroom; slot.quantity = Mathf.Min(3, left); left -= slot.quantity; }
            else if (allSlots) { slot.itemSO = filler; slot.quantity = filler.stackSize; }
            slot.UpdateUI();
        }
        inventory.NotifyChanged(mushroom);
    }
    static DialogueSO CurrentLine() => herbalist.conversations.First(d => d.IsConditionMet());
    static void Speak(bool complete)
    {
        var dialogue = GameManager.Instance.Dialogue;
        dialogue.StartDialogue(CurrentLine(), herbalist);
        Require(dialogue.isDialogueActive, "Dialogue did not open.");
        if (complete) dialogue.AdvanceDialogue();
        dialogue.EndDialogue();
        Require(!GameplayModal.IsOpen && Mathf.Approximately(Time.timeScale, 1), "Dialogue did not restore control/pause.");
    }
    static void PickupAllPoints()
    {
        foreach (var point in UnityEngine.Object.FindFirstObjectByType<ForestMedicineGathering>().points)
        {
            if (point.loot == null || !point.loot.IsAvailable) continue;
            Move(point.position);
            point.loot.TryPickup(body.GetComponent<Collider2D>());
        }
    }
    static IEnumerator Test()
    {
        var wait = Wait(2); while (wait.MoveNext()) yield return null;
        quest = AssetDatabase.LoadAssetAtPath<QuestSO>(ForestMedicineSetup.QuestPath);
        mushroom = quest.objectives[0].targetItem;
        steak = quest.rewards[1].itemSO;
        filler = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Femur.asset");
        inventory = InventoryManager.Instance; manager = QuestManager.Instance;
        Require(quest != null && manager != null && inventory != null, "Quest services missing.");
        DisableInput();
        herbalist = UnityEngine.Object.FindObjectsByType<NPC_Talk>(FindObjectsSortMode.None).Single(n => n.useConversationOrder);
        Require(!manager.IsQuestAccepted(quest) && !manager.GetHasCompletedQuest(quest), "Fresh Play inherited previous quest state.");
        inventory.AddItem(mushroom, 4);
        Speak(true);
        Require(!manager.HasConfirmed(quest) && !manager.IsQuestAccepted(quest), "Unaccepted quest was confirmed.");
        Pass("Direct forest start has all services; four pre-owned mushrooms still require acceptance and confirmation.");
        SceneManager.LoadScene("SampleScene");
        wait = Wait(1); while (wait.MoveNext()) yield return null;
        DisableInput();
        board = UnityEngine.Object.FindFirstObjectByType<QuestBoard>();
        ui = UnityEngine.Object.FindFirstObjectByType<QuestLogUI>();
        Require(board.GetQuests().Contains(quest) && board.GetQuests().Count >= 2, "Existing board quest was lost.");
        Move(board.transform.position);
        wait = Wait(.15f); while (wait.MoveNext()) yield return null;
        board.Open(); ui.HandleQuestClicked(quest); ui.OnDeclineQuestClicked();
        Require(!manager.IsQuestAccepted(quest), "Decline accepted quest.");
        yield return null;
        board.Open(); ui.HandleQuestClicked(quest); ui.OnAcceptQuestClicked(); ui.Close();
        Require(manager.IsQuestAccepted(quest), "Acceptance failed.");
        Require(inventory.GetItemQuantity(mushroom) == 4 && !manager.IsQuestComplete(quest), "Pre-owned mushrooms incorrectly bypassed confirmation.");
        Require(manager.GetCurrentAmount(quest, quest.objectives[0]) == 4, "Mushroom totals across stacks are incorrect.");
        Pass("Pre-owned mushrooms count across stacks after acceptance, with confirmation still required.");

        Pass("Board contains old/new quests; declining keeps quest available; accepting works.");

        ClearBag();
        SceneManager.LoadScene("SampleScene3");
        wait = Wait(1); while (wait.MoveNext()) yield return null;
        DisableInput();
        herbalist = UnityEngine.Object.FindObjectsByType<NPC_Talk>(FindObjectsSortMode.None).Single(n => n.useConversationOrder);
        Require(!manager.HasConfirmed(quest, herbalist.actor), "NPC pre-confirmed.");
        Speak(true);
        Require(!manager.HasConfirmed(quest), "Insufficient mushrooms confirmed.");
        wait = Wait(.2f); while (wait.MoveNext()) yield return null;
        Pass("Talking without enough mushrooms does not confirm.");
        ui = UnityEngine.Object.FindFirstObjectByType<QuestLogUI>();
        ui.RefreshCurrentQuestView();
        // Existing menu opening must work in the forest but cannot pay outside the village board.
        var questUIData = new SerializedObject(ui);
        var questGroup = (CanvasGroup)questUIData.FindProperty("questCanvas").objectReferenceValue;
        questGroup.alpha = 1; questGroup.interactable = true; questGroup.blocksRaycasts = true;
        yield return null;
        ui.HandleQuestClicked(quest);
        Require(ui.IsVisible && !ui.IsRewardVisible, "Forest quest menu incorrectly exposes turn-in.");
        int healthBeforeUI = StatsManager.Instance.currentHealth;
        body.GetComponent<PlayerHealth>().ChangeHealth(-1);
        Require(StatsManager.Instance.currentHealth == healthBeforeUI, "Player took damage while UI blocked input.");
        ui.Close();
        wait = Wait(.2f); while (wait.MoveNext()) yield return null;
        Pass("Quest progress is viewable in forest; board-only reward stays hidden; UI protects player and restores pause.");


        var gathering = UnityEngine.Object.FindFirstObjectByType<ForestMedicineGathering>();
        Require(gathering.points.Count == 3 && gathering.points.Select(p => p.id).Distinct().Count() == 3, "Point IDs not unique.");
        var walls = GameObject.Find("ForestMaze/Collision").GetComponent<Tilemap>();
        var origin = new Vector3Int(8, -5);
        foreach (var point in gathering.points)
        {
            var goal = Vector3Int.FloorToInt(point.position);
            var queue = new Queue<Vector3Int>(); var visited = new HashSet<Vector3Int> { origin }; queue.Enqueue(origin);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var direction in new[] { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right })
                {
                    var next = cell + direction;
                    if (next.x < -14 || next.x > 30 || next.y < -7 || next.y > 21 || walls.HasTile(next) || !visited.Add(next)) continue;
                    queue.Enqueue(next);
                }
            }
            Require(visited.Contains(goal), "Unreachable gathering point: " + point.id);
            // Verify the actual player capsule through the same collision map, not just tile reachability.
            var previousSimulation = Physics2D.simulationMode;
            Physics2D.simulationMode = SimulationMode2D.Script;
            var queuePath = new Queue<Vector3Int>();
            var previous = new Dictionary<Vector3Int, Vector3Int> { [origin] = origin };
            queuePath.Enqueue(origin);
            while (queuePath.Count > 0 && !previous.ContainsKey(goal))
            {
                var cell = queuePath.Dequeue();
                foreach (var direction in new[] { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right })
                {
                    var next = cell + direction;
                    if (next.x < -14 || next.x > 30 || next.y < -7 || next.y > 21 || walls.HasTile(next) || previous.ContainsKey(next)) continue;
                    previous[next] = cell; queuePath.Enqueue(next);
                }
            }
            var path = new List<Vector3Int>();
            for (var cell = goal; cell != origin; cell = previous[cell]) path.Add(cell);
            path.Reverse();
            Move(new Vector2(origin.x + .5f, origin.y + .5f));
            foreach (var cell in path)
            {
                Vector2 target = new(cell.x + .5f, cell.y + .5f);
                for (int tick = 0; tick < 100 && Vector2.Distance(body.position, target) > .02f; tick++)
                { body.linearVelocity = Vector2.ClampMagnitude((target - body.position) / .02f, 5); Physics2D.Simulate(.02f); }
                body.linearVelocity = Vector2.zero;
                Require(Vector2.Distance(body.position, target) < .09f, "Player collider blocked towards mushroom " + point.id + " at " + body.position);
            }
            Physics2D.simulationMode = previousSimulation;
        }
        PickupAllPoints();
        Require(inventory.GetItemQuantity(mushroom) == 3, "Expected 3 real loot pickups. Got " + inventory.GetItemQuantity(mushroom) + "; slots=" + string.Join(",", inventory.itemSlots.Select(s => (s.itemSO == null ? "empty" : s.itemSO.name) + ":" + s.quantity)) + "; points=" + string.Join(",", gathering.points.Select(p => p.id + ":" + (p.loot == null ? "null" : p.loot.IsAvailable + "/" + p.loot.canBePickedUp))) + "; modal=" + GameplayModal.IsOpen);
        Require(gathering.CountWorldMushrooms() == 0, "Picked point still counted.");
        Move(new(8, -4));
        Speak(false);
        Require(!manager.HasConfirmed(quest), "Early close confirmed quest.");
        wait = Wait(.2f); while (wait.MoveNext()) yield return null;
        Pass("Three real Loot pickups, reachable points; early dialogue close restores control and does not confirm.");

        inventory.RemoveItem(mushroom, 1);
        var dialogueBeforeConfirm = GameManager.Instance.Dialogue;
        // Refill, open confirmation, then remove a mushroom externally before the final close.
        inventory.AddItem(mushroom, 1);
        dialogueBeforeConfirm.StartDialogue(CurrentLine(), herbalist);
        dialogueBeforeConfirm.AdvanceDialogue();
        inventory.RemoveItem(mushroom, 1);
        dialogueBeforeConfirm.EndDialogue();
        Require(!manager.HasConfirmed(quest), "Confirmation ignored missing mushrooms at dialogue end.");
        inventory.AddItem(mushroom, 1);
        wait = Wait(.2f); while (wait.MoveNext()) yield return null;
        Pass("Confirmation rechecks current mushroom quantity when the conversation ends.");

        // Consume all mushrooms through the real UseItem path before confirmation.
        StatsManager.Instance.UpdateHealth(-Mathf.Min(5, Mathf.Max(0, StatsManager.Instance.currentHealth - 1)));
        while (inventory.GetItemQuantity(mushroom) > 0)
        {
            var slot = inventory.itemSlots.First(s => s.itemSO == mushroom && s.quantity > 0);
            inventory.UseItem(slot);
        }
        Require(!manager.IsQuestComplete(quest), "Empty bag marked complete.");
        Move(new(8, -4));
        wait = Wait(11.5f); while (wait.MoveNext()) yield return null;
        Require(gathering.CountWorldMushrooms() == 3, "Did not regrow exactly 3 before confirmation.");
        PickupAllPoints();
        Move(new(8, -4));
        wait = Wait(.25f); while (wait.MoveNext()) yield return null;
        Speak(true);
        Require(manager.HasConfirmed(quest) && manager.IsQuestComplete(quest), "Complete read did not confirm.");
        Pass("Use all mushrooms before confirmation; exactly three regrow; full dialogue confirms.");

        while (inventory.GetItemQuantity(mushroom) > 0)
            inventory.UseItem(inventory.itemSlots.First(s => s.itemSO == mushroom && s.quantity > 0));
        Require(manager.HasConfirmed(quest) && !manager.IsQuestComplete(quest), "Confirmation lost or missing item gate bypassed.");
        wait = Wait(11.5f); while (wait.MoveNext()) yield return null;
        Require(gathering.CountWorldMushrooms() == 3, "No regrow after confirmation.");
        PickupAllPoints();
        Move(new(8, -4));
        Pass("Use all mushrooms after confirmation; confirmation persists and supplies regrow.");

        // Dropped loot counts toward available supply and persists after unloading.
        inventory.DropItem(inventory.itemSlots.First(s => s.itemSO == mushroom && s.quantity > 0));
        Require(inventory.GetItemQuantity(mushroom) == 2 && gathering.CountWorldMushrooms() == 1, "Drop not counted.");
        wait = Wait(11.5f); while (wait.MoveNext()) yield return null;
        Require(gathering.CountWorldMushrooms() == 1, "Duplicated supply despite dropped mushroom.");
        Move(new(11, -4));
        SceneManager.LoadScene("SampleScene");
        wait = Wait(.8f); while (wait.MoveNext()) yield return null;
        SceneManager.LoadScene("SampleScene3");
        wait = Wait(.8f); while (wait.MoveNext()) yield return null;
        DisableInput();
        gathering = UnityEngine.Object.FindFirstObjectByType<ForestMedicineGathering>();
        Require(gathering.CountWorldMushrooms() == 1, "Dropped mushroom lost/duplicated on scene reload.");
        FillBag(0, true);
        var available = UnityEngine.Object.FindObjectsByType<Loot>(FindObjectsSortMode.None).First(l => l.itemSO == mushroom && l.IsAvailable);
        Require(!available.TryPickup(body.GetComponent<Collider2D>()) && available.IsAvailable, "Full bag removed loot.");
        ClearBag(); available.TryPickup(body.GetComponent<Collider2D>());
        Require(inventory.GetItemQuantity(mushroom) == 1, "Loot retry failed.");
        FillBag(3, false);
        Move(new(8, -4));
        Pass("Dropped mushrooms count and survive scene unload; full-bag pickup leaves original loot and retries safely.");

        // Real portals, ten crossings.
        for (int i = 0; i < 10; i++)
        {
            var destination = SceneManager.GetActiveScene().name == "SampleScene3" ? "SampleScene" : "SampleScene3";
            var portal = UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p => p.sceneToLoad == destination);
            Move(portal.transform.position);
            wait = Wait(1.6f); while (wait.MoveNext()) yield return null;
            Require(SceneManager.GetActiveScene().name == destination, "Portal crossing failed: " + i);
            DisableInput();
            Require(manager == QuestManager.Instance && inventory == InventoryManager.Instance &&
                manager.HasConfirmed(quest) && inventory.GetItemQuantity(mushroom) >= 3, "Persistent progress lost.");
            Require(UnityEngine.Object.FindObjectsByType<QuestManager>(FindObjectsSortMode.None).Length == 1, "Duplicate quest manager.");
            Require(UnityEngine.Object.FindObjectsByType<InventoryManager>(FindObjectsSortMode.None).Length == 1, "Duplicate inventory.");
            Require(UnityEngine.Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None).Length == 1, "Duplicate player.");
            Require(UnityEngine.Object.FindObjectsByType<DialogueManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 1, "Duplicate dialogue.");
        }
        Pass("Ten real portal crossings preserve quest, confirmation, bag and singleton managers.");
        if (SceneManager.GetActiveScene().name != "SampleScene3") SceneManager.LoadScene("SampleScene3");
        wait = Wait(.8f); while (wait.MoveNext()) yield return null;
        DisableInput(); GameplayModal.CloseCurrent();
        if (StatsManager.Instance.currentHealth > 1) body.GetComponent<PlayerHealth>().ChangeHealth(-1);
        Require(body.gameObject.activeSelf && StatsManager.Instance.currentHealth > 0 && manager.HasConfirmed(quest), "Nonlethal damage lost quest confirmation.");
        Pass("Nonlethal damage keeps quest/confirmation; fatal damage and new-session replay are covered by Verify Game Over.");

        SceneManager.LoadScene("SampleScene");
        wait = Wait(1.6f); while (wait.MoveNext()) yield return null;
        DisableInput();
        board = UnityEngine.Object.FindFirstObjectByType<QuestBoard>();
        ui = UnityEngine.Object.FindFirstObjectByType<QuestLogUI>();
        Move(board.transform.position);
        wait = Wait(.2f); while (wait.MoveNext()) yield return null;
        // Four mushrooms, full inventory: paying leaves one mushroom in its slot, so no room for Steak.
        FillBag(4, true);
        // To force failure, use one overfull legacy stack; the exchange must preserve surplus.
        inventory.itemSlots[0].itemSO = mushroom; inventory.itemSlots[0].quantity = 4;
        for (int i = 1; i < inventory.itemSlots.Length; i++) { inventory.itemSlots[i].itemSO = filler; inventory.itemSlots[i].quantity = filler.stackSize; }
        inventory.NotifyChanged(mushroom);
        int beforeGold = inventory.gold;
        Require(!manager.TryCompleteQuest(quest, board, out _) && inventory.GetItemQuantity(mushroom) == 4 &&
            inventory.gold == beforeGold && !manager.GetHasCompletedQuest(quest), "Full reward exchange partially committed.");
        // Now 3 mushrooms free their slot. Full bag can accept both steaks in that freed slot.
        inventory.itemSlots[0].quantity = 3; inventory.NotifyChanged(mushroom);
        board.Open(); ui.HandleQuestClicked(quest);
        Require(ui.IsRewardVisible, "Board reward button missing.");
        for (int i = 0; i < 30; i++) ui.OnCompleteQuestClicked();
        Require(manager.GetHasCompletedQuest(quest) && inventory.GetItemQuantity(mushroom) == 0 &&
            inventory.GetItemQuantity(steak) == 2 && inventory.gold == beforeGold + 100, "Wrong/duplicate reward.");
        manager.AcceptQuest(quest);
        Require(!manager.IsQuestAccepted(quest) && !ui.IsRewardVisible, "Paid quest accepted again.");
        ui.Close();
        Require(!GameplayModal.IsOpen && Mathf.Approximately(Time.timeScale, 1), "Quest UI left input paused.");
        yield return null;
        bool cursorBefore = Cursor.visible;
        var lockBefore = Cursor.lockState;
        board.Open();
        GameplayModal.CloseCurrent();
        Require(!GameplayModal.IsOpen && Mathf.Approximately(Time.timeScale, 1) &&
            Cursor.visible == cursorBefore && Cursor.lockState == lockBefore, "Modal close did not restore cursor/pause.");
        yield return null;
        board.Open();
        var boardUIData = new SerializedObject(ui);
        var boardGroup = (CanvasGroup)boardUIData.FindProperty("questCanvas").objectReferenceValue;
        boardGroup.alpha = 0;
        yield return null;
        Require(!GameplayModal.IsOpen && Mathf.Approximately(Time.timeScale, 1), "Externally hidden Canvas kept input paused.");
        Pass("Full reward bag leaves all state intact; freed mushroom slot accepts reward; 30 clicks pay exactly once.");
        SceneManager.LoadScene("SampleScene");
        wait = Wait(1); while (wait.MoveNext()) yield return null;
        DisableInput();
        ClearBag();
        var legacyQuest = AssetDatabase.LoadAssetAtPath<QuestSO>("Assets/Scripts/QuestSystem/Quest_LikeTheVideo.asset");
        var legacyOffer = AssetDatabase.LoadAssetAtPath<DialogueSO>("Assets/Scripts/NPC Script/DialogueSOs/Green with Bob_Tell me more.asset");
        var questGiver = UnityEngine.Object.FindObjectsByType<NPC_Talk>(FindObjectsSortMode.None).First(n => n.actor == legacyOffer.lines[0].speaker);
        var dialogue = GameManager.Instance.Dialogue;
        dialogue.StartDialogue(legacyOffer, questGiver);
        for (int i = 0; i < 8 && dialogue.isDialogueActive; i++) dialogue.AdvanceDialogue();
        ui = UnityEngine.Object.FindFirstObjectByType<QuestLogUI>();
        ui.OnAcceptQuestClicked(); ui.Close();
        Require(manager.IsQuestAccepted(legacyQuest), "Original Green Hills NPC offer could not be accepted.");
        foreach (var objective in legacyQuest.objectives)
        {
            if (objective.targetItem != null) inventory.AddItem(objective.targetItem, objective.requiredAmount);
            if (objective.targetNPC != null) GameManager.Instance.DialogueHistory.RecordNPC(objective.targetNPC);
            if (objective.targetLocation != null) GameManager.Instance.LocationHistory.RecordLocation(objective.targetLocation);
        }
        wait = Wait(.3f); while (wait.MoveNext()) yield return null;
        var legacyThanks = AssetDatabase.LoadAssetAtPath<DialogueSO>("Assets/Scripts/NPC Script/DialogueSOs/PurpleBob_QuestComplete.asset");
        dialogue.StartDialogue(legacyThanks, questGiver);
        for (int i = 0; i < 8 && dialogue.isDialogueActive; i++) dialogue.AdvanceDialogue();
        int beforeLegacyGold = inventory.gold;
        int CountReward(ItemSO item) => inventory.GetItemQuantity(item) + UnityEngine.Object.FindObjectsByType<Loot>(FindObjectsSortMode.None)
            .Where(l => l.itemSO == item && l.IsAvailable).Sum(l => l.quantity);
        var rewardCounts = legacyQuest.rewards.Where(r => !r.itemSO.isGold && !r.itemSO.isEXP)
            .ToDictionary(r => r.itemSO, r => CountReward(r.itemSO));
        ui.OnCompleteQuestClicked(); ui.Close();
        Require(manager.GetHasCompletedQuest(legacyQuest) && inventory.gold == beforeLegacyGold + 100,
            "Original Green Hills NPC turn-in/reward regressed.");
        foreach (var reward in legacyQuest.rewards)
            if (rewardCounts.TryGetValue(reward.itemSO, out int beforeReward))
                Require(CountReward(reward.itemSO) == beforeReward + reward.quantity, "Original quest lost overflow reward: " + reward.itemSO.itemName);
        Require(inventory.GetItemQuantity(legacyQuest.objectives[0].targetItem) == 0, "Original quest did not consume its mushrooms.");
        ui.OnCompleteQuestClicked();
        Require(inventory.gold == beforeLegacyGold + 100 && manager.GetHasCompletedQuest(quest), "Legacy claim repeated or changed forest completion.");
        Require(UnityEngine.Object.FindObjectsByType<Loot>(FindObjectsSortMode.None).Where(l => l.dropId != null && l.IsAvailable)
            .All(l => l.quantity <= Mathf.Max(1, l.itemSO.stackSize)), "Legacy overflow must remain collectible with the normal bag capacity.");
        Pass("Original Green Hills NPC offer/turn-in consumes mushrooms, grants the unchanged reward once and keeps overflow as collectible loot; Forest Medicine stays complete.");
        Require(errors.Count == 0, "Console errors: " + string.Join("\n", errors));
        Pass("Console contains no errors/exceptions during automated checks.");
    }

    static void Finish(bool success)
    {
        GameplayModal.CloseCurrent();
        Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
        SessionState.SetBool(Key, false);
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= Log;
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/forest-medicine-verification.txt", (success ? "PASS\n" : "FAIL\n") + report + "\n" + string.Join("\n", errors));
        File.WriteAllText("Temp/ForestMedicine.result", success ? "VERIFY PASS" : "VERIFY FAIL — see Logs/forest-medicine-verification.txt");
        EditorApplication.isPlaying = false;
        if (Application.isBatchMode) EditorApplication.delayCall += () => EditorApplication.Exit(success ? 0 : 1);
        EditorApplication.delayCall += () =>
        {
            string previous = SessionState.GetString(Key + ".scene", "");
            if (!EditorApplication.isPlayingOrWillChangePlaymode && !string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous);
        };
    }
}

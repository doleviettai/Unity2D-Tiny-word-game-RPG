using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class VerifyLostShipmentQuest
{
    private const string Key = "VerifyLostShipmentQuest.Running";
    private static int stage, initialGold, initialSteak;
    private static double readyAt, deadline;
    private static Rigidbody2D player;
    private static QuestManager manager;
    private static QuestLogUI ui;
    private static QuestSO quest;
    private static ItemSO parcel, steak;
    private static StringBuilder report;
    private static string expectedScene;
    private static int lastFrame;

    static VerifyLostShipmentQuest()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if (SessionState.GetBool(Key, false)) Poll();
    }

    [MenuItem("Tools/Quests/Verify Lost Shipment")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene2.unity");
        SessionState.SetBool(Key, true);
        Poll();
        EditorApplication.isPlaying = true;
    }

    // Retain the existing CLI entry point; the full regression now checks Green Hills NPC turn-in.
    public static void RunLegacyQuestRegression() => VerifyForestMedicine.RunBatch();

    private static void Poll()
    {
        stage = 0;
        expectedScene = null;
        lastFrame = -1;
        report = new StringBuilder();
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    private static void Require(bool test, string message)
    {
        if (!test) throw new Exception(message);
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        try
        {
            double now = EditorApplication.timeSinceStartup;
            if (stage == 0) { readyAt = now + 2; deadline = now + 120; stage = 1; return; }
            Require(now < deadline, "Lost shipment test timed out at stage " + stage);
            if (now < readyAt) return;
            if (expectedScene != null)
            {
                if (SceneManager.GetActiveScene().name != expectedScene) return;
                expectedScene = null;
                readyAt = now + 1;
                return;
            }
            if (stage == 1)
            {
                quest = AssetDatabase.LoadAssetAtPath<QuestSO>(BuildLostShipmentQuest.QuestPath);
                parcel = AssetDatabase.LoadAssetAtPath<ItemSO>(BuildLostShipmentQuest.SupplyPath);
                steak = quest.rewards.Single(r => r.itemSO.name == "Steak").itemSO;
                manager = QuestManager.Instance;
                ui = UnityEngine.Object.FindFirstObjectByType<QuestLogUI>();
                player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>().GetComponent<Rigidbody2D>();
                initialGold = InventoryManager.Instance.gold;
                initialSteak = InventoryManager.Instance.GetItemQuantity(steak);
                PrepareIsland();
                Require(quest.objectives.Count == 2 && quest.boardOnly, "Quest must have two objectives and board-only turn-in.");
                Place(new(-13, -4));
                Require(!Chest().IsOpen && !InventoryManager.Instance.HasItem(parcel), "Chest gave supplies before acceptance.");
                Require(!manager.CompleteQuest(quest), "Unaccepted quest could be claimed.");
                var keeper = Keeper();
                Place(BuildLostShipmentQuest.DockKeeperPosition + Vector2.down);
                Require(keeper.GetComponent<NPC>().currentState == NPC.NPCState.Talk, "Dock keeper trigger did not detect player.");
                CompleteDialogue(Available(keeper), keeper);
                Require(!manager.ConfirmQuest(quest, keeper.actor), "Casual talk confirmed an unaccepted quest.");
                Require(InventoryManager.Instance.gold == initialGold, "Unaccepted chest still gave its old gold reward.");
                report.AppendLine("PASS: before acceptance, chest stays closed, dock keeper offers guidance and no gold/confirmation is granted.");
                Travel("Teleport_Right_To_SampleScene", 2, now);
            }
            else if (stage == 2)
            {
                RequireScene("SampleScene");
                CheckPersistence();
                var board = OpenBoard();
                Require(Visible("acceptCanvasGroup") && !Visible("completeCanvasGroup"), "Board did not offer the unaccepted quest.");
                ui.OnDeclineQuestClicked();
                Require(!manager.IsQuestAccepted(quest), "Decline accepted the quest.");
                ui.RefreshCurrentQuestView();
                ui.HandleQuestClicked(quest);
                ui.OnAcceptQuestClicked();
                Require(!manager.IsQuestAccepted(quest), "Quest could be accepted from the menu away from board interaction.");
                readyAt = now + .2;
                stage = 10;
            }
            else if (stage == 10)
            {
                var board = OpenBoard();
                var oldQuest = AssetDatabase.LoadAssetAtPath<QuestSO>("Assets/Scripts/QuestSystem/Quest_LikeTheVideo.asset");
                var forestQuest = AssetDatabase.LoadAssetAtPath<QuestSO>(ForestMedicineSetup.QuestPath);
                var boardQuests = board.GetQuests();
                var flockQuest = AssetDatabase.LoadAssetAtPath<QuestSO>(BuildPeaceForTheFlockQuest.QuestPath);
                Require(boardQuests.Count == 4 && boardQuests.Contains(oldQuest) && boardQuests.Contains(forestQuest) && boardQuests.Contains(flockQuest),
                    "Hub must preserve Green Hills, Lost Shipment, Forest Medicine and Peace For The Flock.");
                Field<QuestLogSlot[]>("questSlots").Single(s => s.currentQuest == oldQuest).OnSlotClicked();
                Require(ui.SelectedQuest == oldQuest, "Original quest cannot be selected from board list.");
                ui.OnAcceptQuestClicked();
                Require(manager.IsQuestAccepted(oldQuest), "Original Green Hills quest can no longer be accepted.");
                Field<QuestLogSlot[]>("questSlots").Single(s => s.currentQuest == flockQuest).OnSlotClicked();
                ui.OnAcceptQuestClicked();
                Require(manager.IsQuestAccepted(flockQuest), "Flock quest cannot be accepted alongside Green Hills.");
                Field<QuestLogSlot[]>("questSlots").Single(s => s.currentQuest == forestQuest).OnSlotClicked();
                ui.OnAcceptQuestClicked();
                Require(manager.IsQuestAccepted(forestQuest), "Forest Medicine cannot be accepted alongside Green Hills.");
                Field<QuestLogSlot[]>("questSlots").Single(s => s.currentQuest == quest).OnSlotClicked();
                Require(ui.SelectedQuest == quest, "Switching from original quest to Lost Shipment failed.");
                ui.OnAcceptQuestClicked();
                ui.OnAcceptQuestClicked();
                Require(manager.IsQuestAccepted(quest), "Board UI failed to accept the quest.");
                Require(manager.GetCurrentAmount(quest, quest.objectives[1]) == 0, "Earlier NPC conversation counted as confirmation.");
                Require(!manager.CompleteQuest(quest, board), "Incomplete quest could be claimed.");
                report.AppendLine("PASS: hub board offers/declines/accepts the quest through QuestCanvas; early NPC history does not complete confirmation.");
                report.AppendLine("PASS: original Green Hills quest remains selectable/acceptable alongside all map quests; switching selection keeps quest actions separate.");
                TravelToIslands(3, now);
            }
            else if (stage == 3)
            {
                RequireScene("SampleScene2");
                CheckPersistence();
                PrepareIsland();
                var keeper = Keeper();
                Require(Available(keeper).name == "KeeperDirections", "Accepted quest did not select directions dialogue.");
                var inventory = InventoryManager.Instance;
                var originals = inventory.itemSlots.Select(s => (s.itemSO, s.quantity)).ToArray();
                foreach (var slot in inventory.itemSlots) { slot.itemSO = steak; slot.quantity = steak.stackSize; slot.UpdateUI(); }
                Place(new(-13, -4));
                Require(!Chest().IsOpen && !inventory.HasItem(parcel), "Full bag consumed the parcel/chest.");
                for (int i = 0; i < originals.Length; i++)
                { inventory.itemSlots[i].itemSO = originals[i].itemSO; inventory.itemSlots[i].quantity = originals[i].quantity; inventory.itemSlots[i].UpdateUI(); }
                StepPhysics();
                Require(Chest().IsOpen && inventory.GetItemQuantity(parcel) == 1, "Chest did not grant exactly one parcel after freeing space.");
                StepPhysics();
                Require(inventory.GetItemQuantity(parcel) == 1 && inventory.gold == initialGold, "Chest duplicated supplies or gave gold.");
                Require(manager.GetCurrentAmount(quest, quest.objectives[0]) == 1 && manager.GetCurrentAmount(quest, quest.objectives[1]) == 0,
                    "Pickup progress did not keep confirmation pending.");
                var slotWithParcel = inventory.itemSlots.Single(s => s.itemSO == parcel);
                inventory.UseItem(slotWithParcel);
                inventory.DropItem(slotWithParcel);
                slotWithParcel.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
                slotWithParcel.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Right });
                UnityEngine.Object.FindFirstObjectByType<ShopManager>(FindObjectsInactive.Include)?.SellItem(parcel);
                Require(inventory.GetItemQuantity(parcel) == 1 && inventory.gold == initialGold, "Parcel could be used, sold or dropped.");
                report.AppendLine("PASS: full bag preserves chest, freeing a slot grants one parcel, no 100-gold loot remains, parcel cannot be used/sold/dropped.");
                Travel("Teleport_Far_Island_To_Hub", 4, now);
            }
            else if (stage == 4)
            {
                RequireScene("SampleScene");
                CheckPersistence();
                var board = OpenBoard();
                Require(!Visible("completeCanvasGroup"), "Reward button appeared before NPC confirmation.");
                Require(Field<TMP_Text>("questDescriptionText").text.Contains("bãi cập bờ phía đông"), "QuestCanvas omitted return-to-dock guidance.");
                ui.OnCompleteQuestClicked();
                Require(!manager.CompleteQuest(quest, board) && InventoryManager.Instance.HasItem(parcel), "Returning early consumed parcel or rewarded quest.");
                report.AppendLine("PASS: far-island exit preserves parcel; hub board blocks early reward and directs player back to the eastern dock.");
                TravelToIslands(5, now);
            }
            else if (stage == 5)
            {
                RequireScene("SampleScene2");
                CheckPersistence();
                PrepareIsland();
                Place(new(-13, -4));
                Require(Chest().IsOpen && InventoryManager.Instance.GetItemQuantity(parcel) == 1, "Reentering islands duplicated or reset parcel.");
                var keeper = Keeper();
                Place(BuildLostShipmentQuest.DockKeeperPosition + Vector2.down);
                var confirmation = Available(keeper);
                Require(confirmation.name == "KeeperConfirmation" && confirmation.IsConditionMet(), "Primary-objective dialogue is blocked by confirmation itself.");
                GameManager.Instance.Dialogue.StartDialogue(confirmation, keeper);
                GameManager.Instance.Dialogue.EndDialogue();
                Require(!manager.IsQuestConfirmed(quest), "Closing confirmation after its first line completed objective.");
                readyAt = now + .3;
                stage = 6;
            }
            else if (stage == 6)
            {
                var keeper = Keeper();
                CompleteDialogue(Available(keeper), keeper);
                Require(manager.IsQuestComplete(quest) && manager.IsQuestConfirmed(quest), "Finished confirmation did not complete objective.");
                Require(!manager.HasConfirmed(AssetDatabase.LoadAssetAtPath<QuestSO>(ForestMedicineSetup.QuestPath)),
                    "Dock keeper confirmation leaked into Forest Medicine.");
                Require(Available(keeper).name == "KeeperConfirmed", "Confirmed reminder dialogue was not selected.");
                Require(InventoryManager.Instance.GetItemQuantity(parcel) == 1 && InventoryManager.Instance.gold == initialGold,
                    "NPC consumed parcel or granted reward.");
                ui.RefreshCurrentQuestView();
                ui.HandleQuestClicked(quest);
                ui.ShowQuestTurnIn(quest);
                ui.OnCompleteQuestClicked();
                Require(!Visible("completeCanvasGroup") && !manager.CompleteQuest(quest), "Menu or NPC turn-in request bypassed board-only reward.");
                report.AppendLine("PASS: cancelling dialogue does not confirm; reading all lines confirms once, keeps parcel and opens no reward UI; menu cannot claim reward.");
                Travel("Teleport_Right_To_SampleScene", 7, now);
            }
            else if (stage == 7)
            {
                RequireScene("SampleScene");
                CheckPersistence();
                var board = OpenBoard();
                Require(Visible("completeCanvasGroup") && !Visible("acceptCanvasGroup"), "Ready quest did not show claim button at board.");
                Place(board.transform.position + Vector3.down * 4);
                ui.OnCompleteQuestClicked();
                Require(!manager.GetHasCompletedQuest(quest), "Stale button granted reward after leaving board range.");
                ui.Close();
                readyAt = now + .2;
                stage = 11;
            }
            else if (stage == 11)
            {
                var board = OpenBoard();
                ui.OnCompleteQuestClicked();
                Require(manager.GetHasCompletedQuest(quest) && !manager.IsQuestAccepted(quest), "Quest was not marked rewarded.");
                Require(InventoryManager.Instance.GetItemQuantity(parcel) == 0, "Board did not consume the parcel.");
                Require(InventoryManager.Instance.gold == initialGold + 80 && InventoryManager.Instance.GetItemQuantity(steak) == initialSteak + 1,
                    "Board reward differs from 80 gold and one steak.");
                ui.OnCompleteQuestClicked();
                ui.OnAcceptQuestClicked();
                manager.AcceptQuest(quest);
                Require(!manager.CompleteQuest(quest, board) && !manager.IsQuestAccepted(quest), "Rewarded quest could be repeated.");
                Require(Field<TMP_Text>("questDescriptionText").text.Contains("Đã nhận thưởng"), "Claimed state missing from QuestCanvas.");
                report.AppendLine("PASS: only in-range board claim consumes one parcel and grants exactly 80 gold + one steak; leaving range and repeated clicks are guarded.");
                TravelToIslands(8, now);
            }
            else if (stage == 8)
            {
                RequireScene("SampleScene2");
                CheckPersistence();
                PrepareIsland();
                Place(new(-13, -4));
                Require(Chest().IsOpen && !InventoryManager.Instance.HasItem(parcel), "Rewarded quest respawned a parcel.");
                Require(Available(Keeper()).name == "KeeperRewarded", "Dock keeper did not remember claimed reward.");
                Travel("Teleport_Right_To_SampleScene", 9, now);
            }
            else if (stage == 9)
            {
                RequireScene("SampleScene");
                CheckPersistence();
                OpenBoard();
                Require(!Visible("acceptCanvasGroup") && !Visible("completeCanvasGroup"), "Rewarded board offered another claim/accept.");
                Require(InventoryManager.Instance.gold == initialGold + 80 && InventoryManager.Instance.GetItemQuantity(steak) == initialSteak + 1,
                    "Scene round trip duplicated rewards.");
                report.AppendLine("PASS: claimed state, NPC thanks and empty chest persist through another island/hub round trip; no duplicate items or rewards.");
                var northGate = UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p => p.sceneToLoad == "SampleScene3");
                Travel(northGate.name, 12, now);
            }
            else if (stage == 12)
            {
                RequireScene("SampleScene3");
                CheckPersistence();
                PrepareIsland();
                var gathering = UnityEngine.Object.FindFirstObjectByType<ForestMedicineGathering>();
                var forestQuest = gathering.quest;
                Require(manager.IsQuestAccepted(forestQuest) && !manager.HasConfirmed(forestQuest), "Forest quest lost its independent accepted state.");
                foreach (var point in gathering.points)
                {
                    Place(point.position);
                    if (point.loot != null && point.loot.IsAvailable) point.loot.TryPickup(player.GetComponent<Collider2D>());
                }
                Require(InventoryManager.Instance.GetItemQuantity(gathering.mushroom) >= 3, "Combined session could not gather three mushrooms.");
                var herbalist = UnityEngine.Object.FindObjectsByType<NPC_Talk>(FindObjectsSortMode.None).Single(n => n.useConversationOrder);
                Place(herbalist.transform.position + Vector3.down);
                CompleteDialogue(Available(herbalist), herbalist);
                Require(manager.IsQuestComplete(forestQuest) && manager.GetHasCompletedQuest(quest), "Forest confirmation changed shipment state.");
                Require(InventoryManager.Instance.gold == initialGold + 80, "Herbalist granted a board-only reward.");
                var southGate = UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p => p.sceneToLoad == "SampleScene");
                Travel(southGate.name, 13, now);
            }
            else if (stage == 13)
            {
                RequireScene("SampleScene");
                var forestQuest = AssetDatabase.LoadAssetAtPath<QuestSO>(ForestMedicineSetup.QuestPath);
                var mushrooms = forestQuest.objectives[0].targetItem;
                int before = InventoryManager.Instance.GetItemQuantity(mushrooms);
                OpenBoard(forestQuest);
                Require(Visible("completeCanvasGroup"), "Forest reward did not appear after shipment was paid.");
                for (int i = 0; i < 30; i++) ui.OnCompleteQuestClicked();
                Require(manager.GetHasCompletedQuest(forestQuest) && manager.GetHasCompletedQuest(quest), "Combined quest completions were not retained.");
                Require(InventoryManager.Instance.gold == initialGold + 180 && InventoryManager.Instance.GetItemQuantity(steak) == initialSteak + 3 &&
                    InventoryManager.Instance.GetItemQuantity(mushrooms) == before - 3, "Combined quest rewards or mushroom cost are incorrect.");
                var oldQuest = AssetDatabase.LoadAssetAtPath<QuestSO>("Assets/Scripts/QuestSystem/Quest_LikeTheVideo.asset");
                Require(manager.IsQuestAccepted(oldQuest) && !manager.GetHasCompletedQuest(oldQuest), "Completing map quests changed the original Green Hills quest.");
                report.AppendLine("PASS: island then forest gameplay pays exactly 180 gold + three steaks, consumes only their own items and keeps Green Hills and the flock quest active.");
                var eastGate = UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p => p.sceneToLoad == "SampleScene4");
                Travel(eastGate.name, 14, now);
            }
            else if (stage == 14)
            {
                RequireScene("SampleScene4");
                CheckPersistence();
                PrepareIsland();
                var flockQuest = AssetDatabase.LoadAssetAtPath<QuestSO>(BuildPeaceForTheFlockQuest.QuestPath);
                Require(manager.IsQuestAccepted(flockQuest) && manager.GetCurrentAmount(flockQuest, flockQuest.objectives[0]) == 0,
                    "Flock combat progress was changed by earlier quests.");
                var thieves = UnityEngine.Object.FindObjectsByType<QuestEnemyTarget>(FindObjectsSortMode.None)
                    .Where(t => t.quest == flockQuest).ToArray();
                Require(thieves.Length == 3, "Combined session is missing its three sheep thieves.");
                foreach (var thief in thieves) thief.GetComponent<Enemy_Health>().ChangeHealth(-999);
                Require(manager.GetCurrentAmount(flockQuest, flockQuest.objectives[0]) == 3 && !manager.IsQuestComplete(flockQuest),
                    "Flock kills did not remain separate from NPC confirmation.");
                var farmer = GameObject.Find("Farmer - Quest Giver").GetComponent<NPC_Talk>();
                Place(BuildPeaceForTheFlockQuest.FarmerPosition + Vector2.down);
                CompleteDialogue(Available(farmer), farmer);
                Require(manager.IsQuestComplete(flockQuest) && InventoryManager.Instance.gold == initialGold + 180,
                    "Farmer did not confirm independently or granted reward outside the board.");
                var gate = UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p => p.sceneToLoad == "SampleScene");
                Travel(gate.name, 15, now);
            }
            else if (stage == 15)
            {
                RequireScene("SampleScene");
                var flockQuest = AssetDatabase.LoadAssetAtPath<QuestSO>(BuildPeaceForTheFlockQuest.QuestPath);
                var pumpkin = flockQuest.rewards.Single(r => r.itemSO.name == "Pumpkin").itemSO;
                int beforePumpkin = InventoryManager.Instance.GetItemQuantity(pumpkin);
                OpenBoard(flockQuest);
                for (int i = 0; i < 30; i++) ui.OnCompleteQuestClicked();
                Require(manager.GetHasCompletedQuest(flockQuest) && manager.GetHasCompletedQuest(quest) &&
                    manager.GetHasCompletedQuest(AssetDatabase.LoadAssetAtPath<QuestSO>(ForestMedicineSetup.QuestPath)), "Combined completions were not retained.");
                Require(InventoryManager.Instance.gold == initialGold + 300 && InventoryManager.Instance.GetItemQuantity(steak) == initialSteak + 3 &&
                    InventoryManager.Instance.GetItemQuantity(pumpkin) == beforePumpkin + 3, "Three-map combined rewards are incorrect or duplicated.");
                Require(manager.IsQuestAccepted(AssetDatabase.LoadAssetAtPath<QuestSO>("Assets/Scripts/QuestSystem/Quest_LikeTheVideo.asset")),
                    "Completing the farm quest removed Green Hills.");
                report.AppendLine("PASS: all four board quests coexist; islands, forest and farm pay exactly 300 gold, three steaks and three pumpkins; original Green Hills stays active.");
                Finish(true, "Map 2, map 3, map 4 and original Green Hills coexist correctly in one Play Mode session.");
            }
        }
        catch (Exception e) { Debug.LogException(e); Finish(false, e.Message); }
    }

    private static T Field<T>(string name) where T : class => typeof(QuestLogUI).GetField(name,
        BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ui) as T;
    private static bool Visible(string name) => Field<CanvasGroup>(name).alpha > .5f;
    private static QuestSupplyChest Chest() => UnityEngine.Object.FindFirstObjectByType<QuestSupplyChest>();
    private static NPC_Talk Keeper() => GameObject.Find("Dock Keeper - Shipment Confirmation").GetComponent<NPC_Talk>();
    private static DialogueSO Available(NPC_Talk npc) => (DialogueSO)typeof(NPC_Talk).GetMethod("GetAvailableConversation",
        BindingFlags.Instance | BindingFlags.NonPublic).Invoke(npc, null);

    private static void CompleteDialogue(DialogueSO dialogue, NPC_Talk npc)
    {
        var dialogueManager = GameManager.Instance.Dialogue;
        dialogueManager.StartDialogue(dialogue, npc);
        Require(dialogueManager.isDialogueActive, "Could not start dock keeper dialogue.");
        for (int i = 0; i < 8 && dialogueManager.isDialogueActive; i++) dialogueManager.AdvanceDialogue();
        Require(!dialogueManager.isDialogueActive, "Dock keeper dialogue did not close.");
    }

    private static QuestBoard OpenBoard(QuestSO selected = null)
    {
        var board = UnityEngine.Object.FindFirstObjectByType<QuestBoard>();
        Place(board.GetComponent<Collider2D>().bounds.center);
        Require(board.CanAccessQuest(quest), "Physical hub board trigger is not available.");
        board.Interact();
        ui.HandleQuestClicked(selected != null ? selected : quest);
        return board;
    }

    private static void CheckPersistence()
    {
        Require(QuestManager.Instance == manager && InventoryManager.Instance != null, "Quest/inventory service was replaced during teleport.");
        Require(UnityEngine.Object.FindObjectsByType<QuestManager>(FindObjectsSortMode.None).Length == 1, "Duplicate QuestManager survived scene load.");
    }

    private static void PrepareIsland()
    {
        foreach (var script in player.GetComponents<MonoBehaviour>())
            if (script.GetType().Name == "Player" || script is PlayerMovement) script.enabled = false;
        foreach (var enemy in UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None))
        { enemy.enabled = false; enemy.GetComponent<Rigidbody2D>().simulated = false; }
    }

    private static void Place(Vector2 position)
    {
        player.linearVelocity = Vector2.zero;
        player.position = position;
        Physics2D.SyncTransforms();
        StepPhysics();
    }

    private static void StepPhysics()
    {
        Physics2D.simulationMode = SimulationMode2D.Script;
        for (int i = 0; i < 4; i++) Physics2D.Simulate(.02f);
        Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
    }

    private static void RequireScene(string scene) => Require(SceneManager.GetActiveScene().name == scene, "Expected " + scene + " at stage " + stage);
    private static void TravelToIslands(int next, double now)
    {
        var gate = UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p => p.sceneToLoad == "SampleScene2");
        Travel(gate.name, next, now);
    }

    private static void Travel(string gateName, int next, double now)
    {
        ui.Close();
        var gate = GameObject.Find(gateName).GetComponent<SceneChanger>();
        expectedScene = gate.sceneToLoad;
        Place(gate.GetComponent<Collider2D>().bounds.center);
        Require((bool)typeof(SceneChanger).GetField("isChangingScene", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gate),
            "Physical portal trigger did not detect player: " + gateName + " at " + player.position);
        stage = next;
        readyAt = EditorApplication.timeSinceStartup + 1;
    }

    private static void Finish(bool pass, string message)
    {
        GameplayModal.CloseCurrent();
        report.AppendLine((pass ? "PASS: " : "FAIL: ") + message);
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/lost-shipment-test.txt", report.ToString());
        SessionState.SetBool(Key, false);
        SessionState.SetInt(Key + ".Exit", pass ? 0 : 1);
        EditorApplication.update -= Tick;
        Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
        EditorApplication.isPlaying = false;
        Debug.Log("LOST_SHIPMENT_TEST " + (pass ? "PASS: " : "FAIL: ") + message);
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        int exitCode = SessionState.GetInt(Key + ".Exit", -1);
        if (state != PlayModeStateChange.EnteredEditMode || exitCode < 0) return;
        SessionState.EraseInt(Key + ".Exit");
        if (Application.isBatchMode) EditorApplication.Exit(exitCode);
    }
}

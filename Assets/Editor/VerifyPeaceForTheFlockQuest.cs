using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class VerifyPeaceForTheFlockQuest
{
    private const string Key = "VerifyPeaceForTheFlockQuest.Running";
    private static int stage, goldBeforeClaim, pumpkinBeforeClaim;
    private static double readyAt, deadline;
    private static Rigidbody2D player;
    private static QuestManager manager;
    private static QuestLogUI ui;
    private static QuestSO quest;
    private static ItemSO pumpkin;
    private static StringBuilder report;
    private static string expectedScene;
    private static int lastFrame;

    static VerifyPeaceForTheFlockQuest()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if (SessionState.GetBool(Key, false)) Poll();
    }

    [MenuItem("Tools/Quests/Verify Peace For The Flock")]
    public static void Run()
    {
        if (!Application.isBatchMode && EditorApplication.isPlaying)
            throw new InvalidOperationException("Stop Play Mode first.");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene4.unity");
        SessionState.SetBool(Key, true);
        Poll();
        EditorApplication.isPlaying = true;
    }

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
            if (stage == 0) { readyAt = now + 2; deadline = now + 150; stage = 1; return; }
            Require(now < deadline, "Peace for the flock test timed out at stage " + stage);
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
                RequireScene("SampleScene4");
                quest = AssetDatabase.LoadAssetAtPath<QuestSO>(BuildPeaceForTheFlockQuest.QuestPath);
                Require(quest != null, "PeaceForTheFlock.asset is missing.");
                pumpkin = quest.rewards.Single(r => r.itemSO != null && r.itemSO.name == "Pumpkin").itemSO;
                manager = QuestManager.Instance;
                ui = UnityEngine.Object.FindFirstObjectByType<QuestLogUI>();
                player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>().GetComponent<Rigidbody2D>();

                PrepareFarm();
                Require(quest.questName == "Bình yên cho đàn cừu", "Unexpected quest name.");
                Require(quest.objectives.Count == 2 && quest.boardOnly, "Quest must have 2 objectives and board-only turn-in.");
                Require(quest.rewards.Any(r => r.itemSO.isGold && r.quantity == 120) &&
                        quest.rewards.Any(r => r.itemSO == pumpkin && r.quantity == 3),
                        "Rewards must be 120 Gold and 3 Pumpkins.");

                foreach (var farmBoard in UnityEngine.Object.FindObjectsByType<QuestBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    Require(!farmBoard.enabled, "SampleScene4 QuestBoard must be disabled.");

                var farmer = Farmer();
                Place(BuildPeaceForTheFlockQuest.FarmerPosition + Vector2.down);
                Require(farmer.GetComponent<NPC>().currentState == NPC.NPCState.Talk, "Farmer trigger did not detect player.");
                Require(Available(farmer).name == "FarmerGreeting", "Pre-accept farmer did not select FarmerGreeting.");
                CompleteDialogue(Available(farmer), farmer);
                Require(!manager.IsQuestAccepted(quest) && !manager.ConfirmQuest(quest, farmer.actor),
                    "Pre-accept farmer talk accepted or confirmed quest.");

                // Defeat one Sheep Thief Goblin before accepting: must not record progress or soft-lock later.
                var preAcceptGoblin = ActiveThieves().First();
                DefeatEnemy(preAcceptGoblin);
                Require(!manager.IsEnemyMemberDefeated(quest, BuildPeaceForTheFlockQuest.EnemyGroup, "SheepThiefGoblin_1"),
                    "Pre-accept kill was permanently recorded against unaccepted quest.");

                report.AppendLine("PASS: before acceptance, farmer gives greeting pointing to village board, pre-accept kill does not count.");
                Travel("Teleport_Left_To_SampleScene", 2, now);
            }
            else if (stage == 2)
            {
                RequireScene("SampleScene");
                CheckPersistence();
                var board = OpenBoard();
                var boardQuests = board.GetQuests();
                Require(boardQuests.Contains(quest), "Hub QuestBoard does not contain PeaceForTheFlock.");
                Require(boardQuests.Count >= 3, "Hub QuestBoard lost existing quests.");
                Require(Visible("acceptCanvasGroup") && !Visible("completeCanvasGroup"), "Board did not offer unaccepted quest.");

                ui.OnDeclineQuestClicked();
                Require(!manager.IsQuestAccepted(quest), "Decline accepted the quest.");
                ui.RefreshCurrentQuestView();
                ui.HandleQuestClicked(quest);
                ui.OnAcceptQuestClicked();
                Require(!manager.IsQuestAccepted(quest), "Quest accepted from menu away from board.");

                readyAt = now + .2;
                stage = 12;
            }
            else if (stage == 12)
            {
                OpenBoard();
                ui.HandleQuestClicked(quest);
                Require(ObjectiveProgressText(0) == "0/3" && ObjectiveProgressText(1) == "Đang làm",
                    "Initial objective display did not show 0/3 and Đang làm.");
                ui.OnAcceptQuestClicked();
                Require(manager.IsQuestAccepted(quest), "Board UI failed to accept quest.");
                Require(manager.GetCurrentAmount(quest, quest.objectives[0]) == 0 &&
                        manager.GetCurrentAmount(quest, quest.objectives[1]) == 0,
                        "Pre-accept goblin kill or NPC talk counted after acceptance.");

                report.AppendLine("PASS: hub QuestBoard preserves existing quests, declines/accepts Bình yên cho đàn cừu, initial progress is 0/3 and Đang làm.");
                TravelToFarm(3, now);
            }
            else if (stage == 3)
            {
                RequireScene("SampleScene4");
                CheckPersistence();
                PrepareFarm();

                var thieves = ActiveThieves();
                Require(thieves.Length == 3, "Expected all 3 Sheep Thief Goblins to respawn after pre-accept combat, found " + thieves.Length);

                var farmer = Farmer();
                Place(BuildPeaceForTheFlockQuest.FarmerPosition + Vector2.down);
                Require(Available(farmer).name == "FarmerDirections", "Accepted quest did not select FarmerDirections.");
                CompleteDialogue(Available(farmer), farmer);
                Require(manager.GetCurrentAmount(quest, quest.objectives[1]) == 0,
                    "Talking to farmer before defeating 3 goblins completed confirmation objective.");

                // Unrelated enemy group must never advance progress.
                manager.RecordEnemyDefeated(null, "SwampGoblin", "SwampGoblin_1");
                Require(manager.GetCurrentAmount(quest, quest.objectives[0]) == 0, "Unrelated enemy group incremented sheep thief objective.");

                // Defeat Goblin 1 -> 1/3, and verify duplicate member ID is ignored.
                DefeatEnemy(thieves[0]);
                ui.HandleQuestClicked(quest);
                Require(manager.GetCurrentAmount(quest, quest.objectives[0]) == 1 && ObjectiveProgressText(0) == "1/3",
                    "Defeating first Sheep Thief Goblin did not update QuestCanvas to 1/3.");
                manager.RecordEnemyDefeated(quest, BuildPeaceForTheFlockQuest.EnemyGroup, "SheepThiefGoblin_1");
                Require(manager.GetCurrentAmount(quest, quest.objectives[0]) == 1, "Same Sheep Thief Goblin was counted twice.");

                report.AppendLine("PASS: all 3 goblins available after acceptance, early farmer talk gives directions without confirming, Goblin 1 updates QuestCanvas to 1/3 without duplicate counting.");
                Travel("Teleport_Left_To_SampleScene", 4, now);
            }
            else if (stage == 4)
            {
                RequireScene("SampleScene");
                CheckPersistence();
                var board = OpenBoard();
                Require(manager.GetCurrentAmount(quest, quest.objectives[0]) == 1 && ObjectiveProgressText(0) == "1/3",
                    "1/3 goblin progress did not persist across scene change.");
                Require(!Visible("completeCanvasGroup") && !manager.CompleteQuest(quest, board),
                    "Incomplete 1/3 quest could be claimed at board.");
                TravelToFarm(5, now);
            }
            else if (stage == 5)
            {
                RequireScene("SampleScene4");
                CheckPersistence();
                PrepareFarm();

                var remaining = ActiveThieves();
                Require(remaining.Length == 2 && remaining.All(g => g.uniqueMemberId != "SheepThiefGoblin_1"),
                    "Defeated Goblin 1 respawned after returning to SampleScene4.");

                DefeatEnemy(remaining[0]);
                ui.HandleQuestClicked(quest);
                Require(manager.GetCurrentAmount(quest, quest.objectives[0]) == 2 && ObjectiveProgressText(0) == "2/3",
                    "Defeating second goblin did not update QuestCanvas to 2/3.");

                var farmer = Farmer();
                Place(BuildPeaceForTheFlockQuest.FarmerPosition + Vector2.down);
                Require(Available(farmer).name == "FarmerDirections", "2/3 goblins prematurely unlocked FarmerConfirmation.");

                DefeatEnemy(remaining[1]);
                ui.HandleQuestClicked(quest);
                Require(manager.GetCurrentAmount(quest, quest.objectives[0]) == 3 &&
                        ObjectiveProgressText(0) == "Hoàn thành" &&
                        ObjectiveProgressText(1) == "Đang làm",
                        "Defeating 3rd goblin did not mark objective 1 Hoàn thành while keeping confirmation Đang làm.");

                report.AppendLine("PASS: 1/3 persisted across scene transition, Goblin 1 stayed defeated, Goblin 2 -> 2/3, Goblin 3 -> Hoàn thành while confirmation stays Đang làm.");
                Travel("Teleport_Left_To_SampleScene", 6, now);
            }
            else if (stage == 6)
            {
                RequireScene("SampleScene");
                CheckPersistence();
                var board = OpenBoard();
                Require(!Visible("completeCanvasGroup"), "Reward button appeared before talking to farmer.");
                Require(Field<TMP_Text>("questDescriptionText").text.Contains("bác nông dân"),
                    "QuestCanvas omitted guidance reminding player to report to farmer.");
                ui.OnCompleteQuestClicked();
                Require(!manager.CompleteQuest(quest, board), "Quest rewarded before farmer confirmation.");
                report.AppendLine("PASS: hub board blocks early claim at 3/3 before farmer confirmation and reminds player to report to farmer.");
                TravelToFarm(7, now);
            }
            else if (stage == 7)
            {
                RequireScene("SampleScene4");
                CheckPersistence();
                PrepareFarm();

                Require(ActiveThieves().Length == 0, "Defeated Sheep Thief Goblins respawned on farm return.");
                var farmer = Farmer();
                Place(BuildPeaceForTheFlockQuest.FarmerPosition + Vector2.down);
                var confirmation = Available(farmer);
                Require(confirmation.name == "FarmerConfirmation" && confirmation.IsConditionMet(),
                    "3/3 primary objective did not unlock FarmerConfirmation.");

                // Closing early before finishing lines must not confirm.
                GameManager.Instance.Dialogue.StartDialogue(confirmation, farmer);
                GameManager.Instance.Dialogue.EndDialogue();
                Require(!manager.IsQuestConfirmed(quest), "Closing farmer dialogue on line 1 prematurely confirmed quest.");
                readyAt = now + .3;
                stage = 8;
            }
            else if (stage == 8)
            {
                var farmer = Farmer();
                int goldBeforeTalk = InventoryManager.Instance.gold;
                int pumpkinBeforeTalk = InventoryManager.Instance.GetItemQuantity(pumpkin);

                CompleteDialogue(Available(farmer), farmer);
                Require(manager.IsQuestConfirmed(quest) && manager.IsQuestComplete(quest),
                    "Reading full FarmerConfirmation did not complete confirmation objective.");
                ui.HandleQuestClicked(quest);
                Require(ObjectiveProgressText(1) == "Hoàn thành", "Objective 2 did not switch to Hoàn thành after farmer confirmation.");
                Require(Available(farmer).name == "FarmerConfirmed", "Farmer did not switch to FarmerConfirmed reminder.");
                Require(InventoryManager.Instance.gold == goldBeforeTalk &&
                        InventoryManager.Instance.GetItemQuantity(pumpkin) == pumpkinBeforeTalk,
                        "Farmer directly granted rewards instead of leaving them at QuestBoard.");

                ui.RefreshCurrentQuestView();
                ui.HandleQuestClicked(quest);
                ui.ShowQuestTurnIn(quest);
                ui.OnCompleteQuestClicked();
                Require(!Visible("completeCanvasGroup") && !manager.CompleteQuest(quest),
                    "Menu or NPC turn-in bypassed board-only reward.");

                report.AppendLine("PASS: early close does not confirm; full FarmerConfirmation marks objective 2 Hoàn thành, opens no turn-in screen and grants no direct reward.");
                Travel("Teleport_Left_To_SampleScene", 9, now);
            }
            else if (stage == 9)
            {
                RequireScene("SampleScene");
                CheckPersistence();
                goldBeforeClaim = InventoryManager.Instance.gold;
                pumpkinBeforeClaim = InventoryManager.Instance.GetItemQuantity(pumpkin);

                var board = OpenBoard();
                Require(Visible("completeCanvasGroup") && !Visible("acceptCanvasGroup"),
                    "Confirmed quest did not display Nhận thưởng at hub QuestBoard.");

                // Out-of-range guard check.
                Place(board.transform.position + Vector3.down * 4);
                ui.OnCompleteQuestClicked();
                Require(!manager.GetHasCompletedQuest(quest), "Out-of-range click claimed board reward.");

                ui.Close();
                readyAt = now + .2;
                stage = 13;
            }
            else if (stage == 13)
            {
                var board = OpenBoard();
                ui.OnCompleteQuestClicked();
                Require(manager.GetHasCompletedQuest(quest) && !manager.IsQuestAccepted(quest),
                    "Quest was not marked completed/rewarded.");
                Require(InventoryManager.Instance.gold == goldBeforeClaim + 120 &&
                        InventoryManager.Instance.GetItemQuantity(pumpkin) == pumpkinBeforeClaim + 3,
                        "Board did not grant exact 120 Gold + 3 Pumpkins.");

                ui.OnCompleteQuestClicked();
                ui.OnAcceptQuestClicked();
                manager.AcceptQuest(quest);
                Require(!manager.CompleteQuest(quest, board) && !manager.IsQuestAccepted(quest),
                    "Rewarded quest could be accepted or rewarded again.");
                Require(Field<TMP_Text>("questDescriptionText").text.Contains("Đã nhận thưởng"),
                    "QuestCanvas did not display Đã nhận thưởng.");

                report.AppendLine("PASS: hub QuestBoard granted exact 120 Gold + 3 Pumpkins once and marked Đã nhận thưởng.");
                TravelToFarm(10, now);
            }
            else if (stage == 10)
            {
                RequireScene("SampleScene4");
                CheckPersistence();
                PrepareFarm();

                Require(ActiveThieves().Length == 0, "Rewarded quest respawned Sheep Thief Goblins.");
                var sheep = GameObject.Find("SunnyFarm").GetComponentsInChildren<VillageSheep>();
                Require(sheep.Length == 7, "Expected 7 peaceful sheep in fenced pasture.");
                Place(BuildPeaceForTheFlockQuest.FarmerPosition + Vector2.down);
                Require(Available(Farmer()).name == "FarmerRewarded", "Farmer did not switch to post-reward dialogue.");

                Travel("Teleport_Left_To_SampleScene", 11, now);
            }
            else if (stage == 11)
            {
                RequireScene("SampleScene");
                CheckPersistence();
                OpenBoard();
                Require(!Visible("acceptCanvasGroup") && !Visible("completeCanvasGroup"),
                    "Rewarded quest showed accept/complete button after round-trip.");
                Require(InventoryManager.Instance.gold == goldBeforeClaim + 120 &&
                        InventoryManager.Instance.GetItemQuantity(pumpkin) == pumpkinBeforeClaim + 3,
                        "Scene round-trip duplicated rewards.");

                report.AppendLine("PASS: post-reward farm remains peaceful (0 goblins, 7 sheep, FarmerRewarded dialogue) and hub board stays claimed.");
                Finish(true, "Full Peace For The Flock gameplay and edge cases verified in Play Mode.");
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Finish(false, e.Message);
        }
    }

    private static T Field<T>(string name) where T : class => typeof(QuestLogUI).GetField(name,
        BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ui) as T;
    private static bool Visible(string name) => Field<CanvasGroup>(name).alpha > .5f;

    private static string ObjectiveProgressText(int index)
    {
        var slots = Field<QuestObjectiveSlot[]>("objectiveSlots");
        var tracker = typeof(QuestObjectiveSlot).GetField("trackingText", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(slots[index]) as TMP_Text;
        return tracker != null ? tracker.text : string.Empty;
    }

    private static QuestEnemyTarget[] ActiveThieves() => UnityEngine.Object
        .FindObjectsByType<QuestEnemyTarget>(FindObjectsSortMode.None)
        .Where(t => t.gameObject.activeInHierarchy && t.enemyGroupId == BuildPeaceForTheFlockQuest.EnemyGroup)
        .OrderBy(t => t.uniqueMemberId, StringComparer.Ordinal)
        .ToArray();

    private static void DefeatEnemy(QuestEnemyTarget target)
    {
        var health = target.GetComponent<Enemy_Health>();
        Require(health != null, "Sheep Thief Goblin is missing Enemy_Health.");
        health.ChangeHealth(-Mathf.Max(999, health.currentHealth + 10));
    }

    private static NPC_Talk Farmer() => GameObject.Find("Farmer - Quest Giver").GetComponent<NPC_Talk>();
    private static DialogueSO Available(NPC_Talk npc) => (DialogueSO)typeof(NPC_Talk)
        .GetMethod("GetAvailableConversation", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(npc, null);

    private static void CompleteDialogue(DialogueSO dialogue, NPC_Talk npc)
    {
        var dialogueManager = GameManager.Instance.Dialogue;
        dialogueManager.StartDialogue(dialogue, npc);
        Require(dialogueManager.isDialogueActive, "Could not start farmer dialogue.");
        for (int i = 0; i < 8 && dialogueManager.isDialogueActive; i++) dialogueManager.AdvanceDialogue();
        Require(!dialogueManager.isDialogueActive, "Farmer dialogue did not close.");
    }

    private static QuestBoard OpenBoard()
    {
        var board = UnityEngine.Object.FindFirstObjectByType<QuestBoard>();
        Place(board.GetComponent<Collider2D>().bounds.center);
        Require(board.CanAccessQuest(quest), "Physical hub board trigger is not available.");
        board.Interact();
        ui.HandleQuestClicked(quest);
        return board;
    }

    private static void CheckPersistence()
    {
        Require(QuestManager.Instance == manager && InventoryManager.Instance != null, "Quest/inventory service was replaced during teleport.");
        Require(UnityEngine.Object.FindObjectsByType<QuestManager>(FindObjectsSortMode.None).Length == 1, "Duplicate QuestManager survived scene load.");
    }

    private static void PrepareFarm()
    {
        foreach (var script in player.GetComponents<MonoBehaviour>())
            if (script.GetType().Name == "Player" || script is PlayerMovement) script.enabled = false;
        foreach (var enemy in UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None))
        {
            enemy.enabled = false;
            enemy.GetComponent<Rigidbody2D>().simulated = false;
        }
    }

    private static void Place(Vector2 position)
    {
        player.linearVelocity = Vector2.zero;
        player.position = position;
        Physics2D.SyncTransforms();
        Physics2D.simulationMode = SimulationMode2D.Script;
        for (int i = 0; i < 4; i++) Physics2D.Simulate(.02f);
        Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
    }

    private static void RequireScene(string scene) => Require(SceneManager.GetActiveScene().name == scene, "Expected " + scene + " at stage " + stage);

    private static void TravelToFarm(int next, double now)
    {
        var gate = UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p => p.sceneToLoad == "SampleScene4");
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
        File.WriteAllText("Logs/peace-for-the-flock-test.txt", report.ToString());
        SessionState.SetBool(Key, false);
        SessionState.SetInt(Key + ".Exit", pass ? 0 : 1);
        EditorApplication.update -= Tick;
        Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
        EditorApplication.isPlaying = false;
        Debug.Log("PEACE_FOR_THE_FLOCK_TEST " + (pass ? "PASS: " : "FAIL: ") + message);
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        int exitCode = SessionState.GetInt(Key + ".Exit", -1);
        if (state != PlayModeStateChange.EnteredEditMode || exitCode < 0) return;
        SessionState.EraseInt(Key + ".Exit");
        if (Application.isBatchMode) EditorApplication.Exit(exitCode);
    }
}

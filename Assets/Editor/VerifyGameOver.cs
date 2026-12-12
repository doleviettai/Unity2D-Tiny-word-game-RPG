using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class VerifyGameOver
{
    private const string Key = "VerifyGameOver.Running";
    private static IEnumerator steps;
    private static StringBuilder report;
    private static readonly List<string> errors = new();
    private static int lastFrame;
    private static double deadline;

    static VerifyGameOver()
    {
        EditorApplication.playModeStateChanged += PlayState;
        if (SessionState.GetBool(Key, false)) Attach();
    }
    [MenuItem("Tools/UI/Verify Game Over")]
    public static void Run()
    {
        if (EditorApplication.isPlaying || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Stop Play Mode and save scene edits first.");
        SessionState.SetString(Key + ".scene", SceneManager.GetActiveScene().path);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool(Key, true); Attach(); EditorApplication.isPlaying = true;
    }
    public static void RunBatch()
    {
        double ready = EditorApplication.timeSinceStartup + 8;
        void StartWhenReady()
        {
            if (EditorApplication.timeSinceStartup < ready || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= StartWhenReady; Run();
        }
        EditorApplication.update += StartWhenReady;
    }
    private static void Attach()
    {
        steps = Test(); report = new StringBuilder(); errors.Clear(); lastFrame = -1;
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
    }
    private static void Log(string text, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(text + "\n" + stack);
    }
    private static void Tick()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        try
        {
            Require(EditorApplication.timeSinceStartup < deadline, "Game Over regression timed out.");
            if (!steps.MoveNext()) Finish(true);
        }
        catch (Exception error) { report.AppendLine("FAIL: " + error); Finish(false); }
    }
    private static IEnumerator Wait(float duration)
    {
        double until = EditorApplication.timeSinceStartup + duration;
        while (EditorApplication.timeSinceStartup < until) yield return null;
    }

    private static IEnumerator Test()
    {
        Application.runInBackground = true;
        var wait = Wait(2); while (wait.MoveNext()) yield return null;
        var screen = GameOverUI.Instance;
        Require(screen != null && !screen.IsOpen, "Game Over prefab was not initialized hidden.");
        int startingGold = InventoryManager.Instance.gold;
        int startingHealth = StatsManager.Instance.currentHealth, startingMax = StatsManager.Instance.maxHealth;
        int startingDamage = StatsManager.Instance.damage, startingSpeed = StatsManager.Instance.speed;
        var experience = UnityEngine.Object.FindFirstObjectByType<ExpManager>();
        int startingLevel = experience.level, startingExp = experience.currentExp;
        var tree = UnityEngine.Object.FindFirstObjectByType<SkillTreeManager>();
        int startingPoints = tree.availablePoints;
        var startingSkills = tree.skillSlots.ToDictionary(s => s.skillSO, s => (s.currentLevel, s.isUnlocked));
        var startingItems = InventoryManager.Instance.itemSlots.Where(s => s.itemSO != null && s.quantity > 0)
            .GroupBy(s => s.itemSO).ToDictionary(g => g.Key, g => g.Sum(s => s.quantity));
        var startingPosition = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>().transform.position;
        var quest = AssetDatabase.LoadAssetAtPath<QuestSO>(BuildLostShipmentQuest.QuestPath);
        var mushroom = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Mushroom.asset");
        var fakeActor = ScriptableObject.CreateInstance<ActorSO>();
        var fakeLocation = ScriptableObject.CreateInstance<LocationSO>(); fakeLocation.locationID = "game-over-regression";
        var completed = ScriptableObject.CreateInstance<QuestSO>(); completed.objectives = new(); completed.rewards = new();

        foreach (string scene in new[] { "SampleScene", "SampleScene2", "SampleScene3", "SampleScene4", "SampleScene5" })
        {
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
            player.GetComponent<Rigidbody2D>().position = new(90, 90); player.transform.position = new(90, 90, 0);
            if (SceneManager.GetActiveScene().name != scene) SceneManager.LoadScene(scene);
            wait = Wait(.8f); while (wait.MoveNext()) yield return null;
            foreach (var enemy in UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None))
            { enemy.enabled = false; enemy.GetComponent<Animator>().enabled = false; }
            player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
            var oldStats = StatsManager.Instance;
            var oldInventory = InventoryManager.Instance;
            var oldQuests = QuestManager.Instance;
            var oldGuide = ControlsGuideUI.Instance;
            var oldGame = GameManager.Instance;
            Require(!player.IsDead && oldStats.currentHealth > 1, "Expected a living player before combat.");
            if (scene != "SampleScene")
            {
                oldQuests.AcceptQuest(quest);
                oldQuests.AcceptQuest(completed); Require(oldQuests.CompleteQuest(completed), "Could not prepare completed quest state.");
                oldQuests.SetPointAvailable("game-over-gathering", false);
                var flock = AssetDatabase.LoadAssetAtPath<QuestSO>(BuildPeaceForTheFlockQuest.QuestPath);
                oldQuests.AcceptQuest(flock); oldQuests.RecordEnemyDefeated(flock, BuildPeaceForTheFlockQuest.EnemyGroup, "SheepThiefGoblin_1");
            }
            oldInventory.gold = 999;
            oldInventory.AddItem(mushroom, 1);
            oldGame.DialogueHistory.RecordNPC(fakeActor); oldGame.LocationHistory.RecordLocation(fakeLocation);
            experience = UnityEngine.Object.FindFirstObjectByType<ExpManager>(); experience.GainExperience(50);
            tree = UnityEngine.Object.FindFirstObjectByType<SkillTreeManager>();
            var healthSkill = tree.skillSlots.First(s => s.skillSO.name.StartsWith("MaxHealthBoost", StringComparison.Ordinal));
            healthSkill.UnLock(); int beforeMax = oldStats.maxHealth, beforePoints = tree.availablePoints;
            healthSkill.TryUpgradeSkillUp();
            Require(oldStats.maxHealth == beforeMax + 1 && tree.availablePoints == beforePoints - 1, "Skill subscriptions duplicated across replay.");

            var attacker = new GameObject("Game Over Enemy Attack", typeof(Enemy_Combat));
            var attack = attacker.GetComponent<Enemy_Combat>();
            var body = player.GetComponent<Rigidbody2D>(); body.position = new(80, 80); player.transform.position = new(80, 80, 0);
            Physics2D.SyncTransforms();
            attacker.transform.position = player.GetComponent<Collider2D>().bounds.center;
            attack.attackPoint = attacker.transform; attack.weaponRange = .6f;
            attack.playerLayer = 1 << player.gameObject.layer; attack.damage = 1;
            int beforeHit = oldStats.currentHealth;
            attack.Attack();
            Require(oldStats.currentHealth == beforeHit - 1 && !screen.IsOpen && !player.IsDead, "Nonlethal enemy attack opened Game Over.");
            wait = Wait(.4f); while (wait.MoveNext()) yield return null;
            attack.damage = oldStats.currentHealth;
            attack.Attack();
            Require(oldStats.currentHealth == 0 && player.IsDead && oldGame.IsGameOver && screen.IsOpen && Time.timeScale == 0,
                "Lethal enemy attack did not show Game Over and pause gameplay.");
            Require(GameplayModal.Owns(screen) && GameplayModal.IsBlockingInventory && Cursor.visible, "Game Over did not own input/cursor.");
            Require(body.linearVelocity == Vector2.zero, "Enemy knocked back the player after death.");
            GameplayModal.CloseCurrent();
            ControlsGuideUI.Instance.Open();
            player.ChangeHealth(1000); attack.Attack();
            Require(screen.IsOpen && Time.timeScale == 0 && oldStats.currentHealth == 0, "Game Over was dismissed or player revived without replay.");
            wait = Wait(1.4f); while (wait.MoveNext()) yield return null;
            Require(screen.IsOpen && oldStats.currentHealth == 0 && !screen.IsRestarting, "Old automatic recovery still ran.");
            if (scene == "SampleScene") SavePreview(screen);
            var restart = screen.transform.Find("Panel/Card/RestartButton").GetComponent<Button>();
            Click(restart); screen.Restart(); screen.Restart();
            while (screen.IsRestarting) yield return null;
            wait = Wait(.6f); while (wait.MoveNext()) yield return null;

            Require(SceneManager.GetActiveScene().name == "SampleScene" && !screen.IsOpen && Time.timeScale == 1 && !GameplayModal.IsOpen,
                "Replay did not return to the village with gameplay resumed.");
            Require(oldGame == null && oldStats == null && oldInventory == null && oldQuests == null && oldGuide == null,
                "Replay retained old session roots.");
            Require(StatsManager.Instance.currentHealth == startingHealth && StatsManager.Instance.maxHealth == startingMax &&
                StatsManager.Instance.damage == startingDamage && StatsManager.Instance.speed == startingSpeed, "Replay did not reset player stats/health.");
            Require(InventoryManager.Instance.gold == startingGold, "Replay did not reset gold.");
            var currentItems = InventoryManager.Instance.itemSlots.Where(s => s.itemSO != null && s.quantity > 0)
                .GroupBy(s => s.itemSO).ToDictionary(g => g.Key, g => g.Sum(s => s.quantity));
            Require(currentItems.Count == startingItems.Count && startingItems.All(kv => currentItems.TryGetValue(kv.Key, out int amount) && amount == kv.Value),
                "Replay did not reset inventory.");
            Require(QuestManager.Instance.GetTrackedQuests().Count == 0 && !QuestManager.Instance.GetHasCompletedQuest(completed) &&
                QuestManager.Instance.IsPointAvailable("game-over-gathering"), "Replay kept quest/collection progress.");
            Require(!GameManager.Instance.DialogueHistory.HasSpokenWith(fakeActor) && !GameManager.Instance.LocationHistory.HasVisitedLocation(fakeLocation),
                "Replay kept old conversation/location history.");
            experience = UnityEngine.Object.FindFirstObjectByType<ExpManager>(); tree = UnityEngine.Object.FindFirstObjectByType<SkillTreeManager>();
            Require(experience.level == startingLevel && experience.currentExp == startingExp && tree.availablePoints == startingPoints &&
                tree.skillSlots.All(s => startingSkills.TryGetValue(s.skillSO, out var original) && s.currentLevel == original.currentLevel && s.isUnlocked == original.isUnlocked),
                "Replay did not reset experience/skills.");
            Require(Count<PlayerHealth>() == 1 && Count<GameManager>() == 1 && Count<InventoryManager>() == 1 && Count<QuestManager>() == 1 &&
                Count<DialogueManager>() == 1 && Count<ShopManager>() == 1 && Count<ControlsGuideUI>() == 1 && Count<GameOverUI>() == 1 && Count<EventSystem>() == 1,
                "Replay duplicated persistent player/UI/services.");
            player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
            Require(!player.IsDead && Vector2.Distance(player.transform.position, startingPosition) < .15f &&
                UnityEngine.Object.FindFirstObjectByType<CinemachineCamera>().Follow == player.transform, "Replay spawn or camera follow is incorrect.");
            Require(UnityEngine.Object.FindFirstObjectByType<QuestBoard>().GetQuests().Count == 4, "Replay removed village quests.");
            player.ChangeHealth(-1); Require(StatsManager.Instance.currentHealth == startingHealth - 1, "New player did not accept damage after replay.");
            player.ChangeHealth(1);
            ControlsGuideUI.Instance.Open(); Require(ControlsGuideUI.Instance.IsOpen, "Help failed after replay.");
            ControlsGuideUI.Instance.Close(); yield return null;
            report.AppendLine("PASS: " + scene + " lethal enemy hit shows locked Game Over; one replay returns to village and resets stats, bag, gold, skills, quests and history without duplicate services.");
        }
        Require(errors.Count == 0, "Game Over errors: " + string.Join("\n", errors));
        report.AppendLine("PASS: five successive deaths/replays, camera/spawn, new player controls and help work; no console errors/exceptions.");
    }

    private static int Count<T>() where T : UnityEngine.Object => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
    private static void Click(Button button)
    {
        Canvas.ForceUpdateCanvases(); var rect = (RectTransform)button.transform;
        var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = point };
        var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(click, hits);
        Require(hits.Count > 0 && (hits[0].gameObject == button.gameObject || hits[0].gameObject.transform.IsChildOf(button.transform)), "Replay button is blocked.");
        ExecuteEvents.Execute(button.gameObject, click, ExecuteEvents.pointerClickHandler);
    }
    private static void SavePreview(GameOverUI screen)
    {
        var canvas = screen.GetComponent<Canvas>();
        var cameraObject = new GameObject("Game Over Preview", typeof(Camera)); var camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true; camera.orthographicSize = 540; camera.transform.position = new(0, 0, -10);
        camera.cullingMask = 1 << LayerMask.NameToLayer("UI"); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new(.1f, .08f, .1f);
        var target = new RenderTexture(1920,1080,24); target.Create(); camera.targetTexture = target; var previous = RenderTexture.active;
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
        Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
        var picture = new Texture2D(1920,1080,TextureFormat.RGB24,false); picture.ReadPixels(new Rect(0,0,1920,1080),0,0); picture.Apply();
        Directory.CreateDirectory("Logs"); File.WriteAllBytes("Logs/game-over-preview.png",picture.EncodeToPNG());
        RenderTexture.active = previous; camera.targetTexture = null; canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
        target.Release(); UnityEngine.Object.Destroy(target); UnityEngine.Object.Destroy(picture); UnityEngine.Object.Destroy(cameraObject); Canvas.ForceUpdateCanvases();
    }
    private static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static void Finish(bool pass)
    {
        GameplayModal.CloseCurrent(force:true); EditorApplication.update -= Tick; Application.logMessageReceived -= Log;
        report.AppendLine((pass ? "PASS" : "FAIL") + ": Game Over and new-session replay regression.");
        Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/game-over-test.txt",report + "\n" + string.Join("\n",errors));
        SessionState.SetBool(Key,false); SessionState.SetInt(Key+".exit",pass?0:1); EditorApplication.isPlaying=false;
    }
    private static void PlayState(PlayModeStateChange state)
    {
        int exit=SessionState.GetInt(Key+".exit",-1); if(state!=PlayModeStateChange.EnteredEditMode || exit<0)return;
        SessionState.EraseInt(Key+".exit"); if(Application.isBatchMode)EditorApplication.Exit(exit);
        else {string scene=SessionState.GetString(Key+".scene","");if(!string.IsNullOrEmpty(scene))EditorSceneManager.OpenScene(scene);}
    }
}

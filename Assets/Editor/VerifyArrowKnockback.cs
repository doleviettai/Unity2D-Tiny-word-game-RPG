using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class VerifyArrowKnockback
{
    private const string Key = "VerifyArrowKnockback.Running";
    private static IEnumerator steps;
    private static readonly List<string> errors = new();
    private static StringBuilder report;
    private static double deadline;
    private static int lastFrame, defeats;

    static VerifyArrowKnockback()
    {
        EditorApplication.playModeStateChanged += PlayState;
        if (SessionState.GetBool(Key, false)) Attach();
    }

    [MenuItem("Tools/Combat/Verify Arrow Knockback")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
        if (Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount)
            .Any(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Save scene edits before running the combat regression.");
        SessionState.SetString(Key + ".scene", UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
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
        steps = Test(); report = new StringBuilder(); errors.Clear(); lastFrame = -1; defeats = 0;
        deadline = EditorApplication.timeSinceStartup + 60;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Application.logMessageReceived -= Log;
        Application.logMessageReceived += Log;
        Enemy_Health.OnMonsterDefeated -= Defeated;
        Enemy_Health.OnMonsterDefeated += Defeated;
    }

    private static void Defeated(int exp) => defeats++;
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
            Require(EditorApplication.timeSinceStartup < deadline, "Arrow knockback test timed out.");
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
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();
        player.enabled = false;
        var targets = UnityEngine.Object.FindObjectsByType<QuestEnemyTarget>(FindObjectsSortMode.None)
            .OrderBy(t => t.uniqueMemberId, StringComparer.Ordinal).ToArray();
        Require(targets.Length == 3, "Expected three farm quest enemies.");
        foreach (var enemy in UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None))
        { enemy.enabled = false; enemy.GetComponent<Rigidbody2D>().simulated = false; }
        var manager = QuestManager.Instance;
        var quest = targets[0].quest;
        manager.AcceptQuest(quest);
        var health = targets[0].GetComponent<Enemy_Health>();
        Position(targets[0], new(80, 80));
        int before = health.currentHealth;
        Require(before > 1, "Expected enemy to survive one damage.");
        var arrow = Fire(targets[0], 1);
        while (health != null && health.currentHealth == before) yield return null;
        Require(health != null && health.currentHealth == before - 1 && !health.IsDefeated && health.gameObject.activeInHierarchy,
            "Nonlethal arrow did not damage a living enemy correctly.");
        Require(health.GetComponent<Rigidbody2D>().linearVelocity.x > 0, "Living enemy did not receive arrow knockback.");
        Require(manager.GetCurrentAmount(quest, quest.objectives[0]) == 0 && defeats == 0, "Nonlethal hit counted as a defeat.");
        UnityEngine.Object.Destroy(arrow.gameObject);
        wait = Wait(.5f); while (wait.MoveNext()) yield return null;
        Require(health.GetComponent<Rigidbody2D>().linearVelocity == Vector2.zero, "Living enemy did not finish knockback.");
        report.AppendLine("PASS: real arrow collision damages and knocks back a living enemy; stun finishes normally without quest progress.");

        string member = targets[0].uniqueMemberId;
        string group = targets[0].enemyGroupId;
        Position(targets[0], new(80, 80));
        Fire(targets[0], health.currentHealth);
        while (!manager.IsEnemyMemberDefeated(quest, group, member)) yield return null;
        yield return null;
        Require(manager.GetCurrentAmount(quest, quest.objectives[0]) == 1 && defeats == 1,
            "Lethal arrow did not record exactly one quest defeat/EXP event.");
        Require(errors.Count == 0, "Lethal arrow produced errors: " + string.Join("\n", errors));
        report.AppendLine("PASS: lethal arrow hides/removes quest Goblin, counts one kill and emits one defeat event without starting an inactive coroutine.");

        // Melee uses the same damage-then-knockback sequence as arrows.
        Position(targets[1], new(80, 83));
        var attacker = new GameObject("Knockback Regression Attacker");
        attacker.transform.position = targets[1].transform.position + Vector3.left * 2;
        var combat = attacker.AddComponent<Player_Combat>();
        var attackPoint = new GameObject("Melee Attack Point").transform;
        attackPoint.SetParent(attacker.transform);
        attackPoint.position = targets[1].GetComponent<Collider2D>().bounds.center;
        combat.attackPoint = attackPoint;
        combat.enemyLayers = 1 << targets[1].gameObject.layer;
        StatsManager.Instance.weaponRange = .5f;
        StatsManager.Instance.damage = targets[1].GetComponent<Enemy_Health>().currentHealth + 1;
        Require(Physics2D.OverlapCircleAll(attackPoint.position, StatsManager.Instance.weaponRange, combat.enemyLayers)
            .Any(c => c.GetComponent<Enemy_Health>() == targets[1].GetComponent<Enemy_Health>()), "Melee attack point did not overlap its target.");
        combat.DealDamage();
        yield return null;
        Require(manager.GetCurrentAmount(quest, quest.objectives[0]) == 2 && defeats == 2, "Lethal melee did not record exactly one additional kill.");
        Require(errors.Count == 0, "Lethal melee produced errors: " + string.Join("\n", errors));
        report.AppendLine("PASS: real melee damage also handles a quest enemy becoming inactive during the hit.");

        // Ordinary enemies are destroyed at end of frame, so their death flag
        // must also prevent a new knockback before Destroy takes effect.
        var ordinary = targets[2].GetComponent<Enemy_Health>();
        UnityEngine.Object.Destroy(targets[2]);
        yield return null;
        Position(ordinary, new(80, 86));
        var finalArrow = Fire(ordinary, ordinary.currentHealth);
        double hitBy = EditorApplication.timeSinceStartup + 5;
        while (ordinary != null && !ordinary.IsDefeated)
        {
            Require(EditorApplication.timeSinceStartup < hitBy,
                "Ordinary arrow missed its collider: target=" + ordinary.GetComponent<Collider2D>().bounds +
                ", arrow=" + (finalArrow != null ? finalArrow.transform.position.ToString() : "expired"));
            yield return null;
        }
        yield return null;
        Require(defeats == 3 && manager.GetCurrentAmount(quest, quest.objectives[0]) == 2, "Ordinary death altered quest progress or emitted duplicate defeat events.");
        Require(errors.Count == 0, "Combat produced errors: " + string.Join("\n", errors));
        report.AppendLine("PASS: lethal arrow against ordinary enemy emits one defeat event, leaves quest progress unchanged and logs no errors.");
    }

    private static void Position(Component target, Vector2 position)
    {
        var body = target.GetComponent<Rigidbody2D>();
        body.simulated = true; body.gravityScale = 0; body.linearVelocity = Vector2.zero; body.position = position;
        target.transform.position = position;
        Physics2D.SyncTransforms();
    }

    private static Arrow Fire(Component target, int damage)
    {
        var bounds = target.GetComponent<Collider2D>().bounds;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Arrow.prefab");
        var arrow = UnityEngine.Object.Instantiate(prefab, new Vector3(bounds.min.x - 1.25f, bounds.center.y, 0), Quaternion.identity).GetComponent<Arrow>();
        arrow.damage = damage; arrow.speed = 12; arrow.direction = Vector2.right; arrow.lifeSpawn = 3;
        arrow.knockbackForce = 3; arrow.knockbackTime = .2f; arrow.stunTime = .1f;
        arrow.enemyLayer = 1 << target.gameObject.layer; arrow.obstacleLayer = 0; arrow.rb.gravityScale = 0;
        return arrow;
    }

    private static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static void Finish(bool pass)
    {
        EditorApplication.update -= Tick; Application.logMessageReceived -= Log;
        Enemy_Health.OnMonsterDefeated -= Defeated;
        report.AppendLine((pass ? "PASS" : "FAIL") + ": arrow/melee knockback regression.");
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/arrow-knockback-test.txt", report + "\n" + string.Join("\n", errors));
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

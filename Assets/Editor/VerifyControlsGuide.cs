using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class VerifyControlsGuide
{
    private const string Key = "VerifyControlsGuide.Running";
    private static IEnumerator steps;
    private static StringBuilder report;
    private static readonly List<string> errors = new();
    private static int lastFrame;
    private static double deadline;

    static VerifyControlsGuide()
    {
        EditorApplication.playModeStateChanged += PlayState;
        if (SessionState.GetBool(Key, false)) Attach();
    }

    [MenuItem("Tools/UI/Verify Controls Guide")]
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
        deadline = EditorApplication.timeSinceStartup + 90;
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
            Require(EditorApplication.timeSinceStartup < deadline, "Controls guide test timed out.");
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
        var guide = ControlsGuideUI.Instance;
        Require(guide != null, "GameManager did not spawn the controls guide.");
        var movement = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();
        movement.enabled = false;
        var body = movement.GetComponent<Rigidbody2D>();
        foreach (string scene in new[] { "SampleScene", "SampleScene2", "SampleScene3", "SampleScene4", "SampleScene5" })
        {
            if (SceneManager.GetActiveScene().name != scene)
            {
                body.position = new(90, 90); body.transform.position = body.position;
                SceneManager.LoadScene(scene);
                wait = Wait(.8f); while (wait.MoveNext()) yield return null;
            }
            Require(ControlsGuideUI.Instance == guide && UnityEngine.Object.FindObjectsByType<ControlsGuideUI>(FindObjectsSortMode.None).Length == 1,
                "Guide duplicated or disappeared in " + scene);
            var help = guide.transform.Find("HUD/HelpButton").GetComponent<Button>();
            var close = guide.transform.Find("GuideOverlay/Card/CloseButton").GetComponent<Button>();
            Require(!guide.IsOpen && help.interactable, "Guide must start closed and accessible from HUD.");
            Time.timeScale = .8f; body.linearVelocity = Vector2.right;
            Click(help);
            Require(guide.IsOpen && GameplayModal.Owns(guide) && Time.timeScale == 0 && GameplayModal.IsBlockingInventory,
                "Guide did not pause and lock gameplay.");
            Require(body.linearVelocity == Vector2.zero, "Player kept moving when help opened.");
            int damage = StatsManager.Instance.damage;
            movement.GetComponent<Player_Combat>().DealDamage();
            Require(StatsManager.Instance.damage == damage, "Player could attack through the guide.");
            Require(!GameManager.Instance.Dialogue.CanStartDialogue(), "Dialogue could overlap the guide.");
            Canvas.ForceUpdateCanvases();
            foreach (var text in guide.GetComponentsInChildren<TMP_Text>(true))
            {
                text.ForceMeshUpdate(true, true);
                Require(!text.isTextOverflowing, "Guide text overflows: " + text.name);
            }
            if (scene == "SampleScene") SavePreview(guide);
            Click(close);
            Require(!guide.IsOpen && !GameplayModal.IsOpen && Mathf.Approximately(Time.timeScale, .8f), "Close button did not restore gameplay.");
            yield return null;
            guide.Toggle();
            Require(guide.IsOpen, "Help hotkey action did not reopen the guide.");
            GameplayModal.CloseCurrent();
            Require(!guide.IsOpen && Mathf.Approximately(Time.timeScale, .8f), "L/Esc modal close did not restore pause state.");
            Time.timeScale = 1;
            yield return null;
            report.AppendLine("PASS: " + scene + " has one readable HUD guide; mouse open/close, hotkey toggle, pause and combat/dialogue blocking work.");
        }
        guide.Open();
        SceneManager.LoadScene("SampleScene");
        wait = Wait(.8f); while (wait.MoveNext()) yield return null;
        Require(!guide.IsOpen && !GameplayModal.IsOpen && Time.timeScale == 1, "Changing scene with help open kept gameplay paused.");
        Require(errors.Count == 0, "Guide errors: " + string.Join("\n", errors));
        report.AppendLine("PASS: scene changes close help safely; no console errors/exceptions.");
    }

    private static void Click(Button button)
    {
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)button.transform;
        var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        Require(point.x >= 0 && point.x <= Screen.width && point.y >= 0 && point.y <= Screen.height, "Guide button is off-screen: " + button.name);
        var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = point };
        var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(click, hits);
        Require(hits.Count > 0 && (hits[0].gameObject == button.gameObject || hits[0].gameObject.transform.IsChildOf(button.transform)),
            "Guide button is blocked: " + button.name);
        ExecuteEvents.Execute(button.gameObject, click, ExecuteEvents.pointerClickHandler);
    }

    private static void SavePreview(ControlsGuideUI guide)
    {
        var canvas = guide.GetComponent<Canvas>();
        var cameraObject = new GameObject("Guide Preview Camera", typeof(Camera));
        var camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true; camera.orthographicSize = 540; camera.cullingMask = 1 << LayerMask.NameToLayer("UI");
        camera.transform.position = new(0, 0, -10); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new(.12f, .18f, .22f);
        var target = new RenderTexture(1920, 1080, 24); target.Create(); camera.targetTexture = target;
        var previous = RenderTexture.active;
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
        Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
        var picture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); picture.Apply();
        Directory.CreateDirectory("Logs"); File.WriteAllBytes("Logs/controls-guide-preview.png", picture.EncodeToPNG());
        RenderTexture.active = previous; camera.targetTexture = null;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
        target.Release(); UnityEngine.Object.Destroy(target); UnityEngine.Object.Destroy(picture); UnityEngine.Object.Destroy(cameraObject);
        Canvas.ForceUpdateCanvases();
    }

    private static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static void Finish(bool pass)
    {
        GameplayModal.CloseCurrent(); EditorApplication.update -= Tick; Application.logMessageReceived -= Log;
        report.AppendLine((pass ? "PASS" : "FAIL") + ": controls guide regression.");
        Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/controls-guide-test.txt", report + "\n" + string.Join("\n", errors));
        SessionState.SetBool(Key, false); SessionState.SetInt(Key + ".exit", pass ? 0 : 1); EditorApplication.isPlaying = false;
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

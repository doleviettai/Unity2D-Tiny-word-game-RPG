using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Nhiệm vụ map 5 "Dẹp loạn đầm lầy": hạ Swamp Boss - Goblin Chief, báo tin cho trinh sát,
// rồi về QuestBoard ở SampleScene nhận 200 vàng + 1 giáp. Xem docs/quest-ideas/sample-scene-5.md.
public static class BuildSwampUprisingQuest
{
    public const string Folder = "Assets/World/GoblinSwamp/Quest";
    public const string QuestPath = Folder + "/SwampUprising.asset";
    public const string ScoutActorPath = Folder + "/Scout.asset";
    public const string BossName = "Swamp Boss - Goblin Chief";
    public const string ScoutName = "Swamp Scout - Quest NPC";
    public const string EnemyGroup = "SwampGoblinChief";
    // Khoảng đất cạnh đường vào phía bắc, xa tầm phát hiện của mọi Goblin (gần nhất ở (-7, 8)).
    public static readonly Vector2 ScoutPosition = new(10.5f, 17f);

    [MenuItem("Tools/Quests/Build Swamp Uprising (SampleScene5)")]
    public static void Build()
    {
        try
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var hub = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            ConfigureHub();
            EditorSceneManager.MarkSceneDirty(hub);
            EditorSceneManager.SaveScene(hub);

            var swamp = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene5.unity");
            ConfigureSwampScene();
            EditorSceneManager.MarkSceneDirty(swamp);
            EditorSceneManager.SaveScene(swamp);

            AssetDatabase.SaveAssets();
            Debug.Log("SWAMP_UPRISING_BUILD PASS: hub board, goblin chief target and scout dialogues saved.");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else throw;
        }
    }

    private static T Asset<T>(string name) where T : ScriptableObject
    {
        string path = Folder + "/" + name + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static QuestSO EnsureAssets()
    {
        if (!AssetDatabase.IsValidFolder("Assets/World/GoblinSwamp"))
            AssetDatabase.CreateFolder("Assets/World", "GoblinSwamp");
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/World/GoblinSwamp", "Quest");

        var actor = Asset<ActorSO>("Scout");
        actor.actorName = "Trinh sát";
        actor.portrait = ScoutFrames()[0];

        var quest = Asset<QuestSO>("SwampUprising");
        quest.questName = "Dẹp loạn đầm lầy";
        quest.questDescription = "Thủ lĩnh Goblin đang tập hợp tay sai trước hang trong đầm lầy. Hãy đánh bại hắn, báo tin cho trinh sát rồi về bảng nhiệm vụ nhận thưởng.";
        quest.questLevel = 2;
        quest.boardOnly = true;
        quest.turnInScene = "SampleScene";
        quest.confirmationHint = "Quay lại gặp trinh sát gần lối vào phía bắc đầm lầy và đọc hết lời xác nhận.";
        quest.objectives = new List<QuestObjective>
        {
            new() { description = "Đánh bại thủ lĩnh Goblin", targetEnemyId = EnemyGroup, requiredAmount = 1 },
            new() { description = "Báo tin cho trinh sát", requiredAmount = 1, requiresQuestConfirmation = true }
        };

        var data = new SerializedObject(quest);
        var objectives = data.FindProperty("objectives");
        objectives.GetArrayElementAtIndex(0).FindPropertyRelative("target").objectReferenceValue = null;
        objectives.GetArrayElementAtIndex(1).FindPropertyRelative("target").objectReferenceValue = actor;
        data.ApplyModifiedPropertiesWithoutUndo();

        quest.rewards = new List<QuestReward>
        {
            new() { itemSO = Item("Gold"), quantity = 200 },
            new() { itemSO = Item("Armour"), quantity = 1 }
        };
        return quest;
    }

    private static ItemSO Item(string name)
    {
        var item = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/" + name + ".asset");
        if (item == null) throw new InvalidOperationException("Missing item " + name);
        return item;
    }

    private static void ConfigureHub()
    {
        var quest = EnsureAssets();
        var board = UnityEngine.Object.FindFirstObjectByType<QuestBoard>();
        if (board == null) throw new InvalidOperationException("Hub QuestBoard is missing.");
        var data = new SerializedObject(board);
        var quests = data.FindProperty("additionalQuests");
        bool found = false;
        for (int i = 0; i < quests.arraySize; i++)
            if (quests.GetArrayElementAtIndex(i).objectReferenceValue == quest) found = true;
        if (!found)
        {
            quests.arraySize++;
            quests.GetArrayElementAtIndex(quests.arraySize - 1).objectReferenceValue = quest;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    // Also called by BuildGoblinSwamp so rebuilding SampleScene5 retains the quest setup.
    public static void ConfigureSwampScene()
    {
        if (SceneManager.GetActiveScene().name != "SampleScene5")
            throw new InvalidOperationException("Expected SampleScene5.");

        var quest = EnsureAssets();
        var actor = AssetDatabase.LoadAssetAtPath<ActorSO>(ScoutActorPath);

        foreach (var board in UnityEngine.Object.FindObjectsByType<QuestBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            board.enabled = false;
            EditorUtility.SetDirty(board);
        }

        ConfigureBoss(quest);
        var talk = BuildScout(actor);

        DialogueSO Dialogue(string name, params string[] lines)
        {
            var dialogue = Asset<DialogueSO>(name);
            dialogue.lines = lines.Select(text => new DialogueLine { speaker = actor, text = text }).ToArray();
            dialogue.options = Array.Empty<DialogueOption>();
            dialogue.requiredNPCs = Array.Empty<ActorSO>();
            dialogue.requiredLocations = Array.Empty<LocationSO>();
            dialogue.requiredItems = Array.Empty<ItemSO>();
            dialogue.requiredCompletedQuests = Array.Empty<QuestSO>();
            dialogue.offerQuestOnEnd = null;
            dialogue.turnInQuestOnEnd = null;
            dialogue.requiredAcceptedQuest = null;
            dialogue.requiredPrimaryObjectivesQuest = null;
            dialogue.requiredConfirmedQuest = null;
            dialogue.requiredRewardedQuest = null;
            dialogue.confirmQuestOnEnd = null;
            dialogue.removeAfterPlay = false;
            dialogue.removeTheseOnPlay = new List<DialogueSO>();
            return dialogue;
        }

        var greeting = Dialogue(
            "ScoutGreeting",
            "Tôi đã báo vị trí thủ lĩnh lên làng. Hãy nhận nhiệm vụ ở bảng trước khi tiến vào trại.");

        var directions = Dialogue(
            "ScoutDirections",
            "Theo đường đất tới trại phía đông nam. Tên Goblin to lớn trước hang chính là thủ lĩnh. Hạ hắn là được.");
        directions.requiredAcceptedQuest = quest;

        var confirmation = Dialogue(
            "ScoutConfirmation",
            "Bạn đã hạ được thủ lĩnh rồi sao? Tốt quá! Tôi sẽ báo làng chuẩn bị lại đường tiếp tế.",
            "Cảm ơn bạn, hãy về bảng nhiệm vụ nhận phần thưởng.");
        confirmation.requiredPrimaryObjectivesQuest = quest;
        confirmation.confirmQuestOnEnd = quest;

        var confirmed = Dialogue(
            "ScoutConfirmed",
            "Tin thắng trận đã được xác nhận. Phần thưởng đang chờ bạn ở bảng nhiệm vụ trong làng.");
        confirmed.requiredConfirmedQuest = quest;

        var rewarded = Dialogue(
            "ScoutRewarded",
            "Làng đã nhận được tin rồi. Cảm ơn bạn đã giúp mọi người yên tâm hơn.");
        rewarded.requiredRewardedQuest = quest;

        talk.conversations = new List<DialogueSO> { greeting, directions, confirmation, confirmed, rewarded };
        talk.currentConversation = null;
        EditorUtility.SetDirty(talk);
    }

    private static void ConfigureBoss(QuestSO quest)
    {
        var enemies = UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        // Chỉ boss được tính; Goblin thường vẫn hoạt động nhưng không làm tăng tiến độ.
        foreach (var enemy in enemies)
        {
            if (enemy.name == BossName) continue;
            var stale = enemy.GetComponent<QuestEnemyTarget>();
            if (stale != null) UnityEngine.Object.DestroyImmediate(stale, true);
        }

        var bosses = enemies.Where(e => e.name == BossName).ToArray();
        if (bosses.Length != 1)
            throw new InvalidOperationException("Expected exactly 1 " + BossName + ", found " + bosses.Length);

        var boss = bosses[0];
        var target = boss.GetComponent<QuestEnemyTarget>() ?? boss.gameObject.AddComponent<QuestEnemyTarget>();
        target.quest = quest;
        target.enemyGroupId = EnemyGroup;
        target.uniqueMemberId = EnemyGroup + "_1";
        EditorUtility.SetDirty(target);
        EditorUtility.SetDirty(boss.gameObject);
    }

    private static NPC_Talk BuildScout(ActorSO actor)
    {
        // Dựng lại từ đầu mỗi lần để công cụ chạy lặp không tạo bản trùng.
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t != null && t.name == ScoutName && t.parent == null) UnityEngine.Object.DestroyImmediate(t.gameObject);

        var frames = ScoutFrames();
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/GoblinSwamp/SwampLitSprites.mat");

        var root = new GameObject(ScoutName, typeof(SpriteRenderer));
        root.layer = 14;
        root.transform.position = ScoutPosition;
        root.transform.localScale = Vector3.one * .95f;

        var sr = root.GetComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        if (material != null) sr.sharedMaterial = material;
        sr.color = new(.86f, .92f, .78f, 1);
        sr.sortingLayerName = "Default";
        sr.sortingOrder = 1000 - Mathf.RoundToInt((ScoutPosition.y - .2f) * 16);
        if (material != null)
        {
            var look = root.AddComponent<SwampPresentation>();
            look.target = sr;
            look.swampMaterial = material;
            look.feetOffset = -.2f;
        }

        root.AddComponent<Animator>().runtimeAnimatorController = ScoutController(frames);
        root.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        var trigger = root.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 1.5f;
        var body = root.AddComponent<CapsuleCollider2D>();
        body.size = new(.5f, .7f);
        body.offset = new(0, .35f);

        var npc = root.AddComponent<NPC>();
        npc.currentState = NPC.NPCState.Idle;
        var talk = root.AddComponent<NPC_Talk>();
        npc.talk = talk;
        talk.actor = actor;

        var template = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/NPC.prefab").transform.Find("Interacticon");
        var icon = UnityEngine.Object.Instantiate(template.gameObject, root.transform);
        icon.name = "Interacticon";
        icon.transform.localPosition = new(0, 1.3f, 0);
        icon.transform.localScale = Vector3.one * 1.5f;
        icon.SetActive(true);
        var iconRenderer = icon.GetComponent<SpriteRenderer>();
        iconRenderer.enabled = true;
        iconRenderer.sortingLayerName = "Default";
        iconRenderer.sortingOrder = 2000;
        talk.interactAnim = icon.GetComponent<Animator>();

        EditorUtility.SetDirty(root);
        return talk;
    }

    // Archer xanh làm trinh sát. Hàng trên cùng của sheet 1536x1344 (ô 192px) là 6 khung đứng yên.
    private static Sprite[] ScoutFrames()
    {
        const string texturePath = "Assets/Sprites/Factions/Knights/Troops/Archer/Blue/Archer_Blue.png";
        var frames = new Sprite[6];
        Texture2D texture = null, readable = null;
        for (int i = 0; i < frames.Length; i++)
        {
            string path = Folder + "/ScoutIdle" + i + ".asset";
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (frames[i] != null) continue;

            if (texture == null)
            {
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (texture == null) throw new InvalidOperationException("Missing texture " + texturePath);
                readable = new Texture2D(2, 2);
                readable.LoadImage(File.ReadAllBytes(texturePath));
            }

            int x0 = i * 192, y0 = readable.height - 192;
            int left = x0 + 192, right = x0, bottom = y0 + 192, top = y0;
            for (int y = y0; y < y0 + 192; y++)
                for (int x = x0; x < x0 + 192; x++)
                    if (readable.GetPixel(x, y).a > .05f)
                    {
                        left = Math.Min(left, x);
                        right = Math.Max(right, x);
                        bottom = Math.Min(bottom, y);
                        top = Math.Max(top, y);
                    }
            if (right < left) { left = x0; right = x0 + 191; bottom = y0; top = y0 + 191; }
            var sprite = Sprite.Create(texture, new Rect(left, bottom, right - left + 1, top - bottom + 1), new(.5f, 0), 64);
            sprite.name = "Scout Idle " + i;
            AssetDatabase.CreateAsset(sprite, path);
            frames[i] = sprite;
        }
        if (readable != null) UnityEngine.Object.DestroyImmediate(readable);
        return frames;
    }

    private static RuntimeAnimatorController ScoutController(Sprite[] frames)
    {
        string controllerPath = Folder + "/ScoutController.controller";
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (existing != null) return existing;

        var clip = new AnimationClip { frameRate = 8 };
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AnimationUtility.SetObjectReferenceCurve(clip,
            new EditorCurveBinding { path = "", type = typeof(SpriteRenderer), propertyName = "m_Sprite" },
            frames.Select((s, i) => new ObjectReferenceKeyframe { time = i / 8f, value = s }).ToArray());
        AssetDatabase.CreateAsset(clip, Folder + "/ScoutIdle.anim");

        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.layers[0].stateMachine.AddState("Idle").motion = clip;
        return controller;
    }
}

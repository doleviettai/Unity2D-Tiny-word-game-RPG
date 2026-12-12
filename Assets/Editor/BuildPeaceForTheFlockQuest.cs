using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildPeaceForTheFlockQuest
{
    public const string Folder = "Assets/World/SunnyFarm/Quest";
    public const string QuestPath = Folder + "/PeaceForTheFlock.asset";
    public const string FarmerActorPath = Folder + "/Farmer.asset";
    public const string EnemyGroup = "SheepThiefGoblin";
    public static readonly Vector2 FarmerPosition = new(9, 13);

    [MenuItem("Tools/Quests/Build Peace For The Flock (SampleScene4)")]
    public static void Build()
    {
        try
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var hub = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            ConfigureHub();
            EditorSceneManager.MarkSceneDirty(hub);
            EditorSceneManager.SaveScene(hub);

            var farm = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene4.unity");
            ConfigureFarmScene();
            EditorSceneManager.MarkSceneDirty(farm);
            EditorSceneManager.SaveScene(farm);

            AssetDatabase.SaveAssets();
            Debug.Log("PEACE_FOR_THE_FLOCK_BUILD PASS: hub board, 3 sheep thief goblins and farmer dialogues saved.");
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
        if (!AssetDatabase.IsValidFolder("Assets/World/SunnyFarm"))
            AssetDatabase.CreateFolder("Assets/World", "SunnyFarm");
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/World/SunnyFarm", "Quest");

        var actor = Asset<ActorSO>("Farmer");
        actor.actorName = "Bác nông dân";
        actor.portrait = FarmerSprite();

        var quest = Asset<QuestSO>("PeaceForTheFlock");
        quest.questName = "Bình yên cho đàn cừu";
        quest.questDescription = "Ba Goblin đang đe dọa đàn cừu ở nông trại phía đông. Hãy tiêu diệt chúng, báo tin cho bác nông dân rồi về bảng nhiệm vụ nhận thưởng.";
        quest.questLevel = 1;
        quest.boardOnly = true;
        quest.turnInScene = "SampleScene";
        quest.confirmationHint = "Quay lại gặp bác nông dân cạnh nhà lớn ở nông trại và đọc hết lời cảm ơn để xác nhận.";
        quest.objectives = new List<QuestObjective>
        {
            new() { description = "Tiêu diệt Goblin trộm cừu", targetEnemyId = EnemyGroup, requiredAmount = 3 },
            new() { description = "Báo tin cho bác nông dân", requiredAmount = 1, requiresQuestConfirmation = true }
        };

        var data = new SerializedObject(quest);
        var objectives = data.FindProperty("objectives");
        objectives.GetArrayElementAtIndex(0).FindPropertyRelative("target").objectReferenceValue = null;
        objectives.GetArrayElementAtIndex(1).FindPropertyRelative("target").objectReferenceValue = actor;
        data.ApplyModifiedPropertiesWithoutUndo();

        quest.rewards = new List<QuestReward>
        {
            new() { itemSO = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Gold.asset"), quantity = 120 },
            new() { itemSO = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Pumpkin.asset"), quantity = 3 }
        };
        return quest;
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

    // Also called by BuildSunnyFarm so rebuilding SampleScene4 retains the quest setup.
    public static void ConfigureFarmScene()
    {
        if (SceneManager.GetActiveScene().name != "SampleScene4")
            throw new InvalidOperationException("Expected SampleScene4.");

        var quest = EnsureAssets();
        var actor = AssetDatabase.LoadAssetAtPath<ActorSO>(FarmerActorPath);

        foreach (var board in UnityEngine.Object.FindObjectsByType<QuestBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            board.enabled = false;
            EditorUtility.SetDirty(board);
        }

        RemoveLegacyHarvestSubAssets();

        var farmerObj = GameObject.Find("Farmer - Quest Giver");
        if (farmerObj == null) throw new InvalidOperationException("Farmer - Quest Giver is missing in SampleScene4.");
        var talk = farmerObj.GetComponent<NPC_Talk>();
        if (talk == null) throw new InvalidOperationException("Farmer NPC_Talk is missing.");
        talk.actor = actor;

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
            "FarmerGreeting",
            "Ba con Goblin cứ lảng vảng ngoài đồng cỏ. Bác đã nhờ giúp trên bảng nhiệm vụ ở làng, cháu xem giúp bác nhé.");

        var directions = Dialogue(
            "FarmerDirections",
            "Chúng ở ngoài rào phía đông, gần trại nhỏ phía đông nam. Cháu cẩn thận nhé!");
        directions.requiredAcceptedQuest = quest;

        var confirmation = Dialogue(
            "FarmerConfirmation",
            "Cháu đuổi hết bọn Goblin rồi à? Tốt quá, đàn cừu an toàn rồi!",
            "Cảm ơn cháu. Bác đã gửi tiền và bí ngô ở bảng nhiệm vụ, cháu về nhận nhé.");
        confirmation.requiredPrimaryObjectivesQuest = quest;
        confirmation.confirmQuestOnEnd = quest;

        var confirmed = Dialogue(
            "FarmerConfirmed",
            "Đàn cừu lại yên tâm gặm cỏ rồi. Cháu nhớ về bảng nhiệm vụ nhận phần thưởng nhé.");
        confirmed.requiredConfirmedQuest = quest;

        var rewarded = Dialogue(
            "FarmerRewarded",
            "Nhờ cháu mà nông trại lại yên bình. Khi rảnh cứ ghé thăm đàn cừu nhé!");
        rewarded.requiredRewardedQuest = quest;

        talk.conversations = new List<DialogueSO> { greeting, directions, confirmation, confirmed, rewarded };
        talk.currentConversation = null;
        EditorUtility.SetDirty(talk);

        var allEnemies = UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var enemy in allEnemies)
        {
            if (!enemy.name.StartsWith("Sheep Thief Goblin", StringComparison.Ordinal))
            {
                var stale = enemy.GetComponent<QuestEnemyTarget>();
                if (stale != null) UnityEngine.Object.DestroyImmediate(stale);
                if (enemy.gameObject.activeSelf)
                {
                    enemy.gameObject.SetActive(false);
                    EditorUtility.SetDirty(enemy.gameObject);
                }
            }
        }

        var sheepThieves = allEnemies
            .Where(e => e.name.StartsWith("Sheep Thief Goblin", StringComparison.Ordinal))
            .OrderBy(e => e.name, StringComparer.Ordinal)
            .ToArray();
        if (sheepThieves.Length != 3)
            throw new InvalidOperationException("Expected exactly 3 Sheep Thief Goblin enemies, found " + sheepThieves.Length);

        Vector2[] perimeterPositions = { new(21f, -2.5f), new(29.5f, .5f), new(29.5f, 4f) };
        for (int i = 0; i < sheepThieves.Length; i++)
        {
            sheepThieves[i].gameObject.SetActive(true);
            sheepThieves[i].transform.position = perimeterPositions[i];
            sheepThieves[i].playerDetectRange = 3f;
            sheepThieves[i].speed = 1.3f;
            var sr = sheepThieves[i].GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.enabled = true;
                sr.sortingOrder = 1000 - Mathf.RoundToInt((perimeterPositions[i].y - .4f) * 16);
                EditorUtility.SetDirty(sr);
            }
            EditorUtility.SetDirty(sheepThieves[i].transform);
            EditorUtility.SetDirty(sheepThieves[i]);

            var target = sheepThieves[i].GetComponent<QuestEnemyTarget>() ?? sheepThieves[i].gameObject.AddComponent<QuestEnemyTarget>();
            target.quest = quest;
            target.enemyGroupId = EnemyGroup;
            target.uniqueMemberId = EnemyGroup + "_" + (i + 1);
            EditorUtility.SetDirty(target);
            EditorUtility.SetDirty(sheepThieves[i].gameObject);
        }
    }

    private static void RemoveLegacyHarvestSubAssets()
    {
        const string libraryPath = "Assets/World/SunnyFarm/FarmTileLibrary.asset";
        var subAssets = AssetDatabase.LoadAllAssetsAtPath(libraryPath);
        if (subAssets == null || subAssets.Length == 0) return;

        string[] legacyNames =
        {
            "Farm Pumpkin Harvest",
            "Farmer Harvest Offer",
            "Farmer Harvest Turn In",
            "Farmer Small Talk",
            "Farmer Actor"
        };

        bool removed = false;
        foreach (var sub in subAssets)
        {
            if (sub != null && legacyNames.Contains(sub.name))
            {
                UnityEngine.Object.DestroyImmediate(sub, true);
                removed = true;
            }
        }

        if (removed)
        {
            var main = AssetDatabase.LoadMainAssetAtPath(libraryPath);
            if (main != null) EditorUtility.SetDirty(main);
        }
    }

    private static Sprite FarmerSprite()
    {
        string path = Folder + "/FarmerIdle0.asset";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null) return sprite;

        const string texturePath = "Assets/Sprites/Factions/Knights/Troops/Pawn/Yellow/Pawn_Yellow.png";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        var readable = new Texture2D(2, 2);
        readable.LoadImage(File.ReadAllBytes(texturePath));
        int left = 192, right = 0, bottom = 1152, top = 960;
        for (int y = 960; y < 1152; y++)
            for (int x = 0; x < 192; x++)
                if (readable.GetPixel(x, y).a > .05f)
                {
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    bottom = Math.Min(bottom, y);
                    top = Math.Max(top, y);
                }
        UnityEngine.Object.DestroyImmediate(readable);
        sprite = Sprite.Create(texture, new Rect(left, bottom, right - left + 1, top - bottom + 1), new(.5f, 0), 64);
        sprite.name = "Farmer Idle 0";
        AssetDatabase.CreateAsset(sprite, path);
        return sprite;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ForestMedicineSetup
{
    public const string Folder = "Assets/World/ForestMedicine";
    public const string QuestPath = Folder + "/ForestMedicineQuest.asset";
    static ForestMedicineSetup() { EditorApplication.update += Poll; }
    private static void Poll()
    {
        const string request = "Temp/ForestMedicine.request";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(request)) return;
        string action = File.ReadAllText(request).Trim();
        File.Delete(request);
        if (action == "build") Build();
        if (action == "verify") VerifyForestMedicine.Run();
    }

    [MenuItem("Tools/Quests/Build Forest Medicine Quest")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play mode before building the quest."); return; }
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
        {
            Debug.LogWarning("Save scene edits before building the quest. No changes were made.");
            File.WriteAllText("Temp/ForestMedicine.result", "BLOCKED: unsaved scene edits");
            return;
        }
        string previous = SceneManager.GetActiveScene().path;
        try
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var mushroom = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Mushroom.asset");
            var gold = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Gold.asset");
            var steak = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Steak.asset");
            var actor = LoadOrCreate<ActorSO>(Folder + "/Herbalist.asset");
            actor.actorName = "Người hái thuốc";
            var npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/NPC.prefab");
            actor.portrait = npcPrefab.GetComponentsInChildren<SpriteRenderer>(true).First(s => s.name != "Interacticon").sprite;
            EditorUtility.SetDirty(actor);
            var quest = LoadOrCreate<QuestSO>(QuestPath);
            quest.questName = "Nấm thuốc cho dân làng";
            quest.questDescription = "Hãy thu thập 3 cây nấm trong rừng và nhờ người hái thuốc kiểm tra. Sau đó mang nấm về bảng nhiệm vụ để nhận thưởng.";
            quest.questLevel = 1;
            quest.turnInScene = "SampleScene";
            quest.objectives = new List<QuestObjective> {
                new() { description = "Thu thập nấm", requiredAmount = 3 },
                new() { description = "Nhờ người hái thuốc xác nhận", requiredAmount = 1, requiresQuestConfirmation = true }
            };
            quest.rewards = new List<QuestReward> {
                new() { itemSO = gold, quantity = 100 }, new() { itemSO = steak, quantity = 2 }
            };
            var serializedQuest = new SerializedObject(quest);
            serializedQuest.FindProperty("objectives").GetArrayElementAtIndex(0).FindPropertyRelative("target").objectReferenceValue = mushroom;
            serializedQuest.FindProperty("objectives").GetArrayElementAtIndex(1).FindPropertyRelative("target").objectReferenceValue = actor;
            serializedQuest.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(quest);

            string[] texts = {
                "Tôi đã nhận được số nấm gửi từ bảng nhiệm vụ. Cảm ơn bạn đã giúp dân làng!",
                "Tôi cần nấm để làm thuốc. Yêu cầu đã được đăng ở bảng nhiệm vụ trong làng rồi.",
                "Bạn đã tìm đúng loại nấm. Hãy bổ sung cho đủ ba cây trước khi mang về bảng nhé.",
                "Hãy mang ba cây nấm về bảng nhiệm vụ để nhận thưởng nhé.",
                "Đúng loại nấm tôi cần rồi! Cảm ơn bạn, dân làng sẽ có thuốc sớm thôi. Giữ đủ ba cây và mang về bảng nhiệm vụ để nhận thưởng nhé.",
                "Hãy tìm ở các nhánh rừng và trên đồi giữa map. Mang đủ ba cây về cho tôi kiểm tra nhé."
            };
            var dialogues = new List<DialogueSO>();
            for (int i = 0; i < texts.Length; i++)
            {
                var dialogue = LoadOrCreate<DialogueSO>(Folder + "/Herbalist-" + i + ".asset");
                dialogue.lines = new[] { new DialogueLine { speaker = actor, text = texts[i] } };
                dialogue.options = Array.Empty<DialogueOption>();
                dialogue.questCondition = new QuestDialogueCondition { quest = quest, actor = actor, state = (QuestDialogueState)i };
                dialogue.confirmQuestOnEnd = i == 4 ? quest : null;
                dialogue.offerQuestOnEnd = null;
                dialogue.turnInQuestOnEnd = null;
                dialogue.removeAfterPlay = false;
                dialogues.Add(dialogue);
                EditorUtility.SetDirty(dialogue);
            }
            var hub = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            var board = UnityEngine.Object.FindObjectsByType<QuestBoard>(FindObjectsSortMode.None).Single();
            var boardData = new SerializedObject(board);
            var additional = boardData.FindProperty("additionalQuests");
            bool exists = false;
            for (int i = 0; i < additional.arraySize; i++)
                exists |= additional.GetArrayElementAtIndex(i).objectReferenceValue == quest;
            if (!exists)
            {
                additional.arraySize++;
                additional.GetArrayElementAtIndex(additional.arraySize - 1).objectReferenceValue = quest;
            }
            boardData.ApplyModifiedPropertiesWithoutUndo();
            ConfigureUI();
            PreserveDialogue();
            EditorSceneManager.MarkSceneDirty(hub);
            EditorSceneManager.SaveScene(hub);

            var forest = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene3.unity");
            var old = GameObject.Find("ForestMedicine");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var root = new GameObject("ForestMedicine");
            var npc = (GameObject)PrefabUtility.InstantiatePrefab(npcPrefab);
            npc.name = "Herbalist - Người hái thuốc";
            npc.transform.SetParent(root.transform);
            npc.transform.position = new Vector3(9, -3.5f, 0);
            npc.transform.localScale = Vector3.one * .8f;
            npc.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var npcVisual = npc.GetComponentsInChildren<SpriteRenderer>(true).First(s => s.name != "Interacticon");
            npcVisual.transform.localPosition = new Vector3(0, .6f, 0);
            var iconTransform = npc.transform.Find("Interacticon");
            if (iconTransform != null) iconTransform.localPosition = new Vector3(0, 1.4f, 0);
            foreach (var collider in npc.GetComponentsInChildren<Collider2D>())
            {
                collider.enabled = collider.isTrigger;
                if (collider is CircleCollider2D circle) { circle.offset = Vector2.zero; circle.radius = 1.5f; }
            }
            var behaviour = npc.GetComponent<NPC>();
            behaviour.currentState = NPC.NPCState.Idle;
            var talk = npc.GetComponent<NPC_Talk>();
            talk.actor = actor;
            talk.useConversationOrder = true;
            talk.conversations = dialogues;
            talk.currentConversation = null;
            foreach (var sprite in npc.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sprite.enabled = true;
                sprite.sortingLayerName = "Default";
                sprite.sortingOrder = sprite.name == "Interacticon" ? 3000 : 1060;
                if (sprite.name != "Interacticon")
                {
                    var depth = sprite.gameObject.AddComponent<ForestDepthSort>();
                    depth.target = sprite;
                    depth.feetOffset = -.6f;
                }
            }
            var gathering = root.AddComponent<ForestMedicineGathering>();
            gathering.quest = quest;
            gathering.mushroom = mushroom;
            gathering.lootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LootPrefab.prefab");
            gathering.points = new List<ForestMedicineGathering.Point> {
                new() { id = "forest-medicine-southwest", position = new(-7.5f, -1.5f) },
                new() { id = "forest-medicine-east", position = new(17.5f, 5.5f) },
                new() { id = "forest-medicine-hill", position = new(8.5f, 8.5f) }
            };
            ConfigureUI();
            PreserveDialogue();
            EditorSceneManager.MarkSceneDirty(forest);
            EditorSceneManager.SaveScene(forest);
            AssetDatabase.SaveAssets();
            File.WriteAllText("Temp/ForestMedicine.result", "BUILD PASS: quest, hub board, forest NPC, three gathering points and notices saved.");
            Debug.Log("FOREST_MEDICINE BUILD PASS");
        }
        catch (Exception error)
        {
            File.WriteAllText("Temp/ForestMedicine.result", "BUILD FAIL: " + error);
            Debug.LogException(error);
        }
        finally
        {
            if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous);
        }
    }

    private static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }
    private static void PreserveDialogue()
    {
        var game = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        var dialogue = UnityEngine.Object.FindFirstObjectByType<DialogueManager>(FindObjectsInactive.Include);
        if (game == null || dialogue == null) return;
        var objects = new List<GameObject>(game.persistentObject);
        if (!objects.Contains(dialogue.transform.root.gameObject)) objects.Add(dialogue.transform.root.gameObject);
        game.persistentObject = objects.ToArray();
        PrefabUtility.RecordPrefabInstancePropertyModifications(game);
    }
    private static void ConfigureUI()
    {
        var ui = UnityEngine.Object.FindFirstObjectByType<QuestLogUI>(FindObjectsInactive.Include);
        var serialized = new SerializedObject(ui);
        var title = (TMP_Text)serialized.FindProperty("questNameText").objectReferenceValue;
        var canvas = ui.GetComponentInParent<Canvas>();
        var noticeCanvas = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>().healthText.canvas;
        var previous = noticeCanvas.transform.Find("QuestNotice");
        if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var noticeObject = new GameObject("QuestNotice", typeof(RectTransform));
        noticeObject.transform.SetParent(noticeCanvas.transform, false);
        var notice = noticeObject.AddComponent<TextMeshProUGUI>();
        notice.font = title.font;
        notice.fontSize = 25;
        notice.color = new Color(1, .94f, .65f);
        notice.alignment = TextAlignmentOptions.Center;
        notice.raycastTarget = false;
        var rect = notice.rectTransform;
        rect.anchorMin = new Vector2(.15f, .84f);
        rect.anchorMax = new Vector2(.85f, .97f);
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        var presenter = noticeCanvas.GetComponent<QuestNotice>() ?? noticeCanvas.gameObject.AddComponent<QuestNotice>();
        var presenterData = new SerializedObject(presenter);
        presenterData.FindProperty("text").objectReferenceValue = notice;
        presenterData.ApplyModifiedPropertiesWithoutUndo();
        // A close button on the existing canvas; works in board view and in the quest menu.
        var closePrevious = canvas.transform.Find("QuestClose");
        if (closePrevious != null) UnityEngine.Object.DestroyImmediate(closePrevious.gameObject);
        var close = new GameObject("QuestClose", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
        close.transform.SetParent(canvas.transform, false);
        var closeRect = close.GetComponent<RectTransform>();
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(.86f, .8f);
        closeRect.sizeDelta = new Vector2(150, 42);
        var labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(close.transform, false);
        var label = labelObject.AddComponent<TextMeshProUGUI>();
        label.font = title.font; label.fontSize = 22; label.text = "Đóng (L)";
        label.alignment = TextAlignmentOptions.Center; label.color = Color.black; label.raycastTarget = false;
        label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        UnityEditor.Events.UnityEventTools.AddPersistentListener(close.GetComponent<UnityEngine.UI.Button>().onClick, ui.Close);
    }
}

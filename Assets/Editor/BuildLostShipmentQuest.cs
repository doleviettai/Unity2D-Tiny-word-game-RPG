using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildLostShipmentQuest
{
    public const string Folder = "Assets/World/CoastalIslands/Quest";
    public const string QuestPath = Folder + "/LostShipment.asset";
    public const string SupplyPath = Folder + "/SupplyParcel.asset";
    public static readonly Vector2 DockKeeperPosition = new(29, 17);

    [MenuItem("Tools/Quests/Build Lost Shipment (SampleScene2)")]
    public static void Build()
    {
        try
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var hub = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            ConfigureHub();
            EditorSceneManager.MarkSceneDirty(hub);
            EditorSceneManager.SaveScene(hub);
            var islands = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene2.unity");
            ConfigureIslandScene();
            EditorSceneManager.MarkSceneDirty(islands);
            EditorSceneManager.SaveScene(islands);
            AssetDatabase.SaveAssets();
            Debug.Log("LOST_SHIPMENT_BUILD PASS: hub board, parcel chest and dock keeper saved.");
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

    private static Sprite[] ChestSprites() => AssetDatabase.LoadAllAssetsAtPath(
        "Assets/World/ForestMaze/ForestTileLibrary.asset").OfType<Sprite>().ToArray();

    private static QuestSO EnsureAssets()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/World/CoastalIslands", "Quest");
        var parcel = Asset<ItemSO>("SupplyParcel");
        parcel.itemName = "Kiện hàng tiếp tế";
        parcel.itemDescription = "Kiện tiếp tế của làng. Nhờ người giữ bến xác nhận, rồi mang về bảng nhiệm vụ. Không thể dùng, bán hoặc thả.";
        parcel.icon = ChestSprites().Single(s => s.name == "Chest Closed");
        parcel.stackSize = 1;
        parcel.isQuestItem = true;
        var actor = Asset<ActorSO>("DockKeeper");
        actor.actorName = "Người giữ bến";
        actor.portrait = KeeperSprite(0);
        var quest = Asset<QuestSO>("LostShipment");
        quest.questName = "Kiện hàng thất lạc";
        quest.questDescription = "Goblin đã mang kiện hàng tiếp tế ra đảo xa phía tây. Hãy lấy lại kiện hàng, nhờ người giữ bến xác nhận rồi về bảng nhiệm vụ nhận thưởng.";
        quest.questLevel = 1;
        quest.boardOnly = true;
        quest.turnInScene = "SampleScene";
        quest.confirmationHint = "Quay lại bãi cập bờ phía đông và nói chuyện hết lời xác nhận với người giữ bến. Giữ kiện hàng đến khi trả tại bảng.";
        quest.objectives = new List<QuestObjective>
        {
            new() { description = "Thu hồi kiện hàng tiếp tế", requiredAmount = 1 },
            new() { description = "Nhờ người giữ bến xác nhận", requiredAmount = 1, requiresQuestConfirmation = true }
        };
        var data = new SerializedObject(quest);
        var objectives = data.FindProperty("objectives");
        objectives.GetArrayElementAtIndex(0).FindPropertyRelative("target").objectReferenceValue = parcel;
        objectives.GetArrayElementAtIndex(1).FindPropertyRelative("target").objectReferenceValue = actor;
        data.ApplyModifiedPropertiesWithoutUndo();
        quest.rewards = new List<QuestReward>
        {
            new() { itemSO = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Gold.asset"), quantity = 80 },
            new() { itemSO = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Steak.asset"), quantity = 1 }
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

    // Also called by the island map builder so rebuilding terrain retains the quest.
    public static void ConfigureIslandScene()
    {
        if (SceneManager.GetActiveScene().name != "SampleScene2")
            throw new InvalidOperationException("Expected SampleScene2.");
        var quest = EnsureAssets();
        foreach (var board in UnityEngine.Object.FindObjectsByType<QuestBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            board.enabled = false;
        var previous = GameObject.Find("LostShipmentQuest");
        if (previous != null) UnityEngine.Object.DestroyImmediate(previous);
        var root = new GameObject("LostShipmentQuest");

        var chest = GameObject.Find("Far Island - Reward Chest") ?? GameObject.Find("Far Island - Supply Chest");
        if (chest == null) throw new InvalidOperationException("Far-island chest is missing.");
        chest.name = "Far Island - Supply Chest";
        var oldReward = chest.GetComponent<ForestRewardChest>();
        if (oldReward != null) UnityEngine.Object.DestroyImmediate(oldReward);
        var pickup = chest.GetComponent<QuestSupplyChest>() ?? chest.AddComponent<QuestSupplyChest>();
        pickup.quest = quest;
        pickup.supplyItem = AssetDatabase.LoadAssetAtPath<ItemSO>(SupplyPath);
        pickup.closedSprite = ChestSprites().Single(s => s.name == "Chest Closed");
        pickup.openSprite = ChestSprites().Single(s => s.name == "Chest Open");
        chest.GetComponent<SpriteRenderer>().sprite = pickup.closedSprite;
        EditorUtility.SetDirty(pickup);

        var keeper = new GameObject("Dock Keeper - Shipment Confirmation");
        keeper.transform.SetParent(root.transform);
        keeper.transform.position = DockKeeperPosition;
        keeper.layer = LayerMask.NameToLayer("NPC");
        var renderer = keeper.AddComponent<SpriteRenderer>();
        renderer.sprite = KeeperSprite(0);
        renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/HubVillage/VillageSprites.mat");
        renderer.sortingOrder = 1000 - Mathf.RoundToInt(DockKeeperPosition.y * 16);
        var sort = keeper.AddComponent<IslandDepthSort>();
        sort.target = renderer;
        keeper.AddComponent<Animator>().runtimeAnimatorController = KeeperController();
        keeper.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        var trigger = keeper.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 1.8f;
        var body = keeper.AddComponent<CapsuleCollider2D>();
        body.size = new(.5f, .7f);
        body.offset = new(0, .35f);
        var npc = keeper.AddComponent<NPC>();
        npc.currentState = NPC.NPCState.Idle;
        var talk = keeper.AddComponent<NPC_Talk>();
        npc.talk = talk;
        var template = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/NPC.prefab").transform.Find("Interacticon");
        var icon = UnityEngine.Object.Instantiate(template.gameObject, keeper.transform);
        icon.name = "Interacticon";
        icon.transform.localPosition = new(0, 1.3f, 0);
        icon.transform.localScale = Vector3.one * 1.5f;
        icon.SetActive(true);
        var iconRenderer = icon.GetComponent<SpriteRenderer>();
        iconRenderer.enabled = true;
        iconRenderer.sortingLayerName = "Default";
        iconRenderer.sortingOrder = 2000;
        talk.interactAnim = icon.GetComponent<Animator>();
        talk.actor = AssetDatabase.LoadAssetAtPath<ActorSO>(Folder + "/DockKeeper.asset");

        DialogueSO Dialogue(string name, params string[] lines)
        {
            var dialogue = Asset<DialogueSO>(name);
            dialogue.lines = lines.Select(text => new DialogueLine { speaker = talk.actor, text = text }).ToArray();
            return dialogue;
        }
        var greeting = Dialogue("KeeperGreeting", "Kiện hàng của làng bị mang ra đảo xa rồi. Nếu muốn giúp, hãy nhận yêu cầu ở bảng nhiệm vụ trong làng nhé.");
        var directions = Dialogue("KeeperDirections", "Từ đảo giữa, đi xuống phía nam rồi qua cầu phía tây. Kiện hàng nằm trong chiếc rương trên đảo xa.", "Lấy được hàng thì quay lại đây để mình kiểm tra nhé.");
        directions.requiredAcceptedQuest = quest;
        var confirmation = Dialogue("KeeperConfirmation", "Đúng kiện hàng của làng rồi, dây buộc vẫn còn nguyên!", "Cảm ơn bạn. Hãy mang kiện hàng về bảng nhiệm vụ trong làng để nhận phần thưởng.");
        confirmation.requiredPrimaryObjectivesQuest = quest;
        confirmation.confirmQuestOnEnd = quest;
        var confirmed = Dialogue("KeeperConfirmed", "Mình đã xác nhận giúp bạn rồi. Nhớ mang kiện hàng về trả tại bảng nhiệm vụ nhé.");
        confirmed.requiredConfirmedQuest = quest;
        var rewarded = Dialogue("KeeperRewarded", "Nhờ bạn mà chuyến tiếp tế được tiếp tục. Cảm ơn nhiều!");
        rewarded.requiredRewardedQuest = quest;
        talk.conversations = new() { greeting, directions, confirmation, confirmed, rewarded };
        EditorUtility.SetDirty(talk);
    }

    private static Sprite KeeperSprite(int frame)
    {
        string path = Folder + "/KeeperIdle" + frame + ".asset";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null) return sprite;
        const string texturePath = "Assets/Sprites/Factions/Knights/Troops/Pawn/Blue/Pawn_Blue.png";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        var readable = new Texture2D(2, 2);
        readable.LoadImage(File.ReadAllBytes(texturePath));
        int left = frame * 192 + 192, right = frame * 192, bottom = 1152, top = 960;
        for (int y = 960; y < 1152; y++)
            for (int x = frame * 192; x < frame * 192 + 192; x++)
                if (readable.GetPixel(x, y).a > .05f)
                { left = Math.Min(left, x); right = Math.Max(right, x); bottom = Math.Min(bottom, y); top = Math.Max(top, y); }
        UnityEngine.Object.DestroyImmediate(readable);
        sprite = Sprite.Create(texture, new Rect(left, bottom, right - left + 1, top - bottom + 1), new(.5f, 0), 64);
        sprite.name = "Dock Keeper Idle " + frame;
        AssetDatabase.CreateAsset(sprite, path);
        return sprite;
    }

    private static RuntimeAnimatorController KeeperController()
    {
        string path = Folder + "/DockKeeper.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller != null) return controller;
        var clip = new AnimationClip { name = "Idle", frameRate = 8 };
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AnimationUtility.SetObjectReferenceCurve(clip,
            new EditorCurveBinding { path = "", type = typeof(SpriteRenderer), propertyName = "m_Sprite" },
            Enumerable.Range(0, 6).Select(i => new ObjectReferenceKeyframe { time = i / 8f, value = KeeperSprite(i) }).ToArray());
        AssetDatabase.CreateAsset(clip, Folder + "/DockKeeperIdle.anim");
        controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.layers[0].stateMachine.AddState("Idle").motion = clip;
        return controller;
    }
}

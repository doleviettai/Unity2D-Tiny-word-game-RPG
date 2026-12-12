using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// The saved scene is fully editable; this menu rebuilds only SampleScene3.
public static class BuildForestMaze
{
    const string ScenePath = "Assets/Scenes/SampleScene3.unity";
    const string LibraryPath = "Assets/World/ForestMaze/ForestTileLibrary.asset";
    const string Sprites = "Assets/Sprites/";
    static Tile library;
    static Material material;
    static Transform decor;
    static Tilemap ground, elevation, collision;
    static readonly Dictionary<string, UnityEngine.Object> assets = new();
    static readonly HashSet<Vector3Int> walk = new();
    static readonly Vector2Int[] route = {
        new(8,-4), new(23,-4), new(23,1), new(0,1), new(0,8),
        new(23,8), new(23,16), new(-9,16)
    };
    static readonly Vector2Int[][] branches = {
        new[] { new Vector2Int(0,1), new(-8,1), new(-8,-2) },
        new[] { new Vector2Int(17,8), new(17,5) },
        new[] { new Vector2Int(-3,16), new(-3,12) }
    };

    [MenuItem("Tools/World/Build Forest Maze (SampleScene3)")]
    public static void Build()
    {
        try
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            var previous = GameObject.Find("ForestMaze");
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous);
            ClearLegacyArtwork();
            SetupAssets();
            GameObject root = new("ForestMaze", typeof(Grid), typeof(ForestSceneActors));
            ground = Map("Ground (Flat)", root.transform, -1000, false);
            elevation = Map("Elevation", root.transform, -850, false);
            decor = Map("Decor", root.transform, -700, false).transform;
            collision = Map("Collision", root.transform, 0, true);
            BuildGround();
            BuildWalls();
            BuildHill();
            BuildProps();
            ConfigureActorsAndPortal();
            ConfigureCamera();
            foreach (var c in root.GetComponentsInChildren<TilemapCollider2D>()) c.ProcessTilemapChanges();
            foreach (var c in root.GetComponentsInChildren<CompositeCollider2D>()) c.GenerateGeometry();
            ValidateLayout();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            RenderPreview();
            Debug.Log("FOREST_MAZE_BUILD PASS: saved scene; 3 dead ends, 4 goblins, reachable hill, reward and south entrance.");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else throw;
        }
    }

    static void ClearLegacyArtwork()
    {
        foreach (Tilemap map in UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            map.ClearAllTiles();
            var renderer = map.GetComponent<TilemapRenderer>();
            if (renderer != null) renderer.enabled = false;
            foreach (var c in map.GetComponents<Collider2D>()) c.enabled = false;
        }
        foreach (SpriteRenderer sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (sr.GetComponentInParent<Enemy_Movement>() != null || sr.transform.root.CompareTag("Player")) continue;
            sr.enabled = false;
        }
        foreach (Collider2D c in UnityEngine.Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.GetComponentInParent<Enemy_Movement>() != null || c.transform.root.CompareTag("Player") ||
                c.CompareTag("Confiner") || c.GetComponent<SceneChanger>() != null) continue;
            c.enabled = false;
        }
        foreach (var e in UnityEngine.Object.FindObjectsByType<Elevation_Entry>(FindObjectsInactive.Include, FindObjectsSortMode.None)) e.enabled = false;
        foreach (var e in UnityEngine.Object.FindObjectsByType<Elevation_Exit>(FindObjectsInactive.Include, FindObjectsSortMode.None)) e.enabled = false;
        foreach (var loot in UnityEngine.Object.FindObjectsByType<Loot>(FindObjectsInactive.Include, FindObjectsSortMode.None)) loot.gameObject.SetActive(false);
        foreach (string name in new[] { "NPC", "Shopkeeper", "Items" })
        {
            var obj = GameObject.Find(name);
            if (obj != null) obj.SetActive(false);
        }
    }

    static void SetupAssets()
    {
        Directory.CreateDirectory("Assets/World/ForestMaze");
        AssetDatabase.Refresh();
        library = AssetDatabase.LoadAssetAtPath<Tile>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }
        // Retain the asset GUID and remove old subassets only after the generated root was removed.
        foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(LibraryPath))
            if (sub != library) UnityEngine.Object.DestroyImmediate(sub, true);
        assets.Clear();
        material = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/HubVillage/VillageSprites.mat");
    }

    static Tilemap Map(string name, Transform parent, int order, bool solid)
    {
        GameObject obj = new(name, typeof(Tilemap), typeof(TilemapRenderer));
        obj.transform.SetParent(parent, false);
        obj.layer = 6;
        var renderer = obj.GetComponent<TilemapRenderer>();
        renderer.sortingOrder = order;
        renderer.sharedMaterial = material;
        renderer.enabled = !solid;
        if (solid)
        {
            obj.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            obj.AddComponent<TilemapCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;
            var composite = obj.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        }
        return obj.GetComponent<Tilemap>();
    }

    static Sprite Crop(string key, string path, Rect rect, Vector2? pivot = null)
    {
        if (assets.TryGetValue(key, out var found)) return (Sprite)found;
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null) throw new Exception("Missing texture: " + path);
        Sprite sprite = Sprite.Create(texture, rect, pivot ?? new Vector2(.5f,.5f), 64, 0, SpriteMeshType.FullRect);
        sprite.name = key;
        AssetDatabase.AddObjectToAsset(sprite, library);
        assets[key] = sprite;
        return sprite;
    }

    static Sprite Full(string key, string path)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        return Crop(key, path, new Rect(0,0,texture.width,texture.height));
    }

    static Tile Tile(string key, Sprite sprite, bool solid = false)
    {
        if (assets.TryGetValue(key, out var found)) return (Tile)found;
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.name = key;
        tile.sprite = sprite;
        tile.colliderType = solid ? UnityEngine.Tilemaps.Tile.ColliderType.Grid : UnityEngine.Tilemaps.Tile.ColliderType.None;
        AssetDatabase.AddObjectToAsset(tile, library);
        assets[key] = tile;
        return tile;
    }

    static Tile Solid => Tile("Forest Solid", null, true);

    static void BuildGround()
    {
        // A seamless interior tile; the corner tile produces black seams if repeated.
        var grass = Tile("Forest Grass", Crop("Grass Interior", Sprites+"Terrain/Ground/Tilemap_Flat.png", new Rect(64,128,64,64)));
        for (int y=-9;y<=23;y++) for (int x=-16;x<=32;x++) ground.SetTile(new(x,y),grass);
        ground.color = new Color(.76f,.85f,.70f,1);
        elevation.color = new Color(.82f,.91f,.78f,1);
    }

    static void Carve(Vector2Int a, Vector2Int b)
    {
        if (a.x != b.x && a.y != b.y) throw new Exception("Corridors must be orthogonal.");
        for(int y=Math.Min(a.y,b.y)-1;y<=Math.Max(a.y,b.y)+1;y++)
            for(int x=Math.Min(a.x,b.x)-1;x<=Math.Max(a.x,b.x)+1;x++) walk.Add(new(x,y));
    }

    static void BuildWalls()
    {
        walk.Clear();
        for(int i=1;i<route.Length;i++) Carve(route[i-1],route[i]);
        foreach(var branch in branches) for(int i=1;i<branch.Length;i++) Carve(branch[i-1],branch[i]);
        Carve(new(8,-7),new(8,-4));
        // Central glade joins the main route through its west and east openings.
        for(int y=4;y<=12;y++) for(int x=3;x<=13;x++) walk.Add(new(x,y));
        var random = new System.Random(9137);
        var tree = Crop("Forest Tree", Sprites+"Resources/Trees/Tree.png", new Rect(0,384,192,192), new(.5f,0));
        for(int y=-8;y<=22;y++) for(int x=-15;x<=31;x++)
        {
            if(walk.Contains(new(x,y))) continue;
            collision.SetTile(new(x,y),Solid);
            // Subtle irregularity keeps the dense walls from looking like a repeated stamp.
            Vector2 pos = new(x+.5f+(float)(random.NextDouble()-.5)*.15f, y-.35f);
            float scale = .70f+(float)random.NextDouble()*.08f;
            var sr = Prop("Trees - Forest Wall",tree,pos,scale,true);
            sr.color = Color.Lerp(new Color(.72f,.84f,.71f),new Color(.9f,.96f,.81f),(float)random.NextDouble());
        }
        // Keep the southern mouth open; all other edges are solid woodland.
    }

    static void BuildHill()
    {
        const string path = Sprites+"Terrain/Ground/Tilemap_Elevation.png";
        for(int y=6;y<=10;y++) for(int x=5;x<=10;x++)
        {
            int tx=x==5?0:x==10?2:1;
            int ty=y==10?0:y==7?2:y==6?3:1;
            var rock=Tile($"Hill {tx}-{ty}",Crop($"Hill Sprite {tx}-{ty}",path,new Rect(tx*64,448-ty*64,64,64)));
            elevation.SetTile(new(x,y),rock);
        }
        // The staircase comes from Elevation's stone stair row.
        var stairs=Tile("Hill Stone Stairs",Crop("Stone Stair Sprite",path,new Rect(64,0,64,64)));
        elevation.SetTile(new(7,6),stairs);
        elevation.SetTile(new(8,6),stairs);
        for(int x=5;x<=10;x++)
        {
            collision.SetTile(new(x,10),Solid);
            if(x!=7 && x!=8) collision.SetTile(new(x,6),Solid);
        }
        for(int y=7;y<=9;y++) {collision.SetTile(new(5,y),Solid);collision.SetTile(new(10,y),Solid);}
        var marker=new GameObject("Hill Staircase - Walk Up Here");
        marker.transform.SetParent(decor,false);
        marker.transform.position=new(8,6.5f,0);
        Prop("Hill Flowers",Full("Hill Mushroom",Sprites+"Deco/02.png"),new(9.4f,9.4f),.8f,true);
    }

    static SpriteRenderer Prop(string name, Sprite sprite, Vector2 pos, float scale, bool depth)
    {
        var obj=new GameObject(name,typeof(SpriteRenderer));
        obj.transform.SetParent(decor,false);
        obj.transform.position=pos;
        obj.transform.localScale=Vector3.one*scale;
        var sr=obj.GetComponent<SpriteRenderer>();
        sr.sprite=sprite;
        sr.sharedMaterial=material;
        sr.sortingOrder=1000-Mathf.RoundToInt((pos.y-.3f)*16);
        if(depth) {var sort=obj.AddComponent<ForestDepthSort>();sort.target=sr;sort.feetOffset=-.3f;}
        return sr;
    }

    static void BuildProps()
    {
        Prop("Dead End 1 - Pumpkin",Full("Pumpkin",Sprites+"Deco/13.png"),new(-7.8f,-2),1.3f,true);
        Prop("Dead End 1 - Bones",Full("Bones",Sprites+"Deco/14.png"),new(-8.7f,-2.5f),.9f,true);
        Prop("Dead End 2 - Mushroom",Full("Mushroom",Sprites+"Deco/03.png"),new(17.5f,5.2f),1.2f,true);
        Prop("Dead End 2 - Small Mushroom",Full("Small Mushroom",Sprites+"Deco/01.png"),new(16.8f,5),1,true);
        Prop("Dead End 3 - Skull Warning",Full("Skull Warning",Sprites+"Deco/16.png"),new(-2.6f,12.4f),1,true);
        Prop("Forest Entrance Sign",Full("Entrance Sign",Sprites+"Deco/17.png"),new(7.3f,-5.5f),.85f,true);
        Prop("South Portal - Stone Threshold",Crop("Entrance Threshold",Sprites+"Terrain/Ground/Tilemap_Elevation.png",new Rect(0,0,192,64)),new(8.5f,-6.8f),1,false);
        var chest=Prop("Forest Reward Chest",ChestSprite(false),new(-8.5f,16.2f),1.3f,true);
        chest.gameObject.layer=10;
        var trigger=chest.gameObject.AddComponent<BoxCollider2D>();
        trigger.isTrigger=true;trigger.size=new(1.7f,1.6f);
        var reward=chest.gameObject.AddComponent<ForestRewardChest>();
        reward.openSprite=ChestSprite(true);
        reward.lootPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LootPrefab.prefab");
        reward.gold=AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Gold.asset");
        reward.quantity=100;
    }

    static Sprite ChestSprite(bool open)
    {
        // A small pixel-art chest in the existing wood/gold palette.
        var texture=new Texture2D(64,48,TextureFormat.RGBA32,false);
        texture.filterMode=FilterMode.Point;
        var pixels=new Color[64*48];
        void Box(int x,int y,int w,int h,Color c){for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)pixels[j*64+i]=c;}
        Color dark=new Color32(46,39,42,255), wood=new Color32(137,75,49,255), light=new Color32(188,116,60,255), gold=new Color32(238,187,74,255);
        Box(6,5,53,5,new Color32(25,40,31,130));
        Box(7,9,50,30,dark);Box(10,12,44,24,wood);
        Box(10,15,44,3,light);Box(10,25,44,2,dark);
        Box(10,34,44,4,light);Box(13,12,4,25,gold);Box(47,12,4,25,gold);
        Box(7,21,50,4,dark);Box(9,23,46,2,gold);
        Box(28,17,10,12,dark);Box(30,19,6,9,gold);Box(32,21,2,3,dark);
        if(open){Box(10,25,44,10,dark);Box(14,27,36,3,gold);Box(10,37,44,3,gold);}
        texture.SetPixels(pixels);texture.Apply();texture.name=open?"Chest Open Texture":"Chest Closed Texture";
        AssetDatabase.AddObjectToAsset(texture,library);
        var sprite=Sprite.Create(texture,new Rect(0,0,64,48),new(.5f,.3f),64,0,SpriteMeshType.FullRect);
        sprite.name=open?"Chest Open":"Chest Closed";AssetDatabase.AddObjectToAsset(sprite,library);return sprite;
    }

    static void ConfigureActorsAndPortal()
    {
        var portal=GameObject.Find("Teleport_Down_To_SampleScene");
        portal.transform.position=new(8,-7.1f,0);
        var box=portal.GetComponent<BoxCollider2D>();box.enabled=true;box.size=new(3,1);box.isTrigger=true;
        var player=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>().gameObject;
        player.transform.position=new(8,-5.5f,0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
        var ps=player.GetComponent<ForestDepthSort>()??player.AddComponent<ForestDepthSort>();ps.target=player.GetComponent<SpriteRenderer>();ps.feetOffset=-.4f;
        Vector2[] positions={new(.5f,1.5f),new(17.5f,8.5f),new(23.5f,8.5f),new(-2.5f,16.5f)};
        var enemies=UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsInactive.Include,FindObjectsSortMode.InstanceID);
        if(enemies.Length<4)throw new Exception("Expected four existing goblins.");
        for(int i=0;i<enemies.Length;i++)
        {
            enemies[i].gameObject.SetActive(i<4);
            if(i>=4)continue;
            enemies[i].name=$"Goblin - Junction {i+1}";enemies[i].transform.position=positions[i];
            enemies[i].playerDetectRange=3.5f;
            var sr=enemies[i].GetComponent<SpriteRenderer>();sr.enabled=true;sr.sharedMaterial=material;
            var sort=enemies[i].GetComponent<ForestDepthSort>()??enemies[i].gameObject.AddComponent<ForestDepthSort>();
            sort.target=sr;sort.feetOffset=-.4f;sr.sortingLayerName="Default";sr.sortingOrder=1000-Mathf.RoundToInt((positions[i].y-.4f)*16);
        }
        foreach(var light in UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {light.color=new(.86f,1,.84f,1);light.intensity=.8f;}
    }

    static void ConfigureCamera()
    {
        var shopCamera=GameObject.Find("ShopKeeperCamera");
        if(shopCamera!=null)
        {
            shopCamera.tag="Untagged";
            var source=PrefabUtility.GetCorrespondingObjectFromSource(shopCamera.transform);
            if(source!=null)shopCamera.transform.localPosition=source.localPosition;
            var accidentalSort=shopCamera.GetComponent<ForestDepthSort>();
            if(accidentalSort!=null)UnityEngine.Object.DestroyImmediate(accidentalSort);
            PrefabUtility.RecordPrefabInstancePropertyModifications(shopCamera.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(shopCamera);
        }
        var shape=GameObject.FindGameObjectWithTag("Confiner").GetComponent<PolygonCollider2D>();
        // Polygon points are local coordinates. Keep this map-wide rectangle in
        // world space instead of inheriting the old scene's translated prefab.
        shape.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        shape.transform.localScale=Vector3.one;
        shape.offset=Vector2.zero;
        shape.enabled=true;shape.isTrigger=true;shape.pathCount=1;
        shape.SetPath(0,new[]{new Vector2(-13,-8),new(29,-8),new(29,22),new(-13,22)});
        PrefabUtility.RecordPrefabInstancePropertyModifications(shape.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(shape);
        foreach(var legacy in UnityEngine.Object.FindObjectsByType<PolygonCollider2D>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(legacy==shape || legacy.name!="Confiner" || legacy.gameObject.scene!=SceneManager.GetActiveScene())continue;
            legacy.enabled=false;
            legacy.name="Confiner (Legacy - Disabled)";
            legacy.gameObject.SetActive(false);
        }
        foreach(var confiner in UnityEngine.Object.FindObjectsByType<CinemachineConfiner2D>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            confiner.BoundingShape2D=shape;
            confiner.InvalidateBoundingShapeCache();
            PrefabUtility.RecordPrefabInstancePropertyModifications(confiner);
        }
    }

    [MenuItem("Tools/World/Fix Forest Camera")]
    public static void FixCamera()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.path!=ScenePath)
            throw new InvalidOperationException("Open SampleScene3 in Edit Mode before fixing its camera.");
        ConfigureCamera();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("FOREST_CAMERA_FIX: saved world bounds (-13,-8) to (29,22) and the active Cinemachine reference.");
    }

    static void ValidateLayout()
    {
        // Check actual collision tiles, including the hill, so artwork cannot mask a blocked route.
        var start=new Vector3Int(8,-5);
        var queue=new Queue<Vector3Int>();var visited=new HashSet<Vector3Int>{start};queue.Enqueue(start);
        while(queue.Count>0)
        {
            var cell=queue.Dequeue();
            foreach(var dir in new[]{Vector3Int.left,Vector3Int.right,Vector3Int.up,Vector3Int.down})
            {
                var next=cell+dir;
                if(next.x< -14||next.x>30||next.y< -7||next.y>21||collision.HasTile(next)||!visited.Add(next))continue;
                queue.Enqueue(next);
            }
        }
        foreach(var goal in new[]{new Vector3Int(-9,16),new(8,8),new(-8,-2),new(17,5),new(-3,12),new(8,-7)})
            if(!visited.Contains(goal))throw new Exception("Unreachable forest goal: "+goal);
        Debug.Log($"FOREST_LAYOUT PASS: {visited.Count} reachable cells, reward, stairs, all 3 dead ends and portal connected.");
    }

    public static void PreviewSaved()
    {
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.delayCall+=()=>{RenderPreview();if(Application.isBatchMode)EditorApplication.Exit(0);};
    }

    static void RenderPreview()
    {
        Directory.CreateDirectory("docs/previews");
        var canvasStates=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Select(c=>(c,c.enabled)).ToArray();
        foreach(var pair in canvasStates)pair.c.enabled=false;
        var obj=new GameObject("Forest Preview",typeof(Camera));var camera=obj.GetComponent<Camera>();
        camera.orthographic=true;camera.backgroundColor=new Color32(31,57,37,255);camera.clearFlags=CameraClearFlags.SolidColor;
        camera.transform.position=new(8,7,-30);camera.orthographicSize=16;
        Capture(camera,2200,1500,"docs/previews/forest-maze.png");
        UnityEngine.Object.DestroyImmediate(obj);
        foreach(var pair in canvasStates)pair.c.enabled=pair.enabled;
    }

    static void Capture(Camera camera,int width,int height,string path)
    {
        var target=new RenderTexture(width,height,24);target.Create();camera.targetTexture=target;camera.Render();
        var previous=RenderTexture.active;RenderTexture.active=target;
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
        File.WriteAllBytes(path,image.EncodeToPNG());RenderTexture.active=previous;camera.targetTexture=null;
        target.Release();UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);
    }
}

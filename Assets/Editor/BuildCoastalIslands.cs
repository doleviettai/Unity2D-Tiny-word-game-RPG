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

public static class BuildCoastalIslands
{
    const string ScenePath = "Assets/Scenes/SampleScene2.unity";
    const string LibraryPath = "Assets/World/CoastalIslands/IslandTileLibrary.asset";
    const string Sprites = "Assets/Sprites/";
    static Tile library;
    static Material material;
    static Transform decor;
    static Tilemap water, sand, grass, elevation, bridges, collision;
    static readonly Dictionary<string,UnityEngine.Object> cache = new();
    static readonly HashSet<Vector3Int> land = new(), greens = new(), deck = new();
    static readonly RectInt[] Islands = {
        new(24,11,12,9), new(3,4,15,14), new(7,22,10,8), new(-2,-7,8,8), new(-18,-8,9,9)
    };
    static readonly RectInt[] Bridges = {
        new(17,12,8,2), new(10,17,2,6), new(4,0,2,5), new(-10,-4,9,2)
    };

    [MenuItem("Tools/World/Build Coastal Islands (SampleScene2)")]
    public static void Build()
    {
        try
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var old = GameObject.Find("CoastalIslands");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            ClearLegacy(); SetupAssets();
            var root = new GameObject("CoastalIslands",typeof(Grid),typeof(IslandSceneActors));
            water = Map("Water",root.transform,-1500);
            sand = Map("Sand Shores",root.transform,-1100);
            grass = Map("Grass Islands",root.transform,-1000);
            bridges = Map("Bridge",root.transform,-900);
            elevation = Map("Elevation and Stairs",root.transform,-800);
            decor = Map("Decor",root.transform,-700).transform;
            collision = Map("Water and Cliff Collision",root.transform,0,true);
            BuildLandAndWater(); BuildBridges(); BuildFoam(); BuildHighIsland();
            BuildCampAndDecor(); ConfigureActors(); ConfigureCamera();
            BuildLostShipmentQuest.ConfigureIslandScene();
            foreach(var c in root.GetComponentsInChildren<TilemapCollider2D>())c.ProcessTilemapChanges();
            foreach(var c in root.GetComponentsInChildren<CompositeCollider2D>())c.GenerateGeometry();
            Validate();
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            RenderPreview();
            Debug.Log("COASTAL_BUILD PASS: five sand-rimmed islands, four narrow bridges, high island, goblin camp, reward and hub portal saved.");
            if(Application.isBatchMode)EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);if(Application.isBatchMode)EditorApplication.Exit(1);else throw;}
    }

    static void ClearLegacy()
    {
        foreach(var map in UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {map.ClearAllTiles();var r=map.GetComponent<TilemapRenderer>();if(r!=null)r.enabled=false;}
        foreach(var sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(sr.GetComponentInParent<Enemy_Movement>()==null && sr.GetComponentInParent<PlayerHealth>()==null)sr.enabled=false;
        foreach(var c in UnityEngine.Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(c.GetComponentInParent<Enemy_Movement>()==null && c.GetComponentInParent<PlayerHealth>()==null && c.GetComponent<SceneChanger>()==null)c.enabled=false;
        foreach(var c in UnityEngine.Object.FindObjectsByType<Elevation_Entry>(FindObjectsInactive.Include,FindObjectsSortMode.None))c.enabled=false;
        foreach(var c in UnityEngine.Object.FindObjectsByType<Elevation_Exit>(FindObjectsInactive.Include,FindObjectsSortMode.None))c.enabled=false;
        foreach(var item in UnityEngine.Object.FindObjectsByType<Loot>(FindObjectsInactive.Include,FindObjectsSortMode.None))item.gameObject.SetActive(false);
        foreach(string name in new[]{"NPC","Shopkeeper","ShopKeeper","Items"})
        {var obj=GameObject.Find(name);if(obj!=null)obj.SetActive(false);}
    }

    static void SetupAssets()
    {
        Directory.CreateDirectory("Assets/World/CoastalIslands"); AssetDatabase.Refresh();
        library=AssetDatabase.LoadAssetAtPath<Tile>(LibraryPath);
        if(library==null){library=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(library,LibraryPath);}
        foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(LibraryPath))if(asset!=library)UnityEngine.Object.DestroyImmediate(asset,true);
        cache.Clear(); land.Clear(); greens.Clear(); deck.Clear();
        material=AssetDatabase.LoadAssetAtPath<Material>("Assets/World/HubVillage/VillageSprites.mat");
    }

    static Tilemap Map(string name,Transform parent,int order,bool solid=false)
    {
        var obj=new GameObject(name,typeof(Tilemap),typeof(TilemapRenderer));obj.transform.SetParent(parent,false);obj.layer=6;
        var r=obj.GetComponent<TilemapRenderer>();r.sortingOrder=order;r.sharedMaterial=material;r.enabled=!solid;
        if(solid)
        {
            obj.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Static;
            obj.AddComponent<TilemapCollider2D>().compositeOperation=Collider2D.CompositeOperation.Merge;
            var c=obj.AddComponent<CompositeCollider2D>();c.geometryType=CompositeCollider2D.GeometryType.Polygons;
        }
        return obj.GetComponent<Tilemap>();
    }

    static Sprite Crop(string key,string path,Rect rect,Vector2? pivot=null,bool trim=false,Vector4 border=default)
    {
        if(cache.TryGetValue(key,out var cached))return (Sprite)cached;
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(texture==null)throw new Exception("Missing texture: "+path);
        if(trim)
        {
            var readable=new Texture2D(2,2);readable.LoadImage(File.ReadAllBytes(path));
            int left=(int)rect.xMax,right=(int)rect.x,bottom=(int)rect.yMax,top=(int)rect.y;
            for(int y=(int)rect.y;y<rect.yMax;y++)for(int x=(int)rect.x;x<rect.xMax;x++)
                if(readable.GetPixel(x,y).a>.05f){left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y);}
            UnityEngine.Object.DestroyImmediate(readable);
            if(right>=left)rect=new Rect(left,bottom,right-left+1,top-bottom+1);
        }
        var sprite=Sprite.Create(texture,rect,pivot??new Vector2(.5f,.5f),64,0,SpriteMeshType.FullRect,border);
        sprite.name=key;AssetDatabase.AddObjectToAsset(sprite,library);cache[key]=sprite;return sprite;
    }

    static Sprite Full(string key,string path)
    {var t=AssetDatabase.LoadAssetAtPath<Texture2D>(path);return Crop(key,path,new Rect(0,0,t.width,t.height),new(.5f,0),true);}

    static Tile Tile(string key,Sprite sprite,bool solid=false)
    {
        if(cache.TryGetValue(key,out var value))return (Tile)value;
        var tile=ScriptableObject.CreateInstance<Tile>();tile.name=key;tile.sprite=sprite;
        tile.colliderType=solid?UnityEngine.Tilemaps.Tile.ColliderType.Grid:UnityEngine.Tilemaps.Tile.ColliderType.None;
        AssetDatabase.AddObjectToAsset(tile,library);cache[key]=tile;return tile;
    }
    static Tile Solid=>Tile("Island Solid",null,true);

    static void FillIsland(RectInt rect,HashSet<Vector3Int> set)
    {
        for(int y=rect.yMin;y<rect.yMax;y++)for(int x=rect.xMin;x<rect.xMax;x++)
        {
            bool corner=(x==rect.xMin||x==rect.xMax-1)&&(y==rect.yMin||y==rect.yMax-1);
            if(!corner)set.Add(new(x,y));
        }
    }

    static Tile Surface(Vector3Int p,HashSet<Vector3Int> set,bool isSand)
    {
        int x=!set.Contains(p+Vector3Int.left)?0:!set.Contains(p+Vector3Int.right)?2:1;
        int y=!set.Contains(p+Vector3Int.up)?0:!set.Contains(p+Vector3Int.down)?2:1;
        string key=$"{(isSand?"Sand":"Grass")} {x}-{y}";
        return Tile(key,Crop(key+" Sprite",Sprites+"Terrain/Ground/Tilemap_Flat.png",new Rect((isSand?320:0)+x*64,192-y*64,64,64)));
    }

    static void BuildLandAndWater()
    {
        foreach(var rect in Islands)
        {FillIsland(rect,land);FillIsland(new RectInt(rect.x+1,rect.y+1,rect.width-2,rect.height-2),greens);}
        foreach(var rect in Bridges)for(int y=rect.yMin;y<rect.yMax;y++)for(int x=rect.xMin;x<rect.xMax;x++)deck.Add(new(x,y));
        var waterTile=Tile("Sea Water",Crop("Sea Texture",Sprites+"Terrain/Water/Water.png",new Rect(0,0,64,64)));
        for(int y=-18;y<=38;y++)for(int x=-30;x<=42;x++)
        {
            var p=new Vector3Int(x,y);water.SetTile(p,waterTile);
            if(!land.Contains(p)&&!deck.Contains(p))collision.SetTile(p,Solid);
        }
        foreach(var p in land)sand.SetTile(p,Surface(p,land,true));
        foreach(var p in greens)grass.SetTile(p,Surface(p,greens,false));
        water.color=new Color(.65f,.93f,1,1);
    }

    static void BuildBridges()
    {
        var horizontal=Crop("Bridge Horizontal",Sprites+"Terrain/Bridge/Bridge_All.png",new Rect(16,192,160,64),border:new Vector4(16,12,16,12));
        var vertical=Crop("Bridge Vertical",Sprites+"Terrain/Bridge/Bridge_All.png",new Rect(0,16,64,160),border:new Vector4(12,16,12,16));
        for(int i=0;i<Bridges.Length;i++)
        {
            var rect=Bridges[i];bool across=rect.width>rect.height;
            var sr=Prop($"Bridge {i+1} - 2 Cells Wide",across?horizontal:vertical,new(rect.center.x,rect.center.y),1,false);
            sr.sortingOrder=-900;sr.drawMode=SpriteDrawMode.Tiled;sr.size=new(rect.width,rect.height);
            sr.gameObject.layer=6;
            foreach(float side in new[]{-1f,1f})
            {
                var rail=sr.gameObject.AddComponent<BoxCollider2D>();
                rail.offset=across?new Vector2(0,side*1.05f):new Vector2(side*1.05f,0);
                rail.size=across?new Vector2(rect.width-2,.1f):new Vector2(.1f,rect.height-2);
            }
            // The inverse water collider leaves exactly this 2-cell-wide deck
            // walkable, including both landings; adjoining water stays solid.
        }
    }

    static Sprite[] FoamFrames()
    {
        var frames=new Sprite[8];
        for(int i=0;i<8;i++)frames[i]=Crop("Foam "+i,Sprites+"Terrain/Water/Foam/Foam.png",new Rect(i*192,0,192,192));
        return frames;
    }

    static void Foam(Vector2 position,float scale,float phase)
    {
        var frames=FoamFrames();var sr=Prop("Foam - Animated Shore",frames[0],position,scale,false);sr.sortingOrder=-1200;
        sr.color=new Color(1,1,1,.85f);
        var animation=sr.gameObject.AddComponent<VillageSpriteAnimation>();animation.frames=frames;animation.framesPerSecond=6;animation.phase=phase;
    }

    static void BuildFoam()
    {
        foreach(var p in land)
            if(!land.Contains(p+Vector3Int.left)||!land.Contains(p+Vector3Int.right)||!land.Contains(p+Vector3Int.up)||!land.Contains(p+Vector3Int.down))
                Foam(new(p.x+.5f,p.y+.5f),1.35f,(p.x*3+p.y*7+1000)%8);
    }

    static void BuildHighIsland()
    {
        const string path=Sprites+"Terrain/Ground/Tilemap_Elevation.png";
        for(int y=23;y<=28;y++)for(int x=8;x<=15;x++)
        {
            int tx=x==8?0:x==15?2:1;
            int ty=y==28?0:y==25?2:y<=24?3:1;
            elevation.SetTile(new(x,y),Tile($"High Cliff {tx}-{ty}",Crop($"High Cliff Sprite {tx}-{ty}",path,new Rect(tx*64,448-ty*64,64,64))));
            if(y>=26 && y<=27 && x>=9 && x<=14)elevation.SetTile(new(x,y),Surface(new(x,y),new HashSet<Vector3Int>(Enumerable.Range(9,6).SelectMany(xx=>Enumerable.Range(26,2).Select(yy=>new Vector3Int(xx,yy)))),false));
        }
        var stair=Tile("Island Stairs",Crop("Island Stair Sprite",path,new Rect(64,0,64,64)));
        for(int y=23;y<=24;y++)for(int x=10;x<=11;x++)elevation.SetTile(new(x,y),stair);
        for(int x=8;x<=15;x++)
        {collision.SetTile(new(x,28),Solid);if(x!=10&&x!=11)collision.SetTile(new(x,23),Solid);}
        for(int y=24;y<=27;y++){collision.SetTile(new(8,y),Solid);collision.SetTile(new(15,y),Solid);}
        Prop("High Island - Summit Bush",Full("Summit Bush",Sprites+"Deco/08.png"),new(13.8f,27),1.2f,true);
    }

    static SpriteRenderer Prop(string name,Sprite sprite,Vector2 position,float scale,bool depth)
    {
        var obj=new GameObject(name,typeof(SpriteRenderer));obj.transform.SetParent(decor,false);obj.transform.position=position;obj.transform.localScale=Vector3.one*scale;
        var sr=obj.GetComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;
        sr.sortingOrder=1000-Mathf.RoundToInt((position.y-.2f)*16);
        if(depth){var sort=obj.AddComponent<IslandDepthSort>();sort.target=sr;sort.feetOffset=-.2f;}
        return sr;
    }

    static void Block(RectInt rect)
    {for(int y=rect.yMin;y<rect.yMax;y++)for(int x=rect.xMin;x<rect.xMax;x++)collision.SetTile(new(x,y),Solid);}

    static void BuildCampAndDecor()
    {
        Prop("Goblin Camp - House",Full("Goblin House",Sprites+"Factions/Goblins/Buildings/Wood_House/Goblin_House.png"),new(11.5f,13.4f),1.6f,true);
        Block(new(10,13,3,2));
        Prop("Goblin Camp - Wood Tower",Crop("Wood Tower",Sprites+"Factions/Goblins/Buildings/Wood_Tower/Wood_Tower_Purple.png",new Rect(0,0,256,192),new(.5f,0),true),new(5.5f,14.5f),1.4f,true);
        Block(new(4,14,3,2));
        var tree=Crop("Coastal Tree",Sprites+"Resources/Trees/Tree.png",new Rect(0,384,192,192),new(.5f,0),true);
        Vector2[] trees={new(26,18),new(32,17.8f),new(34,17.5f),new(4.5f,16.7f),new(16,16.5f),new(2.7f,-5.4f),new(3.8f,-5.7f),new(-16.6f,-1.2f),new(-12,-1.5f)};
        foreach(var p in trees){Prop("Shore Tree",tree,p,.85f,true);Block(new(Mathf.FloorToInt(p.x),Mathf.FloorToInt(p.y),1,1));}
        var bush=Full("Shore Bush",Sprites+"Deco/07.png");
        foreach(var p in new Vector2[]{new(25.7f,12.2f),new(33.6f,13),new(30,17.2f),new(15.7f,5.5f),new(4.2f,6.2f),new(8,15.7f),new(8.5f,23),new(15,26),new(-.8f,-5),new(-16.5f,-6.8f),new(-11.5f,-6.5f)})Prop("Coastal Bush",bush,p,1.3f,true);
        var barrel=Crop("Camp Barrel",Sprites+"Factions/Goblins/Troops/Barrel/Purple/Barrel_Purple.png",new Rect(0,0,128,128),new(.5f,0),true);
        foreach(var p in new Vector2[]{new(14.7f,10),new(15.4f,9.2f),new(9.3f,14),new(-.5f,-5.5f)})Prop("Goblin Supplies - Barrel",barrel,p,.9f,true);
        var bone=Full("Coastal Bone",Sprites+"Deco/14.png");
        foreach(var p in new Vector2[]{new(6.5f,4.8f),new(16.5f,7),new(1,-6.7f),new(-11,-5),new(-17,-2.7f)})Prop("Bones on Sand",bone,p,1.1f,true);
        Vector2[] rocks={new(-21,6),new(-17,12),new(-8,19),new(0,24),new(21,23),new(28,26),new(21,5),new(17,-4),new(-8,6),new(-12,-11),new(8,-10)};
        for(int i=0;i<rocks.Length;i++)
        {
            string path=Sprites+$"Terrain/Water/Rocks/Rocks_0{3+i%2}.png";var frames=new Sprite[8];
            for(int j=0;j<8;j++)frames[j]=Crop($"Water Rock {i%2}-{j}",path,new Rect(j*128,0,128,128));
            Foam(rocks[i],.9f,i%8);
            var sr=Prop("Rocks in Water - Animated",frames[0],rocks[i],1.35f+(i%3)*.2f,false);sr.sortingOrder=-1150;
            var anim=sr.gameObject.AddComponent<VillageSpriteAnimation>();anim.frames=frames;anim.framesPerSecond=6;anim.phase=i%8;
        }
        var libraryAssets=AssetDatabase.LoadAllAssetsAtPath("Assets/World/ForestMaze/ForestTileLibrary.asset");
        var chest=Prop("Far Island - Reward Chest",libraryAssets.OfType<Sprite>().Single(s=>s.name=="Chest Closed"),new(-13,-4),1.5f,true);
        chest.gameObject.layer=10;var trigger=chest.gameObject.AddComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=new(1.7f,1.6f);
        var reward=chest.gameObject.AddComponent<ForestRewardChest>();reward.openSprite=libraryAssets.OfType<Sprite>().Single(s=>s.name=="Chest Open");
        reward.lootPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LootPrefab.prefab");
        reward.gold=AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Gold.asset");reward.quantity=100;
        Prop("Far Island - Hub Portal",Crop("Portal Cave",Sprites+"Enemy Pack/Enemies/Caveborn/Cave/Cave_Idle.png",new Rect(0,0,192,192),new(.5f,0),true),new(-16,-5.8f),1.05f,true);
        Prop("Arrival Sign",Full("Arrival Sign Sprite",Sprites+"Deco/17.png"),new(30.5f,12.2f),.8f,true);
    }

    static void ConfigureActors()
    {
        var player=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();player.transform.position=new(28,15,0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
        var sort=player.GetComponent<IslandDepthSort>()??player.gameObject.AddComponent<IslandDepthSort>();sort.target=player.GetComponent<SpriteRenderer>();sort.feetOffset=-.4f;
        var portal=UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p=>p.sceneToLoad=="SampleScene" && p.name!="Teleport_Right_To_SampleScene");
        portal.name="Teleport_Far_Island_To_Hub";portal.transform.position=new(-16,-5,0);
        var box=portal.GetComponent<BoxCollider2D>();box.enabled=true;box.isTrigger=true;box.offset=Vector2.zero;box.size=new(1.4f,1.4f);
        ConfigureRightExit();
        Vector2[] guards={new(16,12.5f),new(10.7f,17.1f),new(4.7f,5.8f),new(-.5f,-3.2f)};
        var enemies=UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsInactive.Include,FindObjectsSortMode.InstanceID);
        if(enemies.Length<4)throw new Exception("Four existing goblins expected.");
        for(int i=0;i<enemies.Length;i++)
        {
            enemies[i].gameObject.SetActive(i<guards.Length);if(i>=guards.Length)continue;
            enemies[i].name=$"Goblin - Bridge Guard {i+1}";enemies[i].transform.position=guards[i];enemies[i].playerDetectRange=3;
            var sr=enemies[i].GetComponent<SpriteRenderer>();sr.enabled=true;sr.sharedMaterial=material;
            var depth=enemies[i].GetComponent<IslandDepthSort>()??enemies[i].gameObject.AddComponent<IslandDepthSort>();depth.target=sr;depth.feetOffset=-.4f;
            sr.sortingLayerName="Default";sr.sortingOrder=1000-Mathf.RoundToInt((guards[i].y-.4f)*16);
        }
        foreach(var light in UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None)){light.color=Color.white;light.intensity=1;}
    }

    static void ConfigureRightExit()
    {
        var root=GameObject.Find("CoastalIslands");
        if(root==null)throw new InvalidOperationException("The coastal islands have not been built.");
        var assets=AssetDatabase.LoadAllAssetsAtPath(LibraryPath);
        var map=root.transform.Find("Water and Cliff Collision").GetComponent<Tilemap>();
        // Move the former shoreline tree out of the straight eastbound route.
        foreach(var tree in root.GetComponentsInChildren<SpriteRenderer>())
        {
            if(tree.name!="Shore Tree" || Vector2.Distance(tree.transform.position,new(34,15.7f))>.1f)continue;
            tree.transform.position=new(34,17.5f,0);
            tree.sortingOrder=1000-Mathf.RoundToInt((17.5f-.2f)*16);
            map.SetTile(new(34,15),null);
            map.SetTile(new(34,17),assets.OfType<Tile>().Single(t=>t.name=="Island Solid"));
        }
        var portal=root.transform.Find("Teleport_Right_To_SampleScene");
        if(portal==null)
        {
            var obj=new GameObject("Teleport_Right_To_SampleScene",typeof(BoxCollider2D),typeof(SceneChanger));
            obj.transform.SetParent(root.transform,false);portal=obj.transform;
        }
        portal.position=new(35.45f,15,0);
        var box=portal.GetComponent<BoxCollider2D>();box.enabled=true;box.isTrigger=true;box.offset=Vector2.zero;box.size=new(.8f,5);
        var original=UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None)
            .Single(p=>p.name=="Teleport_Far_Island_To_Hub");
        var changer=portal.GetComponent<SceneChanger>();changer.sceneToLoad="SampleScene";
        changer.newPlayerPosition=new(-13,12);changer.fadeAnim=original.fadeAnim;changer.fadeTime=original.fadeTime;
        var sign=root.transform.Find("Decor/Right Exit - Hub Sign");
        if(sign==null)
        {
            var obj=new GameObject("Right Exit - Hub Sign",typeof(SpriteRenderer),typeof(IslandDepthSort));
            obj.transform.SetParent(root.transform.Find("Decor"),false);sign=obj.transform;
        }
        sign.position=new(34.2f,13.5f,0);sign.localScale=Vector3.one*.85f;
        var renderer=sign.GetComponent<SpriteRenderer>();renderer.sprite=assets.OfType<Sprite>().Single(s=>s.name=="Arrival Sign Sprite");
        renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/World/HubVillage/VillageSprites.mat");
        renderer.flipX=true;renderer.sortingOrder=1000-Mathf.RoundToInt((13.5f-.2f)*16);
        var depth=sign.GetComponent<IslandDepthSort>();depth.target=renderer;depth.feetOffset=-.2f;
        map.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
    }

    [MenuItem("Tools/World/Add Right Island Teleport")]
    public static void AddRightTeleport()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.path!=ScenePath)
            throw new InvalidOperationException("Open SampleScene2 in Edit Mode first.");
        ConfigureRightExit();
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        RenderPreview();
        Debug.Log("RIGHT_ISLAND_TELEPORT: saved east exit to SampleScene, arrival (-13,12); existing far-island portal retained.");
    }

    static void ConfigureCamera()
    {
        var shape=GameObject.FindGameObjectWithTag("Confiner").GetComponent<PolygonCollider2D>();
        shape.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);shape.transform.localScale=Vector3.one;shape.offset=Vector2.zero;
        shape.enabled=true;shape.isTrigger=true;shape.pathCount=1;
        shape.SetPath(0,new[]{new Vector2(-24,-12),new(38,-12),new(38,34),new(-24,34)});
        if(PrefabUtility.IsPartOfPrefabInstance(shape)) {PrefabUtility.RecordPrefabInstancePropertyModifications(shape);PrefabUtility.RecordPrefabInstancePropertyModifications(shape.transform);}
        foreach(var other in UnityEngine.Object.FindObjectsByType<PolygonCollider2D>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(other!=shape && other.name=="Confiner"){other.enabled=false;other.gameObject.SetActive(false);}
        foreach(var camera in UnityEngine.Object.FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
        {
            camera.Follow=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>().transform;
            var c=camera.GetComponent<CinemachineConfiner2D>();c.BoundingShape2D=shape;c.InvalidateBoundingShapeCache();
            PrefabUtility.RecordPrefabInstancePropertyModifications(camera);PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        }
        var shopCamera=GameObject.Find("ShopKeeperCamera");if(shopCamera!=null){shopCamera.tag="Untagged";PrefabUtility.RecordPrefabInstancePropertyModifications(shopCamera);}
    }

    static void Validate()
    {
        var start=new Vector3Int(28,15);var visited=new HashSet<Vector3Int>{start};var queue=new Queue<Vector3Int>();queue.Enqueue(start);
        while(queue.Count>0)
        {
            var p=queue.Dequeue();
            foreach(var d in new[]{Vector3Int.left,Vector3Int.right,Vector3Int.up,Vector3Int.down})
            {var n=p+d;if(n.x< -24||n.x>38||n.y< -12||n.y>34||collision.HasTile(n)||!visited.Add(n))continue;queue.Enqueue(n);}
        }
        foreach(var goal in new[]{new Vector3Int(10,10),new(11,26),new(1,-3),new(-13,-4),new(-16,-5)})
            if(!visited.Contains(goal))throw new Exception("Unreachable coastal goal: "+goal);
        Debug.Log($"COASTAL_LAYOUT PASS: {visited.Count} connected walkable cells; all islands, stairs, reward and portal reachable.");
    }

    static void RenderPreview()
    {
        Directory.CreateDirectory("docs/previews");
        var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Select(c=>(c,c.enabled)).ToArray();foreach(var pair in canvases)pair.c.enabled=false;
        var obj=new GameObject("Coastal Preview",typeof(Camera));var camera=obj.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=24;
        camera.transform.position=new(8,10,-30);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(60,160,175,255);
        var target=new RenderTexture(2200,1600,24);target.Create();camera.targetTexture=target;camera.Render();
        var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(2200,1600,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,2200,1600),0,0);image.Apply();
        File.WriteAllBytes("docs/previews/coastal-islands.png",image.EncodeToPNG());RenderTexture.active=old;camera.targetTexture=null;target.Release();
        UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(obj);
        foreach(var pair in canvases)pair.c.enabled=pair.enabled;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class BuildSunnyFarm
{
    const string ScenePath="Assets/Scenes/SampleScene4.unity";
    const string LibraryPath="Assets/World/SunnyFarm/FarmTileLibrary.asset";
    const string Sprites="Assets/Sprites/";
    static Tile library;
    static Material material;
    static Transform decor;
    static Tilemap grass, paths, fields, water, elevation, collision;
    static readonly Dictionary<string,UnityEngine.Object> cache=new();
    static readonly Vector2 FarmerPosition=new(9,13);
    public static readonly Vector2[] HarvestPositions={new(-4.5f,.6f),new(-3.3f,.6f),new(-2.1f,.6f)};

    [MenuItem("Tools/World/Build Sunny Farm (SampleScene4)")]
    public static void Build()
    {
        try
        {
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var old=GameObject.Find("SunnyFarm");if(old!=null)UnityEngine.Object.DestroyImmediate(old);
            ClearLegacy();SetupAssets();
            var root=new GameObject("SunnyFarm",typeof(Grid),typeof(FarmSceneActors));
            grass=Map("Grass",root.transform,-1500);paths=Map("Sand Roads",root.transform,-1400);
            fields=Map("Crop Beds",root.transform,-1300);water=Map("Pond Water",root.transform,-1200);
            elevation=Map("Elevation and Stairs",root.transform,-1000);
            decor=Map("Decor",root.transform,-900).transform;
            collision=Map("Collision",root.transform,0,true);
            BuildGroundAndRoads();BuildMine();BuildHomes();BuildFields();BuildPasture();BuildPond();BuildTreesAndDecor();BuildGoblinCamp();BuildFarmer();ConfigureEntryAndCamera();
            BuildPeaceForTheFlockQuest.ConfigureFarmScene();
            foreach(var c in root.GetComponentsInChildren<TilemapCollider2D>())c.ProcessTilemapChanges();
            foreach(var c in root.GetComponentsInChildren<CompositeCollider2D>())c.GenerateGeometry();
            ValidateLayout();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);RenderPreview();
            if(SceneView.lastActiveSceneView!=null){var view=SceneView.lastActiveSceneView;view.in2DMode=true;view.LookAt(new Vector3(8,7,0),Quaternion.identity,19);}
            Debug.Log("SUNNY_FARM_BUILD PASS: saved 45x30 farm, 3 Yellow houses, farmer quest, 6 crop plots, 7 sheep, pond, mine, and 3 perimeter goblins.");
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
        foreach(var npc in UnityEngine.Object.FindObjectsByType<NPC>(FindObjectsInactive.Include,FindObjectsSortMode.None))npc.gameObject.SetActive(false);
        foreach(var item in UnityEngine.Object.FindObjectsByType<Loot>(FindObjectsInactive.Include,FindObjectsSortMode.None))item.gameObject.SetActive(false);
        foreach(var e in UnityEngine.Object.FindObjectsByType<Elevation_Entry>(FindObjectsInactive.Include,FindObjectsSortMode.None))e.enabled=false;
        foreach(var e in UnityEngine.Object.FindObjectsByType<Elevation_Exit>(FindObjectsInactive.Include,FindObjectsSortMode.None))e.enabled=false;
        var items=GameObject.Find("Items");if(items!=null)items.SetActive(false);
    }

    static void SetupAssets()
    {
        Directory.CreateDirectory("Assets/World/SunnyFarm");AssetDatabase.Refresh();
        library=AssetDatabase.LoadAssetAtPath<Tile>(LibraryPath);
        if(library==null){library=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(library,LibraryPath);}
        foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(LibraryPath))if(asset!=library)UnityEngine.Object.DestroyImmediate(asset,true);
        cache.Clear();material=AssetDatabase.LoadAssetAtPath<Material>("Assets/World/HubVillage/VillageSprites.mat");
    }

    static T Store<T>(T asset,string name) where T:UnityEngine.Object
    {asset.name=name;AssetDatabase.AddObjectToAsset(asset,library);return asset;}
    static Tilemap Map(string name,Transform parent,int order,bool solid=false)
    {
        var obj=new GameObject(name,typeof(Tilemap),typeof(TilemapRenderer));obj.transform.SetParent(parent,false);obj.layer=6;
        var r=obj.GetComponent<TilemapRenderer>();r.sharedMaterial=material;r.sortingOrder=order;r.enabled=!solid;
        if(solid){obj.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Static;obj.AddComponent<TilemapCollider2D>().compositeOperation=Collider2D.CompositeOperation.Merge;obj.AddComponent<CompositeCollider2D>().geometryType=CompositeCollider2D.GeometryType.Polygons;}
        return obj.GetComponent<Tilemap>();
    }
    static Sprite Crop(string key,string path,Rect rect,Vector2? pivot=null,bool trim=false)
    {
        if(cache.TryGetValue(key,out var asset))return (Sprite)asset;
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(texture==null)throw new Exception("Missing texture: "+path);
        if(trim)
        {
            var copy=new Texture2D(2,2);copy.LoadImage(File.ReadAllBytes(path));int left=(int)rect.xMax,right=(int)rect.x,bottom=(int)rect.yMax,top=(int)rect.y;
            for(int y=(int)rect.y;y<rect.yMax;y++)for(int x=(int)rect.x;x<rect.xMax;x++)if(copy.GetPixel(x,y).a>.05f){left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y);}
            UnityEngine.Object.DestroyImmediate(copy);if(right>=left)rect=new(left,bottom,right-left+1,top-bottom+1);
        }
        var sprite=Store(Sprite.Create(texture,rect,pivot??new Vector2(.5f,.5f),64,0,SpriteMeshType.FullRect),key);cache[key]=sprite;return sprite;
    }
    static Sprite Full(string key,string path){var t=AssetDatabase.LoadAssetAtPath<Texture2D>(path);return Crop(key,path,new(0,0,t.width,t.height),new(.5f,0),true);}
    static Tile Tile(string key,Sprite sprite,bool solid=false)
    {
        if(cache.TryGetValue(key,out var asset))return (Tile)asset;
        var tile=Store(ScriptableObject.CreateInstance<Tile>(),key);tile.sprite=sprite;tile.colliderType=solid?UnityEngine.Tilemaps.Tile.ColliderType.Grid:UnityEngine.Tilemaps.Tile.ColliderType.None;cache[key]=tile;return tile;
    }
    static Tile Solid=>Tile("Farm Solid",null,true);
    static Tile Grass=>Tile("Seamless Grass",Crop("Grass Interior",Sprites+"Terrain/Ground/Tilemap_Flat.png",new(64,128,64,64)));
    static Tile Sand=>Tile("Road Sand",Crop("Sand Interior",Sprites+"Terrain/Ground/Tilemap_Flat.png",new(384,128,64,64)));
    static void Fill(Tilemap map,RectInt rect,Tile tile){for(int y=rect.yMin;y<rect.yMax;y++)for(int x=rect.xMin;x<rect.xMax;x++)map.SetTile(new(x,y),tile);}
    static void Block(RectInt rect)=>Fill(collision,rect,Solid);
    static SpriteRenderer Prop(string name,Sprite sprite,Vector2 p,float scale=1,bool depth=true)
    {
        var obj=new GameObject(name,typeof(SpriteRenderer));obj.transform.SetParent(decor,false);obj.transform.position=p;obj.transform.localScale=Vector3.one*scale;
        var sr=obj.GetComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;sr.color=new(1,.99f,.93f,1);sr.sortingOrder=1000-Mathf.RoundToInt((p.y-.2f)*16);
        if(depth){var sort=obj.AddComponent<FarmDepthSort>();sort.target=sr;sort.feetOffset=-.2f;}return sr;
    }

    static void BuildGroundAndRoads()
    {
        Fill(grass,new(-20,-14,58,44),Grass);grass.color=new(1,.99f,.9f,1);
        Fill(paths,new(-14,5,32,3),Sand);Fill(paths,new(7,8,3,6),Sand);Fill(paths,new(1,11,18,2),Sand);
        Fill(paths,new(-9,8,3,6),Sand);Fill(paths,new(7,3,3,2),Sand);Fill(paths,new(-7,3,14,2),Sand);
        Fill(paths,new(14,8,2,4),Sand);Fill(paths,new(16,11,9,2),Sand);
        paths.color=new(1,.96f,.83f,1);fields.color=new(.82f,.75f,.58f,1);
        for(int x=-15;x<=31;x++){collision.SetTile(new(x,-9),Solid);collision.SetTile(new(x,22),Solid);}
        for(int y=-8;y<=21;y++){collision.SetTile(new(31,y),Solid);if(y<4||y>8)collision.SetTile(new(-15,y),Solid);}
        Prop("Farm Junction Sign",Full("Farm Sign",Sprites+"Deco/17.png"),new(10.8f,8.3f),.9f);
    }

    static void BuildMine()
    {
        const string path=Sprites+"Terrain/Ground/Tilemap_Elevation.png";
        for(int y=13;y<=18;y++)for(int x=-12;x<=-5;x++)
        {
            int tx=x==-12?0:x==-5?2:1,ty=y==18?0:y==14?2:y==13?3:1;
            elevation.SetTile(new(x,y),Tile($"Mine Cliff {tx}-{ty}",Crop($"Mine Cliff Sprite {tx}-{ty}",path,new(tx*64,448-ty*64,64,64))));
        }
        var stair=Tile("Mine Stairs",Crop("Mine Stair Sprite",path,new(64,0,64,64)));
        elevation.SetTile(new(-9,13),stair);elevation.SetTile(new(-8,13),stair);
        for(int x=-12;x<=-5;x++){collision.SetTile(new(x,18),Solid);if(x!=-9&&x!=-8)collision.SetTile(new(x,13),Solid);}
        for(int y=14;y<=17;y++){collision.SetTile(new(-12,y),Solid);collision.SetTile(new(-5,y),Solid);}
        Prop("Gold Mine",Full("Gold Mine Sprite",Sprites+"Resources/Gold Mine/GoldMine_Inactive.png"),new(-8.5f,16),1.15f);
        Block(new(-10,16,3,2));
    }

    static void BuildHomes()
    {
        var house=Full("Yellow House",Sprites+"Factions/Knights/Buildings/House/House_Yellow.png");
        Prop("Farmhouse Yellow - Main",house,new(6,14.5f),1.55f);Block(new(5,14,3,2));
        Prop("Farmhouse Yellow 2",house,new(12.5f,15.2f),1.25f);Block(new(11,15,3,2));
        Prop("Farmhouse Yellow 3",house,new(17.5f,14),1.2f);Block(new(16,14,3,2));
        Prop("Yellow Tower - Granary",Full("Yellow Tower",Sprites+"Factions/Knights/Buildings/Tower/Tower_Yellow.png"),new(1.3f,13),.85f);Block(new(0,13,2,2));
        var barrel=Crop("Farm Barrel",Sprites+"Factions/Goblins/Troops/Barrel/Yellow/Barrel_Yellow.png",new(0,0,128,128),new(.5f,0),true);
        foreach(var p in new Vector2[]{new(3.7f,13.3f),new(3.1f,13.5f),new(14.5f,14.2f),new(18.5f,12.9f)})Prop("Farm Supplies - Barrel",barrel,p,.8f);
        var pumpkin=Full("Farm Pumpkin",Sprites+"Deco/13.png");
        foreach(var p in new Vector2[]{new(7.7f,14.2f),new(11,14.4f),new(16,13.6f),new(2.7f,12.8f)})Prop("Farmyard Pumpkin",pumpkin,p,1);
        var hay=HaySprite();foreach(var p in new Vector2[]{new(-.1f,11.2f),new(2,12.7f),new(14.7f,15),new(18.7f,14)})Prop("Hay Bale",hay,p,1.3f);
    }

    static Sprite HaySprite()
    {
        if(cache.TryGetValue("Hay Bale Sprite",out var existing))return (Sprite)existing;
        var texture=new Texture2D(48,32,TextureFormat.RGBA32,false);texture.filterMode=FilterMode.Point;var pixels=new Color[48*32];
        for(int y=5;y<27;y++)for(int x=4;x<44;x++)
        {
            if((x<7||x>40)&&(y<8||y>23))continue;
            Color c=(y==5||y==26||x==4||x==43)?new Color32(111,77,42,255):(x+y*3)%7<2?new Color32(238,201,100,255):new Color32(199,154,69,255);
            if(x==14||x==15||x==32||x==33)c=new Color32(122,88,49,255);pixels[y*48+x]=c;
        }
        texture.SetPixels(pixels);texture.Apply();Store(texture,"Hay Bale Texture");var sprite=Store(Sprite.Create(texture,new(0,0,48,32),new(.5f,.15f),48),"Hay Bale Sprite");cache["Hay Bale Sprite"]=sprite;return sprite;
    }

    static void BuildFields()
    {
        var pumpkin=Full("Field Pumpkin",Sprites+"Deco/13.png");var sprout=Full("Crop Sprout",Sprites+"Deco/10.png");
        for(int row=0;row<2;row++)for(int column=0;column<3;column++)
        {
            int x=-5+column*6,y=-5+row*5;Fill(fields,new(x,y,4,3),Sand);
            for(int r=0;r<2;r++)for(int c=0;c<3;c++)
            {
                if(row==1&&column==0&&r==0)continue;
                Prop("Crop Row - "+(r==0?"Pumpkin":"Sprout"),r==0?pumpkin:sprout,new(x+.5f+c*1.2f,y+.5f+r*1.2f),r==0?.8f:1.1f);
            }
        }
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LootPrefab.prefab");
        var item=AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Pumpkin.asset");
        for(int i=0;i<HarvestPositions.Length;i++)
        {
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab);obj.transform.SetParent(decor,false);obj.transform.position=HarvestPositions[i];obj.transform.localScale=Vector3.one*.8f;
            var loot=obj.GetComponent<Loot>();loot.itemSO=item;loot.quantity=1;loot.canBePickedUp=true;loot.sr.sprite=item.icon;loot.sr.sharedMaterial=material;
            obj.name=$"Harvest Pumpkin {i+1}";var depth=obj.AddComponent<FarmDepthSort>();depth.target=loot.sr;depth.feetOffset=-.3f;
        }
    }

    static void BuildPasture()
    {
        const string fence=Sprites+"Enemy Pack/Enemies/Goblin Raiders/Wooden Fence/Wooden Fence_64x64 tile.png";
        var horizontal=Crop("Fence Horizontal",fence,new(64,128,64,64));var vertical=Crop("Fence Vertical",fence,new(0,64,64,64));
        void Fence(int x,int y,bool across)
        {Prop("Pasture Fence",across?horizontal:vertical,new(x+.5f,y+.5f));collision.SetTile(new(x,y),Solid);}
        for(int x=17;x<=28;x++){Fence(x,-1,true);Fence(x,10,true);}
        for(int y=0;y<=9;y++){if(y<4||y>6)Fence(17,y,false);Fence(28,y,false);}
        var idle=new Sprite[8];var walk=new Sprite[8];
        for(int i=0;i<8;i++)
        {
            idle[i]=Crop("Sheep Idle "+i,Sprites+"Resources/Sheep/HappySheep_Idle.png",new(i*128,0,128,128));
            walk[i]=Crop("Sheep Walk "+i,Sprites+"Resources/Sheep/HappySheep_All.png",new(i*128,0,128,128));
        }
        Vector2[] positions={new(20,2),new(23,1.5f),new(26,3),new(20,6),new(23,5),new(26,7),new(22,8)};
        for(int i=0;i<positions.Length;i++)
        {
            var sr=Prop("Farm Sheep "+(i+1),idle[0],positions[i],.9f);
            var sheep=sr.gameObject.AddComponent<VillageSheep>();sheep.pastureMin=new(19,1);sheep.pastureMax=new(27,8.7f);sheep.idleFrames=idle;sheep.walkFrames=walk;sheep.speed=.45f;
        }
        Prop("Pasture Hay",HaySprite(),new(26.6f,.3f),1.2f);
    }

    static void BuildPond()
    {
        var wet=new HashSet<Vector3Int>();
        for(int y=14;y<=19;y++)for(int x=22;x<=29;x++)if(!((x==22||x==29)&&(y==14||y==19)))wet.Add(new(x,y));
        var waterTile=Tile("Pond Water",Crop("Pond Water Sprite",Sprites+"Terrain/Water/Water.png",new(0,0,64,64)));
        var foam=new Sprite[8];for(int i=0;i<8;i++)foam[i]=Crop("Pond Foam "+i,Sprites+"Terrain/Water/Foam/Foam.png",new(i*192,0,192,192));
        foreach(var p in wet)
        {
            water.SetTile(p,waterTile);collision.SetTile(p,Solid);
            if(wet.Contains(p+Vector3Int.left)&&wet.Contains(p+Vector3Int.right)&&wet.Contains(p+Vector3Int.up)&&wet.Contains(p+Vector3Int.down))continue;
            var sr=Prop("Pond Foam",foam[0],new(p.x+.5f,p.y+.5f),1.3f,false);sr.sortingOrder=-1250;
            var anim=sr.gameObject.AddComponent<VillageSpriteAnimation>();anim.frames=foam;anim.framesPerSecond=6;anim.phase=(p.x+p.y)%8;
        }
        foreach(var p in new[]{new Vector2(24,17),new(27.5f,16)})
        {var frames=new Sprite[8];for(int i=0;i<8;i++)frames[i]=Crop("Pond Rock "+i,Sprites+"Terrain/Water/Rocks/Rocks_03.png",new(i*128,0,128,128));var sr=Prop("Pond Rocks",frames[0],p,1.2f,false);sr.sortingOrder=-1100;var anim=sr.gameObject.AddComponent<VillageSpriteAnimation>();anim.frames=frames;anim.framesPerSecond=6;}
    }

    static void Tree(Vector2 p,float scale=1)
    {Prop("Farm Tree",Crop("Farm Tree Sprite",Sprites+"Resources/Trees/Tree.png",new(0,384,192,192),new(.5f,0),true),p,scale);collision.SetTile(new(Mathf.FloorToInt(p.x),Mathf.FloorToInt(p.y)),Solid);}

    static void BuildTreesAndDecor()
    {
        for(int x=-14;x<=30;x++)
        {Tree(new(x+.5f,20.3f),.83f);Tree(new(x+.5f,21.3f),.83f);Tree(new(x+.5f,-8.3f),.83f);if(x<22)Tree(new(x+.5f,-7.2f),.78f);}
        foreach(var p in new Vector2[]{new(-10.5f,1),new(-2.2f,9.2f),new(14,-5.9f),new(20.5f,12.6f),new(21,18),new(29.3f,18),new(27.7f,20)})Tree(p,.9f);
        var bush=Full("Farm Bush",Sprites+"Deco/07.png");var rock=Full("Farm Small Rock",Sprites+"Deco/04.png");var mushroom=Full("Farm Mushroom",Sprites+"Deco/02.png");
        Vector2[] points={new(-12,11),new(-13,2),new(-11,-3),new(-8,-5),new(-7,1),new(-4,10),new(-3,18),new(1,18),new(4,18),new(9,18),new(15,18),new(19,16),new(21,10),new(30,8),new(30,12),new(15,1),new(13,-3),new(11,-5),new(8,-6),new(3,-6),new(-4,-6),new(-12,17),new(19,-4),new(29,11),new(-1,-1),new(5,-1),new(12,2),new(14,9),new(-6,8),new(-11,8)};
        for(int i=0;i<points.Length;i++)Prop("Grass Detail - "+i,i%3==0?rock:i%3==1?mushroom:bush,points[i],i%3==2?1.2f:1);
    }

    static void BuildGoblinCamp()
    {
        foreach(float x in new[]{23f,25f,27f,29f})Tree(new(x,-3.7f),.8f);
        Prop("Hidden Goblin House",Full("Farm Goblin House",Sprites+"Factions/Goblins/Buildings/Wood_House/Goblin_House.png"),new(26,-6.3f),1.1f);Block(new(25,-6,3,1));
        var barrel=Crop("Goblin Barrel",Sprites+"Factions/Goblins/Troops/Barrel/Purple/Barrel_Purple.png",new(0,0,128,128),new(.5f,0),true);
        foreach(var p in new Vector2[]{new(23.5f,-5.6f),new(24,-5),new(29,-5.3f)})Prop("Goblin Camp Barrel",barrel,p,.8f);
        var enemies=UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsInactive.Include,FindObjectsSortMode.InstanceID);
        Vector2[] positions={new(21,-2.5f),new(29.5f,.5f),new(29.5f,4)};
        if(enemies.Length<3)throw new Exception("Expected at least 3 existing goblins.");
        for(int i=0;i<enemies.Length;i++)
        {
            enemies[i].gameObject.SetActive(i<3);if(i>=3)continue;
            enemies[i].name="Sheep Thief Goblin "+(i+1);enemies[i].transform.position=positions[i];enemies[i].playerDetectRange=3;enemies[i].speed=1.3f;
            var sr=enemies[i].GetComponent<SpriteRenderer>();sr.enabled=true;sr.sharedMaterial=material;sr.sortingLayerName="Default";sr.sortingOrder=1000-Mathf.RoundToInt((positions[i].y-.4f)*16);
            var depth=enemies[i].GetComponent<FarmDepthSort>()??enemies[i].gameObject.AddComponent<FarmDepthSort>();depth.target=sr;depth.feetOffset=-.4f;
        }
    }

    static void BuildFarmer()
    {
        var idle=new Sprite[6];for(int i=0;i<6;i++)idle[i]=Crop("Farmer Idle "+i,Sprites+"Factions/Knights/Troops/Pawn/Yellow/Pawn_Yellow.png",new(i*192,960,192,192),new(.5f,0),true);
        var clip=Store(new AnimationClip(),"Farmer Idle");clip.frameRate=8;var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
        AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding{path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},idle.Select((s,i)=>new ObjectReferenceKeyframe{time=i/8f,value=s}).ToArray());
        var controller=Store(new AnimatorController(),"Farmer Controller");controller.AddLayer("Base Layer");var machine=controller.layers[0].stateMachine;if(!AssetDatabase.Contains(machine))AssetDatabase.AddObjectToAsset(machine,library);machine.AddState("Idle").motion=clip;
        var sr=Prop("Farmer - Quest Giver",idle[0],FarmerPosition,.95f);var root=sr.gameObject;root.layer=14;
        root.AddComponent<Animator>().runtimeAnimatorController=controller;
        root.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Kinematic;
        var trigger=root.AddComponent<CircleCollider2D>();trigger.isTrigger=true;trigger.radius=1.5f;
        var body=root.AddComponent<CapsuleCollider2D>();body.size=new(.5f,.7f);body.offset=new(0,.35f);
        var npc=root.AddComponent<NPC>();npc.currentState=NPC.NPCState.Idle;
        var talk=root.AddComponent<NPC_Talk>();npc.talk=talk;
        var template=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/NPC.prefab").transform.Find("Interacticon");
        var icon=UnityEngine.Object.Instantiate(template.gameObject,root.transform);icon.name="Interacticon";icon.transform.localPosition=new(0,1.3f,0);icon.transform.localScale=Vector3.one*1.5f;icon.SetActive(true);
        var iconRenderer=icon.GetComponent<SpriteRenderer>();iconRenderer.enabled=true;iconRenderer.sortingLayerName="Default";iconRenderer.sortingOrder=2000;talk.interactAnim=icon.GetComponent<Animator>();
        var actor=Store(ScriptableObject.CreateInstance<ActorSO>(),"Farmer Actor");actor.actorName="Bác nông dân";actor.portrait=idle[0];talk.actor=actor;
        var quest=Store(ScriptableObject.CreateInstance<QuestSO>(),"Farm Pumpkin Harvest");quest.questName="Thu hoạch bí ngô";quest.questDescription="Thu hoạch 3 quả bí ngô trong ruộng, rồi quay lại gặp bác nông dân.";quest.questLevel=1;
        quest.objectives=new(){new QuestObjective{description="Thu hoạch 3 bí ngô",requiredAmount=3}};
        quest.rewards=new(){new QuestReward{itemSO=AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Gold.asset"),quantity=50}};
        var serialized=new SerializedObject(quest);serialized.FindProperty("objectives").GetArrayElementAtIndex(0).FindPropertyRelative("target").objectReferenceValue=AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Pumpkin.asset");serialized.ApplyModifiedPropertiesWithoutUndo();
        DialogueSO Dialogue(string name,string text)
        {var d=Store(ScriptableObject.CreateInstance<DialogueSO>(),name);d.lines=new[]{new DialogueLine{speaker=actor,text=text}};return d;}
        var offer=Dialogue("Farmer Harvest Offer","Chào cháu! Bí ngô đã chín rồi. Cháu giúp bác thu hoạch 3 quả ở ruộng phía dưới nhé? Xong việc bác sẽ gửi cháu 50 vàng.");offer.offerQuestOnEnd=quest;
        var thanks=Dialogue("Farmer Harvest Turn In","Bí ngô ngon quá! Cảm ơn cháu đã giúp bác. Đây là 50 vàng phần thưởng.");thanks.requiredCompletedQuests=new[]{quest};thanks.turnInQuestOnEnd=quest;
        var fallback=Dialogue("Farmer Small Talk","Đàn cừu đang ở đồng cỏ phía đông. Cháu nhớ để ý bọn goblin lảng vảng ngoài rào nhé!");
        talk.conversations=new(){offer,fallback,thanks};
    }

    static void ConfigureEntryAndCamera()
    {
        var player=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();player.transform.position=new(-12,6.5f,0);PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
        var sort=player.GetComponent<FarmDepthSort>()??player.gameObject.AddComponent<FarmDepthSort>();sort.target=player.GetComponent<SpriteRenderer>();sort.feetOffset=-.4f;
        var portal=UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p=>p.sceneToLoad=="SampleScene");portal.name="Teleport_Left_To_SampleScene";portal.transform.position=new(-14.5f,6.5f,0);portal.newPlayerPosition=new(27.5f,6.5f);
        var box=portal.GetComponent<BoxCollider2D>();box.enabled=true;box.isTrigger=true;box.offset=Vector2.zero;box.size=new(1,4);
        Prop("Entrance Farm Sign",Full("Entrance Farm Sign Sprite",Sprites+"Deco/17.png"),new(-11,8.2f),.8f);
        var shape=GameObject.FindGameObjectWithTag("Confiner").GetComponent<PolygonCollider2D>();shape.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);shape.transform.localScale=Vector3.one;shape.offset=Vector2.zero;shape.enabled=true;shape.isTrigger=true;shape.pathCount=1;
        shape.SetPath(0,new[]{new Vector2(-16,-10),new(33,-10),new(33,25),new(-16,25)});
        if(PrefabUtility.IsPartOfPrefabInstance(shape)){PrefabUtility.RecordPrefabInstancePropertyModifications(shape);PrefabUtility.RecordPrefabInstancePropertyModifications(shape.transform);}
        foreach(var other in UnityEngine.Object.FindObjectsByType<PolygonCollider2D>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(other!=shape && other.name=="Confiner"){other.enabled=false;other.gameObject.SetActive(false);}
        foreach(var cm in UnityEngine.Object.FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None)){cm.Follow=player.transform;var confiner=cm.GetComponent<CinemachineConfiner2D>();confiner.BoundingShape2D=shape;confiner.InvalidateBoundingShapeCache();PrefabUtility.RecordPrefabInstancePropertyModifications(cm);PrefabUtility.RecordPrefabInstancePropertyModifications(confiner);}
        foreach(var light in UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None)){light.intensity=1;light.color=new(1,.96f,.84f,1);}
        var shopCamera=GameObject.Find("ShopKeeperCamera");if(shopCamera!=null){shopCamera.tag="Untagged";PrefabUtility.RecordPrefabInstancePropertyModifications(shopCamera);}
    }

    static void ValidateLayout()
    {
        var start=new Vector3Int(-12,6);var visited=new HashSet<Vector3Int>{start};var queue=new Queue<Vector3Int>();queue.Enqueue(start);
        while(queue.Count>0){var p=queue.Dequeue();foreach(var d in new[]{Vector3Int.left,Vector3Int.right,Vector3Int.up,Vector3Int.down}){var n=p+d;if(n.x< -14||n.x>30||n.y< -8||n.y>21||collision.HasTile(n)||!visited.Add(n))continue;queue.Enqueue(n);}}
        foreach(var goal in new[]{new Vector3Int(9,12),new(-9,14),new(-4,0),new(18,5),new(24,12),new(21,-5)})if(!visited.Contains(goal))throw new Exception("Unreachable farm area: "+goal);
        Debug.Log($"FARM_LAYOUT PASS: {visited.Count} connected cells, farmer, crop plots, pasture gate, pond bank and mine stairs reachable.");
    }

    static void RenderPreview()
    {
        Directory.CreateDirectory("docs/previews");var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Select(c=>(c,c.enabled)).ToArray();foreach(var pair in canvases)pair.c.enabled=false;
        var obj=new GameObject("Farm Preview",typeof(Camera));var camera=obj.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=18;camera.transform.position=new(8,7,-30);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new(.45f,.6f,.3f);
        var target=new RenderTexture(2300,1600,24);target.Create();camera.targetTexture=target;camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
        var image=new Texture2D(2300,1600,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,2300,1600),0,0);image.Apply();File.WriteAllBytes("docs/previews/sunny-farm.png",image.EncodeToPNG());
        RenderTexture.active=old;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(obj);foreach(var pair in canvases)pair.c.enabled=pair.enabled;
    }
}

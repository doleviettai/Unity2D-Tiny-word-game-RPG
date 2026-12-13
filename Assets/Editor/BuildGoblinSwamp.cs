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

public static class BuildGoblinSwamp
{
    const string ScenePath="Assets/Scenes/SampleScene5.unity";
    const string Folder="Assets/World/GoblinSwamp";
    const string LibraryPath=Folder+"/SwampTileLibrary.asset";
    const string Sprites="Assets/Sprites/";
    static Tile library;
    static Material material;
    static Transform decor;
    static Tilemap ground,road,water,mud,elevation,collision;
    static readonly Dictionary<string,UnityEngine.Object> cache=new();
    static readonly HashSet<Vector3Int> routeCells=new(),wetCells=new(),deckCells=new();
    static readonly Vector2Int[] Route={new(8,20),new(8,16),new(-7,16),new(-7,10),new(10,10),new(10,4),new(-3,4),new(-3,-3),new(24,-3),new(24,0)};
    public static readonly RectInt[] BridgeRects={new(-8,10,2,6),new(-1,10,8,2),new(10,4,2,5),new(2,-3,8,2)};
    static readonly RectInt[] Pools={new(-11,11,9,4),new(0,8,6,5),new(7,5,7,3),new(3,-5,6,5),new(-12,-5,5,4),new(17,13,6,4),new(24,9,5,4),new(-1,18,4,3),new(-10,2,4,4),new(15,5,4,3),new(1,0,3,2)};

    [InitializeOnLoadMethod]
    static void ResumeRequestedBuild()
    {
        const string request="Temp/GoblinSwamp.Build.request";
        if(!File.Exists(request))return;
        File.Delete(request);
        EditorApplication.delayCall+=Build;
    }

    [MenuItem("Tools/World/Build Goblin Swamp (SampleScene5)")]
    public static void Build()
    {
        try
        {
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var old=GameObject.Find("GoblinSwamp");if(old!=null)UnityEngine.Object.DestroyImmediate(old);
            ClearLegacy();SetupAssets();
            var root=new GameObject("GoblinSwamp",typeof(Grid),typeof(SwampSceneActors));root.GetComponent<SwampSceneActors>().swampMaterial=material;
            ground=Map("Moss Grass",root.transform,-1500);road=Map("Winding Earth Path",root.transform,-1400);
            mud=Map("Mud",root.transform,-1300);water=Map("Swamp Pools",root.transform,-1200);
            elevation=Map("Cave Elevation and Stairs",root.transform,-1000);decor=Map("Decor",root.transform,-900).transform;
            collision=Map("Water Cliff and Tree Collision",root.transform,0,true);
            BuildGround();BuildPoolsAndBridges();BuildCave();BuildCamp();BuildTreesAndProps();BuildMud();BuildEnemies();ConfigureEntryAndCamera();ConfigureLights();
            foreach(var c in root.GetComponentsInChildren<TilemapCollider2D>())c.ProcessTilemapChanges();
            foreach(var c in root.GetComponentsInChildren<CompositeCollider2D>())c.GenerateGeometry();
            Validate();
            BuildSwampUprisingQuest.ConfigureSwampScene();
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            RenderPreview();
            // Newly created Light2D shapes update on the next editor frame.
            // Capture again after they have registered with the 2D renderer.
            if(!Application.isBatchMode)EditorApplication.delayCall+=RenderPreview;
            if(SceneView.lastActiveSceneView!=null){var view=SceneView.lastActiveSceneView;view.in2DMode=true;view.LookAt(new(8,7,0),Quaternion.identity,18);}
            Debug.Log("GOBLIN_SWAMP_BUILD PASS: moss swamp, 11 pools, 4 bridges, cliff cave, dense camp, 9 goblins and a 60-health boss, 0.6 global light and orange point lights saved.");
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
        Directory.CreateDirectory(Folder);AssetDatabase.Refresh();library=AssetDatabase.LoadAssetAtPath<Tile>(LibraryPath);
        if(library==null){library=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(library,LibraryPath);}
        foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(LibraryPath))if(asset!=library)UnityEngine.Object.DestroyImmediate(asset,true);
        cache.Clear();routeCells.Clear();wetCells.Clear();deckCells.Clear();
        material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/SwampLitSprites.mat");
        var shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");if(shader==null)throw new Exception("URP 2D lit shader is missing.");
        if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,Folder+"/SwampLitSprites.mat");}else material.shader=shader;
    }
    static T Store<T>(T asset,string name)where T:UnityEngine.Object{asset.name=name;AssetDatabase.AddObjectToAsset(asset,library);return asset;}
    static Tilemap Map(string name,Transform parent,int order,bool solid=false)
    {
        var obj=new GameObject(name,typeof(Tilemap),typeof(TilemapRenderer));obj.transform.SetParent(parent,false);obj.layer=6;
        var r=obj.GetComponent<TilemapRenderer>();r.sharedMaterial=material;r.sortingOrder=order;r.enabled=!solid;
        if(solid){obj.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Static;obj.AddComponent<TilemapCollider2D>().compositeOperation=Collider2D.CompositeOperation.Merge;obj.AddComponent<CompositeCollider2D>().geometryType=CompositeCollider2D.GeometryType.Polygons;}
        return obj.GetComponent<Tilemap>();
    }
    static Sprite Crop(string key,string path,Rect rect,Vector2? pivot=null,bool trim=false,Vector4 border=default)
    {
        if(cache.TryGetValue(key,out var asset))return (Sprite)asset;
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(texture==null)throw new Exception("Missing texture: "+path);
        if(trim)
        {
            var copy=new Texture2D(2,2);copy.LoadImage(File.ReadAllBytes(path));int left=(int)rect.xMax,right=(int)rect.x,bottom=(int)rect.yMax,top=(int)rect.y;
            for(int y=(int)rect.y;y<rect.yMax;y++)for(int x=(int)rect.x;x<rect.xMax;x++)if(copy.GetPixel(x,y).a>.05f){left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y);}
            UnityEngine.Object.DestroyImmediate(copy);if(right>=left)rect=new(left,bottom,right-left+1,top-bottom+1);
        }
        var sprite=Store(Sprite.Create(texture,rect,pivot??new Vector2(.5f,.5f),64,0,SpriteMeshType.FullRect,border),key);cache[key]=sprite;return sprite;
    }
    static Sprite Full(string key,string path){var t=AssetDatabase.LoadAssetAtPath<Texture2D>(path);return Crop(key,path,new(0,0,t.width,t.height),new(.5f,0),true);}
    static Sprite First(string key,string path,int width,int height){var t=AssetDatabase.LoadAssetAtPath<Texture2D>(path);return Crop(key,path,new(0,t.height-height,width,height),new(.5f,0),true);}
    static Tile Tile(string key,Sprite sprite,bool solid=false)
    {if(cache.TryGetValue(key,out var asset))return (Tile)asset;var t=Store(ScriptableObject.CreateInstance<Tile>(),key);t.sprite=sprite;t.colliderType=solid?UnityEngine.Tilemaps.Tile.ColliderType.Grid:UnityEngine.Tilemaps.Tile.ColliderType.None;cache[key]=t;return t;}
    static Tile Solid=>Tile("Swamp Solid",null,true);
    static void Fill(Tilemap map,RectInt rect,Tile tile){for(int y=rect.yMin;y<rect.yMax;y++)for(int x=rect.xMin;x<rect.xMax;x++)map.SetTile(new(x,y),tile);}
    static void Block(RectInt rect)=>Fill(collision,rect,Solid);

    static void BuildGround()
    {
        Fill(ground,new(-20,-14,58,44),Tile("Swamp Grass",Crop("Grass Interior",Sprites+"Terrain/Ground/Tilemap_Flat.png",new(64,128,64,64))));
        ground.color=new Color32(107,127,74,255);
        var earth=Tile("Swamp Earth",Crop("Earth Interior",Sprites+"Terrain/Ground/Tilemap_Flat.png",new(384,128,64,64)));
        for(int i=1;i<Route.Length;i++)
        {
            var a=Route[i-1];var b=Route[i];
            for(int y=Math.Min(a.y,b.y)-1;y<=Math.Max(a.y,b.y)+1;y++)for(int x=Math.Min(a.x,b.x)-1;x<=Math.Max(a.x,b.x)+1;x++)
            {var p=new Vector3Int(x,y);routeCells.Add(p);road.SetTile(p,earth);}
        }
        road.color=new Color32(112,105,70,255);
        for(int x=-15;x<=31;x++){collision.SetTile(new(x,-9),Solid);collision.SetTile(new(x,22),Solid);}
        for(int y=-8;y<=21;y++){collision.SetTile(new(-15,y),Solid);collision.SetTile(new(31,y),Solid);}
    }

    static Sprite[] FoamFrames()
    {var frames=new Sprite[8];for(int i=0;i<8;i++)frames[i]=Crop("Swamp Foam "+i,Sprites+"Terrain/Water/Foam/Foam.png",new(i*192,0,192,192));return frames;}
    static void BuildPoolsAndBridges()
    {
        foreach(var rect in BridgeRects)for(int y=rect.yMin;y<rect.yMax;y++)for(int x=rect.xMin;x<rect.xMax;x++)deckCells.Add(new(x,y));
        var waterTile=Tile("Stagnant Water",Crop("Water Sprite",Sprites+"Terrain/Water/Water.png",new(0,0,64,64)));var foam=FoamFrames();
        foreach(var rect in Pools)for(int y=rect.yMin;y<rect.yMax;y++)for(int x=rect.xMin;x<rect.xMax;x++)
        {if((x==rect.xMin||x==rect.xMax-1)&&(y==rect.yMin||y==rect.yMax-1))continue;wetCells.Add(new(x,y));}
        foreach(var p in wetCells)
        {
            water.SetTile(p,waterTile);if(!deckCells.Contains(p))collision.SetTile(p,Solid);
            if(wetCells.Contains(p+Vector3Int.left)&&wetCells.Contains(p+Vector3Int.right)&&wetCells.Contains(p+Vector3Int.up)&&wetCells.Contains(p+Vector3Int.down))continue;
            var sr=Prop("Swamp Foam",foam[0],new(p.x+.5f,p.y+.5f),1.25f,false);sr.sortingOrder=-1250;sr.color=new(.55f,.7f,.45f,.8f);
            var anim=sr.gameObject.AddComponent<VillageSpriteAnimation>();anim.frames=foam;anim.framesPerSecond=5;anim.phase=(p.x*3+p.y+1000)%8;
        }
        water.color=new(.33f,.5f,.32f,1);
        var horizontal=Crop("Bridge Horizontal",Sprites+"Terrain/Bridge/Bridge_All.png",new(16,192,160,64),border:new Vector4(16,12,16,12));
        var vertical=Crop("Bridge Vertical",Sprites+"Terrain/Bridge/Bridge_All.png",new(0,16,64,160),border:new Vector4(12,16,12,16));
        for(int i=0;i<BridgeRects.Length;i++)
        {
            var rect=BridgeRects[i];bool across=rect.width>rect.height;var sr=Prop("Swamp Bridge "+(i+1),across?horizontal:vertical,new(rect.center.x,rect.center.y),1,false);
            sr.sortingOrder=-1100;sr.drawMode=SpriteDrawMode.Tiled;sr.size=new(rect.width,rect.height);sr.color=new(.7f,.68f,.53f,1);sr.gameObject.layer=6;
            foreach(float side in new[]{-1f,1f}){var rail=sr.gameObject.AddComponent<BoxCollider2D>();rail.offset=across?new Vector2(0,side*1.05f):new(side*1.05f,0);rail.size=across?new Vector2(rect.width-2,.1f):new(.1f,rect.height-2);}
        }
    }

    static SpriteRenderer Prop(string name,Sprite sprite,Vector2 p,float scale=1,bool depth=true)
    {
        var obj=new GameObject(name,typeof(SpriteRenderer));obj.transform.SetParent(decor,false);obj.transform.position=p;obj.transform.localScale=Vector3.one*scale;
        var sr=obj.GetComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;sr.color=new(.8f,.86f,.68f,1);sr.sortingOrder=1000-Mathf.RoundToInt((p.y-.2f)*16);
        if(depth){var sort=obj.AddComponent<SwampPresentation>();sort.target=sr;sort.swampMaterial=material;sort.feetOffset=-.2f;}return sr;
    }

    static void BuildCave()
    {
        const string path=Sprites+"Terrain/Ground/Tilemap_Elevation.png";
        for(int y=-1;y<=7;y++)for(int x=20;x<=30;x++)
        {
            int tx=x==20?0:x==30?2:1,ty=y==7?0:y==2?2:y<=1?3:1;
            elevation.SetTile(new(x,y),Tile($"Cave Cliff {tx}-{ty}",Crop($"Cave Cliff Sprite {tx}-{ty}",path,new(tx*64,448-ty*64,64,64))));
        }
        elevation.color=new(.48f,.58f,.47f,1);
        var stair=Tile("Cave Stone Stairs",Crop("Cave Stair Sprite",path,new(64,0,64,64)));
        for(int y=-1;y<=1;y++)for(int x=24;x<=25;x++)elevation.SetTile(new(x,y),stair);
        for(int x=20;x<=30;x++){collision.SetTile(new(x,7),Solid);if(x!=24&&x!=25)collision.SetTile(new(x,-1),Solid);}
        for(int y=0;y<=6;y++){collision.SetTile(new(20,y),Solid);collision.SetTile(new(30,y),Solid);}
        var cave=Prop("Goblin Cave Entrance",First("Cave Mouth",Sprites+"Enemy Pack/Enemies/Caveborn/Cave/Cave_Idle.png",192,192),new(25,1.5f),2.1f);
        cave.color=new(.65f,.73f,.59f,1);Block(new(23,3,4,2));
    }

    static void BuildCamp()
    {
        var house=Full("Swamp Goblin House",Sprites+"Factions/Goblins/Buildings/Wood_House/Goblin_House.png");
        foreach(var p in new[]{new Vector2(16,-5.8f),new(20,-6.3f),new(16,.2f)}){Prop("Swamp Camp - Goblin House",house,p,1.2f);Block(new(Mathf.FloorToInt(p.x)-1,Mathf.FloorToInt(p.y),2,1));}
        Prop("Swamp Camp - Wood Tower",First("Swamp Tower",Sprites+"Factions/Goblins/Buildings/Wood_Tower/Wood_Tower_Purple.png",256,192),new(28,-5.4f),1.3f);Block(new(27,-6,2,2));
        var barrel=First("Swamp Barrel",Sprites+"Factions/Goblins/Troops/Barrel/Purple/Barrel_Purple.png",128,128);
        foreach(var p in new Vector2[]{new(14,-5.5f),new(14.6f,-5),new(18,-6),new(18.8f,-6),new(28.5f,.3f),new(29,-.1f),new(27,-7),new(17.8f,.4f),new(22,-6.4f)})Prop("Swamp Camp - Barrel",barrel,p,.8f);
        var tnt=First("Swamp TNT",Sprites+"Factions/Goblins/Troops/TNT/Purple/TNT_Purple.png",192,192);
        foreach(var p in new Vector2[]{new(15,-.5f),new(22,-5.7f),new(28,-.1f)})Prop("Swamp Camp - TNT Supplies",tnt,p,.95f);
    }

    static void Tree(Vector2 p,float scale=.85f)
    {
        var cell=new Vector3Int(Mathf.FloorToInt(p.x),Mathf.FloorToInt(p.y));if(routeCells.Contains(cell)||deckCells.Contains(cell))return;
        Prop("Dark Swamp Tree",Crop("Swamp Tree",Sprites+"Resources/Trees/Tree.png",new(0,384,192,192),new(.5f,0),true),p,scale).color=new(.34f,.42f,.3f,1);
        collision.SetTile(cell,Solid);
    }
    static void BuildTreesAndProps()
    {
        for(int x=-14;x<=30;x++)
        {Tree(new(x+.5f,20.2f));Tree(new(x+.5f,21.1f));Tree(new(x+.5f,-8.3f));if(x<13)Tree(new(x+.5f,-7.2f),.8f);}
        for(int y=-7;y<=19;y+=2){Tree(new(-13.6f,y));Tree(new(30.2f,y));}
        foreach(var p in new Vector2[]{new(-11,18),new(-10,17),new(-4,15),new(-2,14),new(14,18),new(16,17),new(22,19),new(25,17),new(18,10),new(20,8),new(-11,7),new(-12,0),new(-9,-1),new(4,6),new(2,5),new(5,2),new(15,3),new(17,3),new(29,8)})Tree(p,.8f);
        var mushroom=Full("Swamp Mushroom",Sprites+"Deco/03.png");var bone=Full("Swamp Bones",Sprites+"Deco/14.png");
        var skull=Crop("Swamp Skull",Sprites+"Enemy Pack/Enemies/Skull/Skull_Idle.png",new(84,92,31,36),new(.5f,0));
        var warning=Full("Swamp Skull Sign",Sprites+"Deco/16.png");
        foreach(var p in new Vector2[]{new(6,17.5f),new(-6,15),new(-4,11),new(9,12.5f),new(13,8.5f),new(-1,5),new(-5,1),new(0,-4),new(11,-1),new(18,2),new(29,-7)})Prop("Swamp Mushroom Cluster",mushroom,p,1);
        foreach(var p in new Vector2[]{new(-9,9),new(9,3),new(-2,-4.8f),new(13,-4),new(17,-4.7f),new(22,-2),new(26,-3.5f),new(26,2)})Prop("Bones in Swamp",bone,p,1.1f);
        foreach(var p in new Vector2[]{new(-6,7),new(0,3),new(14,-1),new(23,-5),new(28,2)})Prop("Swamp Skull",skull,p,1.05f);
        foreach(var p in new Vector2[]{new(6,19),new(13,2),new(22,-.6f)})Prop("Swamp Danger Sign",warning,p,.85f);
        var rock=Full("Swamp Rock",Sprites+"Deco/06.png");
        foreach(var p in new Vector2[]{new(-12,15),new(-2,16),new(5,14),new(15,13),new(28,15),new(-11,-6),new(0,-6),new(12,-6),new(18,4),new(29,6)})Prop("Swamp Rock",rock,p,1.1f);
    }

    static void BuildMud()
    {
        var tile=Tile("Mud Soil",Crop("Mud Soil Sprite",Sprites+"Terrain/Ground/Tilemap_Flat.png",new(384,128,64,64)));
        mud.color=new(.29f,.27f,.16f,1);
        foreach(var rect in new[]{new RectInt(2,14,3,2),new(-4,0,3,2),new(12,-4,3,3)})
        {
            Fill(mud,rect,tile);var obj=new GameObject("Mud Zone - Placeholder",typeof(BoxCollider2D),typeof(SwampMudZone));obj.transform.SetParent(decor,false);obj.transform.position=new(rect.center.x,rect.center.y,0);var trigger=obj.GetComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=new(rect.width,rect.height);
        }
    }

    static void BuildEnemies()
    {
        var old=UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsInactive.Include,FindObjectsSortMode.InstanceID).ToList();if(old.Count==0)throw new Exception("No existing goblin template.");
        while(old.Count<10)old.Add(UnityEngine.Object.Instantiate(old[0],old[0].transform.parent));
        Vector2[] p={new(-7,8),new(11,3),new(0,-3),new(14,-2),new(17,-2),new(19,-4),new(21,-2),new(26,-3),new(28,-2),new(24,-2.3f)};
        for(int i=0;i<old.Count;i++)
        {
            var enemy=old[i];enemy.gameObject.SetActive(i<10);if(i>=10)continue;bool boss=i==9;
            enemy.name=boss?"Swamp Boss - Goblin Chief":"Swamp Goblin "+(i+1);enemy.transform.position=p[i];enemy.transform.localScale=new(boss?-1.7f:-1, boss?1.7f:1,1);
            enemy.speed=boss?1.4f:1.8f;enemy.playerDetectRange=boss?4.5f:3.2f;enemy.attackRange=boss?1.6f:1.2f;enemy.attackCooldown=boss?1.5f:2;
            var hp=enemy.GetComponent<Enemy_Health>();hp.maxHealth=boss?60:8;hp.currentHealth=hp.maxHealth;hp.expReward=boss?50:5;
            var combat=enemy.GetComponent<Enemy_Combat>();combat.damage=boss?3:1;combat.weaponRange=boss?1.2f:.8f;
            var sr=enemy.GetComponent<SpriteRenderer>();sr.enabled=true;sr.sharedMaterial=material;sr.color=boss?new Color(1,.8f,.63f,1):new(.86f,.92f,.75f,1);sr.sortingLayerName="Default";sr.sortingOrder=1000-Mathf.RoundToInt((p[i].y-.4f)*16);
            var look=enemy.GetComponent<SwampPresentation>()??enemy.gameObject.AddComponent<SwampPresentation>();look.target=sr;look.swampMaterial=material;look.feetOffset=-.4f;
        }
    }

    static void ConfigureEntryAndCamera()
    {
        var player=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();player.transform.position=new(8,18.5f,0);PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
        var look=player.GetComponent<SwampPresentation>()??player.gameObject.AddComponent<SwampPresentation>();look.target=player.GetComponent<SpriteRenderer>();look.swampMaterial=material;look.feetOffset=-.4f;
        var gate=UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p=>p.sceneToLoad=="SampleScene");gate.name="Teleport_Up_To_SampleScene";gate.transform.position=new(8,21,0);gate.newPlayerPosition=new(8,-5.5f);
        var trigger=gate.GetComponent<BoxCollider2D>();trigger.enabled=true;trigger.isTrigger=true;trigger.offset=Vector2.zero;trigger.size=new(3,1);
        var shape=GameObject.FindGameObjectWithTag("Confiner").GetComponent<PolygonCollider2D>();shape.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);shape.transform.localScale=Vector3.one;shape.offset=Vector2.zero;shape.enabled=true;shape.isTrigger=true;shape.pathCount=1;
        shape.SetPath(0,new[]{new Vector2(-16,-11),new(34,-11),new(34,25),new(-16,25)});
        if(PrefabUtility.IsPartOfPrefabInstance(shape)){PrefabUtility.RecordPrefabInstancePropertyModifications(shape);PrefabUtility.RecordPrefabInstancePropertyModifications(shape.transform);}
        foreach(var other in UnityEngine.Object.FindObjectsByType<PolygonCollider2D>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(other!=shape && other.name=="Confiner"){other.enabled=false;other.gameObject.SetActive(false);}
        foreach(var cm in UnityEngine.Object.FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None)){cm.Follow=player.transform;var c=cm.GetComponent<CinemachineConfiner2D>();c.BoundingShape2D=shape;c.InvalidateBoundingShapeCache();PrefabUtility.RecordPrefabInstancePropertyModifications(cm);PrefabUtility.RecordPrefabInstancePropertyModifications(c);}
        var shopCamera=GameObject.Find("ShopKeeperCamera");if(shopCamera!=null){shopCamera.tag="Untagged";PrefabUtility.RecordPrefabInstancePropertyModifications(shopCamera);}
    }

    static void AllLayers(Light2D light)
    {
        var obj=new SerializedObject(light);var layers=obj.FindProperty("m_ApplyToSortingLayers");if(layers==null)return;
        var values=SortingLayer.layers;layers.arraySize=values.Length;for(int i=0;i<values.Length;i++)layers.GetArrayElementAtIndex(i).intValue=values[i].id;obj.ApplyModifiedPropertiesWithoutUndo();
    }
    static void ConfigureLights()
    {
        foreach(var light in UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None)){if(light.lightType!=Light2D.LightType.Global)continue;light.intensity=.6f;light.color=new(.86f,.94f,.78f,1);AllLayers(light);}
        foreach(var pair in new[]{("Cave Orange Point Light",new Vector2(25,.4f)),("Camp Orange Point Light",new Vector2(16,-4.5f)),("Tower Orange Point Light",new Vector2(28,-4))})
        {
            var obj=new GameObject(pair.Item1,typeof(Light2D));obj.transform.SetParent(decor,false);obj.transform.position=new(pair.Item2.x,pair.Item2.y,-1);
            var light=obj.GetComponent<Light2D>();light.lightType=Light2D.LightType.Point;light.color=new(1,.38f,.08f,1);light.intensity=1.8f;light.pointLightOuterRadius=4.8f;light.pointLightInnerRadius=.6f;light.pointLightOuterAngle=360;light.pointLightInnerAngle=360;light.falloffIntensity=.65f;AllLayers(light);
        }
    }

    static void Validate()
    {
        var start=new Vector3Int(8,18);var visited=new HashSet<Vector3Int>{start};var q=new Queue<Vector3Int>();q.Enqueue(start);
        while(q.Count>0){var p=q.Dequeue();foreach(var d in new[]{Vector3Int.left,Vector3Int.right,Vector3Int.up,Vector3Int.down}){var n=p+d;if(n.x< -14||n.x>30||n.y< -8||n.y>21||collision.HasTile(n)||!visited.Add(n))continue;q.Enqueue(n);}}
        foreach(var goal in new[]{new Vector3Int(-7,16),new(-7,10),new(10,10),new(10,4),new(-3,4),new(-3,-3),new(24,-3),new(24,1),new(8,21)})if(!visited.Contains(goal))throw new Exception("Unreachable swamp goal: "+goal);
        Debug.Log($"SWAMP_LAYOUT PASS: {visited.Count} connected cells; all 4 bridges, cave approach and top portal reachable.");
    }

    static void RenderPreview()
    {
        Directory.CreateDirectory("docs/previews");var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Select(c=>(c,c.enabled)).ToArray();foreach(var pair in canvases)pair.c.enabled=false;
        var player=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>().GetComponent<SpriteRenderer>();var saved=player.sharedMaterial;player.sharedMaterial=material;
        var obj=new GameObject("Swamp Preview",typeof(Camera));var camera=obj.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=18;camera.transform.position=new(8,7,-30);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new(.12f,.17f,.1f);
        var target=new RenderTexture(2300,1600,24);target.Create();camera.targetTexture=target;camera.Render();var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(2300,1600,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,2300,1600),0,0);image.Apply();File.WriteAllBytes("docs/previews/goblin-swamp.png",image.EncodeToPNG());RenderTexture.active=old;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(obj);player.sharedMaterial=saved;foreach(var pair in canvases)pair.c.enabled=pair.enabled;
    }
}

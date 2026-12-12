using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
public static class VerifySunnyFarm
{
    const string Key="VerifySunnyFarm.Running";
    static int stage,index;
    static double readyAt,deadline;
    static Rigidbody2D player;
    static Tilemap walls;
    static Vector3Int current;
    static StringBuilder report;
    static VillageSheep[] sheep;
    static Vector3[] sheepStart;
    static readonly Vector2[] CameraPoints={new(-12,6.5f),new(-8.5f,14.5f),new(9.5f,12.5f),new(18.5f,5.5f),new(24.5f,12.5f),new(21.5f,-5.5f)};
    static VerifySunnyFarm()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if(SessionState.GetBool(Key,false))Poll();
    }

    [MenuItem("Tools/World/Verify Sunny Farm %#F8")]
    public static void Run()
    {
        if(!Application.isBatchMode && EditorApplication.isPlaying)throw new Exception("Stop Play Mode first.");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene4.unity");
        SessionState.SetBool(Key,true);Poll();EditorApplication.isPlaying=true;
    }
    static void Poll(){stage=0;index=0;report=new();EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
    static void Require(bool test,string message){if(!test)throw new Exception(message);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try
        {
            double now=EditorApplication.timeSinceStartup;
            if(stage==0){deadline=now+90;readyAt=now+2;stage=1;return;}
            Require(now<deadline,"Farm test timed out at stage "+stage);if(now<readyAt)return;
            if(stage==1)
            {
                player=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>().GetComponent<Rigidbody2D>();
                Require(Vector2.Distance(player.position,new(-12,6.5f))<.5f,"Incorrect farm spawn.");
                foreach(var script in player.GetComponents<MonoBehaviour>())if(script.GetType().Name=="Player"||script is PlayerMovement)script.enabled=false;
                var enemies=UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None);Require(enemies.Length==3,"Expected 3 perimeter goblins.");
                foreach(var enemy in enemies)
                {
                    Require(Vector2.Distance(enemy.transform.position,player.position)>20,"Goblin too close to entry.");
                    Require(enemy.transform.position.x>20 && enemy.transform.position.y<5,"Goblin left southeast perimeter.");
                    var target=enemy.GetComponent<QuestEnemyTarget>();
                    Require(target!=null && target.enemyGroupId==BuildPeaceForTheFlockQuest.EnemyGroup,"Sheep Thief Goblin missing QuestEnemyTarget.");
                    enemy.enabled=false;enemy.GetComponent<Rigidbody2D>().simulated=false;
                }
                sheep=GameObject.Find("SunnyFarm").GetComponentsInChildren<VillageSheep>();Require(sheep.Length==7,"Expected 7 sheep.");sheepStart=sheep.Select(s=>s.transform.position).ToArray();
                walls=GameObject.Find("SunnyFarm/Collision").GetComponent<Tilemap>();
                Physics2D.simulationMode=SimulationMode2D.Script;current=new(-12,6);Place(new(-11.5f,6.5f));
                WalkTo(new(9,12));
                var farmer=GameObject.Find("Farmer - Quest Giver").GetComponent<NPC>();
                Require(farmer.currentState==NPC.NPCState.Talk,"Farmer interaction trigger did not detect player.");
                var talk=farmer.GetComponent<NPC_Talk>();Require(talk.interactAnim!=null,"Farmer Interacticon missing.");
                Require(talk.conversations.Count==5 && talk.conversations.All(d=>d!=null && d.offerQuestOnEnd==null && d.turnInQuestOnEnd==null),"Farmer should use board-only flock quest dialogues.");
                CompleteDialogue(talk.conversations[0],talk);
                var pumpkin=AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Scripts/Inventory & Shop/ItemSOs/Pumpkin.asset");
                int beforePumpkins=InventoryManager.Instance.GetItemQuantity(pumpkin);
                WalkTo(new(-9,14));
                foreach(var p in BuildSunnyFarm.HarvestPositions)WalkTo(new(Mathf.FloorToInt(p.x),Mathf.FloorToInt(p.y)));
                Require(InventoryManager.Instance.GetItemQuantity(pumpkin)>=beforePumpkins+3,"Could not pick up 3 normal field pumpkins.");
                WalkTo(new(18,5));WalkTo(new(24,12));WalkTo(new(21,-5));
                WalkTo(new(21,-2));WalkTo(new(29,0));WalkTo(new(29,4));
                Place(new(22.5f,9.4f));for(int i=0;i<25;i++){player.linearVelocity=Vector2.up*6;Physics2D.Simulate(.02f);}player.linearVelocity=Vector2.zero;
                Require(player.position.y<10,"Player crossed closed pasture fence.");
                Place(new(24.5f,13.4f));for(int i=0;i<25;i++){player.linearVelocity=Vector2.up*6;Physics2D.Simulate(.02f);}player.linearVelocity=Vector2.zero;
                Require(player.position.y<14,"Player walked into the pond.");
                Physics2D.simulationMode=SimulationMode2D.FixedUpdate;
                report.AppendLine("PHYSICS/NPC PASS: actual player reached farmer, all 3 normal field pumpkins, mine stairs, pasture opening, pond bank and goblin edge; fence and pond block movement; 3 Sheep Thief Goblins tagged for flock quest.");
                Place(CameraPoints[0]);readyAt=now+3;stage=2;
            }
            else if(stage==2)
            {
                CheckCamera();
                if(++index<CameraPoints.Length){Place(CameraPoints[index]);readyAt=now+3;}
                else
                {
                    for(int i=0;i<sheep.Length;i++)
                    {
                        var p=sheep[i].transform.position;Require(p.x>=19 && p.x<=27 && p.y>=1 && p.y<=8.7f,"Sheep escaped fenced pasture.");
                    }
                    Require(sheep.Where((s,i)=>Vector3.Distance(s.transform.position,sheepStart[i])>.1f).Count()>=5,"Sheep did not roam.");
                    report.AppendLine("SHEEP PASS: 7 sheep stayed within pasture; at least 5 changed position during real-time camera test.");
                    Place(new(-14.5f,6.5f));readyAt=now+3;stage=3;
                }
            }
            else if(stage==3)
            {
                Require(SceneManager.GetActiveScene().name=="SampleScene","Farm left exit did not return to hub.");Require(Vector2.Distance(player.position,new(27.5f,6.5f))<.6f,"Incorrect hub arrival.");CheckCamera();
                var gate=UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p=>p.sceneToLoad=="SampleScene4");Place(gate.GetComponent<Collider2D>().bounds.center);readyAt=now+3;stage=4;
            }
            else if(stage==4)
            {
                Require(SceneManager.GetActiveScene().name=="SampleScene4","Hub east gate did not return to farm.");Require(Vector2.Distance(player.position,new(-12,6.5f))<.6f,"Incorrect farm return position.");Require(player.GetComponent<FarmDepthSort>()!=null,"Persistent player lost farm sorting.");CheckCamera();
                Finish(true,"Farm layout, physical routes, farmer dialogues, field pumpkins, 3 sheep thief goblins, 7 sheep, camera and hub round trip verified.");
            }
        }
        catch(Exception e){Debug.LogException(e);Finish(false,e.Message);}
    }
    static void CompleteDialogue(DialogueSO dialogue,NPC_Talk npc)
    {
        var manager=GameManager.Instance.Dialogue;manager.StartDialogue(dialogue,npc);
        Require(manager.isDialogueActive,"Could not start farmer dialogue.");
        for(int i=0;i<8 && manager.isDialogueActive;i++)manager.AdvanceDialogue();
    }
    static void Place(Vector2 p){player.linearVelocity=Vector2.zero;player.position=p;Physics2D.SyncTransforms();}
    static List<Vector3Int> Path(Vector3Int goal)
    {
        var q=new Queue<Vector3Int>();var prev=new Dictionary<Vector3Int,Vector3Int>{{current,current}};q.Enqueue(current);
        while(q.Count>0){var p=q.Dequeue();if(p==goal)break;foreach(var d in new[]{Vector3Int.left,Vector3Int.right,Vector3Int.up,Vector3Int.down}){var n=p+d;if(n.x< -14||n.x>30||n.y< -8||n.y>21||walls.HasTile(n)||prev.ContainsKey(n))continue;prev[n]=p;q.Enqueue(n);}}
        Require(prev.ContainsKey(goal),"No farm route to "+goal);var result=new List<Vector3Int>();for(var p=goal;p!=current;p=prev[p])result.Add(p);result.Reverse();return result;
    }
    static void WalkTo(Vector3Int goal)
    {
        foreach(var p in Path(goal))
        {
            Vector2 target=new(p.x+.5f,p.y+.5f);
            for(int i=0;i<100 && Vector2.Distance(player.position,target)>.015f;i++){player.linearVelocity=Vector2.ClampMagnitude((target-player.position)/.02f,5);Physics2D.Simulate(.02f);}player.linearVelocity=Vector2.zero;
            Require(Vector2.Distance(player.position,target)<.08f,$"Player blocked towards {target} at {player.position}");
        }
        current=goal;
    }
    static void CheckCamera()
    {
        var cm=UnityEngine.Object.FindFirstObjectByType<CinemachineCamera>();var viewport=Camera.main.WorldToViewportPoint(player.position);report.AppendLine($"CAMERA {SceneManager.GetActiveScene().name}: player={player.position}, viewport={viewport}");
        Require(cm.Follow==player.transform,"Camera lost player.");Require(viewport.z>0 && viewport.x>.08f && viewport.x<.92f && viewport.y>.08f && viewport.y<.92f,"Player left camera view.");
    }
    static void Finish(bool pass,string message)
    {
        report.AppendLine((pass?"PASS: ":"FAIL: ")+message);Directory.CreateDirectory("Logs");File.WriteAllText("Logs/sunny-farm-test.txt",report.ToString());
        SessionState.SetBool(Key,false);SessionState.SetInt(Key+".Exit",pass?0:1);EditorApplication.update-=Tick;Physics2D.simulationMode=SimulationMode2D.FixedUpdate;
        EditorApplication.isPlaying=false;Debug.Log("SUNNY_FARM_TEST "+(pass?"PASS: ":"FAIL: ")+message);
    }
    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        int exitCode=SessionState.GetInt(Key+".Exit",-1);
        if(state!=PlayModeStateChange.EnteredEditMode || exitCode<0)return;
        SessionState.EraseInt(Key+".Exit");
        if(Application.isBatchMode)EditorApplication.Exit(exitCode);
    }
}

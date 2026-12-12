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
public static class VerifyCoastalIslands
{
    const string Key="VerifyCoastalIslands.Running";
    static int stage, gold, cameraIndex;
    static Rigidbody2D player;
    static Tilemap walls;
    static Vector3Int current;
    static double readyAt, deadline;
    static StringBuilder report;
    static readonly Vector2[] CameraPoints={new(28,15),new(16,12.5f),new(11,26.5f),new(4,-3),new(-13,-4)};

    static VerifyCoastalIslands(){if(SessionState.GetBool(Key,false))Poll();}

    [MenuItem("Tools/World/Verify Coastal Islands")]
    public static void Run()
    {
        if(!Application.isBatchMode && EditorApplication.isPlaying)throw new Exception("Stop Play Mode first.");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene2.unity");
        SessionState.SetBool(Key,true);Poll();EditorApplication.isPlaying=true;
    }

    static void Poll(){stage=0;gold=0;cameraIndex=0;report=new();EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
    static void Require(bool test,string message){if(!test)throw new Exception(message);}

    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try
        {
            double now=EditorApplication.timeSinceStartup;
            if(stage==0){readyAt=now+2;deadline=now+90;stage=1;return;}
            Require(now<deadline,"Coastal play test timed out at stage "+stage);
            if(now<readyAt)return;
            if(stage==1)
            {
                player=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>().GetComponent<Rigidbody2D>();
                Require(Vector2.Distance(player.position,new(28,15))<.5f,"Incorrect scene entry position.");
                DisableMovement();
                walls=GameObject.Find("CoastalIslands/Water and Cliff Collision").GetComponent<Tilemap>();
                Require(UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None).Length==4,"Expected four active bridge guards.");
                Loot.OnItemLooted+=CountGold;
                var shipment=AssetDatabase.LoadAssetAtPath<QuestSO>(BuildLostShipmentQuest.QuestPath);
                QuestManager.Instance.AcceptQuest(shipment);
                Physics2D.simulationMode=SimulationMode2D.Script;
                // The real player collider must stop when attempting to leave
                // either side of all four bridges.
                foreach(var rail in new[]{(new Vector2(21,13),Vector2.up),(new Vector2(11,20),Vector2.right),(new Vector2(5,2),Vector2.right),(new Vector2(-6,-3),Vector2.up)})
                    foreach(float side in new[]{-1f,1f})CheckRail(rail.Item1,rail.Item2*side);
                Place(new(28.5f,15.5f));current=new(28,15);
                // Traverse every island and all four bridges using Rigidbody2D
                // movement and physics, including the two-row staircase.
                foreach(var target in new[]{new Vector3Int(10,10),new(11,26),new(1,-3),new(-13,-4)})WalkTo(target);
                for(int i=0;i<10;i++)Physics2D.Simulate(.02f);
                Require(UnityEngine.Object.FindFirstObjectByType<QuestSupplyChest>().IsOpen,"Supply chest did not open.");
                Require(InventoryManager.Instance.GetItemQuantity(shipment.objectives[0].targetItem)==1,"Chest must grant exactly one supply parcel.");
                Require(gold==0,"Supply chest must not grant gold; received "+gold);
                // Ground-to-water movement is blocked away from bridges too.
                CheckShore();
                Physics2D.simulationMode=SimulationMode2D.FixedUpdate;
                report.AppendLine("PHYSICS PASS: four bridges in both directions at their edges; all five islands, stairs and supply chest traversed with actual player collider; water blocks shore exit; one parcel and no gold received.");
                Place(CameraPoints[0]);readyAt=now+3;stage=2;
            }
            else if(stage==2)
            {
                CheckCamera();
                if(++cameraIndex<CameraPoints.Length){Place(CameraPoints[cameraIndex]);readyAt=now+3;}
                else
                {
                    Place(new(-16,-5));readyAt=now+3;stage=3;
                }
            }
            else if(stage==3)
            {
                Require(SceneManager.GetActiveScene().name=="SampleScene","Far-island portal did not reach hub.");
                Require(Vector2.Distance(player.position,new(-13,12))<.6f,"Wrong return location in hub.");
                CheckCamera();
                var gate=UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p=>p.sceneToLoad=="SampleScene2");
                // The hub's west trigger is offset from its GameObject origin.
                Place(gate.GetComponent<Collider2D>().bounds.center);readyAt=now+3;stage=4;
            }
            else if(stage==4)
            {
                Require(SceneManager.GetActiveScene().name=="SampleScene2","Hub west gate did not reach islands.");
                Require(Vector2.Distance(player.position,new(28,15))<.6f,"Wrong island return position.");
                Require(player.GetComponent<IslandDepthSort>()!=null,"Persistent player lost island depth sorting.");
                CheckCamera();
                report.AppendLine("TELEPORT PASS: far island -> hub -> entry island, correct persistent player and camera follow.");
                Finish(true,"Five islands, bridge/water collisions, stairs, loot, camera and round-trip portals verified.");
            }
        }
        catch(Exception e){Debug.LogException(e);Finish(false,e.Message);}
    }

    static void DisableMovement()
    {
        foreach(var c in player.GetComponents<MonoBehaviour>())if(c.GetType().Name=="Player"||c is PlayerMovement)c.enabled=false;
        foreach(var enemy in UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None))
        {enemy.enabled=false;enemy.GetComponent<Rigidbody2D>().simulated=false;}
    }
    static void CountGold(ItemSO item,int amount){if(item.name=="Gold")gold+=amount;}
    static void Place(Vector2 p){player.linearVelocity=Vector2.zero;player.position=p;Physics2D.SyncTransforms();}

    static void CheckRail(Vector2 center,Vector2 direction)
    {
        Place(center);
        for(int i=0;i<30;i++){player.linearVelocity=direction*6;Physics2D.Simulate(.02f);}
        player.linearVelocity=Vector2.zero;
        Require(Vector2.Dot(player.position-center,direction)<1.05f,"Player escaped bridge into water at "+center+" towards "+direction);
    }

    static void CheckShore()
    {
        Place(new(-15.5f,-7.4f));
        for(int i=0;i<30;i++){player.linearVelocity=Vector2.down*6;Physics2D.Simulate(.02f);}
        player.linearVelocity=Vector2.zero;
        Require(player.position.y> -8.1f,"Player walked off sand into water.");
    }

    static List<Vector3Int> Path(Vector3Int goal)
    {
        var q=new Queue<Vector3Int>();var prev=new Dictionary<Vector3Int,Vector3Int>{{current,current}};q.Enqueue(current);
        while(q.Count>0)
        {
            var p=q.Dequeue();if(p==goal)break;
            foreach(var d in new[]{Vector3Int.left,Vector3Int.right,Vector3Int.up,Vector3Int.down})
            {var n=p+d;if(n.x< -24||n.x>38||n.y< -12||n.y>34||walls.HasTile(n)||prev.ContainsKey(n))continue;prev[n]=p;q.Enqueue(n);}
        }
        Require(prev.ContainsKey(goal),"No walkable path to "+goal);var path=new List<Vector3Int>();
        for(var p=goal;p!=current;p=prev[p])path.Add(p);path.Reverse();return path;
    }

    static void WalkTo(Vector3Int goal)
    {
        foreach(var p in Path(goal))Drive(new(p.x+.5f,p.y+.5f));current=goal;
    }
    static void Drive(Vector2 target)
    {
        for(int i=0;i<100 && Vector2.Distance(player.position,target)>.015f;i++)
        {player.linearVelocity=Vector2.ClampMagnitude((target-player.position)/.02f,5);Physics2D.Simulate(.02f);}
        player.linearVelocity=Vector2.zero;
        Require(Vector2.Distance(player.position,target)<.08f,$"Player blocked en route to {target} at {player.position}");
    }
    static void CheckCamera()
    {
        var camera=Camera.main;var cm=UnityEngine.Object.FindFirstObjectByType<CinemachineCamera>();
        var viewport=camera.WorldToViewportPoint(player.position);
        report.AppendLine($"CAMERA {SceneManager.GetActiveScene().name}: player={player.position}, camera={camera.transform.position}, viewport={viewport}");
        Require(cm.Follow==player.transform,"Camera stopped following persistent player.");
        Require(viewport.z>0 && viewport.x>.08f && viewport.x<.92f && viewport.y>.08f && viewport.y<.92f,"Player left camera view.");
    }
    static void Finish(bool pass,string message)
    {
        report.AppendLine((pass?"PASS: ":"FAIL: ")+message);Directory.CreateDirectory("Logs");File.WriteAllText("Logs/coastal-playtest.txt",report.ToString());
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Loot.OnItemLooted-=CountGold;Physics2D.simulationMode=SimulationMode2D.FixedUpdate;
        bool batch=Application.isBatchMode;EditorApplication.isPlaying=false;
        Debug.Log("COASTAL_TEST "+(pass?"PASS: ":"FAIL: ")+message);
        if(batch)EditorApplication.delayCall+=()=>EditorApplication.Exit(pass?0:1);
    }
}

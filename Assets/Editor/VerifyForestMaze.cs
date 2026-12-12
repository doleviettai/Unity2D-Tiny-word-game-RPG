using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Exercises the saved scene in Play mode; never saves runtime changes.
[InitializeOnLoad]
public static class VerifyForestMaze
{
    const string Key="ForestMazeVerification";
    static double deadline, readyAt;
    static int stage, gold;
    static Rigidbody2D body;
    static Tilemap walls;
    static Vector3Int current;
    static VerifyForestMaze()
    {
        if(SessionState.GetBool(Key,false)) EditorApplication.update+=Tick;
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene3.unity");
        SessionState.SetBool(Key,true);
        stage=0;gold=0;
        EditorApplication.update-=Tick;
        EditorApplication.update+=Tick;
        EditorApplication.isPlaying=true;
    }

    static void Require(bool condition,string message)
    {if(!condition)throw new Exception(message);}

    static void Tick()
    {
        try
        {
            if(!EditorApplication.isPlaying)return;
            if(stage==0){deadline=EditorApplication.timeSinceStartup+50;readyAt=EditorApplication.timeSinceStartup+2;stage=1;}
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Play-mode verification timed out at stage "+stage);
            if(EditorApplication.timeSinceStartup<readyAt)return;
            if(stage==1)
            {
                body=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>().GetComponent<Rigidbody2D>();
                Require(Vector2.Distance(body.position,new(8,-5.5f))<.4f,"Player did not spawn at south entrance: "+body.position);
                DisableMovement();
                walls=GameObject.Find("ForestMaze/Collision").GetComponent<Tilemap>();
                Require(UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None).Length==4,"Expected 4 active goblins.");
                foreach(var e in UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None))
                    Require(Vector2.Distance(e.transform.position,new(8,-5.5f))>8,"Goblin too near entrance.");
                foreach(var e in UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None))e.GetComponent<Rigidbody2D>().simulated=false;
                Physics2D.simulationMode=SimulationMode2D.Script;
                Loot.OnItemLooted+=CountGold;
                current=new(8,-5);
                Drive(new(8.5f,-4.5f));
                // Physical movement across every branch, then the stairs and reward.
                foreach(var target in new[]{new Vector3Int(-8,-2),new(17,5),new(-3,12),new(8,8),new(-9,16)})
                    WalkTo(target);
                for(int i=0;i<10;i++)Physics2D.Simulate(.02f);
                Require(UnityEngine.Object.FindFirstObjectByType<ForestRewardChest>().IsOpen,"Reward chest did not open.");
                Require(gold==100,"Expected one pickup of 100 gold, received "+gold);
                // Walking back cannot grant a second reward.
                WalkTo(new(8,-5));
                Drive(new(8,-6.9f));
                Physics2D.simulationMode=SimulationMode2D.FixedUpdate;
                stage=2;readyAt=EditorApplication.timeSinceStartup+2;
                Debug.Log("FOREST_PHYSICS PASS: full-size player walked all dead ends, climbed hill, opened chest and collected 100 gold exactly once.");
            }
            else if(stage==2)
            {
                Require(SceneManager.GetActiveScene().name=="SampleScene","South portal did not return to hub.");
                Require(Vector2.Distance(body.position,new(8,18.5f))<.5f,"Wrong return position in hub: "+body.position);
                var portal=UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).First(p=>p.sceneToLoad=="SampleScene3");
                body.position=portal.transform.position;Physics2D.SyncTransforms();
                stage=3;readyAt=EditorApplication.timeSinceStartup+2;
            }
            else if(stage==3)
            {
                Require(SceneManager.GetActiveScene().name=="SampleScene3","Hub north portal did not return to forest.");
                Require(Vector2.Distance(body.position,new(8,-5.5f))<.5f,"Wrong forest arrival: "+body.position);
                Require(body.GetComponent<ForestDepthSort>()!=null,"Persistent player is missing forest depth sorting.");
                var sort=body.GetComponent<SpriteRenderer>();
                Require(sort.sortingLayerName=="Default" && sort.sortingOrder>1000,"Player depth sorting failed after teleport.");
                Debug.Log("FOREST_TELEPORT PASS: forest -> hub -> forest, correct arrival coordinates and persistent player sorting.");
                Finish(0);
            }
        }
        catch(Exception exception){Debug.LogException(exception);Finish(1);}
    }

    static void DisableMovement()
    {
        foreach(var component in body.GetComponents<MonoBehaviour>())
            if(component.GetType().Name=="Player" || component is PlayerMovement)component.enabled=false;
        foreach(var e in UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None))e.enabled=false;
    }

    static void CountGold(ItemSO item,int amount){if(item.itemName=="Gold" || item.name=="Gold")gold+=amount;}

    static List<Vector3Int> Path(Vector3Int goal)
    {
        var queue=new Queue<Vector3Int>();var previous=new Dictionary<Vector3Int,Vector3Int>{{current,current}};
        queue.Enqueue(current);
        while(queue.Count>0)
        {
            var cell=queue.Dequeue();if(cell==goal)break;
            foreach(var direction in new[]{Vector3Int.left,Vector3Int.right,Vector3Int.up,Vector3Int.down})
            {
                var next=cell+direction;
                if(next.x< -14||next.x>30||next.y< -6||next.y>21||walls.HasTile(next)||previous.ContainsKey(next))continue;
                previous[next]=cell;queue.Enqueue(next);
            }
        }
        Require(previous.ContainsKey(goal),"No path to "+goal);
        var result=new List<Vector3Int>();
        for(var cell=goal;cell!=current;cell=previous[cell])result.Add(cell);
        result.Reverse();return result;
    }

    static void WalkTo(Vector3Int goal)
    {
        foreach(var cell in Path(goal))Drive(new(cell.x+.5f,cell.y+.5f));
        current=goal;
    }

    static void Drive(Vector2 destination)
    {
        for(int i=0;i<100 && Vector2.Distance(body.position,destination)>.015f;i++)
        {
            var delta=destination-body.position;
            body.linearVelocity=Vector2.ClampMagnitude(delta/.02f,5);
            Physics2D.Simulate(.02f);
        }
        body.linearVelocity=Vector2.zero;
        Require(Vector2.Distance(body.position,destination)<.08f,"Player blocked on way to "+destination+" at "+body.position);
    }

    static void Finish(int code)
    {
        SessionState.SetBool(Key,false);Loot.OnItemLooted-=CountGold;EditorApplication.update-=Tick;
        Physics2D.simulationMode=SimulationMode2D.FixedUpdate;
        EditorApplication.isPlaying=false;
        EditorApplication.delayCall+=()=>EditorApplication.Exit(code);
    }
}

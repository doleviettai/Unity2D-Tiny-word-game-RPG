using System;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class VerifyRightIslandTeleport
{
    const string Key="VerifyRightIslandTeleport.Running";
    static int stage;
    static double readyAt, deadline;
    static Rigidbody2D player;
    static StringBuilder report;

    static VerifyRightIslandTeleport(){if(SessionState.GetBool(Key,false))Poll();}

    [MenuItem("Tools/World/Verify Right Island Teleport")]
    public static void Run()
    {
        if(EditorApplication.isPlaying || SceneManager.GetActiveScene().name!="SampleScene2")
            throw new InvalidOperationException("Open SampleScene2 in Edit Mode first.");
        SessionState.SetBool(Key,true);Poll();EditorApplication.isPlaying=true;
    }

    static void Poll(){stage=0;report=new();EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
    static void Require(bool result,string message){if(!result)throw new Exception(message);}

    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try
        {
            double now=EditorApplication.timeSinceStartup;
            if(stage==0){readyAt=now+2;deadline=now+30;stage=1;return;}
            Require(now<deadline,"Player could not reach the east trigger by running right.");
            if(now<readyAt)return;
            if(stage==1)
            {
                player=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>().GetComponent<Rigidbody2D>();
                Require(Vector2.Distance(player.position,new(28,15))<.5f,"Unexpected island spawn position.");
                var portals=UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None);
                Require(portals.Count(p=>p.sceneToLoad=="SampleScene")==2,"Expected both east and far-island exits.");
                Require(portals.Any(p=>p.name=="Teleport_Far_Island_To_Hub"),"Far-island exit was lost.");
                foreach(var script in player.GetComponents<MonoBehaviour>())
                    if(script.GetType().Name=="Player" || script is PlayerMovement)script.enabled=false;
                player.linearVelocity=Vector2.right*4;stage=2;
            }
            else if(stage==2)
            {
                if(SceneManager.GetActiveScene().name=="SampleScene2")
                {
                    // SceneChanger places the persistent player at the hub's
                    // coordinates immediately before the new scene finishes loading.
                    if(Vector2.Distance(player.position,new(-13,12))<.5f)
                    {player.linearVelocity=Vector2.zero;return;}
                    Require(Mathf.Abs(player.position.y-15)<.3f,"Eastbound path shifted player vertically at "+player.position);
                    player.linearVelocity=Vector2.right*4;
                }
                else
                {
                    Require(SceneManager.GetActiveScene().name=="SampleScene","East exit loaded the wrong scene.");
                    player.linearVelocity=Vector2.zero;readyAt=now+2;stage=3;
                }
            }
            else if(stage==3)
            {
                Require(Vector2.Distance(player.position,new(-13,12))<.5f,"Incorrect hub arrival position.");
                CheckCamera();report.AppendLine("EAST EXIT PASS: actual player ran right from (28,15), reached the new trigger and arrived safely at (-13,12) in SampleScene.");
                var westGate=UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p=>p.sceneToLoad=="SampleScene2");
                player.position=westGate.GetComponent<Collider2D>().bounds.center;Physics2D.SyncTransforms();
                readyAt=now+3;stage=4;
            }
            else if(stage==4)
            {
                Require(SceneManager.GetActiveScene().name=="SampleScene2","Hub west gate failed to return to islands.");
                Require(Vector2.Distance(player.position,new(28,15))<.5f,"Incorrect return position in SampleScene2.");
                CheckCamera();readyAt=now+2;stage=5;
            }
            else if(stage==5)
            {
                Require(SceneManager.GetActiveScene().name=="SampleScene2","Arrival immediately bounced back to hub.");
                Finish(true,"Right exit, hub arrival, return gate, camera follow and no immediate bounce verified.");
            }
        }
        catch(Exception e){Debug.LogException(e);Finish(false,e.Message);}
    }

    static void CheckCamera()
    {
        var cm=UnityEngine.Object.FindFirstObjectByType<CinemachineCamera>();
        var viewport=Camera.main.WorldToViewportPoint(player.position);
        Require(cm.Follow==player.transform,"Camera lost the persistent player.");
        Require(viewport.z>0 && viewport.x>.08f && viewport.x<.92f && viewport.y>.08f && viewport.y<.92f,"Player is outside camera view.");
        report.AppendLine($"CAMERA {SceneManager.GetActiveScene().name}: player={player.position}, viewport={viewport}");
    }

    static void Finish(bool pass,string message)
    {
        report.AppendLine((pass?"PASS: ":"FAIL: ")+message);Directory.CreateDirectory("Logs");File.WriteAllText("Logs/right-island-teleport-test.txt",report.ToString());
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
        Debug.Log("RIGHT_ISLAND_TELEPORT_TEST "+(pass?"PASS: ":"FAIL: ")+message);
    }
}

using System;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs the real Cinemachine Brain over several frames, including the east edge
// and a round trip through the hub. Runtime changes are discarded on exit.
[InitializeOnLoad]
public static class VerifyForestCamera
{
    const string Key = "VerifyForestCamera.Running";
    static readonly Vector2[] Positions = {
        new(8,-5.5f), new(8.5f,-4), new(23.5f,-4), new(23.5f,1.5f),
        new(.5f,1.5f), new(.5f,8.5f), new(17.5f,8.5f),
        new(23.5f,8.5f), new(23.5f,16.5f), new(-8.5f,16.5f)
    };
    static int stage, index;
    static double readyAt, deadline;
    static Rigidbody2D player;
    static StringBuilder report;

    static VerifyForestCamera()
    {
        if (SessionState.GetBool(Key,false)) BeginPolling();
    }

    [MenuItem("Tools/World/Verify Forest Camera")]
    public static void Run()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "SampleScene3")
            throw new InvalidOperationException("Open SampleScene3 in Edit Mode first.");
        SessionState.SetBool(Key,true);
        BeginPolling();
        EditorApplication.isPlaying = true;
    }

    static void BeginPolling()
    {
        stage=0; index=0; report=new StringBuilder();
        EditorApplication.update-=Tick;
        EditorApplication.update+=Tick;
    }

    static void Check(bool result,string message)
    {
        if (!result) throw new Exception(message);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        try
        {
            double now=EditorApplication.timeSinceStartup;
            if (stage==0) {deadline=now+90; readyAt=now+2; stage=1; return;}
            Check(now<deadline,"Camera test timed out.");
            if (now<readyAt) return;
            if (stage==1)
            {
                player=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>().GetComponent<Rigidbody2D>();
                foreach (var component in player.GetComponents<MonoBehaviour>())
                    if (component.GetType().Name=="Player" || component is PlayerMovement) component.enabled=false;
                foreach (var enemy in UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None))
                {enemy.enabled=false; enemy.GetComponent<Rigidbody2D>().simulated=false;}
                Place(Positions[index]); readyAt=now+3; stage=2;
            }
            else if (stage==2)
            {
                CheckCamera();
                if (++index<Positions.Length) {Place(Positions[index]); readyAt=now+3;}
                else
                {
                    var portal=UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None)
                        .Single(p=>p.sceneToLoad=="SampleScene");
                    Place(portal.transform.position); readyAt=now+3; stage=3;
                }
            }
            else if (stage==3)
            {
                Check(SceneManager.GetActiveScene().name=="SampleScene","Forest exit did not reach hub.");
                CheckCamera();
                var portal=UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None)
                    .Single(p=>p.sceneToLoad=="SampleScene3");
                Place(portal.transform.position); readyAt=now+3; stage=4;
            }
            else if (stage==4)
            {
                Check(SceneManager.GetActiveScene().name=="SampleScene3","Return portal did not reach forest.");
                CheckCamera();
                Place(new(23.5f,8.5f)); readyAt=now+3; stage=5;
            }
            else if (stage==5)
            {
                CheckCamera(); Finish(true,"Camera follows on east corridor and after both scene transitions.");
            }
        }
        catch (Exception exception) {Finish(false,exception.Message);}
    }

    static void Place(Vector2 position)
    {
        player.linearVelocity=Vector2.zero;
        player.position=position;
        Physics2D.SyncTransforms();
    }

    static void CheckCamera()
    {
        var camera=Camera.main;
        var virtualCamera=UnityEngine.Object.FindFirstObjectByType<CinemachineCamera>();
        var confiner=virtualCamera.GetComponent<CinemachineConfiner2D>();
        Vector3 viewport=camera.WorldToViewportPoint(player.position);
        string row=$"{SceneManager.GetActiveScene().name} player={player.position} camera={camera.transform.position} viewport={viewport} shape={confiner.BoundingShape2D?.bounds}";
        report.AppendLine(row);
        Check(virtualCamera.Follow==player.transform,"Follow target no longer points at the persistent player. "+row);
        Check(viewport.z>0 && viewport.x>.1f && viewport.x<.9f && viewport.y>.1f && viewport.y<.9f,
            "Player left the visible camera area. "+row);
    }

    static void Finish(bool pass,string message)
    {
        report.AppendLine((pass?"PASS: ":"FAIL: ")+message);
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/forest-camera-test.txt",report.ToString());
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log("FOREST_CAMERA "+(pass?"PASS: ":"FAIL: ")+message);
        EditorApplication.isPlaying=false;
    }
}

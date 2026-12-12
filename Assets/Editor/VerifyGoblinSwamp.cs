using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
public static class VerifyGoblinSwamp
{
    const string Key="VerifyGoblinSwamp.Running";
    static int stage,index;
    static double readyAt,deadline;
    static Rigidbody2D player;
    static Tilemap walls;
    static Vector3Int current;
    static StringBuilder report;
    static readonly Vector2[] CameraPoints={new(8,18.5f),new(-7,16),new(10,10),new(-3,4),new(14,-3),new(25,1.5f)};
    static VerifyGoblinSwamp(){if(SessionState.GetBool(Key,false))Poll();}

    [MenuItem("Tools/World/Verify Goblin Swamp %#F7")]
    public static void Run()
    {
        if(EditorApplication.isPlaying || SceneManager.GetActiveScene().name!="SampleScene5")throw new Exception("Open SampleScene5 in Edit Mode first.");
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
            if(stage==0){readyAt=now+2;deadline=now+90;stage=1;return;}
            Require(now<deadline,"Swamp verification timed out at stage "+stage);if(now<readyAt)return;
            if(stage==1)
            {
                player=UnityEngine.Object.FindFirstObjectByType<PlayerHealth>().GetComponent<Rigidbody2D>();
                Require(Vector2.Distance(player.position,new(8,18.5f))<.5f,"Incorrect swamp spawn.");
                foreach(var script in player.GetComponents<MonoBehaviour>())if(script.GetType().Name=="Player"||script is PlayerMovement)script.enabled=false;
                var enemies=UnityEngine.Object.FindObjectsByType<Enemy_Movement>(FindObjectsSortMode.None);Require(enemies.Length==10,"Expected nine regular goblins and one boss.");
                Require(enemies.Count(e=>e.transform.position.x>=14 && e.transform.position.y<0)>=7,"Camp does not contain most enemies.");
                foreach(var enemy in enemies){Require(Vector2.Distance(player.position,enemy.transform.position)>8,"Goblin too near entrance.");enemy.enabled=false;enemy.GetComponent<Rigidbody2D>().simulated=false;}
                var boss=GameObject.Find("Swamp Boss - Goblin Chief");var hp=boss.GetComponent<Enemy_Health>();Require(hp.maxHealth==60 && hp.currentHealth==60,"Boss health was not initialized.");Require(Mathf.Abs(boss.transform.localScale.x)>1.6f && boss.GetComponent<Enemy_Combat>().damage==3,"Boss scale or damage not configured.");
                hp.ChangeHealth(-5);Require(hp.currentHealth==55,"Boss did not receive damage through existing combat health.");
                walls=GameObject.Find("GoblinSwamp/Water Cliff and Tree Collision").GetComponent<Tilemap>();
                Physics2D.simulationMode=SimulationMode2D.Script;current=new(8,18);Place(new(8.5f,18.5f));
                foreach(var target in new[]{new Vector3Int(-7,16),new(-7,10),new(10,10),new(10,4),new(-3,4),new(-3,-3),new(24,-3),new(24,1)})WalkTo(target);
                foreach(var edge in new[]{(new Vector2(-7,13),Vector2.right),(new Vector2(3,11),Vector2.up),(new Vector2(11,6),Vector2.right),(new Vector2(6,-2),Vector2.up)})
                    foreach(float side in new[]{-1f,1f})
                    {Place(edge.Item1);for(int i=0;i<30;i++){player.linearVelocity=edge.Item2*side*6;Physics2D.Simulate(.02f);}Require(Mathf.Abs(Vector2.Dot(player.position-edge.Item1,edge.Item2))<1.05f,"Player escaped a swamp bridge into water.");}
                Place(new(19.5f,12.4f));for(int i=0;i<30;i++){player.linearVelocity=Vector2.up*6;Physics2D.Simulate(.02f);}Require(player.position.y<13,"Player crossed puddle collision.");
                var zones=UnityEngine.Object.FindObjectsByType<SwampMudZone>(FindObjectsSortMode.None);Require(zones.Length==3 && zones.All(z=>z.GetComponent<Collider2D>().isTrigger),"Mud placeholders must be triggers.");
                foreach(var z in zones){var p=z.transform.position;var c=walls.WorldToCell(p);Require(!walls.HasTile(c),"Mud trigger is placed on solid obstacle.");}
                Physics2D.simulationMode=SimulationMode2D.FixedUpdate;player.linearVelocity=Vector2.zero;
                report.AppendLine("PHYSICS/BOSS PASS: player traversed all four bridges, winding route and cave stairs; bridge edges and water block passage; 10 enemies, 60-health larger boss receiving damage, and 3 mud triggers verified.");
                CheckLighting();Place(CameraPoints[0]);readyAt=now+3;stage=2;
            }
            else if(stage==2)
            {
                CheckCamera();
                if(++index<CameraPoints.Length){Place(CameraPoints[index]);readyAt=now+3;}
                else{Place(new(8,21));readyAt=now+3;stage=3;}
            }
            else if(stage==3)
            {
                Require(SceneManager.GetActiveScene().name=="SampleScene","Top portal did not reach hub.");Require(Vector2.Distance(player.position,new(8,-5.5f))<.6f,"Wrong hub arrival.");CheckCamera();
                Require(!player.GetComponent<SpriteRenderer>().sharedMaterial.name.StartsWith("SwampLit"),"Swamp material leaked into hub.");
                var gate=UnityEngine.Object.FindObjectsByType<SceneChanger>(FindObjectsSortMode.None).Single(p=>p.sceneToLoad=="SampleScene5");Place(gate.GetComponent<Collider2D>().bounds.center);readyAt=now+3;stage=4;
            }
            else if(stage==4)
            {
                Require(SceneManager.GetActiveScene().name=="SampleScene5","Hub south portal did not return to swamp.");Require(Vector2.Distance(player.position,new(8,18.5f))<.6f,"Wrong swamp return position.");CheckCamera();
                Require(player.GetComponent<SpriteRenderer>().sharedMaterial.shader.name.Contains("Sprite-Lit"),"Persistent player did not regain swamp lighting.");
                Finish(true,"Swamp route, collisions, boss, real 2D illumination, camera, material restoration and hub round trip verified.");
            }
        }
        catch(Exception e){Debug.LogException(e);Finish(false,e.Message);}
    }

    static void CheckLighting()
    {
        var lights=UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None);
        Require(lights.Any(l=>l.lightType==Light2D.LightType.Global && Mathf.Abs(l.intensity-.6f)<.01f),"Swamp global intensity is not 0.6.");
        var points=lights.Where(l=>l.lightType==Light2D.LightType.Point).ToArray();Require(points.Length>=2 && points.All(l=>l.color.r>l.color.g*2),"Orange point lights missing.");
        var grass=GameObject.Find("GoblinSwamp/Moss Grass").GetComponent<Tilemap>();Require(((Color32)grass.color).r==107 && ((Color32)grass.color).g==127 && ((Color32)grass.color).b==74,"Moss tint differs from #6B7F4A.");
        var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Select(c=>(c,c.enabled)).ToArray();foreach(var pair in canvases)pair.c.enabled=false;
        var obj=new GameObject("Swamp Light Verification",typeof(Camera));var camera=obj.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=7;camera.transform.position=new(23,-1,-30);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
        float MeanRed()
        {
            var target=new RenderTexture(256,192,24);target.Create();camera.targetTexture=target;camera.Render();var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(256,192,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,256,192),0,0);image.Apply();
            float sum=0;foreach(var c in image.GetPixels32())sum+=c.r/255f;float mean=sum/(256*192);RenderTexture.active=old;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);return mean;
        }
        float on=MeanRed();foreach(var light in points)light.enabled=false;float off=MeanRed();foreach(var light in points)light.enabled=true;
        UnityEngine.Object.DestroyImmediate(obj);foreach(var pair in canvases)pair.c.enabled=pair.enabled;
        report.AppendLine($"LIGHTING: mean red with orange lights={on:F4}, without={off:F4}");Require(on>off+.005f,"Point lights did not visibly illuminate lit sprites.");
    }

    static void Place(Vector2 p){player.linearVelocity=Vector2.zero;player.position=p;Physics2D.SyncTransforms();}
    static List<Vector3Int> Path(Vector3Int goal)
    {
        var q=new Queue<Vector3Int>();var prev=new Dictionary<Vector3Int,Vector3Int>{{current,current}};q.Enqueue(current);
        while(q.Count>0){var p=q.Dequeue();if(p==goal)break;foreach(var d in new[]{Vector3Int.left,Vector3Int.right,Vector3Int.up,Vector3Int.down}){var n=p+d;if(n.x< -14||n.x>30||n.y< -8||n.y>21||walls.HasTile(n)||prev.ContainsKey(n))continue;prev[n]=p;q.Enqueue(n);}}
        Require(prev.ContainsKey(goal),"No swamp route to "+goal);var result=new List<Vector3Int>();for(var p=goal;p!=current;p=prev[p])result.Add(p);result.Reverse();return result;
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
        var cm=UnityEngine.Object.FindFirstObjectByType<CinemachineCamera>();var v=Camera.main.WorldToViewportPoint(player.position);report.AppendLine($"CAMERA {SceneManager.GetActiveScene().name}: player={player.position}, viewport={v}");Require(cm.Follow==player.transform,"Camera lost persistent player.");Require(v.z>0 && v.x>.08f && v.x<.92f && v.y>.08f && v.y<.92f,"Player left camera view.");
    }
    static void Finish(bool pass,string message)
    {
        report.AppendLine((pass?"PASS: ":"FAIL: ")+message);Directory.CreateDirectory("Logs");File.WriteAllText("Logs/goblin-swamp-test.txt",report.ToString());SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Physics2D.simulationMode=SimulationMode2D.FixedUpdate;EditorApplication.isPlaying=false;Debug.Log("GOBLIN_SWAMP_TEST "+(pass?"PASS: ":"FAIL: ")+message);
    }
}

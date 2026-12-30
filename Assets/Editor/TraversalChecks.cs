using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Reflection;
using Object=UnityEngine.Object;

// Run in a disposable batch session. Exercise the physical rig and projectile
// separately from the staged poses used for animation recording.
[InitializeOnLoad]
public static class TraversalChecks
{
    const string Key="Transfer.Traversal.Check";
    static TraversalChecks()
    {
        if(SessionState.GetBool(Key,false)) EditorApplication.update+=Tick;
    }
    public static void Run()
    {
        if(!Application.isBatchMode) throw new Exception("Batch only");
        EditorSceneManager.OpenScene("Assets/Lab/Relay07.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.update-=Tick;
        EditorApplication.update+=Tick;
        EditorApplication.EnterPlaymode();
    }
    static void Require(bool condition,string message)
    {
        if(!condition) throw new Exception(message);
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || Time.timeSinceLevelLoad<1 || !SessionState.GetBool(Key,false)) return;
        SessionState.EraseBool(Key);
        EditorApplication.update-=Tick;
        try
        {
            var trial=Object.FindAnyObjectByType<RelayTrial>();
            var body=trial.runner;
            var move=body.GetComponent<PlayerMovement>();
            var wall=body.GetComponent<WallRun>();
            var cap=body.GetComponentInChildren<CapsuleCollider>();
            var old=Physics.simulationMode;
            Physics.simulationMode=SimulationMode.Script;
            void Flag(string name,object v)=>typeof(PlayerMovement).GetProperty(name).SetValue(move,v);
            void Call(object obj,string name)=>obj.GetType().GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(obj,null);
            void Crouch(int frames)
            {
                var control=typeof(PlayerMovement).GetMethod("ControlCrouch",BindingFlags.NonPublic|BindingFlags.Instance);
                for(int i=0;i<frames;i++) control.Invoke(move,new object[]{1f/60});
                Physics.SyncTransforms();
            }
            void Place(Vector3 p)
            {
                body.position=p;
                body.linearVelocity=Vector3.zero;
                Physics.SyncTransforms();
            }
            Place(new Vector3(0,1,0));
            float sole=cap.bounds.min.y;
            Flag("isCrouching",true);
            Crouch(30);
            Require(Mathf.Abs(cap.bounds.min.y-sole)<.005f && cap.height<1.04f,$"Crouch sole {sole} -> {cap.bounds.min.y}, height {cap.height}, dt {Time.deltaTime}");
            var bar=GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.transform.position=new Vector3(0,1.79f,0);
            Physics.SyncTransforms();
            typeof(PlayerMovement).GetField("standRequested",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(move,true);
            Crouch(1);
            Require(move.isCrouching,"Stood under beam");
            // Move into a low edge mid-rise, when the top sphere already
            // overlaps. A sweep alone can miss a collider at its origin.
            bar.SetActive(false);
            Crouch(2);
            float halfRise=cap.height;
            bar.SetActive(true);
            Physics.SyncTransforms();
            Crouch(1);
            Require(move.isCrouching && cap.height<halfRise,"Kept standing into an overlapping shutter");
            bar.SetActive(false);
            Crouch(30);
            Require(!move.isCrouching && cap.height>1.97f && Mathf.Abs(cap.bounds.min.y-sole)<.005f,$"Stand failed {cap.height}, {cap.bounds.min.y}");
            Debug.Log("PASS crouch, blocked rise and stand");
            Flag("isGrounded",false);
            Flag("verticalMovement",1f);
            foreach(int side in new[]{-1,1})
            {
                Place(new Vector3(side*11.41f,2.2f,0));
                Flag("horizontalMovement",0f);
                Call(wall,"Update");
                Require(wall.ContactSide==side && !body.useGravity,"No attach "+side);
                Call(wall,"FixedUpdate");
                Require(body.linearVelocity.x*side>0,"No adhesion");
                Flag("horizontalMovement",-1f*side);
                Call(wall,"Update");
                Require(wall.ContactSide==0 && body.useGravity,"No release");
                Flag("horizontalMovement",0f);
                Call(wall,"Update");
                Require(wall.ContactSide==0,"Instant recapture");
            }
            Debug.Log("PASS left and right wall adhesion, release and cooldown");
            Place(new Vector3(-2,1,1));
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position=new Vector3(0,1.2f,2);
            floor.transform.localScale=new Vector3(2,.006f,2);
            Physics.SyncTransforms();
            for(int i=0;i<12;i++)
            {
                float x=(i%3-1)*.76f;
                var origin=new Vector3(x,2.68f,1.65f);
                var knife=Object.Instantiate(trial.transfer.objectToThrow,origin,Quaternion.Euler(15*i,0,0));
                var detector=knife.GetComponent<ThrowableDetection>();
                var projectile=KnifePhysics.Prepare(knife,body);
                detector.TrackFlight(body);
                projectile.linearVelocity=new Vector3(0,-20,6);
                if(i>=6) projectile.position=origin+new Vector3(0,-1.8f,.54f);
                for(int k=0;k<8 && !detector.targetHit;k++)
                {
                    if(i<6) Physics.Simulate(.02f);
                    detector.ResolveFlight();
                }
                Require(detector.targetHit && detector.ImpactNormal.y>.95f &&
                    Mathf.Abs(detector.ImpactPoint.y-1.203f)<.03f,"Missed thin deck "+i+" at "+detector.ImpactPoint);
                Require(KnifePhysics.TryGetLanding(cap,detector,out var land) && land.y>=2.2f,"Unsafe landing "+i);
                knife.SetActive(false);
                Object.Destroy(knife);
            }
            Physics.simulationMode=old;
            Debug.Log("PASS 6 live impacts and 6 forced crossings on 6 mm floor");
            EditorApplication.Exit(0);
        }
        catch(Exception error){ Debug.LogException(error); EditorApplication.Exit(1); }
    }
}

#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HuyenLo.Probes;
using HuyenLo.Probes.Simulation;
using HuyenLo.Probes.UI;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace HuyenLo.ProbeTests
{
    public sealed class CameraRefinementTests
    {
        const string Evidence="/tmp/huyen-lo-camera-refinement";
        [Serializable] sealed class Sample
        {
            public string phase;public float t,px,py,cx,cy,vx,vy,offset,viewportX,viewportY,dt;public int facing;public bool grounded;
        }
        [Serializable] sealed class Trace
        {
            public string label,method;public float aspect,zoom;public Sample[] rows;
        }
        BambooProbeMotor motor;BambooProbeInput input;BambooProbeCamera controller;
        Camera output;CinemachineCamera vcam;ArenaMockZoneManager zones;WorldInteractableSession world;
        readonly List<Sample> rows=new();string phase="setup",run;float began;int lastFrame=-1;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/CombatArena.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            motor=Object.FindAnyObjectByType<BambooProbeMotor>();input=motor.GetComponent<BambooProbeInput>();input.enabled=false;
            controller=Object.FindAnyObjectByType<BambooProbeCamera>();output=Camera.main;vcam=controller.GetComponent<CinemachineCamera>();
            zones=Object.FindAnyObjectByType<ArenaMockZoneManager>();world=motor.GetComponent<WorldInteractableSession>();
            Object.FindAnyObjectByType<ArenaUiRouter>().CloseAllModals();
            output.aspect=2.249f; // fixed comparison viewport only; never saved to scene
            Assert.AreEqual(5.625f,vcam.Lens.OrthographicSize,.001f);Assert.AreEqual(RigidbodyInterpolation2D.Interpolate,motor.GetComponent<Rigidbody2D>().interpolation);
            Directory.CreateDirectory(Evidence);run=File.Exists(Evidence+"/run-label.txt")?File.ReadAllText(Evidence+"/run-label.txt").Trim():"regression";
            Place(new Vector2(32.25f,6.75f));yield return Drive(30,0);rows.Clear();began=Time.time;
            phase="setup";lastFrame=-1;RenderPipelineManager.endCameraRendering+=Record;
        }
        [UnityTearDown] public IEnumerator Teardown()
        {
            RenderPipelineManager.endCameraRendering-=Record;
            if(world!=null)world.enabled=true;if(motor!=null)motor.ClearInput();if(output!=null)output.ResetAspect();yield return null;
        }
        void Record(ScriptableRenderContext context,Camera camera)
        {
            if(camera!=output||motor==null||Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
            var p=motor.transform.position;var v=output.WorldToViewportPoint(p);
            rows.Add(new Sample{phase=phase,t=Time.time-began,px=p.x,py=p.y,cx=output.transform.position.x,cy=output.transform.position.y,
                vx=motor.Velocity.x,vy=motor.Velocity.y,offset=controller.CurrentHorizontalOffset,viewportX=v.x,viewportY=v.y,
                facing=motor.Facing,dt=Time.deltaTime,grounded=motor.Grounded});
        }
        void Save(string id)=>File.WriteAllText(Evidence+"/"+run+"-"+id+".json",JsonUtility.ToJson(new Trace{
            label=run,method="Fixed-tick public motor intents, endCameraRendering observations; no movement tuning changes",aspect=output.aspect,zoom=output.orthographicSize,rows=rows.ToArray()}));
        void Place(Vector2 p)
        {
            Assert.IsTrue(motor.PlaceOnGround(p));controller.SnapAfterTeleport(motor.Position);vcam.PreviousStateIsValid=false;
        }
        IEnumerator Drive(int ticks,float axis,bool jump=false,int hold=0)
        {
            for(int i=0;i<ticks;i++){motor.SubmitIntent(axis,jump&&i==0,i<hold,i>=hold);yield return new WaitForFixedUpdate();}
        }
        [UnityTest] public IEnumerator RapidDirectionChangesDoNotSwingCameraAcrossPlayer()
        {
            phase="rapid";for(int turn=0;turn<24;turn++)yield return Drive(10,turn%2==0?-1:1);
            phase="settle";yield return Drive(75,0);Save("rapid");
            var a=rows.Where(s=>s.phase=="rapid").ToArray();Assert.Greater(a.Length,20);
            float cameraSwing=a.Max(s=>s.cx)-a.Min(s=>s.cx);
            float playerSwing=a.Max(s=>s.px)-a.Min(s=>s.px);
            // A stationary camera still has a changing camera-minus-player value.
            // Measure actual camera travel and amplification of the owner's motion.
            Assert.Less(cameraSwing,1.5f,"Rapid reversals must not sweep the camera across several world units");
            Assert.Less(cameraSwing,playerSwing+.35f,"Camera must not amplify the owner's small oscillation");
            Assert.LessOrEqual(a.Max(s=>Mathf.Abs(s.offset)),1.01f,"Direction offset should be modest, not proportional to viewport width");
        }
        [UnityTest] public IEnumerator RunStopAndReversalKeepPlayerVisibleAndSettle()
        {
            Place(new Vector2(30f,6.75f));phase="initial";yield return Drive(40,0);rows.Clear();began=Time.time;
            phase="run-right";yield return Drive(50,1);phase="stop-right";yield return Drive(75,0);
            phase="run-left";yield return Drive(50,-1);phase="stop-left";yield return Drive(75,0);Save("run-stop");
            Assert.IsTrue(rows.All(s=>s.viewportX>.1f&&s.viewportX<.9f));
            var tail=rows.Where(s=>s.phase=="stop-left"&&s.t>rows.Last(s=>s.phase=="run-left").t+.8f).ToArray();
            Assert.Greater(tail.Length,2);Assert.Less(tail.Max(s=>s.cx)-tail.Min(s=>s.cx),.05f);
            Assert.Less(Mathf.Abs(controller.CurrentHorizontalOffset),.06f,"Idle look-ahead should relax to neutral");
        }
        [UnityTest] public IEnumerator TeleportRespawnAndZoneChangesResetCameraWithoutLongSweep()
        {
            phase="run";yield return Drive(45,1);Assert.Greater(controller.CurrentHorizontalOffset,.1f);
            zones.SwitchZone(ArenaMockZoneManager.ThanhTrucVienZoneId);phase="academy";yield return Drive(3,0);
            Assert.Less(Mathf.Abs(controller.CurrentHorizontalOffset),.03f);
            Assert.IsTrue(output.WorldToViewportPoint(motor.transform.position).x is >=0 and <=1);
            zones.SwitchZone(ArenaMockZoneManager.VanKheZoneId);phase="village";yield return Drive(3,0);
            Assert.Less(Mathf.Abs(controller.CurrentHorizontalOffset),.03f);
            phase="run-before-short-reset";yield return Drive(20,-1);
            motor.ResetProbe();vcam.PreviousStateIsValid=false;phase="short-reset";yield return Drive(3,0);
            Assert.Less(Mathf.Abs(controller.CurrentHorizontalOffset),.03f);
            motor.GetComponent<BambooProbeCombatSession>().SetPlayerHpMpForProbe(0,0);
            Object.FindAnyObjectByType<ArenaUiRouter>().ReturnToSafeSpawnFromDeath();phase="respawn";yield return Drive(3,0);Save("reset");
            Assert.AreEqual("mock_vankhe",zones.CurrentZoneId);Assert.AreEqual(32.25f,motor.Position.x,.03f);
            Assert.Less(Mathf.Abs(controller.CurrentHorizontalOffset),.03f);
        }
        [UnityTest] public IEnumerator JumpsDropAndBothMapEdgesPreserveCameraBoundsAndZoom()
        {
            phase="single-jump";yield return Drive(110,0,true,1);Assert.IsTrue(motor.Grounded);
            phase="two-beat-jump";yield return Drive(130,0,true,30);Assert.Greater(motor.AirJumpCount,0);Assert.IsTrue(motor.Grounded);
            Place(new Vector2(22.5f,7.5f));phase="drop";yield return Drive(30,1);yield return Drive(70,0);Assert.IsTrue(motor.Grounded);
            world.enabled=false; // isolate confiner checks from intentionally automatic edge exits
            foreach(var p in new[]{new Vector2(.5f,5.25f),new Vector2(62.45f,6f)})
            {
                Place(p);phase=p.x<1?"west-bound":"east-bound";yield return Drive(10,0);
                var bounds=zones.CurrentCameraBounds.bounds;float half=output.orthographicSize*output.aspect;
                Assert.GreaterOrEqual(output.transform.position.x-half,bounds.min.x-.03f);Assert.LessOrEqual(output.transform.position.x+half,bounds.max.x+.03f);
                Assert.AreEqual(5.625f,output.orthographicSize,.001f);
            }
            world.enabled=true;Save("vertical-bounds");
            Assert.IsTrue(rows.All(s=>s.viewportY>=0&&s.viewportY<=1),"Character must stay vertically in view while jumping/falling");
        }
    }
}
#endif

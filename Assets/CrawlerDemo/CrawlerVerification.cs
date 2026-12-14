using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Policies;
using Unity.MLAgentsExamples;
using WoARobotics;

[Serializable] public class CrawlerMetric {
 public int minimumSolverIterations, minimumSolverVelocityIterations;
 public string name, policy, model; public int observations, actions, joints, rigidbodies, dynamicBodies, samples, uprightSamples, footContactSamples, actionChanges, episodes, ignoredJumps;
 public float horizontalPath, longestEpisodeDisplacement, uprightFraction, footContactFraction, initialTargetSpeed;
 public bool walking; public Vector3 initialPosition, finalPosition;
 [NonSerialized] public CrawlerAgent agent;
 [NonSerialized] public Vector3 previous, episodeStart;
 [NonSerialized] public int previousEpisodes;
 [NonSerialized] public float[] previousActions;
}
[Serializable] public class CrawlerReport {
 public string runId, utc, unity, processArchitecture, gpu, graphicsApi, actualBackend, result, reason;
 public bool inferenceObserved;
 public float simulatedSeconds, realtimeSeconds, fixedDeltaTime; public int agents, walkingAgents, unexpectedResets, failuresDuringCheck, requestedResets;
 public int episodeNumber;
 public string episodeOutcome, episodeReason, contactedBodyPart, episodeReportPath; public int verificationSeed=13013;
 public List<CrawlerMetric> metrics = new List<CrawlerMetric>();
}
public class CrawlerVerification : MonoBehaviour {
  CrawlerReport report = new CrawlerReport(); bool done; float realStarted; StreamWriter trace; bool quitWhenDone; CrawlerEpisodeController episode; int initialFailures;
 public static CrawlerVerification Active { get; private set; }
 public bool IsRunning => !done;
 public CrawlerReport Report => report;
 public string ReportPath { get; private set; }
 public static void BeginFromUI(){if(Active&&Active.IsRunning)return;if(Active)Destroy(Active.gameObject);new GameObject("Crawler verification").AddComponent<CrawlerVerification>();}
 static string Arg(string k,string fallback) {var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,k);return i>=0&&i+1<a.Length?a[i+1]:fallback;}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Seed(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-crawler-selftest")>=0) UnityEngine.Random.InitState(13013);}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Install(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-crawler-selftest")>=0)new GameObject("Crawler feasibility observer").AddComponent<CrawlerVerification>();}
 void Awake(){Active=this;quitWhenDone=Array.IndexOf(Environment.GetCommandLineArgs(),"-crawler-selftest")>=0;realStarted=Time.realtimeSinceStartup;Application.runInBackground=true;Application.logMessageReceived+=Log;report.runId=Arg("-run-id",Guid.NewGuid().ToString("N"));report.utc=DateTime.UtcNow.ToString("o");report.unity=Application.unityVersion;report.processArchitecture=System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString();report.gpu=SystemInfo.graphicsDeviceName;report.graphicsApi=SystemInfo.graphicsDeviceType.ToString();}
 void Log(string message,string stack,LogType type){if(!done&&(type==LogType.Exception||type==LogType.Error))Finish(false,message);}
 bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
 IEnumerator Start(){
  yield return null;
  if(done)yield break;
  episode=CrawlerEpisodeController.Active;
  if(!episode||!episode.Ready){Finish(false,"Episode controller not ready");yield break;}
  initialFailures=episode.Session.failures;episode.BeginValidation();report.episodeNumber=episode.Current.number;
  var agents=FindObjectsByType<CrawlerAgent>();
  report.agents=agents.Length;report.fixedDeltaTime=Time.fixedDeltaTime;
  if(agents.Length!=1){Finish(false,"Expected a single Crawler");yield break;}
  string csv=Arg("-trace","");if(csv!=""){trace=new StreamWriter(csv);trace.WriteLine("simulatedSeconds,agent,episode,x,y,z,upright,footGrounded,action0,action1,action19");}
  bool allConfigured=true;
  foreach(var a in agents){
   var b=a.GetComponent<BehaviorParameters>();var rbs=a.GetComponentsInChildren<Rigidbody>();int dynamic=0;foreach(var rb in rbs)if(!rb.isKinematic)dynamic++;
   var info=new CrawlerPolicyInfo(a);
   var m=new CrawlerMetric{model=info.Model,policy=info.Policy,name=a.name,agent=a,observations=b.BrainParameters.VectorObservationSize,actions=b.BrainParameters.ActionSpec.NumContinuousActions,joints=a.GetComponentsInChildren<ConfigurableJoint>().Length,rigidbodies=rbs.Length,dynamicBodies=dynamic,initialPosition=a.body.position,previous=a.body.position,episodeStart=a.body.position,previousEpisodes=a.CompletedEpisodes,initialTargetSpeed=a.TargetWalkingSpeed};
   m.minimumSolverIterations=int.MaxValue;m.minimumSolverVelocityIterations=int.MaxValue;foreach(var rb in rbs){m.minimumSolverIterations=Mathf.Min(m.minimumSolverIterations,rb.solverIterations);m.minimumSolverVelocityIterations=Mathf.Min(m.minimumSolverVelocityIterations,rb.solverVelocityIterations);}
   allConfigured &= b.Model!=null&&b.BehaviorType==BehaviorType.InferenceOnly&&b.InferenceDevice==InferenceDevice.Burst&&m.policy=="Unity.MLAgents.Policies.SentisPolicy"&&m.actions==20&&m.observations==32&&m.joints==8&&m.dynamicBodies==9&&m.minimumSolverIterations>=12&&m.minimumSolverVelocityIterations>=12;
   report.metrics.Add(m);
  }
  if(!allConfigured){Finish(false,"Model/policy/physics configuration mismatch");yield break;}
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-crawler-inject-ground")>=0){
   var fixture=GameObject.CreatePrimitive(PrimitiveType.Cube);fixture.name="INJECTED ground collision fixture";fixture.tag="ground";fixture.transform.position=episode.Agent.body.position;fixture.transform.localScale=Vector3.one*.8f;Physics.SyncTransforms();Debug.Log("CRAWLER_SYNTHETIC_GROUND_FIXTURE");
  }
  while(report.simulatedSeconds<20&&!done){
   yield return new WaitForFixedUpdate(); if(done)yield break; report.simulatedSeconds+=Time.fixedDeltaTime;
   foreach(var m in report.metrics){
    var a=m.agent;Vector3 p=a.body.position;if(!Finite(p.x)||!Finite(p.y)||!Finite(p.z)){Finish(false,"Nonfinite body pose");yield break;}
    m.samples++;bool upright=Vector3.Dot(a.body.up,Vector3.up)>.5f;if(upright)m.uprightSamples++;
    bool contact=false;foreach(var g in new[]{a.leg0Lower,a.leg1Lower,a.leg2Lower,a.leg3Lower}){var c=g.GetComponent<GroundContact>();if(c&&c.touchingGround)contact=true;}if(contact)m.footContactSamples++;
    int episodes=a.CompletedEpisodes;
    Vector3 delta=p-m.previous;delta.y=0;
    if(episodes!=m.previousEpisodes){m.episodes+=episodes-m.previousEpisodes;m.episodeStart=p;}
    else if(delta.magnitude<2){m.horizontalPath+=delta.magnitude;Vector3 displacement=p-m.episodeStart;displacement.y=0;m.longestEpisodeDisplacement=Mathf.Max(m.longestEpisodeDisplacement,displacement.magnitude);}
    else{m.ignoredJumps++;m.episodeStart=p;}
    m.previous=p;m.previousEpisodes=episodes;
    var actions=a.GetStoredActionBuffers().ContinuousActions;
    if(actions.Length!=20){Finish(false,"Action size mismatch");yield break;}
    bool changed=false;for(int i=0;i<20;i++){if(!Finite(actions[i])){Finish(false,"Nonfinite policy action");yield break;}if(m.previousActions!=null&&Mathf.Abs(actions[i]-m.previousActions[i])>.00001f)changed=true;}
    if(changed)m.actionChanges++;if(m.previousActions==null)m.previousActions=new float[20];for(int i=0;i<20;i++)m.previousActions[i]=actions[i];
    if(trace!=null&&m.samples%5==0)trace.WriteLine(string.Format(CultureInfo.InvariantCulture,"{0:F3},{1},{2},{3:F5},{4:F5},{5:F5},{6},{7},{8:F5},{9:F5},{10:F5}",report.simulatedSeconds,report.metrics.IndexOf(m),episodes,p.x,p.y,p.z,upright?1:0,contact?1:0,actions[0],actions[1],actions[19]));
   }
  }
  if(done)yield break;
  Evaluate();
 }
 void Evaluate(){
  report.walkingAgents=0;
  foreach(var m in report.metrics){m.finalPosition=m.agent.body.position;m.uprightFraction=(float)m.uprightSamples/m.samples;m.footContactFraction=(float)m.footContactSamples/m.samples;m.walking=m.longestEpisodeDisplacement>=3&&m.horizontalPath>=3&&m.uprightFraction>=.7f&&m.footContactFraction>=.2f&&m.actionChanges>=20&&m.episodes==0;if(m.walking)report.walkingAgents++;}
  ObserveInference();

  bool pass=report.processArchitecture=="Arm64"&&report.inferenceObserved&&report.walkingAgents==report.agents&&episode.Session.unexpectedResets==0&&episode.Session.failures==initialFailures;
  string summary=episode.Current.outcome=="SUCCESS"?"Goal reached. ":"20 s complete. ";
  Finish(pass,summary+(pass?"CPU inference and walking checks passed.":"Check the worker backend, architecture, motion metrics and episode counters."));
 }
 void ObserveInference(){
  if(!episode || !episode.Agent)return;
  var info=new CrawlerPolicyInfo(episode.Agent);
  report.actualBackend=info.Backend;
  report.inferenceObserved=info.Backend=="CPU" && info.Policy=="Unity.MLAgents.Policies.SentisPolicy"
    && report.metrics.Count==1 && report.metrics[0].actionChanges>0;
 }
 void Capture(string path,Transform body){
  var cam=Camera.main;if(!cam)cam=FindAnyObjectByType<Camera>();
  var rt=new RenderTexture(1280,720,24);var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
  var oldPosition=cam.transform.position;var oldRotation=cam.transform.rotation;var oldTarget=cam.targetTexture;var oldActive=RenderTexture.active;var oldRect=cam.rect;
  try{cam.transform.position=body.position+new Vector3(-7,5,-7);cam.transform.LookAt(body.position);cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());}
  finally{cam.transform.SetPositionAndRotation(oldPosition,oldRotation);cam.targetTexture=oldTarget;cam.rect=oldRect;RenderTexture.active=oldActive;rt.Release();Destroy(rt);Destroy(tex);}
 }
 void Update(){
  if(done)return;
  if(episode&&episode.Ready&&!episode.Running){if(episode.Current.outcome=="SUCCESS"&&report.metrics.Count>0)Evaluate();else Finish(false,"Episode ended: "+episode.Current.reason);}
  else if(Time.realtimeSinceStartup-realStarted>150)Finish(false,"Realtime watchdog");
 }
 void Finish(bool pass,string reason){if(done)return;done=true;trace?.Dispose();
  foreach(var m in report.metrics)if(m.agent){m.finalPosition=m.agent.body.position;if(m.samples>0){m.uprightFraction=(float)m.uprightSamples/m.samples;m.footContactFraction=(float)m.footContactSamples/m.samples;}}
  string capture=Arg("-capture","");if(capture!=""&&report.metrics.Count>0)Capture(capture,report.metrics[0].agent.body);
  ObserveInference();if(episode){episode.CompleteValidation(pass);report.unexpectedResets=episode.Session.unexpectedResets;report.failuresDuringCheck=episode.Session.failures-initialFailures;report.requestedResets=episode.Session.explicitResets;report.episodeOutcome=episode.Current.outcome;report.episodeReason=episode.Current.reason;report.contactedBodyPart=episode.Current.contactedBodyPart;report.episodeReportPath=episode.ReportPath;}report.realtimeSeconds=Time.realtimeSinceStartup-realStarted;report.result=pass?"PASS":"FAIL";report.reason=reason;ReportPath=Arg("-report",Path.Combine(Application.persistentDataPath,"CrawlerReports",report.runId,"crawler-report.json"));Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ReportPath)));File.WriteAllText(ReportPath,JsonUtility.ToJson(report,true));Debug.Log("CRAWLER_"+report.result+" report="+ReportPath);if(quitWhenDone)Application.Quit(pass?0:1);}
 void OnDestroy(){trace?.Dispose();Application.logMessageReceived-=Log;}
}
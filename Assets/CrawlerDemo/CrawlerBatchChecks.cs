using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WoARobotics;
using Unity.MLAgentsExamples;
[Serializable] public class CrawlerBatchTrial {
 public int number,samples,uprightSamples,footSamples,changingActions;
 public string outcome,reason;
 public float simulatedSeconds,path,displacement,uprightFraction,footFraction,targetSpeed;
 public bool finite=true,qualifiedWalking;
 [NonSerialized] public Vector3 start,previous;
 [NonSerialized] public float[] previousActions;
}
[Serializable] public class CrawlerBatchReport {
 public string runId,utc,architecture,result,scope="40 consecutive normal episodes; accelerated simulated time; not a throughput benchmark";
 public int requested=40,completed,successes,timeouts,failures,qualifiedWalking,unexpectedResets;
 public List<CrawlerBatchTrial> trials=new List<CrawlerBatchTrial>();
}
// Only installed by the explicit regression flag. Normal Player behavior is unchanged.
public sealed class CrawlerBatchChecks : MonoBehaviour {
 CrawlerBatchReport report=new CrawlerBatchReport();CrawlerEpisodeController e;CrawlerBatchTrial trial;bool done,waiting;int frozenFrames,sdkAfterEnd;float started;
 static string Arg(string key,string fallback){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:fallback;}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Seed(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-crawler-batch-selftest")>=0)UnityEngine.Random.InitState(141214);}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-crawler-batch-selftest")>=0)new GameObject("Crawler batch regression").AddComponent<CrawlerBatchChecks>();}
 void Start(){started=Time.realtimeSinceStartup;Application.runInBackground=true;e=CrawlerEpisodeController.Active;report.runId=Arg("-run-id",Guid.NewGuid().ToString("N"));report.utc=DateTime.UtcNow.ToString("o");report.architecture=System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString();Application.logMessageReceived+=Log;}
 void Log(string message,string stack,LogType type){if(!done&&(type==LogType.Error||type==LogType.Exception))Finish(false,message);}
 bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
 void Begin(){trial=new CrawlerBatchTrial{number=report.completed+1,start=e.Agent.body.position,previous=e.Agent.body.position,targetSpeed=e.Agent.TargetWalkingSpeed};waiting=false;}
 void FixedUpdate(){
  if(done||trial==null||waiting||!e.Running)return;
  var a=e.Agent;var p=a.body.position;trial.finite &= Finite(p.x)&&Finite(p.y)&&Finite(p.z);trial.samples++;
  if(Vector3.Dot(a.body.up,Vector3.up)>.5f)trial.uprightSamples++;
  bool grounded=false;foreach(var part in new[]{a.leg0Lower,a.leg1Lower,a.leg2Lower,a.leg3Lower})if(part.GetComponent<GroundContact>().touchingGround)grounded=true;
  if(grounded)trial.footSamples++;
  var delta=p-trial.previous;delta.y=0;trial.path+=delta.magnitude;trial.previous=p;
  var actions=a.GetStoredActionBuffers().ContinuousActions;bool changed=false;
  for(int i=0;i<actions.Length;i++){trial.finite &= Finite(actions[i]);if(trial.previousActions!=null&&Mathf.Abs(actions[i]-trial.previousActions[i])>.00001f)changed=true;}
  if(changed)trial.changingActions++;
  if(trial.previousActions==null)trial.previousActions=new float[actions.Length];for(int i=0;i<actions.Length;i++)trial.previousActions[i]=actions[i];
 }
 void Update(){
  if(done)return;
  if(Time.realtimeSinceStartup-started>420){Finish(false,"Batch realtime watchdog");return;}
  if(!e||!e.Ready)return;
  if(trial==null)Begin();
  if(!waiting&&!e.Running){
   trial.outcome=e.Current.outcome;trial.reason=e.Current.reason;trial.simulatedSeconds=e.Current.simulatedSeconds;
   var d=e.Agent.body.position-trial.start;d.y=0;trial.displacement=d.magnitude;
   if(trial.samples>0){trial.uprightFraction=(float)trial.uprightSamples/trial.samples;trial.footFraction=(float)trial.footSamples/trial.samples;}
   trial.qualifiedWalking=trial.finite&&trial.displacement>=3&&trial.path>=3&&trial.uprightFraction>=.7f&&trial.footFraction>=.2f&&trial.changingActions>=20;
   report.trials.Add(trial);report.completed++;if(trial.outcome=="SUCCESS")report.successes++;else if(trial.outcome=="TIMEOUT")report.timeouts++;else report.failures++;
   if(trial.qualifiedWalking)report.qualifiedWalking++;report.unexpectedResets=e.Session.unexpectedResets;
   waiting=true;frozenFrames=0;sdkAfterEnd=e.Agent.CompletedEpisodes;Save();
  }
  if(waiting){
   if(Time.timeScale!=0||e.Agent.CompletedEpisodes!=sdkAfterEnd){Finish(false,"An outcome resumed or reset automatically");return;}
   if(++frozenFrames<4)return;
   if(report.completed==report.requested){bool pass=report.architecture=="Arm64"&&report.failures==0&&report.unexpectedResets==0&&report.successes>0;foreach(var t in report.trials)pass &= t.finite&&t.uprightFraction>=.7f;Finish(pass,"Physical episode stability; successes/timeouts/qualified walking are reported separately.");return;}
   e.NextEpisode();Begin();
  }
 }
 void LateUpdate(){if(!done&&e&&e.Running)Time.timeScale=5;}
 void Save(){File.WriteAllText(Arg("-batch-report",Path.Combine(Application.persistentDataPath,"crawler-batch-report.json")),JsonUtility.ToJson(report,true));}
 void Finish(bool pass,string reason){if(done)return;done=true;report.result=pass?"PASS":"FAIL";Save();Debug.Log("CRAWLER_BATCH_"+report.result+" "+reason);Application.Quit(pass?0:1);}
 void OnDestroy(){Application.logMessageReceived-=Log;}
}
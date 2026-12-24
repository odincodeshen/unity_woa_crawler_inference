using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WoARobotics;
[Serializable] public class CrawlerUIReport {public string runId,utc,result,reason;public List<string> checks=new List<string>();}
public class CrawlerViewerChecks : MonoBehaviour {
 CrawlerUIReport report=new CrawlerUIReport();bool done;float started;
 string Arg(string key,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,key);return i>=0&&i+1<a.Length?a[i+1]:fallback;}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-crawler-ui-selftest")>=0)new GameObject("Crawler viewer integration checks").AddComponent<CrawlerViewerChecks>();}
 void Awake(){Application.runInBackground=true;started=Time.realtimeSinceStartup;report.runId=Arg("-run-id",Guid.NewGuid().ToString("N"));report.utc=DateTime.UtcNow.ToString("o");Application.logMessageReceived+=Log;}
 void Log(string text,string stack,LogType type){if(!done&&(type==LogType.Error||type==LogType.Exception))Finish(false,text);}
 void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);report.checks.Add(name);}
 IEnumerator Start(){
  yield return null;
  var viewer=FindAnyObjectByType<CrawlerViewer>();if(!viewer){Finish(false,"Viewer missing");yield break;}
  var e=viewer.Episodes;string failure=null;
  try{
   Check(e.Ready&&FindObjectsByType<CrawlerAgent>().Length==1,"Exactly one active Crawler");
   Check(e.Agent.GetComponentsInChildren<CrawlerGroundProbe>().Length==5,"Five original failure parts instrumented");
   bool solvers=true;foreach(var rb in e.Agent.GetComponentsInChildren<Rigidbody>())solvers &= rb.solverIterations==12&&rb.solverVelocityIterations==12;
   Check(solvers,"All Crawler rigidbodies use upstream 12/12 solver iterations");
   var policy=viewer.Policy;
   Check(policy!=null && policy.Model.StartsWith("Crawler",StringComparison.OrdinalIgnoreCase) &&
     policy.Backend=="CPU" && policy.Architecture=="Arm64","Panel identifies selected Crawler worker and ARM64 runtime");
   Check(policy.Observations==32 && policy.Actions==20 && policy.Joints==8,"Panel shows 32 observations, 20 actions and 8 joints");
   viewer.ToggleInspector();
   Check(viewer.InspectorVisible,"Inspector replaces walking controls");
   viewer.TogglePause();Check(Time.timeScale==0,"Pause freezes simulation");
  }catch(Exception ex){failure=ex.ToString();}
  if(failure!=null){Finish(false,failure);yield break;}
  Vector3 pose=e.Agent.body.position;float fixedTime=Time.fixedTime;for(int i=0;i<5;i++)yield return null;
  try{
   Check(Time.fixedTime==fixedTime&&Vector3.Distance(pose,e.Agent.body.position)<.0001f,"Physics remains frozen across rendered frames");
   viewer.ToggleInspector();
   Check(!viewer.InspectorVisible,"Inspector closes while paused");
   float oldYaw=viewer.CameraYaw;viewer.Orbit(90,1000);viewer.Zoom(-1000);
   Check(Mathf.Abs(Mathf.DeltaAngle(oldYaw,viewer.CameraYaw)-90)<.01f&&viewer.CameraPitch==80&&viewer.CameraDistance==6,"Camera orbit and zoom limits work while paused");

  }catch(Exception ex){failure=ex.ToString();}
  if(failure!=null){Finish(false,failure);yield break;}
  yield return null;
  Vector3 beforeCamera=Camera.main.transform.position;viewer.Orbit(45,-20);
  yield return null;yield return null;
  try{
   Check(Vector3.Distance(beforeCamera,Camera.main.transform.position)>.1f&&Time.timeScale==0&&Vector3.Distance(pose,e.Agent.body.position)<.0001f,"Actual camera moves while physical robot remains paused");
   viewer.ResetView();Check(viewer.CameraYaw==225&&viewer.CameraPitch==24&&viewer.CameraDistance==12,"Reset view restores the default camera");
   viewer.TogglePause();Check(Time.timeScale==1,"Resume restores simulation");
  }catch(Exception ex){Finish(false,ex.ToString());yield break;}
  var fixture=GameObject.CreatePrimitive(PrimitiveType.Cube);fixture.name="SYNTHETIC test ground";fixture.tag="ground";fixture.transform.position=e.Agent.body.position;fixture.transform.localScale=Vector3.one*.8f;Physics.SyncTransforms();
  float deadline=Time.realtimeSinceStartup+3;while(e.Running&&Time.realtimeSinceStartup<deadline)yield return null;
  Destroy(fixture);
  try{Check(e.Current.outcome=="FAILED"&&!string.IsNullOrEmpty(e.Current.contactedBodyPart)&&Time.timeScale==0,"Synthetic ground collider triggers physical failure with named body part");}catch(Exception ex){Finish(false,ex.ToString());yield break;}
  int sdk=e.Agent.CompletedEpisodes;for(int i=0;i<8;i++)yield return null;
  try{
   Check(e.Agent.CompletedEpisodes==sdk&&!e.Running,"Failure does not restart automatically");
   viewer.TogglePause();Check(Time.timeScale==0,"Resume cannot bypass terminal result");
   viewer.NextEpisode();Check(e.Running&&e.Agent.CompletedEpisodes==sdk+1,"Next episode explicitly resets once");
   e.GoalReached();Check(e.Current.outcome=="SUCCESS"&&!e.Running&&Time.timeScale==0,"Injected goal event freezes with success");
   int resets=e.Session.explicitResets;viewer.NextEpisode();Check(e.Running&&e.Session.explicitResets==resets+1,"Next episode resumes after success and records requested reset");
   viewer.StopEpisode();Check(e.Current.outcome=="STOPPED","User may stop an episode");
   Check(File.Exists(e.ReportPath)&&e.Session.failures==1&&e.Session.successes==1,"Episode outcome/counter log saved");
   viewer.RunCheck();
  }catch(Exception ex){failure=ex.ToString();}
  if(failure!=null){Finish(false,failure);yield break;}
  yield return null;yield return null;
  try{
   Check(viewer.IsChecking&&e.Checking,"UI starts a fresh validation episode");
   sdk=e.Agent.CompletedEpisodes;viewer.TogglePause();viewer.NextEpisode();viewer.StopEpisode();
   Check(Time.timeScale==1&&e.Agent.CompletedEpisodes==sdk&&e.Running,"Controls locked during validation");
  }catch(Exception ex){failure=ex.ToString();}
  if(failure!=null){Finish(false,failure);yield break;}
  while(viewer.IsChecking&&!done)yield return null;if(done)yield break;
  try{
   Check((CrawlerVerification.Active.Report.result=="PASS"||CrawlerVerification.Active.Report.result=="FAIL")&&!string.IsNullOrEmpty(CrawlerVerification.Active.Report.reason),"Interactive check completes with explicit measured result");
   Check(CrawlerVerification.Active.Report.result!="FAIL"||e.Current.outcome=="FAILED"||e.Current.outcome=="SUCCESS","Failed stability check keeps terminal outcome visible");
   var measured=CrawlerVerification.Active.Report;
   Check(measured.episodeNumber==e.Current.number && measured.actualBackend==viewer.Policy.Backend &&
     measured.metrics.Count==1 && measured.metrics[0].model==viewer.Policy.Model,
     "Walking result identifies the measured episode and panel policy");
   Check(File.Exists(CrawlerVerification.Active.ReportPath),"Walking report saved");
   Check(!e.Running&&Time.timeScale==0,"Completed check leaves result visible and app alive");
  }catch(Exception ex){failure=ex.ToString();}
  if(failure!=null){Finish(false,failure);yield break;}
  Destroy(viewer.gameObject);yield return null;yield return null;
  try{Check(Time.timeScale==1,"Unloading tutorial controller restores previous time scale");}catch(Exception ex){failure=ex.ToString();}
  Finish(failure==null,failure??"Programmatic controls and synthetic physical ground fixture passed; goal event injected. See separate walking result; no mouse automation.");
 }
 void Update(){if(!done&&Time.realtimeSinceStartup-started>160)Finish(false,"Viewer check timeout");}
 void Finish(bool pass,string reason){if(done)return;done=true;report.result=pass?"PASS":"FAIL";report.reason=reason;File.WriteAllText(Arg("-ui-report",Path.Combine(Application.persistentDataPath,"crawler-ui-report.json")),JsonUtility.ToJson(report,true));Debug.Log("CRAWLER_UI_"+report.result);Application.Quit(pass?0:1);}
 void OnDestroy(){Application.logMessageReceived-=Log;}
}

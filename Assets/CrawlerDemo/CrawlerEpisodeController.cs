using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using Unity.MLAgentsExamples;

namespace WoARobotics {
 [Serializable] public class CrawlerEpisodeRecord {
  public int goalCount, reached;
  public float spacing, bearing, travelled, efficiency, legSeconds;
  public Vector3 origin;
  public List<Vector3> goals=new List<Vector3>();
  public List<float> contactTimes=new List<float>();
  public int number, sdkEpisodes, unexpectedResets;
  public string outcome, reason, contactedBodyPart, utc;
  public float simulatedSeconds, targetSpeed, goalRadius; public Vector3 initialGoal, finalGoal;
 }
 [Serializable] public class CrawlerEpisodeSession {
  public string sessionId, unity, architecture;
  public int explicitResets, unexpectedResets, failures, successes;
  public List<CrawlerEpisodeRecord> episodes=new List<CrawlerEpisodeRecord>();
 }
 // Runs before Agent.OnEnable so the other nine robots never start simulating.
 [DefaultExecutionOrder(-10000)]
 public sealed class CrawlerEpisodeController : MonoBehaviour {
  public static CrawlerEpisodeController Active {get;private set;}
  public CrawlerAgent Agent {get;private set;}
  public Transform Target {get;private set;}
  public bool Ready {get;private set;}
  public bool Running {get;private set;}
  public bool Checking {get;private set;}
  public CrawlerEpisodeRecord Current {get;private set;}
  public CrawlerEpisodeSession Session {get;private set;}
  public string ReportPath {get;private set;}
  int expectedSdkEpisodes; float startTime, previousScale; TargetController goal;
  CrawlerTrail trail;
  Vector3 origin;
  bool advancePending;
  float spacing,bearing,legStart;
  int goalCount=1;
  public float Speed => Running && Time.timeScale>0 ? trail.Speed : 0;
  public float Remaining => CrawlerTrail.Distance(Agent.body.position,Target.position);
  public float LegElapsed => Running ? Mathf.Max(0,Time.time-legStart) : Current.legSeconds;
  public int EpisodeNumber => Session.episodes.Count+1;
  public float Elapsed => Running?Time.time-startTime:(Current==null?0:Current.simulatedSeconds);
  // This application exclusively runs a local policy, including in the Editor.
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
  static void UseLocalInference(){Unity.MLAgents.CommunicatorFactory.Enabled=false;}

  void Awake(){
   Active=this;previousScale=Time.timeScale;
   var agents=FindObjectsByType<CrawlerAgent>();
   Array.Sort(agents,(a,b)=>a.transform.position.sqrMagnitude.CompareTo(b.transform.position.sqrMagnitude));
   if(agents.Length==0)throw new InvalidOperationException("Crawler missing");
      // The upstream scene also contains static-target variants. Use its moving-goal environment.
   Agent=Array.Find(agents,a=>a.TargetPrefab&&a.TargetPrefab.GetComponent<TargetController>()&&a.TargetPrefab.GetComponent<TargetController>().spawnRadius>0);
   if(!Agent)throw new InvalidOperationException("Dynamic-goal Crawler missing");
   foreach(var a in agents)if(a!=Agent){var root=a.transform.root;((root!=Agent.transform.root)?root.gameObject:a.gameObject).SetActive(false);}
   // Keep upstream assets unchanged. Only the tutorial instance delegates episode endings.
   Agent.MaxStep=0;
   // Scene-level Physics defaults do not update already-created rigidbodies.
   // Match the upstream Crawler's 12/12 solver budget on this robot only.
   foreach(var rb in Agent.GetComponentsInChildren<Rigidbody>()){
    rb.solverIterations=12;
    rb.solverVelocityIterations=12;
   }
   foreach(var g in Agent.GetComponentsInChildren<GroundContact>())if(g.agentDoneOnGroundContact){
    g.agentDoneOnGroundContact=false;
    var probe=g.gameObject.AddComponent<CrawlerGroundProbe>();probe.Owner=this;
   }
   Session=new CrawlerEpisodeSession{sessionId=Guid.NewGuid().ToString("N"),unity=Application.unityVersion,architecture=System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString()};
   ReportPath=Path.Combine(Application.persistentDataPath,"CrawlerEpisodes",Session.sessionId,"episodes.json");
  }
  void Start(){
   Target=typeof(CrawlerAgent).GetField("m_Target",BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(Agent)as Transform;
   if(!Target)throw new InvalidOperationException("Crawler goal missing");
   goal=Target.GetComponent<TargetController>();goal.respawnIfTouched=false;goal.respawnIfFallsOffPlatform=false;
   goal.onCollisionEnterEvent.AddListener(GoalCollision);
   trail=new CrawlerTrail(transform);
   PlaceGoal();Ready=true;StartRecord();
  }
  void PlaceGoal(){
   // Reject goals inside/near the initial leg footprint; do not move the robot.
   for(int i=0;i<32;i++){goal.MoveTargetToRandomPosition();var d=Target.position-Agent.body.position;d.y=0;if(d.magnitude>=8)break;}
   var offset=Target.position-Agent.body.position;offset.y=0;
   if(offset.magnitude<8)Target.position=new Vector3(Agent.body.position.x+12,Target.position.y,Agent.body.position.z);
   var rb=Target.GetComponent<Rigidbody>();if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
   Physics.SyncTransforms();
  }
  void StartRecord(){
   Current=new CrawlerEpisodeRecord{number=EpisodeNumber,outcome="RUNNING",utc=DateTime.UtcNow.ToString("o"),targetSpeed=Agent.TargetWalkingSpeed,goalRadius=spacing>0?spacing:goal.spawnRadius,initialGoal=Target.position};
   Current.goalCount=goalCount;Current.spacing=spacing;Current.bearing=bearing;
   Current.origin=Agent.body.position;
   Current.goals.Add(Target.position);
   advancePending=false;
   legStart=Time.time;
   trail.Reset(Current.origin,Target.position);
   expectedSdkEpisodes=Agent.CompletedEpisodes;startTime=Time.time;Running=true;Time.timeScale=1;Debug.Log("CRAWLER_EPISODE_START goal="+Target.position+" radius="+Current.goalRadius+" environment="+Agent.transform.root.name);
  }
  public void NextEpisode(){if(!Ready||Running||Checking)return;ResetAndStart();}
  void ResetAndStart(){
   Session.explicitResets++;Agent.EndEpisode();
   if(spacing>0){
    origin=Agent.body.position;
    Agent.TargetWalkingSpeed=9;
    PlaceStation(0);
   }else PlaceGoal();
   StartRecord();Save();
  }
  public void StartRoute(bool five,float distance,float degrees){
   if(!Ready||Checking||!float.IsFinite(distance)||!float.IsFinite(degrees))return;
   if(Running)End("STOPPED","Replaced by a new route.","");
   spacing=Mathf.Clamp(distance,10,60);
   bearing=Mathf.Repeat(degrees,360);
   goalCount=five?5:1;
   ResetAndStart();
  }
  void PlaceStation(int index){
   // A 60 degree chord has the same length as the radius.
   Vector3 position=origin+Quaternion.Euler(0,bearing+index*60,0)*Vector3.forward*spacing;
   position.y=1.01f;
   var rb=Target.GetComponent<Rigidbody>();
   rb.linearVelocity=rb.angularVelocity=Vector3.zero;
   rb.position=position;rb.rotation=Quaternion.identity;
   Target.SetPositionAndRotation(position,Quaternion.identity);
   Physics.SyncTransforms();
  }
  void FixedUpdate(){
   if(!Running||Agent.CompletedEpisodes!=expectedSdkEpisodes)return;
   trail.Sample(Current,Agent.body.position,true);
   if(!advancePending)return;
   advancePending=false;
   PlaceStation(Current.reached);
   Current.goals.Add(Target.position);
   legStart=Time.fixedTime;
   trail.Advance(Target.position);
  }
  public void TogglePause(){if(Ready&&Running&&!Checking)Time.timeScale=Time.timeScale==0?1:0;}
  public void StopEpisode(){if(Ready&&!Checking)End("STOPPED","Stopped. Press N to restart.","");}
  public void StartRandom(){
   if(!Ready||Checking)return;
   if(Running)End("STOPPED","Replaced by a random goal.","");
   spacing=bearing=0;goalCount=1;
   ResetAndStart();
  }
  public void BeginValidation(){
   if(!Ready||Checking)return;
   if(Running)End("STOPPED","A fresh validation episode was requested.","");
   UnityEngine.Random.InitState(13013);StartRandom();Checking=true;
  }
  public void CompleteValidation(bool pass){
   Checking=false;
   if(Running)End(pass?"MEASURED":"FAILED",pass?"Walking check complete. See the result below.":"Validation failed. See the walking report.","");
  }
  void GoalCollision(Collision collision){if(collision.transform.IsChildOf(Agent.transform)){Debug.Log("CRAWLER_GOAL_CONTACT goal="+Target.position+" robot="+Agent.body.position+" collider="+collision.transform.name);GoalReached();}}
  public void GoalReached(){
   // Multiple legs can report contact during one physics step.
   if(!Running||advancePending)return;
   Current.reached++;
   Current.contactTimes.Add(Elapsed);
   if(Current.reached==goalCount)End("SUCCESS",goalCount==1?"The robot touched the green goal.":"All five goals reached in one episode.","");
   else advancePending=true;
  }
  public void GroundFailure(string part){if(Running)End("FAILED","Ground contact: "+part+". Only lower legs may touch the floor.",part);}
  void Update(){
   if(!Ready||!Running)return;
   int delta=Agent.CompletedEpisodes-expectedSdkEpisodes;
   if(delta>0){Session.unexpectedResets+=delta;Current.unexpectedResets+=delta;End("FAILED","Unexpected SDK episode reset (not requested by Next episode).","");}
   else if(!advancePending&&LegElapsed>=30)End("TIMEOUT","No goal contact within 30 seconds on this leg.","");
  }
  void End(string outcome,string reason,string part){
   if(!Running)return;
   if(Agent.CompletedEpisodes==expectedSdkEpisodes)trail.Sample(Current,Agent.body.position,false);
   Current.legSeconds=LegElapsed;
   Current.simulatedSeconds=Time.time-startTime;Current.outcome=outcome;Current.reason=reason;Current.contactedBodyPart=part;Current.sdkEpisodes=Agent.CompletedEpisodes;Current.finalGoal=Target.position;
   Running=false;Time.timeScale=0;
   if(outcome=="FAILED"||outcome=="TIMEOUT")Session.failures++;
   if(outcome=="SUCCESS")Session.successes++;
   Session.episodes.Add(Current);Save();
   Debug.Log("CRAWLER_EPISODE_"+outcome+" episode="+Current.number+" reason="+reason+" report="+ReportPath);
  }
  void Save(){Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));File.WriteAllText(ReportPath,JsonUtility.ToJson(Session,true));}
  void OnDestroy(){trail?.Dispose();if(goal)goal.onCollisionEnterEvent.RemoveListener(GoalCollision);Time.timeScale=previousScale;if(Active==this)Active=null;}
 }
}
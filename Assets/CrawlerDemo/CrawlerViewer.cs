using UnityEngine;
using Unity.MLAgentsExamples;
namespace WoARobotics {
 [RequireComponent(typeof(CrawlerEpisodeController))]
 public sealed class CrawlerViewer : MonoBehaviour {
  Camera view; CrawlerPanel panel;
  public CrawlerPolicyInfo Policy {get; private set;}
  bool snap=true,dragging;Vector3 lastMouse;
  int framedEpisode,framedStation;
  float yaw=225,pitch=24,distance=12;
  float followYaw;
  Vector3 focus;
  bool resetFocus=true;
  public bool InspectorVisible {get; private set;}
  public void ToggleInspector(){if(!IsChecking)InspectorVisible=!InspectorVisible;}
  public float CameraYaw => yaw;
  public float CameraPitch => pitch;
  public float CameraDistance => distance;
  float UIScale => Mathf.Max(.01f, Mathf.Min(Screen.width/1180f,Screen.height/800f));
  public bool Overview {get;private set;}
  public bool ShowSetup {get;set;}=true;
  Rect RoutePanel => new Rect(Screen.width/UIScale-348,16,328,ShowSetup?234:44);
  Rect CameraPanel => new Rect(Screen.width/UIScale-420,Screen.height/UIScale-137,400,119);
  public void Orbit(float horizontal,float vertical){if(!float.IsFinite(horizontal)||!float.IsFinite(vertical))return;Overview=false;yaw=Mathf.Repeat(yaw+horizontal,360);pitch=Mathf.Clamp(pitch+vertical,10,80);snap=true;}
  public void Zoom(float amount){if(!float.IsFinite(amount))return;Overview=false;distance=Mathf.Clamp(distance+amount,6,35);snap=true;}
  public void ToggleOverview(){Overview=!Overview;snap=resetFocus=true;if(Overview)ShowSetup=false;}
  public void StartRoute(bool five,float spacing,float bearing){
   if(IsChecking||!Episodes.Ready)return;
   Episodes.StartRoute(five,spacing,bearing);
   ShowSetup=false;
   pitch=20;distance=14;snap=true;
  }
  public void ResetView(){Overview=false;yaw=225;pitch=24;distance=12;snap=true;}
  public CrawlerEpisodeController Episodes => GetComponent<CrawlerEpisodeController>();
  public CrawlerAgent SelectedAgent => Episodes.Agent;
  public bool IsChecking => CrawlerVerification.Active&&CrawlerVerification.Active.IsRunning;
  void ResizeView(){
   if(!view)return;
   float edge=440f*UIScale/Mathf.Max(1,Screen.width);
   var area=new Rect(edge,0,1-edge,1);
   if(view.rect!=area)view.rect=area;
  }
  void Start(){view=Camera.main;if(!view)view=FindAnyObjectByType<Camera>();if(view){var fly=view.GetComponent<FlyCamera>();if(fly)fly.enabled=false;view.fieldOfView=45;ResizeView();Policy=new CrawlerPolicyInfo(SelectedAgent);}}
  public void TogglePause(){if(!IsChecking)Episodes.TogglePause();}
  public void NextEpisode(){if(!IsChecking){Episodes.NextEpisode();snap=true;}}
  public void StopEpisode(){if(!IsChecking)Episodes.StopEpisode();}
  public void RunCheck(){if(!IsChecking&&Episodes.Ready)CrawlerVerification.BeginFromUI();}
  void Update(){
   ResizeView();
   if(Input.GetKeyDown(KeyCode.I))ToggleInspector();
   if(Input.GetKeyDown(KeyCode.Escape))Application.Quit();if(Input.GetKeyDown(KeyCode.N))NextEpisode();if(Input.GetKeyDown(KeyCode.P))TogglePause();if(Input.GetKeyDown(KeyCode.V))ResetView();
   if(Input.GetKeyDown(KeyCode.M))ToggleOverview();
   var mouse=Input.mousePosition;var guiMouse=new Vector2(mouse.x/UIScale,(Screen.height-mouse.y)/UIScale);
   bool overScene=view&&view.pixelRect.Contains(mouse)&&!CameraPanel.Contains(guiMouse)&&!RoutePanel.Contains(guiMouse);
   if(Input.GetMouseButtonDown(1)){dragging=overScene;lastMouse=mouse;}
   if(Input.GetMouseButton(1)&&dragging){var delta=mouse-lastMouse;Orbit(delta.x*.25f,delta.y*.2f);lastMouse=mouse;}
   if(Input.GetMouseButtonUp(1))dragging=false;
   if(overScene&&Input.mouseScrollDelta.y!=0)Zoom(-Input.mouseScrollDelta.y*2);
  }
  void LateUpdate(){
   if(!SelectedAgent||!view||!Episodes.Ready)return;
   var record=Episodes.Current;
   // Aim once per new goal. The user can still orbit freely between contacts.
   bool newEpisode=framedEpisode!=record.number;
   if(newEpisode){snap=resetFocus=true;framedEpisode=record.number;}
   if(record.spacing>0&&(newEpisode||framedStation!=record.goals.Count)){
    var direction=SelectedAgent.body.position-Episodes.Target.position;
    yaw=Mathf.Repeat(Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,360);
    framedStation=record.goals.Count;
   }
   view.orthographic=Overview;
   if(Overview){
    float radius=record.spacing>0?record.spacing:Mathf.Max(10,CrawlerTrail.Distance(record.origin,record.initialGoal));
    float halfWidth=view.pixelWidth/UIScale/2;
    float usableHeight=view.pixelHeight/UIScale-RoutePanel.yMax-155;
    float scale=(radius+5)/Mathf.Min(halfWidth,usableHeight/2);
    view.orthographicSize=view.pixelHeight/UIScale*scale/2;
    var centerPoint=record.origin+Vector3.back*((155-RoutePanel.yMax)*scale/2);
    view.transform.SetPositionAndRotation(centerPoint+Vector3.up*95,Quaternion.Euler(90,0,0));
    return;
   }
   // Orbit and aim around the same filtered point. Reject footfall bob more
   // strongly than forward motion. Never feed the camera back into physics.
   Vector3 center=SelectedAgent.body.position+Vector3.up*.3f;
   float dt=Time.unscaledDeltaTime;
   if(resetFocus)focus=center;
   else if(Time.timeScale>0){
    float y=Mathf.Lerp(focus.y,center.y,1-Mathf.Exp(-3f*dt));
    focus=Vector3.Lerp(focus,center,1-Mathf.Exp(-10f*dt));
    focus.y=y;
   }
   if(snap)followYaw=yaw;
   else if(Time.timeScale>0)followYaw=Mathf.LerpAngle(followYaw,yaw,1-Mathf.Exp(-4.5f*dt));
   float a=followYaw*Mathf.Deg2Rad,p=pitch*Mathf.Deg2Rad;
   view.transform.position=focus+distance*new Vector3(Mathf.Sin(a)*Mathf.Cos(p),Mathf.Sin(p),Mathf.Cos(a)*Mathf.Cos(p));
   view.transform.LookAt(focus);
   resetFocus=snap=false;
  }
  void OnGUI(){
   if(panel==null)panel=new CrawlerPanel(this);
   var saved=GUI.matrix;
   float scale=UIScale;
   try{
    GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
    panel.Draw(Screen.height/scale, CameraPanel, RoutePanel);
   }finally{GUI.matrix=saved;}
  }
 }
}

using UnityEngine;
// Prototype travel helpers, displayed as a small debugging overlay.
public class PlaytestShortcuts05:MonoBehaviour {
 public AlleyGame game;public Transform desk,apartment,mirror;public Renderer mirrorSurface;bool help=true;
 void Start(){Application.targetFrameRate=60;QualitySettings.vSyncCount=0;Physics.gravity=new Vector3(0,-9.81f,0);Time.fixedDeltaTime=.02f;Physics.defaultSolverIterations=8;Physics.defaultSolverVelocityIterations=2;game.BeginGame();}
 public void Travel(Transform target){
  if(!target)return;var use=GetComponent<PhysicsInteractor05>();if(use)use.Drop();if(game.guard&&game.guard.InTerminal)game.guard.LeaveTerminal();var cc=GetComponent<CharacterController>();cc.enabled=false;transform.position=target.position+Vector3.up*.06f;cc.enabled=true;game.ResetMovementView();game.BeginGame();
 }
 public void VisitMirror(){
  Travel(mirror);
  if(mirrorSurface)game.LookAtMirror(mirrorSurface.bounds.center+Vector3.up*.15f);
 }
 void Update(){if(Input.GetKeyDown(KeyCode.F1))help=!help;if(Input.GetKeyDown(KeyCode.F2))Travel(desk);if(Input.GetKeyDown(KeyCode.F3))Travel(apartment);if(Input.GetKeyDown(KeyCode.F4))VisitMirror();if(transform.position.y<-8)Travel(desk);}
 GUIStyle style;
 void OnGUI(){
  if(!help||game.IsPaused||game.guard&&game.guard.InTerminal)return;
  // Bản 14 (mục 12): chữ HUD bị cắt ở mép dưới — khung cao cố định 40 px không đủ 2 dòng và cỡ chữ không theo độ phân giải.
  // Sửa: cỡ chữ co giãn theo chiều cao màn hình, đo chiều cao thật của khối chữ, cách mép dưới 36 px (nhân tỷ lệ).
  if(style==null){style=new GUIStyle(GUI.skin.label){wordWrap=true};style.normal.textColor=new Color(.83f,.87f,.88f);}
  float uiScale=Screen.height/1080f;
  style.fontSize=Mathf.Clamp(Mathf.RoundToInt(15*uiScale),11,16);
  string hudText="WASD: đi · Chuột: nhìn · Chuột phải: zoom · Shift: chạy · Space: nhảy · E: tương tác · F: đèn pin\nF2: phòng trực · F3: căn 101 · F4: gương 403 · F5: khu xem 6 nhân vật · F1: ẩn hướng dẫn";
  float hudHeight=style.CalcHeight(new GUIContent(hudText),Screen.width-72);
  GUI.Label(new Rect(36,Screen.height-hudHeight-6*uiScale,Screen.width-72,hudHeight),hudText,style);
 }
}


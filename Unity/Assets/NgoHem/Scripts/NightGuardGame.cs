using UnityEngine;
// Twelve feeds, staggered captures, three physical four-way monitors.
public class NightGuardGame:MonoBehaviour {
 public AlleyGame player;public Camera[] cameras;public Renderer[] monitors;public Shader monitorShader;
 public Transform deskUse,deskView,evidence,door302;public GameObject apparition;
 public bool InTerminal{get;private set;}public bool Recorded{get;private set;}public bool Collected{get;private set;}public bool Complete{get;private set;}
 public int selected=3;public int RenderedFrames{get;private set;}public bool Expanded{get;private set;}public bool DeskMode{get;private set;}
 Texture ReviewFrame=>tape[(next-stored+tape.Length+(int)(Time.unscaledTime*7)%stored)%tape.Length];
 public Texture ActiveFeed=>feeds==null?null:Reviewing&&selected==3&&stored>0?ReviewFrame:feeds[selected];public RenderTexture[] MonitorAtlases=>atlases;
 public double[] CaptureMilliseconds{get;private set;}public int[] CaptureCounts{get;private set;}
 RenderTexture[] feeds,atlases;Material[] screens;float[] due;Vector3 savedViewPosition;Quaternion savedViewRotation;int savedMask;float renderAt,knockAt;int warmIndex;NPCActor12 ghostActor;LODGroup[] trees;AudioSource knock;bool torchWasOn;AudioClip cachedKnock;GUIStyle title,small,feedTitle;
 Light corridor;
 readonly RenderTexture[] tape=new RenderTexture[12];
 int stored,next;
 public bool Reviewing {get;private set;}
 public int FramesOnTape=>stored;
 public string Objective=>Complete?"Đã khép hồ sơ 302   ·   Có thể tiếp tục khám phá khu nhà.":Collected?"Quay lại phòng trực, đối chiếu dấu vết với bản ghi.":Recorded?"Tầng 3   /   Cúi nhìn dấu vết sát khung cửa 302, nhấn E để chụp.":"Đến phòng trực. Kiểm tra camera K04, ghi lại bất thường.";
 public string TerminalHint=>"← → / bấm ô: chọn camera · Space: phóng lớn · Tab: nhìn bàn trực · R: lưu clip · E / Esc: rời bàn";
 void Start(){
  ghostActor=apparition?apparition.GetComponent<NPCActor12>():null;var allTrees=FindObjectsByType<LODGroup>(FindObjectsSortMode.None);var list=new System.Collections.Generic.List<LODGroup>();foreach(var t in allTrees)if(t.name.Contains("Tree04"))list.Add(t);trees=list.ToArray();
  feeds=new RenderTexture[cameras.Length];due=new float[cameras.Length];CaptureMilliseconds=new double[cameras.Length];CaptureCounts=new int[cameras.Length];atlases=new RenderTexture[monitors.Length];screens=new Material[monitors.Length];
  for(int i=0;i<cameras.Length;i++){feeds[i]=new RenderTexture(i==3?768:320,i==3?432:180,16,RenderTextureFormat.ARGB32){name="CCTV K"+(i+1),filterMode=FilterMode.Bilinear};feeds[i].Create();var c=cameras[i];c.targetTexture=feeds[i];c.enabled=false;c.allowHDR=false;c.allowMSAA=false;c.farClipPlane=70;c.renderingPath=i==3?RenderingPath.Forward:RenderingPath.VertexLit;c.cullingMask&=~(1<<30);}
  for(int i=0;i<monitors.Length;i++){atlases[i]=new RenderTexture(640,360,0,RenderTextureFormat.ARGB32){name="CCTV four-way "+i};atlases[i].Create();screens[i]=new Material(monitorShader?monitorShader:Shader.Find("Unlit/Texture"));screens[i].mainTexture=atlases[i];monitors[i].sharedMaterial=screens[i];Compose(i);}
  var k=cameras[3];
  k.transform.position=new Vector3(-16.67f,9.41f,36.52f);
  k.transform.LookAt(new Vector3(-15.48f,8.10f,39.50f));
  k.fieldOfView=51;k.nearClipPlane=.06f;
  corridor=new GameObject("K04 diffuse").AddComponent<Light>();
  corridor.enabled=false;corridor.type=LightType.Point;corridor.range=5.4f;corridor.intensity=1.49f;
  corridor.color=new Color(.86f,.94f,1);corridor.renderMode=LightRenderMode.ForcePixel;
  corridor.transform.position=new Vector3(-16.42f,8.99f,38.25f);
  knock=gameObject.AddComponent<AudioSource>();knock.spatialBlend=1;knock.minDistance=1;knock.maxDistance=15;transform.position=door302.position;if(apparition)apparition.SetActive(false);
 }
 void Compose(int group){var old=RenderTexture.active;RenderTexture.active=atlases[group];GL.Clear(true,true,new Color(.01f,.015f,.018f));GL.PushMatrix();GL.LoadPixelMatrix(0,640,360,0);for(int j=0;j<4;j++){int i=group*4+j;if(i<feeds.Length)Graphics.DrawTexture(new Rect((j%2)*320+2,(j/2)*180+2,316,176),feeds[i]);}GL.PopMatrix();RenderTexture.active=old;}
 public void Select(int index){selected=(index+cameras.Length)%cameras.Length;Reviewing=false;if(due!=null)due[selected]=0;if(InTerminal&&selected==3&&!Recorded)Capture(3,true);}
 public void ToggleDesk(){DeskMode=!DeskMode;}
 public bool EnterTerminal(){
  if(InTerminal||Vector3.Distance(player.view.position,deskUse.position)>2.1f)return false;
  savedViewPosition=player.view.localPosition;savedViewRotation=player.view.localRotation;var cam=player.view.GetComponent<Camera>();savedMask=cam.cullingMask;cam.cullingMask&=~((1<<28)|(1<<29)|(1<<30));InTerminal=true;Expanded=false;DeskMode=false;
  torchWasOn=player.flashlight.enabled;player.flashlight.enabled=false;player.view.position=deskView.position;player.view.LookAt(monitors[1].bounds.center);
  if(!Application.isBatchMode){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}if(!Recorded||Collected)selected=3;
  Capture(selected,selected==3&&!Recorded);
  if(Collected){Complete=true;Reviewing=stored>0;Expanded=true;player.Notify("Bản ghi K04 khớp dấu vết tại 302. Đã lưu vào sổ trực.",6);}return true;
 }
 public void LeaveTerminal(){if(!InTerminal)return;InTerminal=false;Reviewing=Expanded=DeskMode=false;player.flashlight.enabled=torchWasOn;player.view.localPosition=savedViewPosition;player.view.localRotation=savedViewRotation;player.view.GetComponent<Camera>().cullingMask=savedMask;if(!Application.isBatchMode){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}if(apparition)apparition.SetActive(false);}
 public bool Record(){if(!InTerminal||selected!=3||Recorded||DeskMode)return false;
  Capture(3,true);Recorded=true;Reviewing=true;Expanded=true;player.Notify("Đã lưu đoạn camera K04 / cửa 302. Lên kiểm tra hiện trường.",6);return true;}
 public bool CanPhotograph(){
  if(!Recorded||Collected||InTerminal||!evidence)return false;
  Vector3 origin=player.view.position,delta=evidence.position-origin;
  if(delta.sqrMagnitude>2.45f*2.45f||Vector3.Dot(delta.normalized,player.view.forward)<.991f)return false;
  return !Physics.Raycast(origin,delta.normalized,out var hit,delta.magnitude-.025f,AlleyGame.InteractionMask,QueryTriggerInteraction.Ignore)||hit.transform==evidence;
 }
 public bool TryInteract(){if(InTerminal){LeaveTerminal();return true;}if(Vector3.Distance(player.view.position,deskUse.position)<2.1f)return EnterTerminal();if(CanPhotograph()){Collected=true;player.Notify("Đã chụp dấu vết tại cửa 302. Mang về đối chiếu với clip.",6);return true;}return false;}
 void Update(){
  if(feeds==null)return;if(!player.HasStarted&&warmIndex<cameras.Length&&Time.unscaledTime>=renderAt){Capture(warmIndex++,false);renderAt=Time.unscaledTime+.12f;return;}bool visible=InTerminal||Vector3.SqrMagnitude(player.transform.position-deskUse.position)<36;
  if(visible&&Time.unscaledTime>=renderAt){int index=-1;float late=-1;for(int i=0;i<due.Length;i++){float x=Time.unscaledTime-due[i];if(x>=0&&x>late){late=x;index=i;}}if(InTerminal&&selected==3&&!Recorded&&Time.unscaledTime>=due[3])index=3;
  if(index>=0){Capture(index,InTerminal&&index==3&&!Recorded);due[index]=Time.unscaledTime+(InTerminal&&index==selected? .12f:1.8f);}
  renderAt=Time.unscaledTime+(InTerminal?.041f:.095f);}
  if(!InTerminal)return;if(selected==3&&!Recorded&&Time.time>knockAt){knockAt=Time.time+.78f;knock.PlayOneShot(KnockClip());}
  if(Input.GetKeyDown(KeyCode.RightArrow))Select(selected+1);if(Input.GetKeyDown(KeyCode.LeftArrow))Select(selected-1);if(Input.GetKeyDown(KeyCode.R)){
   if(Recorded&&stored>0){selected=3;Reviewing=!Reviewing;DeskMode=false;Expanded=true;}
   else if(!Record()){Select(3);Expanded=true;DeskMode=false;}
  }if(Input.GetKeyDown(KeyCode.Space)){Expanded=!Expanded;DeskMode=false;}if(Input.GetKeyDown(KeyCode.Tab))ToggleDesk();
 }
 void Capture(int index,bool ghost){
  if(apparition)apparition.SetActive(ghost);if(ghost&&ghostActor)ghostActor.Pose(Time.time);
  foreach(var t in trees)if(t)t.ForceLOD(2);
  var clock=System.Diagnostics.Stopwatch.StartNew();Shader.SetGlobalFloat("_CCTVView09",1);
  corridor.enabled=index==3;
  try{cameras[index].Render();
   if(ghost&&index==3){
    if(!tape[next]){tape[next]=new RenderTexture(feeds[index].width,feeds[index].height,0);tape[next].Create();}
    Graphics.Blit(feeds[index],tape[next]);stored=Mathf.Min(stored+1,tape.Length);next=(next+1)%tape.Length;
   }
  }finally{corridor.enabled=false;Shader.SetGlobalFloat("_CCTVView09",0);foreach(var t in trees)if(t)t.ForceLOD(-1);if(apparition)apparition.SetActive(false);}
  clock.Stop();CaptureMilliseconds[index]+=clock.Elapsed.TotalMilliseconds;CaptureCounts[index]++;RenderedFrames++;Compose(index/4);
 }
 public void DrawTerminal(){
  if(title==null){title=new GUIStyle(GUI.skin.label){fontSize=20,fontStyle=FontStyle.Bold};small=new GUIStyle(GUI.skin.label){fontSize=13,wordWrap=true};feedTitle=new GUIStyle(GUI.skin.label){fontSize=13,fontStyle=FontStyle.Bold};title.normal.textColor=new Color(.78f,.9f,.82f);small.normal.textColor=new Color(.8f,.86f,.85f);feedTitle.normal.textColor=Color.white;}
  if(!DeskMode){GUI.color=new Color(.008f,.014f,.018f,1);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=Color.white;GUI.Label(new Rect(22,14,Screen.width-44,32),"PHÒNG TRỰC B2  /  GIÁM SÁT 12 CAMERA",title);
   if(Expanded){GUI.DrawTexture(new Rect(24,58,Screen.width-48,Screen.height-130),ActiveFeed,ScaleMode.ScaleToFit,false);GUI.Label(new Rect(34,62,300,25),"K"+(selected+1).ToString("00")+(Reviewing?"  /  BẢN GHI":"  /  TRỰC TIẾP"),feedTitle);}
   else{float w=(Screen.width-60)/4f,h=(Screen.height-140)/3f;for(int i=0;i<feeds.Length;i++){var r=new Rect(18+(i%4)*(w+7),58+(i/4)*(h+7),w,h);GUI.color=i==selected?new Color(.42f,.76f,.60f):new Color(.12f,.18f,.20f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;GUI.DrawTexture(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),feeds[i],ScaleMode.ScaleToFit,false);GUI.Label(new Rect(r.x+8,r.y+5,110,23),"K"+(i+1).ToString("00")+"  ● LIVE",feedTitle);if(GUI.Button(r,"",GUIStyle.none))Select(i);}}
  }
  GUI.color=new Color(.012f,.022f,.025f,.95f);GUI.DrawTexture(new Rect(0,Screen.height-57,Screen.width,57),Texture2D.whiteTexture);GUI.color=Color.white;GUI.Label(new Rect(20,Screen.height-53,Screen.width-40,24),Recorded?TerminalHint.Replace("lưu clip","xem lại / trực tiếp"):TerminalHint,small);GUI.Label(new Rect(20,Screen.height-29,Screen.width-40,22),Complete?"HỒ SƠ 302   /   Dấu vết trùng khớp với K04. Đã hoàn tất ca trực.":Recorded?"K04: ĐÃ LƯU BẢN GHI · E để rời bàn và kiểm tra 302":"Đang chọn K"+(selected+1).ToString("00")+" · R để ghi lại bất thường ở K04",small);
 }
 AudioClip KnockClip(){if(cachedKnock)return cachedKnock;int rate=22050;float[] a=new float[rate/4];for(int i=0;i<a.Length;i++){float t=i/(float)rate;a[i]=Mathf.Sin(t*2*Mathf.PI*92)*Mathf.Exp(-t*43)*.55f;}cachedKnock=AudioClip.Create("Door impact original",a.Length,1,rate,false);cachedKnock.SetData(a,0);return cachedKnock;}
 void OnDestroy(){if(corridor)Destroy(corridor.gameObject);foreach(var frame in tape)if(frame){frame.Release();Destroy(frame);}if(feeds!=null)foreach(var t in feeds)if(t){t.Release();Destroy(t);}if(atlases!=null)foreach(var t in atlases)if(t){t.Release();Destroy(t);}if(screens!=null)foreach(var m in screens)if(m)Destroy(m);if(cachedKnock)Destroy(cachedKnock);}
}




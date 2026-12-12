using UnityEngine;
using System;
using System.Linq;
using System.Collections.Generic;
// Humanoid clips provide locomotion and the authored finger grip. IK aims the
// complete arm pose, preserving its wrist relationship instead of folding it.
[DefaultExecutionOrder(50)] [RequireComponent(typeof(Animator))]
public class GuardMotion10:MonoBehaviour {
 public Shader lensShader;public AlleyGame game;
 public float Speed{get;private set;}public float AimWeight{get;private set;}public float WristAngle{get;private set;}public float AimDot{get;private set;}public float GripRadius{get;private set;}public float FootError{get;private set;}
 public Transform BeamOrigin{get;private set;}public bool HumanReady=>anim&&anim.isHuman&&anim.avatar&&anim.avatar.isValid;
 public float GaitPhase=>anim?anim.GetCurrentAnimatorStateInfo(0).normalizedTime%1:0;public int StepCount{get;private set;}
 Animator anim;GuardCharacter01 old;PhysicsInteractor05 use;Transform hand,forearm,upper,index,middle,ring,pinky;
 Transform thumbBase,thumbMid,thumbEnd;
 Transform leftArm,leftElbow,leftWrist,leftIndex,leftPinky;Vector3 last;Transform[,] gripJoints=new Transform[4,3];
 GameObject torch,viewTorch;Renderer lens,viewLens,glare,viewGlare;MaterialPropertyBlock block;List<Renderer> leftHands=new List<Renderer>(),rightHands=new List<Renderer>();
 class Foot{public bool contact;public Vector3 anchor,previous;public bool initialized;public float drop;}
 Foot leftFoot=new Foot(),rightFoot=new Foot();
 Transform B(HumanBodyBones b)=>anim.GetBoneTransform(b);
 void Awake(){
  game=GetComponentInParent<AlleyGame>();anim=GetComponent<Animator>();old=GetComponent<GuardCharacter01>();if(old)old.animate=false;if(!HumanReady){Debug.LogError("Guard10 requires a valid humanoid avatar.");enabled=false;return;}
  anim.applyRootMotion=false;anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;use=game.GetComponent<PhysicsInteractor05>();hand=B(HumanBodyBones.RightHand);forearm=B(HumanBodyBones.RightLowerArm);upper=B(HumanBodyBones.RightUpperArm);index=B(HumanBodyBones.RightIndexProximal);middle=B(HumanBodyBones.RightMiddleProximal);ring=B(HumanBodyBones.RightRingProximal);pinky=B(HumanBodyBones.RightLittleProximal);last=game.transform.position;block=new MaterialPropertyBlock();
  leftArm=B(HumanBodyBones.LeftUpperArm);leftElbow=B(HumanBodyBones.LeftLowerArm);leftWrist=B(HumanBodyBones.LeftHand);
  leftIndex=B(HumanBodyBones.LeftIndexProximal);leftPinky=B(HumanBodyBones.LeftLittleProximal);
  thumbBase=B(HumanBodyBones.RightThumbProximal);thumbMid=B(HumanBodyBones.RightThumbIntermediate);thumbEnd=B(HumanBodyBones.RightThumbDistal);
  string[] fingers={"Index","Middle","Ring","Little"};string[] segments={"Proximal","Intermediate","Distal"};for(int f=0;f<4;f++)for(int j=0;j<3;j++)gripJoints[f,j]=B((HumanBodyBones)Enum.Parse(typeof(HumanBodyBones),"Right"+fingers[f]+segments[j]));
  game.view.GetComponent<Camera>().cullingMask=(game.view.GetComponent<Camera>().cullingMask&~((1<<28)|(1<<29)))|(1<<30);CreateViewHands();torch=MakeTorch(29,"Guard10 physical flashlight",out lens,out glare);viewTorch=MakeTorch(30,"Guard10 view flashlight",out viewLens,out viewGlare);BeamOrigin=new GameObject("LGT_Flashlight_Emitter10").transform;BeamOrigin.SetParent(torch.transform,false);BeamOrigin.localPosition=Vector3.forward*.155f;
  viewTorch.transform.SetParent(torch.transform,false);
  InitTurning();
 }
 void CreateViewHands(){foreach(var sk in GetComponentsInChildren<SkinnedMeshRenderer>().ToArray()){
  if(sk.name!="GuardHands"&&!sk.name.StartsWith("GuardRolledCuff")&&!sk.name.StartsWith("Guard11_CoatSleeve"))continue;
  var copy=Instantiate(sk,sk.transform.parent);copy.name="View / "+sk.name;copy.gameObject.layer=30;copy.bones=sk.bones;copy.rootBone=sk.rootBone;copy.quality=SkinQuality.Bone4;copy.updateWhenOffscreen=true;copy.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;copy.receiveShadows=false;
  if(sk.name=="GuardHands"){copy.name="View / RightHand";copy.sharedMesh=rightViewMesh ? rightViewMesh : HalfHand(sk,"Right");var lc=Instantiate(copy,copy.transform.parent);lc.name="View / LeftHand";lc.sharedMesh=leftViewMesh ? leftViewMesh : HalfHand(sk,"Left");leftHands.Add(lc);rightHands.Add(copy);}else if(sk.name.Contains("Left")||sk.name.EndsWith("_L"))leftHands.Add(copy);else rightHands.Add(copy);
 }}
 public Mesh leftViewMesh, rightViewMesh;
 public static Mesh HalfHand(SkinnedMeshRenderer sk,string side){var mesh=Instantiate(sk.sharedMesh);mesh.name="View "+side+" hand10";var weights=mesh.boneWeights;var belongs=sk.bones.Select(b=>b&&(b.name.Contains(side+"Hand")||b.name.Contains(side+"ForeArm"))).ToArray();float Weight(int i){var w=weights[i];return(belongs[w.boneIndex0]?w.weight0:0)+(belongs[w.boneIndex1]?w.weight1:0)+(belongs[w.boneIndex2]?w.weight2:0)+(belongs[w.boneIndex3]?w.weight3:0);}for(int s=0;s<mesh.subMeshCount;s++){var tris=mesh.GetTriangles(s);var kept=new List<int>();for(int i=0;i<tris.Length;i+=3)if(Weight(tris[i])+Weight(tris[i+1])+Weight(tris[i+2])>1.5f){kept.Add(tris[i]);kept.Add(tris[i+1]);kept.Add(tris[i+2]);}mesh.SetTriangles(kept,s);}return mesh;}
 void Update(){
  Vector3 delta=game.transform.position-last;last=game.transform.position;delta.y=0;float actual=delta.magnitude>1?0:delta.magnitude/Mathf.Max(.001f,Time.deltaTime);Speed=Mathf.MoveTowards(Speed,Mathf.Min(5,actual),Time.deltaTime*18);bool seated=game.guard&&game.guard.InTerminal;AimWeight=Mathf.MoveTowards(AimWeight,game.flashlight.enabled&&!seated?1:0,Time.deltaTime*5);
  UpdateBodyYaw(seated);
  float sp=seated?0:Mathf.Max(Speed,turnStep);anim.SetFloat("Speed",sp,.08f,Time.deltaTime);if(hasDirParam)anim.SetFloat("PlaybackDir",seated?1:playDir);
  // Bản 11: khi tốc độ vượt ngưỡng clip nhanh nhất thì tăng tốc phát, dưới ngưỡng clip đi chậm nhất thì
  // giảm tốc phát (thay vì trộn với Idle), để bước chân không trượt trên mặt đất.
  if(game.realisticGait){if(maxThreshold<0)ReadThresholds();float play=1;if(sp>maxThreshold&&maxThreshold>0)play=sp/maxThreshold;else if(sp>.35f&&sp<minWalkThreshold)play=Mathf.Lerp(.7f,1,Mathf.InverseLerp(.35f,minWalkThreshold,sp));anim.speed=Mathf.MoveTowards(anim.speed,Mathf.Clamp(play,.6f,1.45f),Time.deltaTime*2);}anim.SetBool("Seated",seated);if(anim.layerCount>2)anim.SetLayerWeight(2,AimWeight);
  // Bản 12: thân dưới (hông + chân) có hướng riêng (bodyYaw), thân trên + đầu vặn về hướng camera.
 }
 [SerializeField] float authoredWalk, authoredJog;
 public void SetGaitThresholds(float walk, float jog) { authoredWalk = walk; authoredJog = jog; }
 float maxThreshold=-1,minWalkThreshold=1.2f;
 // ---- Bản 11b: thân người phản ứng theo vật lý ----
 // Nghiêng thân để giữ trọng tâm khi có gia tốc: góc ≈ atan(a/g). Người chạy nghiêng trước 5-8°,
 // vào cua nghiêng vào tâm (a = v·ω), phanh gấp ngả ra sau. Đầu bù ngược ~60% để mắt giữ thăng bằng.
 Vector3 dynLastVel,dynLeanVel;Vector2 dynLean;float dynLastYaw,dynBreath;CharacterController dynCc;
 void BodyDynamics(){
  if(!game.realisticGait)return;float dt=Time.deltaTime;if(dt<=0)return;
  if(!dynCc)dynCc=game.GetComponent<CharacterController>();Vector3 v=dynCc?dynCc.velocity:Vector3.zero;v.y=0;
  Vector3 acc=(v-dynLastVel)/dt;dynLastVel=v;float yaw=game.transform.eulerAngles.y;float omega=Mathf.DeltaAngle(dynLastYaw,yaw)*Mathf.Deg2Rad/dt;dynLastYaw=yaw;
  Vector3 la=game.transform.InverseTransformDirection(acc);float sp=v.magnitude;
  float g=9.81f;float baseLean=Mathf.Lerp(1.2f,7.5f,Mathf.InverseLerp(1.4f,5.6f,sp));                        // nghiêng do lực cản + đạp đất
  float pitch=baseLean+Mathf.Clamp(Mathf.Atan2(la.z,g)*Mathf.Rad2Deg*.7f,-9,12);                                   // tăng tốc nghiêng trước, phanh ngả sau
  float roll=Mathf.Clamp(Mathf.Atan2(sp*omega,g)*Mathf.Rad2Deg*.65f+Mathf.Atan2(la.x,g)*Mathf.Rad2Deg*.4f,-14,14); // vào cua nghiêng vào tâm
  // đứng yên: dồn trọng tâm qua lại giữa hai chân rất chậm (chu kỳ ~6 s, ±1°) như người đứng gác thật
  float idleW=1-Mathf.InverseLerp(.05f,.4f,sp);float tt=Time.time;
  roll+=Mathf.Sin(tt*Mathf.PI*2/6.3f)*1.1f*idleW;pitch+=Mathf.Sin(tt*Mathf.PI*2/4.1f+1.3f)*.35f*idleW;
  // mệt: cúi người trước thêm tới 4° khi đang chạy/đi lúc thể lực cạn
  pitch+=(1-game.Stamina01)*4f*Mathf.InverseLerp(.3f,2f,sp);
  Vector2 want=new Vector2(pitch,roll);dynLean=Vector2.SmoothDamp(dynLean,want,ref dynLeanVel2,.16f,80f,dt);
  dynBreath+=dt*Mathf.Lerp(.27f,.75f,1-game.Stamina01)*Mathf.PI*2;float breath=Mathf.Sin(dynBreath)*Mathf.Lerp(.35f,1.6f,1-game.Stamina01);
  var spine=anim.GetBoneTransform(HumanBodyBones.Spine);var chest=anim.GetBoneTransform(HumanBodyBones.Chest);var head=anim.GetBoneTransform(HumanBodyBones.Head);var neck=anim.GetBoneTransform(HumanBodyBones.Neck);
  Vector3 right=game.transform.right,fwd=game.transform.forward;
  Quaternion Lean(float k)=>Quaternion.AngleAxis(dynLean.x*k,right)*Quaternion.AngleAxis(-dynLean.y*k,fwd);
  if(spine)spine.rotation=Lean(.45f)*spine.rotation;
  if(chest)chest.rotation=Quaternion.AngleAxis(breath,right)*Lean(.4f)*chest.rotation;
  if(neck)neck.rotation=Quaternion.Inverse(Lean(.25f))*neck.rotation;                                              // cổ + đầu bù lại cho mắt nhìn thẳng
  if(head)head.rotation=Quaternion.Inverse(Lean(.35f))*head.rotation;
 }
 Vector2 dynLeanVel2;
 // ---- Bản 12b: hạ hông khi một chân đứng thấp hơn (bậc thang, lề đường, dốc) ----
 // Chân IK chỉ duỗi được tới khi thẳng gối; nếu nền dưới một bàn chân thấp hơn gốc nhân vật thì người thật hạ hông
 // xuống đúng chừng đó (gối chân cao gập lại). Không hạ hông thì chân "treo lơ lửng" trên bậc dưới.
 float pelvisOffset,pelvisVel;
 void PelvisDrop(){float want=-Mathf.Clamp(Mathf.Max(leftFoot.drop,rightFoot.drop),0,.22f);
  pelvisOffset=Mathf.SmoothDamp(pelvisOffset,want,ref pelvisVel,.09f,2f,Time.deltaTime);
  if(Mathf.Abs(pelvisOffset)>.001f)anim.bodyPosition+=Vector3.up*pelvisOffset;}
 // ---- Bản 12: xoay người như người thật ----
 // Người thật không xoay cả thân theo mắt: xoay đầu trước (cổ ~±70°), rồi ngực, rồi hông; khi vặn quá ~65°
 // hoặc đứng yên vặn lâu thì bước chân xoay lại cho hông thẳng hướng nhìn ("turn in place").
 // Khi đi ngang (strafe) hông xoay theo hướng di chuyển tối đa 55° để chân bước tới (không trượt ngang),
 // thân trên vặn ngược lại để vẫn nhìn thẳng. Đi lùi: hông giữ hướng trước, clip đi được phát NGƯỢC (PlaybackDir = -1).
 [Header("Bản 12 - xoay người")]
 public float turnStartAngle=65f,maxStrafeHip=55f,maxBackHip=40f,settleDelay=1.2f;
 float bodyYaw,bodyYawVel,lastRootYaw,settleTimer,turnStep,playDir=1;bool turning,hasDirParam;Quaternion baseLocalRot;Vector3 headFwdLocal;
 public float BodyYaw=>bodyYaw;public bool TurningInPlace=>turning;
 void InitTurning(){baseLocalRot=transform.localRotation;lastRootYaw=game.transform.eulerAngles.y;foreach(var prm in anim.parameters)if(prm.name=="PlaybackDir")hasDirParam=true;
  var h=B(HumanBodyBones.Head);if(h)headFwdLocal=Quaternion.Inverse(h.rotation)*transform.forward;}
 public void ResetAfterTravel(){
  if(!game||!anim)return;
  last=game.transform.position;lastRootYaw=dynLastYaw=game.transform.eulerAngles.y;
  bodyYaw=bodyYawVel=turnStep=settleTimer=pelvisOffset=pelvisVel=0;turning=false;
  leftFoot.contact=rightFoot.contact=false;leftFoot.drop=rightFoot.drop=0;
  dynLastVel=Vector3.zero;dynLean=Vector2.zero;dynLeanVel2=Vector2.zero;
  SetBodyYaw();
 }
 void UpdateBodyYaw(bool seated){
  float dt=Time.deltaTime;float rootYaw=game.transform.eulerAngles.y;float dYaw=Mathf.DeltaAngle(lastRootYaw,rootYaw);lastRootYaw=rootYaw;
  if(seated||!game.realisticGait||dt<=0){bodyYaw=0;bodyYawVel=0;turning=false;turnStep=0;playDir=1;SetBodyYaw();return;}
  bodyYaw=Mathf.Clamp(bodyYaw-dYaw,-120,120);                                         // chỉ xoay chuột: hông đứng yên trong thế giới
  if(!dynCc)dynCc=game.GetComponent<CharacterController>();Vector3 v=dynCc?dynCc.velocity:Vector3.zero;v.y=0;
  Vector3 lv=game.transform.InverseTransformDirection(v);float spd=lv.magnitude;float moveW=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,1.1f,spd));
  float dirWant=1;
  if(moveW>.02f){
   float moveAng=Mathf.Atan2(lv.x,lv.z)*Mathf.Rad2Deg;bool back=Mathf.Abs(moveAng)>110;
   float hip=back?Mathf.Clamp(Mathf.DeltaAngle(0,moveAng+180),-maxBackHip,maxBackHip):Mathf.Clamp(moveAng,-maxStrafeHip,maxStrafeHip);
   if(back)dirWant=-1;
   bodyYaw=Mathf.SmoothDampAngle(bodyYaw,hip*moveW,ref bodyYawVel,Mathf.Lerp(.32f,.14f,moveW),540,dt);   // đang đi: hông bám hướng bước
   turning=false;settleTimer=0;
  }else{
   settleTimer=Mathf.Abs(dYaw)/dt<12?settleTimer+dt:0;
   if(!turning&&(Mathf.Abs(bodyYaw)>turnStartAngle||(Mathf.Abs(bodyYaw)>18&&settleTimer>settleDelay)))turning=true;
   if(turning){bodyYaw=Mathf.SmoothDampAngle(bodyYaw,0,ref bodyYawVel,.24f,420,dt);if(Mathf.Abs(bodyYaw)<3&&Mathf.Abs(bodyYawVel)<20)turning=false;}
   else bodyYawVel=0;
  }
  // xoay tại chỗ = vài bước nhỏ: cho blend tree chạy chu kỳ đi chậm theo vận tốc góc của hông
  float wantStep=turning?Mathf.Clamp(Mathf.Abs(bodyYawVel)/160f,.35f,1.1f):0;turnStep=Mathf.MoveTowards(turnStep,wantStep,dt*(turning?6:3));
  playDir=Mathf.MoveTowards(playDir,dirWant,dt*7);                                     // đổi chiều phát qua 0 trong ~0.3 s: khựng chân rất ngắn như người thật
  SetBodyYaw();
 }
 void SetBodyYaw(){if(transform==game.transform)return;   // phòng khi Animator gắn thẳng lên gốc người chơi: không tự xoay gốc
  var pr=transform.parent?transform.parent.rotation:Quaternion.identity;
  transform.localRotation=Quaternion.Inverse(pr)*Quaternion.AngleAxis(bodyYaw,Vector3.up)*pr*baseLocalRot;}
 void ApplyTwist(){
  if(!game.realisticGait)return;Vector3 up=Vector3.up;float y=-bodyYaw;
  var spine=B(HumanBodyBones.Spine);var chest=B(HumanBodyBones.Chest);var neck=B(HumanBodyBones.Neck);var head=B(HumanBodyBones.Head);
  // vặn thân phân bố theo cột sống người: thắt lưng ít (~22%), ngực nhiều (~33%), cổ ~20%; đầu lo phần còn lại
  if(spine)spine.rotation=Quaternion.AngleAxis(y*.22f,up)*spine.rotation;
  if(chest)chest.rotation=Quaternion.AngleAxis(y*.33f,up)*chest.rotation;
  if(neck)neck.rotation=Quaternion.AngleAxis(y*.20f,up)*neck.rotation;
  if(head){Vector3 hf=head.rotation*headFwdLocal;hf.y=0;Vector3 vf=game.view.forward;vf.y=0;
   if(hf.sqrMagnitude>1e-4f&&vf.sqrMagnitude>1e-4f){float res=Mathf.Clamp(Vector3.SignedAngle(hf,vf,up),-35,35);head.rotation=Quaternion.AngleAxis(res*.8f,up)*head.rotation;}}
 }
 void ReadThresholds(){if(authoredWalk > 0 && authoredJog >= authoredWalk){minWalkThreshold=authoredWalk;maxThreshold=authoredJog;return;}maxThreshold=4.1f;minWalkThreshold=2.25f;
#if UNITY_EDITOR
  var ac=anim.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
  if(ac)foreach(var st in ac.layers[0].stateMachine.states)if(st.state.motion is UnityEditor.Animations.BlendTree bt){float mx=0,mn=99;foreach(var c in bt.children){if(c.threshold>mx)mx=c.threshold;if(c.threshold>.3f&&c.threshold<mn)mn=c.threshold;}if(mx>0){maxThreshold=mx;minWalkThreshold=mn;}}
#else
  if(Locomotion11Thresholds.Max>0){maxThreshold=Locomotion11Thresholds.Max;minWalkThreshold=Locomotion11Thresholds.MinWalk;}
#endif
 }
 void OnAnimatorIK(int layer){if(!HumanReady||!game)return;bool seated=game.guard&&game.guard.InTerminal;
  if(layer==0){FootError=0;if(!seated){PelvisDrop();PlaceFoot(AvatarIKGoal.LeftFoot,leftFoot,anim.leftFeetBottomHeight);PlaceFoot(AvatarIKGoal.RightFoot,rightFoot,anim.rightFeetBottomHeight);}anim.SetLookAtWeight(.55f,0,.75f,0,.65f);anim.SetLookAtPosition(game.view.position+game.view.forward*4);if(use&&use.Held){anim.SetIKPositionWeight(AvatarIKGoal.LeftHand,.85f);anim.SetIKPosition(AvatarIKGoal.LeftHand,use.Held.worldCenterOfMass);}}
 }
 void PlaceFoot(AvatarIKGoal goal,Foot state,float sole){Vector3 pos=anim.GetIKPosition(goal);Quaternion rotation=anim.GetIKRotation(goal);if(!Physics.Raycast(pos+Vector3.up*.30f,Vector3.down,out var hit,.70f,~((1<<26)|(1<<28)|(1<<29)|(1<<30)),QueryTriggerInteraction.Ignore)){state.contact=false;state.drop=0;return;}float height=pos.y-hit.point.y-sole;float rootY=game.transform.position.y;state.drop=pos.y-rootY-sole<.06f?Mathf.Max(0,rootY-hit.point.y):0;bool low=height<.075f;Vector3 planted=pos;planted.y=hit.point.y+sole;if(low&&!state.contact){state.anchor=planted;if((Speed>.45f||turnStep>.35f)&&game.useAnimationSteps){game.PlayAnimatedStep(Mathf.Max(Speed,.9f));StepCount++;}}if(low&&state.contact&&Speed>.15f&&Vector3.Distance(state.anchor,planted)<.38f){planted.x=state.anchor.x;planted.z=state.anchor.z;}state.contact=low;float weight=1-Mathf.SmoothStep(.03f,.18f,Mathf.Max(0,height));anim.SetIKPositionWeight(goal,weight);anim.SetIKRotationWeight(goal,weight*.65f);anim.SetIKPosition(goal,planted);anim.SetIKRotation(goal,Quaternion.FromToRotation(rotation*Vector3.up,hit.normal)*rotation);FootError=Mathf.Max(FootError,Mathf.Max(0,height));}
 public static Vector3 CircleCenter(Vector3 a,Vector3 b,Vector3 c,Vector3 axis,out float radius){Vector3 origin=(a+b+c)/3;a-=axis*Vector3.Dot(a-origin,axis);b-=axis*Vector3.Dot(b-origin,axis);c-=axis*Vector3.Dot(c-origin,axis);Vector3 u=b-a,v=c-a,n=Vector3.Cross(u,v);if(n.sqrMagnitude<.00000001f){radius=.025f;return(a+c)*.5f;}var center=a+(v.sqrMagnitude*Vector3.Cross(n,u)+u.sqrMagnitude*Vector3.Cross(v,n))/(2*n.sqrMagnitude);radius=Vector3.Distance(center,a);if(radius>.07f||radius<.012f){radius=.025f;return(a+c)*.5f;}return center;}
 const float HandleRadius=.018f;
 Vector3 PalmNormal()=>Vector3.Cross(index.position-hand.position,pinky.position-hand.position).normalized;
 Vector3 GripCenter(){
  GripRadius=HandleRadius;
  return (index.position+middle.position+ring.position+pinky.position)*.25f-PalmNormal()*(HandleRadius+.008f);
 }
 // Place each finger bone around the cylindrical handle using its measured segment length.
 void WrapFingers(Vector3 center,Quaternion frame){
  Vector3 axis=frame*Vector3.forward, lateral=frame*Vector3.right, normal=frame*Vector3.up;
  for(int f=0;f<4;f++){
   Transform mid=gripJoints[f,1],end=gripJoints[f,2];
   Vector3 tipLocal=end.InverseTransformVector((end.position-mid.position)*.70f);
   float radius=HandleRadius+Mathf.Lerp(.008f,.005f,f/3f);
   for(int j=0;j<3;j++){
    Transform joint=gripJoints[f,j];
    Vector3 segment=j<2?gripJoints[f,j+1].position-joint.position:end.TransformVector(tipLocal);
    Vector3 radial=Vector3.ProjectOnPlane(joint.position-center,axis);
    float r=radial.magnitude,len=segment.magnitude;
    if(r<.001f||len<.001f)continue;
    float cos=Mathf.Clamp((r*r+radius*radius-len*len)/(2*r*radius),-1,1);
    Vector3 destination=radius*(radial.normalized*cos+Vector3.Cross(radial.normalized,axis)*Mathf.Sqrt(1-cos*cos));
    joint.rotation=Quaternion.FromToRotation(segment,destination-radial)*joint.rotation;
   }
  }
  if(!thumbBase||!thumbMid||!thumbEnd)return;
  Vector3 thumbTip=thumbEnd.InverseTransformVector((thumbEnd.position-thumbMid.position)*.62f);
  TurnSegment(thumbBase,thumbMid.position,center-lateral*.048f+normal*.001f+axis*.042f);
  TurnSegment(thumbMid,thumbEnd.position,center-lateral*.018f-normal*.016f+axis*.049f);
  TurnSegment(thumbEnd,thumbEnd.position+thumbEnd.TransformVector(thumbTip),center+lateral*.005f-normal*.022f+axis*.044f);
 }
 static void TurnSegment(Transform joint,Vector3 tip,Vector3 target){
  joint.rotation=Quaternion.FromToRotation(tip-joint.position,target-joint.position)*joint.rotation;
 }
 void AimArm(Transform view, Vector3 grip, Vector3 barrelAxis){
  Vector3 shoulder=upper.position;
  float armLength=Vector3.Distance(shoulder,forearm.position);
  float forearmLength=Vector3.Distance(forearm.position,hand.position);
  float reach=armLength+forearmLength;
  float lift=Mathf.SmoothStep(0,1,AimWeight);
  float swing=Mathf.Sin(GaitPhase*2f*Mathf.PI)*Mathf.Clamp01(Speed/2f);
  Vector3 lowGrip=shoulder+game.transform.right*.06f-Vector3.up*(reach*.78f)+game.transform.forward*(.17f+.055f*swing);
  float down=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.93f,-view.forward.y));
  Vector3 highGrip=view.TransformPoint(new Vector3(.155f+.068f*down,-.145f+.05f*down,reach*.61f));
  Vector3 desiredGrip=Vector3.Lerp(lowGrip,highGrip,lift);
  Vector3 lowAxis=(game.transform.forward-Vector3.up*.14f).normalized;
  Vector3 direction=Vector3.Slerp(lowAxis,(view.position+view.forward*6f-highGrip).normalized,lift);
  Vector3 hint=shoulder+game.transform.right*.09f-game.transform.up*.22f+game.transform.forward*Mathf.Lerp(-.04f,.26f,lift);
  Vector3 fingers=(index.position+middle.position)*.5f-hand.position;
  Quaternion from=Quaternion.LookRotation(barrelAxis,fingers);
  Quaternion to=Quaternion.LookRotation(direction,desiredGrip-hint);
  Quaternion change=to*Quaternion.Inverse(from);
  Vector3 restWrist=shoulder+game.transform.right*.05f-Vector3.up*(reach*.89f)+game.transform.forward*(.11f+.055f*swing);
  Vector3 targetWrist=Vector3.Lerp(restWrist,highGrip-change*(grip-hand.position),lift);
  Quaternion initialWrist=hand.rotation;
  SolveElbow(upper,forearm,hand,targetWrist,hint);
  Quaternion relaxed=Quaternion.LookRotation(direction,hand.position-forearm.position)*Quaternion.Inverse(from)*initialWrist;
  hand.rotation=Quaternion.Slerp(relaxed,change*initialWrist,lift);
 }
 static void SolveElbow(Transform shoulder,Transform elbow,Transform wrist,Vector3 wanted,Vector3 hint){
  Vector3 from=shoulder.position,target=wanted-from,line=target.normalized;
  float a=Vector3.Distance(from,elbow.position),b=Vector3.Distance(elbow.position,wrist.position);
  float distance=Mathf.Clamp(target.magnitude,Mathf.Abs(a-b)+.005f,(a+b)*.975f);
  Vector3 bend=Vector3.ProjectOnPlane(hint-from,line);
  if(bend.sqrMagnitude<.00001f)bend=Vector3.ProjectOnPlane(elbow.position-from,line);
  float along=(a*a-b*b+distance*distance)/(2f*distance);
  Vector3 nextElbow=from+line*along+bend.normalized*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
  shoulder.rotation=Quaternion.FromToRotation(elbow.position-from,nextElbow-from)*shoulder.rotation;
  elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,from+line*distance-elbow.position)*elbow.rotation;
 }
 void KeepFreeArmClear(){
  if(!leftIndex||!leftPinky||(use&&use.Held))return;
  // Retargeted clips can pull the left elbow through the ribs. Keep a natural clip when it already clears the coat.
  Vector3 side=Vector3.ProjectOnPlane(upper.position-leftArm.position,Vector3.up).normalized,front=Vector3.Cross(side,Vector3.up),shoulder=leftArm.position;
  float inward=Mathf.Max(Vector3.Dot(leftWrist.position-shoulder,side),Vector3.Dot(leftElbow.position-shoulder,side));
  float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.025f,.10f,inward));
  if(weight<=0)return;
  float reach=Vector3.Distance(shoulder,leftElbow.position)+Vector3.Distance(leftElbow.position,leftWrist.position);
  float swing=Mathf.Sin(GaitPhase*2*Mathf.PI)*Mathf.Clamp01(Speed/2);
  Vector3 wanted=shoulder-side*.055f-Vector3.up*(reach*.90f)+front*(.075f-.11f*swing);
  Vector3 hint=shoulder-side*.115f-Vector3.up*.22f-front*.12f;
  Vector3 fingers=(leftIndex.position+leftPinky.position)*.5f-leftWrist.position;
  Quaternion initial=Quaternion.LookRotation(fingers,leftIndex.position-leftPinky.position);
  Quaternion wrist=leftWrist.rotation;
  Quaternion upperLocal=leftArm.localRotation,elbowLocal=leftElbow.localRotation,handLocal=leftWrist.localRotation;
  SolveElbow(leftArm,leftElbow,leftWrist,wanted,hint);
  leftWrist.rotation=Quaternion.LookRotation(leftWrist.position-leftElbow.position,front)*Quaternion.Inverse(initial)*wrist;
  leftWrist.localRotation=Quaternion.Slerp(handLocal,leftWrist.localRotation,weight);
  leftElbow.localRotation=Quaternion.Slerp(elbowLocal,leftElbow.localRotation,weight);
  leftArm.localRotation=Quaternion.Slerp(upperLocal,leftArm.localRotation,weight);
 }
 void LateUpdate(){
  if(!HumanReady)return;
  bool seated=game.guard&&game.guard.InTerminal;
  var view=game.view;
  if(!seated){BodyDynamics();ApplyTwist();KeepFreeArmClear();}
  Vector3 axis=(index.position-pinky.position).normalized;
  Vector3 localGrip=hand.InverseTransformPoint(GripCenter());
  if(!seated)AimArm(view,hand.TransformPoint(localGrip),axis);
  axis=(index.position-pinky.position).normalized;
  Vector3 center=hand.TransformPoint(localGrip);
  Vector3 palm=Vector3.Cross(index.position-hand.position,pinky.position-hand.position).normalized;
  var gripFrame=Quaternion.LookRotation(axis,palm);
  WrapFingers(center,gripFrame);
  torch.transform.SetPositionAndRotation(center,gripFrame);
  bool visible=!seated;
  foreach(var r in rightHands)r.enabled=visible;
  foreach(var r in leftHands)r.enabled=use&&use.Held&&!seated;
  torch.SetActive(visible);viewTorch.SetActive(visible);
  SetEmission(lens,game.flashlight.enabled);SetEmission(viewLens,game.flashlight.enabled);
  glare.enabled=viewGlare.enabled=game.flashlight.enabled&&!seated;
  WristAngle=Vector3.Angle(((index.position+middle.position)*.5f-hand.position).normalized,(hand.position-forearm.position).normalized);AimDot=Vector3.Dot(axis,view.forward);
 }
 void SetEmission(Renderer r,bool on){r.GetPropertyBlock(block);block.SetColor("_EmissionColor",on?new Color(2.2f,2.1f,1.95f):Color.black);r.SetPropertyBlock(block);}
 GameObject MakeTorch(int layer,string name,out Renderer lensRenderer,out Renderer glareRenderer){var root=new GameObject(name);root.layer=layer;root.transform.SetParent(transform,false);var metal=new Material(Shader.Find("Standard")){name="Torch10_Metal"};metal.color=new Color(.025f,.032f,.035f);metal.SetFloat("_Metallic",.65f);metal.SetFloat("_Glossiness",.42f);var glass=new Material(Shader.Find("Standard")){name="Torch10_Lens"};glass.color=new Color(.85f,.87f,.82f);glass.EnableKeyword("_EMISSION");glass.SetColor("_EmissionColor",new Color(2.2f,2.1f,1.95f));lensRenderer=null;
  for(int i=0;i<3;i++){var part=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Destroy(part.GetComponent<Collider>());part.layer=layer;part.transform.SetParent(root.transform,false);part.transform.localRotation=Quaternion.Euler(90,0,0);part.transform.localPosition=Vector3.forward*(i==0?0:i==1?.113f:.143f);part.transform.localScale=i==0?new Vector3(.036f,.09f,.036f):new Vector3(.065f,i==1?.025f:.002f,.065f);var r=part.GetComponent<Renderer>();r.sharedMaterial=i==2?glass:metal;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;if(i==2)lensRenderer=r;}
  var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);Destroy(quad.GetComponent<Collider>());quad.name="LED glare10";quad.layer=layer;quad.transform.SetParent(root.transform,false);quad.transform.localPosition=Vector3.forward*.149f;quad.transform.localScale=Vector3.one*.06f;glareRenderer=quad.GetComponent<Renderer>();glareRenderer.sharedMaterial=new Material(lensShader?lensShader:Shader.Find("NgoHem/FlashlightLens10"));glareRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return root;
 }

 public void InitializePreview(AlleyGame owner){game=owner;Awake();}
 public void EvaluatePreview(bool aiming){AimWeight=aiming?1:0;game.flashlight.enabled=aiming;LateUpdate();}
}



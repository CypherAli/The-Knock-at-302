using UnityEngine;
using System.Collections.Generic;
using System.Linq;
// Rest-pose based two-bone limb solving. No bone translations or scale changes.
[DefaultExecutionOrder(90)]public class GuardMotion09:MonoBehaviour {
 public AlleyGame game;public float Speed{get;private set;}public int DrivenJoints=>rest.Count;public Transform BeamOrigin{get;private set;}public float WristAngle{get;private set;}
 Dictionary<string,Transform> bones=new Dictionary<string,Transform>();Dictionary<Transform,Quaternion> rest=new Dictionary<Transform,Quaternion>();Vector3 last,hipRest;Transform hips;float phase,aim;GameObject torch,viewTorch;List<Renderer> fpsHands=new List<Renderer>();
 class Leg{public Transform upper,knee,foot;public Vector3 localNeutral,anchor;public Quaternion footRest;public bool stance;}
 Leg left,right;Vector3 strideDirection;Transform[][] leftFingers,rightFingers;
 Transform[][] FingerCache(string side){var result=new Transform[5][];for(int i=0;i<5;i++){result[i]=new Transform[4];for(int j=0;j<4;j++)result[i][j]=Bone(side+"Hand"+fingers[i]+(j+1));}return result;}
 Dictionary<Transform,Transform> viewBones=new Dictionary<Transform,Transform>();GameObject viewRig;
 Transform ViewBone(Transform source){if(!source)return null;if(viewBones.TryGetValue(source,out var value))return value;if(!viewRig)viewRig=new GameObject("FPS hands skeleton");value=new GameObject("FPS bone / "+source.name).transform;value.SetParent(viewRig.transform,false);viewBones[source]=value;return value;}
 Transform Bone(string n)=>bones.TryGetValue(n,out var t)?t:null;
 void Awake(){
  game=GetComponentInParent<AlleyGame>();var old=GetComponent<GuardCharacter01>();if(old)old.animate=false;
  foreach(var t in GetComponentsInChildren<Transform>()){string n=t.name;int i=n.LastIndexOf(':');if(i>=0)n=n.Substring(i+1);if(n=="Hips"||n.StartsWith("Spine")||n=="Head"||n.Contains("Arm")||n.Contains("Hand")||n.Contains("Leg")||n.Contains("Foot")){bones[n]=t;rest[t]=t.localRotation;}}
  leftFingers=FingerCache("Left");rightFingers=FingerCache("Right");hips=Bone("Hips");hipRest=hips.localPosition;left=MakeLeg("Left");right=MakeLeg("Right");last=game.transform.position;strideDirection=game.transform.forward;
  var cam=game.view.GetComponent<Camera>();cam.cullingMask&=~((1<<28)|(1<<29));cam.cullingMask|=1<<30;
  foreach(var sk in GetComponentsInChildren<SkinnedMeshRenderer>().ToArray()){
   bool hands=sk.name=="GuardHands"||sk.name.StartsWith("GuardRolledCuff");if(!hands)continue;
   var copy=Instantiate(sk,sk.transform.parent);var o=copy.gameObject;o.name="FPS only / "+sk.name;o.layer=30;copy.bones=sk.bones.Select(ViewBone).ToArray();copy.rootBone=ViewBone(sk.rootBone);copy.quality=SkinQuality.Bone4;copy.updateWhenOffscreen=true;copy.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;copy.receiveShadows=false;if(hands)fpsHands.Add(copy);
   if(sk.name=="GuardHands"){
    copy.name="FPS only / RightHand";copy.sharedMesh=HandMesh(sk,"Right");
    var leftObject=Instantiate(o,o.transform.parent);leftObject.name="FPS only / LeftHand";var lc=leftObject.GetComponent<SkinnedMeshRenderer>();lc.sharedMesh=HandMesh(sk,"Left");fpsHands.Add(lc);
   }
  }
  torch=MakeTorch(29,"Held flashlight");viewTorch=MakeTorch(30,"FPS flashlight");BeamOrigin=new GameObject("Flashlight emitter09").transform;BeamOrigin.SetParent(torch.transform,false);BeamOrigin.localPosition=Vector3.forward*.153f;
 }
 Leg MakeLeg(string side){var f=Bone(side+"Foot");return new Leg{upper=Bone(side+"UpLeg"),knee=Bone(side+"Leg"),foot=f,localNeutral=game.transform.InverseTransformPoint(f.position),footRest=Quaternion.Inverse(game.transform.rotation)*f.rotation};}
 static Material torchBody,torchGlass;
 static GameObject MakeTorch(int layer,string name){
  if(!torchBody){torchBody=new Material(Shader.Find("Standard"));torchBody.color=new Color(.035f,.045f,.047f);torchBody.SetFloat("_Metallic",.65f);torchBody.SetFloat("_Glossiness",.5f);torchGlass=new Material(Shader.Find("Standard"));torchGlass.color=new Color(.65f,.78f,.8f);torchGlass.EnableKeyword("_EMISSION");torchGlass.SetColor("_EmissionColor",new Color(.45f,.55f,.55f));}
  var root=new GameObject(name);root.layer=layer;
  for(int k=0;k<3;k++){var p=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Destroy(p.GetComponent<Collider>());p.name=k==2?"Flashlight lens":"Flashlight housing";p.layer=layer;p.transform.SetParent(root.transform,false);p.transform.localRotation=Quaternion.Euler(90,0,0);p.transform.localPosition=Vector3.forward*(k==0?0:k==1? .115f:.147f);p.transform.localScale=k==0?new Vector3(.043f,.095f,.043f):new Vector3(.073f,k==1? .027f:.003f,.073f);p.GetComponent<Renderer>().sharedMaterial=k==2?torchGlass:torchBody;p.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
  return root;
 }
 void LateUpdate(){
  float dt=Mathf.Max(.001f,Time.deltaTime);Vector3 delta=game.transform.position-last;delta.y=0;last=game.transform.position;float measured=delta.magnitude>1?0:delta.magnitude/dt;if(measured>.10f)strideDirection=Vector3.Slerp(strideDirection,delta.normalized,1-Mathf.Exp(-dt*12));Speed=Mathf.Lerp(Speed,Mathf.Min(measured,5),1-Mathf.Exp(-dt*10));bool seated=game.guard&&game.guard.InTerminal;
  foreach(var p in rest)p.Key.localRotation=p.Value;hips.localPosition=hipRest;
  float blend=Mathf.Clamp01(Speed/.7f),run=Mathf.InverseLerp(2.6f,4.1f,Speed);phase+=Speed*dt*Mathf.PI*2/Mathf.Lerp(1.5f,2.6f,run);
  float lateral=Mathf.Abs(Vector3.Dot(strideDirection,game.transform.right));float stride=Mathf.Lerp(Mathf.Lerp(.26f,.42f,run),.10f,lateral)*blend;float lower=Mathf.Lerp(.04f,.09f,run)*blend;hips.position+=Vector3.up*(-lower+Mathf.Cos(phase*2)*.008f*blend+Mathf.Sin(Time.time*1.4f)*.002f);
  if(seated){hips.position-=Vector3.up*.32f;PoseAngle("LeftUpLeg",-70,game.transform.right);PoseAngle("RightUpLeg",-70,game.transform.right);PoseAngle("LeftLeg",80,game.transform.right);PoseAngle("RightLeg",80,game.transform.right);}
  else{DriveLeg(left,phase,stride,run,blend);DriveLeg(right,phase+Mathf.PI,stride,run,blend);}
  // Keep the torso aligned with the first-person player's mouse heading.
  float pitch=Mathf.DeltaAngle(0,game.view.localEulerAngles.x);PoseAngle("Head",Mathf.Clamp(pitch*.45f,-22,22),game.transform.right);
  RelaxArm("Left",Mathf.Sin(phase)*Mathf.Lerp(11,24,run)*blend);RelaxArm("Right",-Mathf.Sin(phase)*Mathf.Lerp(11,24,run)*blend);
  bool light=game.flashlight&&game.flashlight.enabled&&!seated;aim=Mathf.MoveTowards(aim,light?1:0,dt*4);var camera=game.view;
  if(aim>0){var target=camera.position+camera.forward*.28f+camera.right*.19f-camera.up*.38f;SolveArm("Right",target,camera.right,aim);OrientGrip("Right",camera);}
  var use=game.GetComponent<PhysicsInteractor05>();bool holding=use&&use.Held&&!seated;if(holding)SolveArm("Left",use.Held.worldCenterOfMass-camera.right*.05f,camera.right*-1,1);
  Curl("Left",holding?55:17);Curl("Right",Mathf.Lerp(17,75,aim));
  foreach(var r in fpsHands){bool leftSide=r.name.Contains("Left");r.enabled=!seated&&(leftSide?holding:aim>.1f)&&pitch<58;}
  var rightHand=Bone("RightHand");Vector3 viewOffset=camera.position+camera.forward*.44f+camera.right*.24f-camera.up*.24f-rightHand.position;
  foreach(var pair in viewBones){var source=pair.Key;var target=pair.Value;bool isRight=source.name.Contains("RightHand")||source.name.Contains("RightForeArm")||source.name.Contains("RightArm");target.SetPositionAndRotation(source.position+(isRight?viewOffset:Vector3.zero),source.rotation);target.localScale=source.lossyScale;}
  torch.SetActive(light);viewTorch.SetActive(light&&pitch<58);if(light){Vector3 p=Vector3.zero;for(int i=0;i<4;i++)p+=GuardMotion10.CircleCenter(rightFingers[i][0].position,rightFingers[i][1].position,rightFingers[i][2].position,camera.forward,out float radius);p*=.25f;torch.transform.SetPositionAndRotation(p,Quaternion.LookRotation(camera.forward,camera.up));viewTorch.transform.SetPositionAndRotation(p+viewOffset,torch.transform.rotation);}
 }
 void PoseAngle(string n,float angle,Vector3 axis){var b=Bone(n);if(b)b.rotation=Quaternion.AngleAxis(angle,axis)*b.rotation;}
 void RelaxArm(string side,float swing){var u=Bone(side+"Arm");var e=Bone(side+"ForeArm");var h=Bone(side+"Hand");if(!u||!e||!h)return;var dir=Vector3.down+game.transform.forward*(.06f+Mathf.Sin(swing*Mathf.Deg2Rad));e.rotation=Quaternion.FromToRotation((h.position-e.position).normalized,dir.normalized)*e.rotation;u.rotation=Quaternion.AngleAxis(swing,game.transform.right)*u.rotation;}
 void DriveLeg(Leg leg,float phase,float stride,float run,float blend){float forward=Mathf.Sin(phase)*stride,lift=Mathf.Max(0,Mathf.Cos(phase))*Mathf.Lerp(.065f,.14f,run)*blend;var p=game.transform.TransformPoint(leg.localNeutral)+strideDirection*forward+Vector3.up*lift;bool stance=blend>.2f&&Mathf.Cos(phase)<=0;if(stance&&!leg.stance)leg.anchor=p;if(stance){p.x=leg.anchor.x;p.z=leg.anchor.z;}leg.stance=stance;if(Physics.Raycast(p+Vector3.up*.2f,Vector3.down,out var hit,.48f,~((1<<26)|(1<<28)|(1<<29)|(1<<30)),QueryTriggerInteraction.Ignore))p.y=Mathf.Max(p.y,hit.point.y+.072f+lift);Solve(leg.upper,leg.knee,leg.foot,p,game.transform.forward);leg.foot.rotation=game.transform.rotation*leg.footRest;}
 void SolveArm(string side,Vector3 target,Vector3 hint,float weight){var u=Bone(side+"Arm");var e=Bone(side+"ForeArm");var h=Bone(side+"Hand");if(!u||!e||!h)return;target=Vector3.Lerp(h.position,target,weight);Solve(u,e,h,target,(hint+Vector3.down*.7f).normalized);}
 static void Solve(Transform a,Transform b,Transform c,Vector3 target,Vector3 hint){float l1=Vector3.Distance(a.position,b.position),l2=Vector3.Distance(b.position,c.position);var v=target-a.position;float distance=Mathf.Clamp(v.magnitude,Mathf.Abs(l1-l2)+.002f,l1+l2-.002f);var dir=v.normalized;var bend=Vector3.ProjectOnPlane(hint,dir).normalized;if(bend.sqrMagnitude<.1f)bend=Vector3.ProjectOnPlane(Vector3.forward,dir).normalized;float along=(l1*l1-l2*l2+distance*distance)/(2*distance);var elbow=a.position+dir*along+bend*Mathf.Sqrt(Mathf.Max(0,l1*l1-along*along));a.rotation=Quaternion.FromToRotation(b.position-a.position,elbow-a.position)*a.rotation;b.rotation=Quaternion.FromToRotation(c.position-b.position,target-b.position)*b.rotation;}
 void OrientGrip(string side,Transform camera){var h=Bone(side+"Hand");var index=Bone(side+"HandIndex1");var middle=Bone(side+"HandMiddle1");var forearm=Bone(side+"ForeArm");if(!h||!index||!middle||!forearm)return;var direction=((index.position+middle.position)*.5f-h.position).normalized;var arm=(h.position-forearm.position).normalized;float angle=Vector3.Angle(direction,arm);if(angle>20){var corrected=Vector3.RotateTowards(direction,arm,(angle-20)*Mathf.Deg2Rad,0);h.rotation=Quaternion.FromToRotation(direction,corrected)*h.rotation;}WristAngle=Vector3.Angle(((index.position+middle.position)*.5f-h.position).normalized,arm);}
 static readonly string[] fingers={"Index","Middle","Ring","Pinky","Thumb"};
 void Curl(string side,float amount){var h=Bone(side+"Hand");if(!h)return;var ix=Bone(side+"HandIndex1");var pink=Bone(side+"HandPinky1");Vector3 inward=Vector3.Cross(ix.position-h.position,pink.position-h.position).normalized;if(Vector3.Dot(inward,hips.position-h.position)<0)inward=-inward;var chain=side=="Left"?leftFingers:rightFingers;for(int i=0;i<5;i++)for(int j=1;j<=3;j++){var b=chain[i][j-1];if(!b)continue;var child=chain[i][j];Vector3 direction=child?child.position-b.position:b.TransformDirection(Vector3.up);var axis=Vector3.Cross(direction,inward).normalized;b.rotation=Quaternion.AngleAxis(amount*(i==4? .75f:j==1? .65f:j==2?1:.6f),axis)*b.rotation;}}
 static Mesh HandMesh(SkinnedMeshRenderer sk,string side){var mesh=Instantiate(sk.sharedMesh);mesh.name="FPS "+side+" hand";var weights=mesh.boneWeights;var belongs=sk.bones.Select(b=>b.name.Contains(side+"Hand")||b.name.Contains(side+"ForeArm")).ToArray();float Weight(int i){var w=weights[i];return(belongs[w.boneIndex0]?w.weight0:0)+(belongs[w.boneIndex1]?w.weight1:0)+(belongs[w.boneIndex2]?w.weight2:0)+(belongs[w.boneIndex3]?w.weight3:0);}for(int s=0;s<mesh.subMeshCount;s++){var tris=mesh.GetTriangles(s);var kept=new List<int>();for(int i=0;i<tris.Length;i+=3)if(Weight(tris[i])+Weight(tris[i+1])+Weight(tris[i+2])>1.5f){kept.Add(tris[i]);kept.Add(tris[i+1]);kept.Add(tris[i+2]);}mesh.SetTriangles(kept,s);}return mesh;}
 void OnDestroy(){if(torch)Destroy(torch);if(viewTorch)Destroy(viewTorch);if(viewRig)Destroy(viewRig);}
}


using UnityEngine;
using System.Collections.Generic;
public class GuardCharacter01 : MonoBehaviour {
 public Transform locomotion,view; public Camera playerCamera;
 public bool animate=true; public float travelled; public float BlinkWeight{get;private set;}
 Vector3 last;float phase; List<Joint> joints=new List<Joint>();SkinnedMeshRenderer face;int blink=-1;
 class Joint {public Transform t;public Quaternion rest;public Vector3 axis;public string role;}
 void Awake(){
  last=locomotion?locomotion.position:transform.position;
  foreach(var t in GetComponentsInChildren<Transform>()){
   string n=t.name;string role=null;
   foreach(string s in new[]{"Head","Spine2","LeftArm","RightArm","LeftUpLeg","RightUpLeg","LeftLeg","RightLeg"})if(n.EndsWith(":"+s)||n==s)role=s;
   if(role!=null)joints.Add(new Joint{t=t,rest=t.localRotation,axis=t.InverseTransformDirection(transform.right),role=role});
  }
  foreach(var r in GetComponentsInChildren<SkinnedMeshRenderer>())for(int i=0;i<r.sharedMesh.blendShapeCount;i++)if(r.sharedMesh.GetBlendShapeName(i).EndsWith("Blink")){face=r;blink=i;}
 }
 void LateUpdate(){
  if(!animate){UpdateBlink();return;}
  var p=locomotion?locomotion.position:transform.position;float distance=Vector3.Distance(p,last);last=p;travelled+=distance;
  float speed=Time.deltaTime>0?Mathf.Min(3,distance/Time.deltaTime):0;phase+=speed*Time.deltaTime*7;
  foreach(var j in joints){
   float angle=0;
   if(j.role=="Head"&&view){float pitch=Mathf.DeltaAngle(0,view.localEulerAngles.x);angle=Mathf.Clamp(pitch*.55f,-25,25);}
   else if(j.role=="Spine2")angle=Mathf.Sin(Time.time*1.3f)*.35f;
   else if(j.role.EndsWith("UpLeg"))angle=Mathf.Sin(phase+(j.role.StartsWith("Left")?0:Mathf.PI))*Mathf.Min(18,speed*10);
   else if(j.role.EndsWith("Leg"))angle=Mathf.Max(0,-Mathf.Sin(phase+(j.role.StartsWith("Left")?0:Mathf.PI)))*Mathf.Min(20,speed*12);
   else if(j.role.EndsWith("Arm"))angle=Mathf.Sin(phase+(j.role.StartsWith("Left")?Mathf.PI:0))*Mathf.Min(7,speed*4);
   j.t.localRotation=j.rest*Quaternion.AngleAxis(angle,j.axis);
  }
  UpdateBlink();
 }
 void UpdateBlink(){float tick=Time.time%4.7f;BlinkWeight=tick<.14f?Mathf.Sin(tick/.14f*Mathf.PI)*100:0;
  if(face&&blink>=0)face.SetBlendShapeWeight(blink,BlinkWeight);
 }
 public void ShowHead(bool value){if(playerCamera)playerCamera.cullingMask=value?playerCamera.cullingMask|(1<<28):playerCamera.cullingMask&~(1<<28);}
 public static void ConfigureLayers(Transform root){
  foreach(var r in root.GetComponentsInChildren<Renderer>()){
   bool head=r.name.Contains("Skin")||r.name.Contains("Hair")||r.name.Contains("Eyes")||r.name.Contains("Brows")||r.name.Contains("Lashes");
   r.gameObject.layer=head?28:29;
   if(r is SkinnedMeshRenderer s){s.updateWhenOffscreen=true;s.quality=SkinQuality.Bone4;}
  }
 }
}


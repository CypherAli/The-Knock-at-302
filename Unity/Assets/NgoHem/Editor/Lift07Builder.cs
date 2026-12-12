using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
public static class Lift07Builder {
 static Material metal,wall,trim,black,letters;static List<TextMesh> indicators;static List<Rigidbody> landing;
 static GameObject Part(string name,Transform parent,Vector3 p,Vector3 size,Material mat,bool collider=true){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=p;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=mat;if(!collider)Object.DestroyImmediate(o.GetComponent<Collider>());return o;}
 static Material Mat(string name,Color color,float metallic=0){string dir="Assets/NgoHem/Map07Materials/",p=dir+name+".mat";System.IO.Directory.CreateDirectory(dir);var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,p);}m.color=color;m.SetFloat("_Metallic",metallic);m.SetFloat("_Glossiness",metallic>.1f?.5f:.25f);return m;}
 static Rigidbody Body(GameObject o){o.isStatic=false;var b=o.AddComponent<Rigidbody>();b.isKinematic=true;b.useGravity=false;b.interpolation=RigidbodyInterpolation.Interpolate;b.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;return b;}
 public static void WorldText(TextMesh text){text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");string path="Assets/NgoHem/Map07Materials/WorldText07.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(!material){material=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/NgoHem/Shaders/WorldText07.shader"));AssetDatabase.CreateAsset(material,path);}material.mainTexture=text.font.material.mainTexture;text.GetComponent<Renderer>().sharedMaterial=material;text.gameObject.AddComponent<WorldText07>();}
 static TextMesh Text(string name,string value,Transform parent,Vector3 p,Quaternion rotation,float size){var o=new GameObject(name);o.transform.SetParent(parent,false);o.transform.localPosition=p;o.transform.localRotation=rotation;var t=o.AddComponent<TextMesh>();t.text=value;t.characterSize=size;t.fontSize=64;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=new Color(.72f,.83f,.71f);WorldText(t);return t;}
 public static void Build(AlleyGame player){
  metal=Mat("Lift07_BrushedSteel",new Color(.39f,.42f,.43f),.6f);wall=Mat("Lift07_Wall",new Color(.28f,.30f,.28f));trim=Mat("Lift07_Trim",new Color(.10f,.12f,.12f),.35f);black=Mat("Lift07_Button",new Color(.025f,.032f,.03f));letters=Mat("Lift07_Letter",Color.white);indicators=new List<TextMesh>();landing=new List<Rigidbody>();
  var root=new GameObject("Lift07 / physical nine-stop lift");var lift=root.AddComponent<Lift07>();lift.player=player;lift.floorY=new float[9];for(int i=0;i<9;i++)lift.floorY[i]=.14f+i*3.35f;
  Vector3 center=new Vector3(-13.55f,.14f,24.5f);lift.center=center;
  var cabin=new GameObject("Lift07 Cabin");cabin.transform.SetParent(root.transform,false);cabin.transform.position=center;lift.cabin=Body(cabin);
  Part("Lift07 Cabin floor",cabin.transform,new Vector3(0,-.07f,0),new Vector3(2.16f,.14f,2.12f),trim);Part("Lift07 Cabin ceiling",cabin.transform,new Vector3(0,2.45f,0),new Vector3(2.16f,.10f,2.12f),metal);
  Part("Lift07 Cabin rear",cabin.transform,new Vector3(1.04f,1.20f,0),new Vector3(.08f,2.40f,2.12f),metal);
  foreach(int side in new[]{-1,1}){Part("Lift07 Cabin side",cabin.transform,new Vector3(0,1.20f,side*1.04f),new Vector3(2.16f,2.40f,.08f),metal);Part("Lift07 Cabin fascia",cabin.transform,new Vector3(-1.04f,1.20f,side*.82f),new Vector3(.08f,2.40f,.54f),metal);Part("Lift07 handrail",cabin.transform,new Vector3(.18f,1.0f,side*.94f),new Vector3(1.25f,.035f,.035f),trim,false);}
  var light=new GameObject("Lift07 soft cabin light").AddComponent<Light>();light.transform.SetParent(cabin.transform,false);light.transform.localPosition=new Vector3(0,2.30f,0);light.type=LightType.Point;light.range=3;light.intensity=.75f;light.shadows=LightShadows.None;light.color=new Color(.88f,.91f,.83f);
  Part("Lift07 ceiling diffuser",cabin.transform,new Vector3(0,2.38f,0),new Vector3(.80f,.025f,.28f),letters,false);
  lift.cabinDoors=new Rigidbody[2];for(int side=0;side<2;side++){var o=Part("Lift07 Cabin sliding leaf "+side,cabin.transform,new Vector3(-1.075f,1.10f,(side==0?-1:1)*.275f),new Vector3(.045f,2.2f,.548f),metal);lift.cabinDoors[side]=Body(o);}
  Part("Lift07 cabin controls",cabin.transform,new Vector3(-.45f,1.28f,.984f),new Vector3(.25f,1.10f,.025f),trim,false);
  for(int i=0;i<9;i++){var o=Part("Lift07 cabin button "+i,cabin.transform,new Vector3(-.45f,1.72f-i*.11f,.956f),new Vector3(.09f,.075f,.04f),black);var button=o.AddComponent<LiftButton07>();button.lift=lift;button.floor=i;button.cabin=true;Text("Lift07 button label",i==8?"R":(i+1).ToString(),cabin.transform,new Vector3(-.45f,1.72f-i*.11f,.930f),Quaternion.identity,.045f);}
  var inDisplay=Text("Lift07 cabin floor indicator","1",cabin.transform,new Vector3(-1.00f,2.29f,0),Quaternion.LookRotation(Vector3.left),.10f);indicators.Add(inDisplay);
  for(int i=0;i<9;i++){
   float y=lift.floorY[i];var floor=new GameObject("Lift07 stop "+(i==8?"R":(i+1).ToString()));floor.transform.SetParent(root.transform,false);
   foreach(int side in new[]{-1,1}){Part("Lift07 shaft side",floor.transform,new Vector3(center.x,y+1.675f,center.z+side*1.27f),new Vector3(2.60f,3.35f,.14f),wall);Part("Lift07 landing jamb",floor.transform,new Vector3(center.x-1.16f,y+1.10f,center.z+side*.94f),new Vector3(.14f,2.20f,.78f),trim);}
   Part("Lift07 shaft rear",floor.transform,new Vector3(center.x+1.25f,y+1.675f,center.z),new Vector3(.14f,3.35f,2.68f),wall);
   Part("Lift07 landing header",floor.transform,new Vector3(center.x-1.16f,y+2.775f,center.z),new Vector3(.14f,1.15f,2.68f),wall);
   Part("Lift07 landing threshold",floor.transform,new Vector3(center.x-1.32f,y-.05f,center.z),new Vector3(.52f,.10f,2.40f),metal);
   for(int side=0;side<2;side++){var leaf=Part("Lift07 landing leaf "+i+"_"+side,floor.transform,new Vector3(center.x-1.16f,y+1.10f,center.z+(side==0?-1:1)*.275f),new Vector3(.05f,2.2f,.548f),metal);landing.Add(Body(leaf));}
   var call=Part("Lift07 call button "+i,floor.transform,new Vector3(center.x-1.255f,y+1.10f,center.z+.88f),new Vector3(.05f,.13f,.095f),black);var b=call.AddComponent<LiftButton07>();b.lift=lift;b.floor=i;
   Text("Lift07 call label","E",floor.transform,new Vector3(center.x-1.29f,y+1.10f,center.z+.88f),Quaternion.LookRotation(Vector3.right),.045f);
   indicators.Add(Text("Lift07 landing indicator","1",floor.transform,new Vector3(center.x-1.25f,y+2.38f,center.z),Quaternion.LookRotation(Vector3.right),.11f));
   Text("Lift07 floor label",i==8?"SAN THUONG":"TANG "+(i+1),floor.transform,new Vector3(center.x-1.25f,y+1.70f,center.z+.94f),Quaternion.LookRotation(Vector3.right),.065f);
  }
  lift.landingDoors=landing.ToArray();lift.indicators=indicators.ToArray();
 }
}

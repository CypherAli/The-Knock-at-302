using UnityEngine;
using System.Collections.Generic;

// One weather clock drives visible motion and local tree rustle. No scripted horror beat.
public class NeighborhoodWind04 : MonoBehaviour {
 public AlleyGame player;
 public AudioClip rustle;
 public Transform[] trees;
 public float[] heights;
 public Material fallingLeafMaterial;
 public bool manualPreviewTime;
 public float previewTime;
 public float CurrentStrength {get;private set;}
 public float MaxMeasuredOcclusion {get;private set;}
 public int ActiveRustleSources=>voices.Count;
 public static Vector3 Direction=new Vector3(.93f,0,.36f).normalized;
 class Voice { public AudioSource source;public AudioLowPassFilter filter;public float blocked;public int tree; }
 class Leaf {public Transform transform;public Vector3 velocity;public float life;public float spin;}
 readonly List<Voice> voices=new List<Voice>();
 readonly List<Leaf> leaves=new List<Leaf>();
 readonly System.Random random=new System.Random(1404);
 float nextOcclusion;
 public static float StrengthAt(float t) {
  float slow=.5f+.5f*Mathf.Sin(t*.119f-.6f);
  float wave=.5f+.5f*Mathf.Sin(t*.257f+1.3f);
  return .22f+.60f*slow*slow+.22f*wave;
 }
 public static Vector3 Displacement(float t,Color weights,float amplitude=.5f,float flutter=.035f) {
  float phase=weights.b*Mathf.PI*2;
  float sway=Mathf.Sin(t*.83f+phase)*.75f+Mathf.Sin(t*1.37f+phase*.7f)*.25f;
  float f=Mathf.Sin(t*5.1f+phase)*weights.g*flutter*StrengthAt(t);
  return Direction*(sway*weights.r*amplitude*StrengthAt(t))+new Vector3(.45f*f,f,-.3f*f);
 }
 public void ApplyWeather(float t) {
  CurrentStrength=StrengthAt(t);
  Shader.SetGlobalVector("_HanoiWind04",new Vector4(Direction.x,0,Direction.z,CurrentStrength));
  Shader.SetGlobalFloat("_HanoiWindTime04",t);
 }
 void Start() {
  for(int i=0;i<trees.Length;i++){
   if(!trees[i])continue;
   var o=new GameObject("Rustling canopy / "+trees[i].name);o.transform.SetParent(transform);o.transform.position=trees[i].position+Vector3.up*heights[i]*.64f;
   var a=o.AddComponent<AudioSource>();a.clip=rustle;a.loop=true;a.spatialBlend=1;a.rolloffMode=AudioRolloffMode.Logarithmic;a.minDistance=4;a.maxDistance=33;a.dopplerLevel=0;a.volume=0;a.pitch=.96f+i*.023f;
   var filter=o.AddComponent<AudioLowPassFilter>();filter.cutoffFrequency=18000;
   voices.Add(new Voice{source=a,filter=filter,tree=i});
   if(rustle){a.time=(i*5.137f)%Mathf.Max(1,rustle.length-.2f);a.Play();}
  }
  if(fallingLeafMaterial){
   var mesh=new Mesh{name="Leaf04 loose leaf shared mesh"};mesh.vertices=new[]{new Vector3(-.06f,0,-.11f),new Vector3(.06f,0,-.11f),new Vector3(.06f,0,.11f),new Vector3(-.06f,0,.11f)};
   mesh.uv=new[]{new Vector2(.075f,.68f),new Vector2(.245f,.68f),new Vector2(.245f,.80f),new Vector2(.075f,.80f)};mesh.triangles=new[]{0,1,2,0,2,3};mesh.colors=new[]{Color.clear,Color.clear,Color.clear,Color.clear};mesh.RecalculateNormals();mesh.RecalculateBounds();
   for(int i=0;i<16;i++){
    var o=new GameObject("Windblown leaf "+i);o.transform.SetParent(transform);o.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=o.AddComponent<MeshRenderer>();renderer.sharedMaterial=fallingLeafMaterial;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    var l=new Leaf{transform=o.transform,life=-i*.6f,spin=50+(float)random.NextDouble()*90};leaves.Add(l);ResetLeaf(l,i);
   }
  }
 }
 void ResetLeaf(Leaf leaf,int index) {
  int i=index%trees.Length;Vector3 root=trees[i].position;
  leaf.transform.position=root+new Vector3((float)random.NextDouble()*2-1,heights[i]*.65f+(float)random.NextDouble(),(float)random.NextDouble()*2-1);
  leaf.velocity=Direction*(.25f+(float)random.NextDouble()*.45f)+Vector3.down*(.23f+(float)random.NextDouble()*.25f);
  leaf.life=10+(float)random.NextDouble()*6;leaf.transform.rotation=RandomRotation(index);
 }
 Quaternion RandomRotation(int i)=>Quaternion.Euler(i*37%180,i*119%360,i*17%120);
 public void UpdateOcclusion(Vector3 listener) {
  foreach(var voice in voices){
   Vector3 source=voice.source.transform.position;Vector3 delta=source-listener;
   bool blocked=Physics.Raycast(listener,delta.normalized,delta.magnitude-.15f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
   voice.blocked=blocked?1:0;MaxMeasuredOcclusion=Mathf.Max(MaxMeasuredOcclusion,voice.blocked);
  }
 }
 void Update() {
  float t=manualPreviewTime?previewTime:Time.time;ApplyWeather(t);
  bool started=player&&player.HasStarted;
  if(player&&Time.time>nextOcclusion){nextOcclusion=Time.time+.3f;UpdateOcclusion(player.view.position);}
  foreach(var voice in voices){
   float target=started?(.12f+.40f*CurrentStrength)*Mathf.Lerp(1,.27f,voice.blocked):0;
   voice.source.volume=Mathf.Lerp(voice.source.volume,target,Time.deltaTime*3);
   voice.filter.cutoffFrequency=Mathf.Lerp(voice.filter.cutoffFrequency,Mathf.Lerp(17000,1100,voice.blocked),Time.deltaTime*5);
  }
  for(int i=0;i<leaves.Count;i++){
   var leaf=leaves[i];leaf.life-=Time.deltaTime;
   if(leaf.life<=0||leaf.transform.position.y<-.3f){ResetLeaf(leaf,i);continue;}
   Vector3 delta=(leaf.velocity+Direction*CurrentStrength*.45f+Vector3.right*Mathf.Sin(t*2+i)*.06f)*Time.deltaTime;
   if(Physics.Raycast(leaf.transform.position,delta.normalized,out var hit,delta.magnitude+.015f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
    leaf.transform.position=hit.point+hit.normal*.015f;leaf.life=Mathf.Min(leaf.life,1.4f);leaf.velocity=Vector3.zero;
   }else leaf.transform.position+=delta;
   leaf.transform.Rotate(leaf.spin*Time.deltaTime,23*Time.deltaTime,Mathf.Sin(t+i)*40*Time.deltaTime);
  }
 }
 void OnDisable(){Shader.SetGlobalVector("_HanoiWind04",Vector4.zero);}
}

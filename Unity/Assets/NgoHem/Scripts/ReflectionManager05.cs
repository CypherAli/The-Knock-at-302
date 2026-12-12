using UnityEngine;
using System.Collections.Generic;
public class ReflectionManager05:MonoBehaviour {
 static readonly List<ReflectiveSurface05> surfaces=new List<ReflectiveSurface05>();
 public static void Register(ReflectiveSurface05 s){if(!surfaces.Contains(s))surfaces.Add(s);}public static void Unregister(ReflectiveSurface05 s){surfaces.Remove(s);}
 public Camera source;public int mirrorResolution=640,glassResolution=256,maxPlanesPerFrame=2;public bool includePlayerHead=true;
 public int RenderedPlanes{get;private set;}public int VisibleSurfaces{get;private set;}public int TotalPlaneRenders{get;private set;}public int RegisteredSurfaces=>surfaces.Count;public Camera ReflectionCamera=>reflection;public RenderTexture LastTexture{get;private set;}
 Camera reflection;bool rendering;MaterialPropertyBlock block;Plane[] frustum=new Plane[6];RaycastHit[] hits=new RaycastHit[32];List<Candidate> visible=new List<Candidate>(64);List<string> stale=new List<string>();
 class Entry{public RenderTexture rt;public float touched,next;public Vector3 position,sourcePosition;public Quaternion sourceRotation;public Matrix4x4 vp;public bool head;}
 struct Candidate{public ReflectiveSurface05 s;public float distance;}
 Dictionary<string,Entry> cache=new Dictionary<string,Entry>();Dictionary<ReflectiveSurface05,Entry> bound=new Dictionary<ReflectiveSurface05,Entry>();
 public Vector3 CameraPositionFor(ReflectiveSurface05 s)=>bound.TryGetValue(s,out var e)?e.position:Vector3.positiveInfinity;
 public Vector2 ProjectFor(ReflectiveSurface05 s,Vector3 world){if(!bound.TryGetValue(s,out var e))return Vector2.negativeInfinity;var p=e.vp*new Vector4(world.x,world.y,world.z,1);return new Vector2(p.x/p.w*.5f+.5f,p.y/p.w*.5f+.5f);}
 void OnEnable(){block=new MaterialPropertyBlock();Camera.onPreCull+=BeforeCamera;}void OnDisable(){Camera.onPreCull-=BeforeCamera;}
 void BeforeCamera(Camera c){if(!rendering&&(c==source||c.name.StartsWith("CCTV ")&&c.targetTexture))RenderFor(c);}
 public void RenderFor(Camera c){
  if(rendering||!c)return;Game06ViewPolicy.Prepare(c);if(c.cullingMask==0)return;rendering=true;RenderedPlanes=0;VisibleSurfaces=0;bool security=c!=source;float now=Time.unscaledTime;
  try{
   if(!reflection){var o=new GameObject("Pooled planar reflection");o.hideFlags=HideFlags.HideAndDontSave;reflection=o.AddComponent<Camera>();reflection.enabled=false;}
   GeometryUtility.CalculateFrustumPlanes(c,frustum);visible.Clear();
   for(int i=0;i<surfaces.Count;i++){var s=surfaces[i];if(!s||!s.isActiveAndEnabled||!s.surface||!s.surface.enabled||!s.gameObject.activeInHierarchy||security&&s.glass)continue;var b=s.surface.bounds;float distance=(c.transform.position-b.ClosestPoint(c.transform.position)).sqrMagnitude;if(distance>s.maxDistance*s.maxDistance||!GeometryUtility.TestPlanesAABB(frustum,b))continue;visible.Add(new Candidate{s=s,distance=distance+(s.glass?1000:0)});}
   visible.Sort((a,b)=>a.distance.CompareTo(b.distance));int budget=security?1:Mathf.Max(1,maxPlanesPerFrame);
   for(int i=0;i<visible.Count;i++){
    var s=visible[i].s;var center=s.surface.bounds.center;var delta=center-c.transform.position;int count=Physics.RaycastNonAlloc(c.transform.position,delta.normalized,hits,delta.magnitude-.03f,~((1<<26)|(1<<28)|(1<<29)|(1<<30)),QueryTriggerInteraction.Ignore);bool blocked=false;
    for(int k=0;k<count;k++){var h=hits[k];if(h.transform==s.transform||h.distance>delta.magnitude-.12f)continue;var through=h.collider.GetComponentInParent<ReflectiveSurface05>();if(through&&through.glass)continue;blocked=true;break;}if(!security&&!s.glass&&(s.name=="MIRROR_SURFACE"||visible[i].distance<9))blocked=false;if(blocked)continue;VisibleSurfaces++;
    var n=s.PlaneNormal(c);var p=s.PlanePoint(n);string key=c.GetEntityId()+":"+Mathf.RoundToInt(n.x*1000)+","+Mathf.RoundToInt(n.y*1000)+","+Mathf.RoundToInt(n.z*1000)+":"+Mathf.RoundToInt(Vector3.Dot(n,p)*1000)+":"+(s.glass?"G":"M");
    int res=security?128:s.glass?glassResolution:visible[i].distance<6.25f?mirrorResolution:Mathf.Min(mirrorResolution,640);bool closeMirror=!security&&!s.glass&&visible[i].distance<4f;
    int width=closeMirror?Mathf.RoundToInt(res*Mathf.Clamp(c.aspect,1f,1.78f)):res;
    if(cache.TryGetValue(key,out var existing)&&(existing.rt.width!=width||existing.rt.height!=res)){existing.rt.Release();Destroy(existing.rt);cache.Remove(key);}if(!cache.TryGetValue(key,out var e)){e=new Entry{rt=new RenderTexture(width,res,16,RenderTextureFormat.ARGB32){name="Planar "+key,filterMode=FilterMode.Bilinear,antiAliasing=closeMirror?2:1}};e.rt.Create();cache.Add(key,e);}
    e.touched=now;bool moved=(e.sourcePosition-c.transform.position).sqrMagnitude>.0001f||Quaternion.Angle(e.sourceRotation,c.transform.rotation)>.5f;
    if(RenderedPlanes<budget&&(closeMirror||now>=e.next||e.head!=includePlayerHead||!s.glass&&moved)){RenderPlane(c,n,p,e.rt);e.position=reflection.transform.position;e.vp=reflection.projectionMatrix*reflection.worldToCameraMatrix;e.sourcePosition=c.transform.position;e.sourceRotation=c.transform.rotation;e.head=includePlayerHead;e.next=now+(security ? .20f:s.glass ? .10f:.025f);RenderedPlanes++;TotalPlaneRenders++;LastTexture=e.rt;}
    bound[s]=e;s.surface.GetPropertyBlock(block);block.SetTexture("_MainTex",e.rt);block.SetFloat("_IsGlass",s.glass?1:0);s.surface.SetPropertyBlock(block);
   }
   if(Time.frameCount%128==0){stale.Clear();foreach(var item in cache)if(now-item.Value.touched>5)stale.Add(item.Key);foreach(var key in stale){cache[key].rt.Release();Destroy(cache[key].rt);cache.Remove(key);}}
  }finally{rendering=false;}
 }
 void RenderPlane(Camera c,Vector3 n,Vector3 p,RenderTexture target){
  float d=-Vector3.Dot(n,p);var r=Matrix4x4.identity;r.m00=1-2*n.x*n.x;r.m01=-2*n.x*n.y;r.m02=-2*n.x*n.z;r.m03=-2*d*n.x;r.m10=-2*n.y*n.x;r.m11=1-2*n.y*n.y;r.m12=-2*n.y*n.z;r.m13=-2*d*n.y;r.m20=-2*n.z*n.x;r.m21=-2*n.z*n.y;r.m22=1-2*n.z*n.z;r.m23=-2*d*n.z;
  reflection.CopyFrom(c);reflection.enabled=false;reflection.targetTexture=target;reflection.allowMSAA=target.antiAliasing>1;reflection.allowHDR=false;reflection.useOcclusionCulling=false;reflection.cullingMask=(c.cullingMask|(includePlayerHead?1<<28:0)|(1<<29))&~((1<<27)|(1<<30));if(!includePlayerHead)reflection.cullingMask&=~(1<<28);
  reflection.transform.position=r.MultiplyPoint(c.transform.position);reflection.transform.rotation=Quaternion.LookRotation(r.MultiplyVector(c.transform.forward),r.MultiplyVector(c.transform.up));reflection.worldToCameraMatrix=c.worldToCameraMatrix*r;reflection.projectionMatrix=c.projectionMatrix;
  reflection.aspect=c.aspect;var cp=reflection.worldToCameraMatrix.MultiplyPoint(p+n*.008f);var cn=reflection.worldToCameraMatrix.MultiplyVector(n).normalized;reflection.projectionMatrix=c.CalculateObliqueMatrix(new Vector4(cn.x,cn.y,cn.z,-Vector3.Dot(cp,cn)));bool old=GL.invertCulling;try{GL.invertCulling=!old;reflection.Render();}finally{GL.invertCulling=old;}
 }
 void OnDestroy(){foreach(var e in cache.Values){e.rt.Release();Destroy(e.rt);}cache.Clear();if(reflection)Destroy(reflection.gameObject);}
}


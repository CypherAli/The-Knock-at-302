using UnityEngine;
// Built-in pipeline planar reflection. Each render restores global culling state.
public class GuardMirror:MonoBehaviour {
 public Camera source;public Renderer surface;public Vector3 normal=Vector3.forward;public Shader mirrorShader;public int additionalLayers;
 public Camera ReflectionCamera=>reflection;public RenderTexture ReflectionTexture=>texture;
 Camera reflection;RenderTexture texture;
 void Start(){
  if(!source||!surface)return;
  reflection=new GameObject("Mirror reflection camera").AddComponent<Camera>();reflection.enabled=false;
  texture=new RenderTexture(1024,1024,24){name="403 planar reflection"};texture.Create();
  var material=new Material(mirrorShader?mirrorShader:Shader.Find("NgoHem/PlanarMirror"));material.mainTexture=texture;surface.material=material;
 }
 void LateUpdate(){
  if(!reflection||Vector3.Distance(source.transform.position,surface.bounds.center)>18)return;
  Vector3 n=normal.normalized,p=surface.bounds.center;float d=-Vector3.Dot(n,p);
  Matrix4x4 r=Matrix4x4.identity;
  r.m00=1-2*n.x*n.x;r.m01=-2*n.x*n.y;r.m02=-2*n.x*n.z;r.m03=-2*d*n.x;
  r.m10=-2*n.y*n.x;r.m11=1-2*n.y*n.y;r.m12=-2*n.y*n.z;r.m13=-2*d*n.y;
  r.m20=-2*n.z*n.x;r.m21=-2*n.z*n.y;r.m22=1-2*n.z*n.z;r.m23=-2*d*n.z;
  reflection.CopyFrom(source);reflection.enabled=false;reflection.targetTexture=texture;
  reflection.cullingMask=source.cullingMask|additionalLayers;
  reflection.transform.position=r.MultiplyPoint(source.transform.position);
  reflection.worldToCameraMatrix=source.worldToCameraMatrix*r;
  var cp=reflection.worldToCameraMatrix.MultiplyPoint(p+n*.025f);var cn=reflection.worldToCameraMatrix.MultiplyVector(n).normalized;
  reflection.projectionMatrix=source.CalculateObliqueMatrix(new Vector4(cn.x,cn.y,cn.z,-Vector3.Dot(cp,cn)));
  bool old=GL.invertCulling;bool visible=surface.enabled;
  try{surface.enabled=false;GL.invertCulling=!old;reflection.Render();}finally{GL.invertCulling=old;surface.enabled=visible;}
 }
 void OnDestroy(){if(texture){texture.Release();Destroy(texture);}if(reflection)Destroy(reflection.gameObject);}
}

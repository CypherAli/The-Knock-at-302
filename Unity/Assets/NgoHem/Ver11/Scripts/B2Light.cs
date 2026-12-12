using UnityEngine;

[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class B2Light : MonoBehaviour {
 public Shader shader;
 Material mat;
 Camera eye;
 PerformanceGuard11 budget;
 void OnEnable() {
    eye=GetComponent<Camera>();
    eye.depthTextureMode|=DepthTextureMode.Depth;
    if(Application.isPlaying)budget=FindAnyObjectByType<PerformanceGuard11>();
 }
 void OnDisable(){
    if(mat){if(Application.isPlaying)Destroy(mat);else DestroyImmediate(mat);}
 }
 void OnRenderImage(RenderTexture src,RenderTexture dst) {
    if(!shader||!shader.isSupported||!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGHalf)
      || (budget&&budget.tier==PerformanceGuard11.Tier.Low)){
       Graphics.Blit(src,dst);return;
    }
    if(!mat)mat=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
    int w=Mathf.Max(1,src.width/2),h=Mathf.Max(1,src.height/2);
    var a=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.RGHalf);
    var g=RenderTexture.GetTemporary(Mathf.Max(1,w/4),Mathf.Max(1,h/4),0,RenderTextureFormat.DefaultHDR);
    a.filterMode=g.filterMode=FilterMode.Bilinear;
    try {
        float y=Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f);
        mat.SetVector("_Lens",new Vector4(y*eye.aspect,y,0,0));
        Graphics.Blit(src,a,mat,0);Graphics.Blit(src,g,mat,1);
        mat.SetTexture("_NearAO",a);mat.SetTexture("_Soft",g);
        Graphics.Blit(src,dst,mat,2);
    } finally {
        RenderTexture.ReleaseTemporary(g);RenderTexture.ReleaseTemporary(a);
    }
 }
}

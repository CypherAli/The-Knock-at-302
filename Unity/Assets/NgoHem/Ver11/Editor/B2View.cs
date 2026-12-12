using UnityEditor;
using UnityEngine;
using System.IO;
using UnityEditor.SceneManagement;
public static class B2View {
 public static void Before(){
    EditorSceneManager.OpenScene(Map08Builder.ScenePath);
    Ban14Map.AddDressing(); DoorKit14.Run();
    foreach(var d in Object.FindObjectsByType<ApartmentDoor>()){
      if(d.roomNumber!="302"&&!d.name.Contains("302"))continue;
      foreach(var c in d.GetComponentsInChildren<BoxCollider>())Debug.Log("BOX302 "+c.name+" "+c.bounds.min.ToString("F4")+" "+c.bounds.max.ToString("F4"));
      foreach(var r in d.GetComponentsInChildren<MeshRenderer>()){
        var b=r.GetComponent<MeshFilter>().sharedMesh.bounds;
        Debug.Log("BODY302 "+r.name+" "+r.transform.TransformPoint(b.center).ToString("F4")+" "+Vector3.Scale(b.size,r.transform.lossyScale).ToString("F4")+" "+r.transform.eulerAngles+" "+r.transform.localScale);
      }
    }
    Render("before");
 }
 public static void Render(string folder){
    var g=Object.FindAnyObjectByType<GuardMotion10>();
    bool show=g&&g.gameObject.activeSelf;
    if(show)g.gameObject.SetActive(false);
    var go=new GameObject("B2 eye");
    var cam=go.AddComponent<Camera>();
    if(folder!="before")B2Renovation.Contact(cam);
    cam.allowHDR=true;cam.nearClipPlane=.047f;cam.farClipPlane=140;
    int width=folder=="final"?1920:1280,height=width*9/16;
    var rt=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
    cam.targetTexture=rt;
    var col=new Texture2D(width,height,TextureFormat.RGB24,false);
    Directory.CreateDirectory("../"+folder);
    void Frame(string name,Vector3 v,Vector3 target,float fov){
      cam.transform.SetPositionAndRotation(v, Quaternion.LookRotation(target-v));cam.fieldOfView=fov;
      cam.Render();RenderTexture.active=rt;
      col.ReadPixels(new Rect(0,0,width,height),0,0);col.Apply();
      File.WriteAllBytes("../"+folder+"/"+name+".png",col.EncodeToPNG());
      RenderTexture.active=null;
    }
    Frame("01",new Vector3(-16.11f,8.435f,28.72f),new Vector3(-15.91f,8.14f,35.65f),69);
    Frame("02",new Vector3(-16.69f,8.28f,37.97f),new Vector3(-15.01f,8.04f,39.33f),70);
    Frame("03",new Vector3(-15.84f,8.49f,42.41f),new Vector3(-16.22f,8.05f,35.45f),65);
    Frame("04",new Vector3(-16.2f,8.52f,34.63f),new Vector3(-15.82f,8.16f,42.19f),68);
    Frame("05",new Vector3(-16.6f,8.36f,30.68f),new Vector3(-15.10f,8.14f,31.52f),73);
    Frame("06",new Vector3(-6.40f,1.75f,26f),new Vector3(-10.60f,4.20f,24.4f),75);
    Frame("07",new Vector3(-1.4f,1.69f,16.5f),new Vector3(-7f,3f,25f),68);
    Frame("08",new Vector3(-16.4f,1.75f,25f),new Vector3(-15.9f,1.45f,31f),68);
    Frame("09",new Vector3(0,1.69f,-7),new Vector3(0,1.52f,6f),68);
    Frame("10",new Vector3(-10.30f,1.75f,16.60f),new Vector3(-9.90f,1.20f,18.30f),62);
    Frame("11",new Vector3(-16.55f,5.06f,36.94f),new Vector3(-15.74f,4.82f,40.2f),68);
    Frame("12",new Vector3(-15.97f,11.74f,33.46f),new Vector3(-16.66f,11.42f,30.99f),70);
    cam.targetTexture=null;rt.Release();
    Object.DestroyImmediate(go);Object.DestroyImmediate(rt);Object.DestroyImmediate(col);
    if(show)g.gameObject.SetActive(true);
 }
}

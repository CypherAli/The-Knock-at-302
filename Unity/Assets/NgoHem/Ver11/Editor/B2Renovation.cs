using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System.Collections.Generic;

public static class B2Renovation {
    public const string Art="Assets/NgoHem/Art/B2_15/";
    public const string Root="B2 • Khu tập thể / 15";
    const string Old="Assets/NgoHem/Art/Map04/";
    static readonly Dictionary<string,Material> cache=new Dictionary<string,Material>();
    static Texture2D Tex(string path) {
        var t=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!t)throw new IOException("Thiếu "+path);
        return t;
    }
    public static Color Paint(string hex) {
        ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;
    }
    public static Material Surface(string name,string hex,int kind,float gloss=.22f,float seed=0){
        if(cache.TryGetValue(name,out var cached))return cached;
        var shader=Shader.Find("NgoHem/B2/Be mat cu");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new IOException("Kiểm tra KhuTapThe.shader");
        var p=Art+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(p);
        if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,p);}
        m.shader=shader;m.color=Paint(hex);
        m.SetFloat("_Kind",kind);m.SetFloat("_Glossiness",gloss);m.SetFloat("_Seed",seed);
        string b=Old+"painted_plaster_wall_albedo.jpg",n=Old+"painted_plaster_wall_normal.jpg";
        if(kind==1){b=Art+"scuffed_cement_Diffuse.jpg";n=Art+"scuffed_cement_nor_gl.jpg";}
        if(kind==5){b=Art+"concrete_floor_worn_001_Diffuse.jpg";n=Art+"concrete_floor_worn_001_nor_gl.jpg";}
        m.mainTexture=Tex(b);m.SetTexture("_BumpMap",Tex(n));
        m.SetTexture("_Wear",Tex(Art+"worn_plaster_wall.jpg"));
        m.SetTexture("_WearNormal",Tex(Art+"worn_plaster_wall_nor_gl.jpg"));
        m.SetTexture("_Dust",Tex(Art+"scuffed_cement_Diffuse.jpg"));
        EditorUtility.SetDirty(m);return cache[name]=m;
    }
    static Material WhiteLight(){
        var p=Art+"Tuyp.mat".Normalize();
        var m=AssetDatabase.LoadAssetAtPath<Material>(p);
        if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,p);}
        m.color=Color.white;m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(2.03f,2.28f,2.25f));
        m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);return m;
    }
    static void Textures(){
        foreach(var name in Directory.GetFiles(Art,"*.jpg")){
            var t=(TextureImporter)AssetImporter.GetAtPath(name.Replace('\\','/'));
            var kind=name.Contains("nor_gl")?TextureImporterType.NormalMap:TextureImporterType.Default;
            if(t.textureType==kind&&t.anisoLevel==8)continue;
            t.textureType=kind;t.anisoLevel=8;t.filterMode=FilterMode.Trilinear;t.maxTextureSize=2048;
            t.textureCompression=TextureImporterCompression.CompressedHQ;t.SaveAndReimport();
        }
    }
    static void InsetLights(MeshRenderer r) {
        var filter=r.GetComponent<MeshFilter>();
        var source=filter.sharedMesh;
        if(AssetDatabase.GetAssetPath(source).StartsWith(Art))return;
        var m=Object.Instantiate(source);
        var v=m.vertices;
        for(int k=0;k<v.Length;k++){
            Vector3 p=r.transform.TransformPoint(v[k]);
            if(p.z>27.20f && p.x>-17.98f && p.x<-15.82f)p.x-=1.7f;
            if(p.z>27.20f && p.x>-15.4f && p.x<-13.39f)p.x+=.85f;
            v[k]=r.transform.InverseTransformPoint(p);
        }
        m.vertices=v;m.RecalculateBounds();m.name=r.name;
        string path=Art+r.name+".asset";
        var prior=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!prior)AssetDatabase.CreateAsset(m,path);
        else{EditorUtility.CopySerialized(m,prior);Object.DestroyImmediate(m);m=prior;EditorUtility.SetDirty(prior);}
        filter.sharedMesh=m;
    }
    static void Materials(){
        cache.Clear();
        Material wall=Surface("Voi","D2BF9E",0), floor=Surface("Gach","EEECE3",1), ceiling=Surface("Tran","A9A594",2);
        var tube=WhiteLight();
        var lamp=Surface("Mang den","9B9B8C",3);
        var corn=Surface("Voi ngoai","DAC5A0",0);
        string[] paint={"326255","775241","49666C","47655D","3D5D50","82614C","4F6C69","365651"};
        var disable=new HashSet<string>{"B2H14_Mold","B2H14_FloorRed","B2H14_Stencil","B2H14_Mat","B2H14_Sandal1","B2H14_Sandal2","B2H14_Sandal3","B2H14_WoodShelf","B2H14_Pot","B2H14_Leaf"};
        foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include)){
            string s=r.name;
            if(disable.Contains(s)){r.enabled=false;continue;}
            if(s.StartsWith("SIGN_")&&s.Length==8&&int.TryParse(s.Substring(5),out var num)&&num>=101&&num<=804){r.enabled=false;continue;}
            if(s.StartsWith("B2_hall_")){
                if(s.EndsWith("__Tile"))r.sharedMaterial=floor;
                if(s.EndsWith("__Tube")){r.sharedMaterial=tube;r.shadowCastingMode=ShadowCastingMode.Off;}
                if(s.EndsWith("__Limewash"))r.sharedMaterial=wall;
                if(s.EndsWith("__Metal"))r.sharedMaterial=lamp;
            }
            if(s.StartsWith("B2_structure_")&&s.EndsWith("__Ivory"))r.sharedMaterial=corn;
            if(s.StartsWith("B2_structure_")&&s.EndsWith("__Concrete"))r.sharedMaterial=ceiling;
            if(s.StartsWith("B2_")&&s.EndsWith("__Walnut"))r.sharedMaterial=Surface("Go khung","67513B",3,.29f);
            if(s.StartsWith("B2_")&&s.Contains("_SmallDetails__")&&r.bounds.center.z>27&&Mathf.Abs(r.bounds.center.x+16)<1.09f){
                if(s.EndsWith("__Paper")||s.EndsWith("__Ink")||s.EndsWith("__Wood")||s.EndsWith("__Leaf")||s.EndsWith("__Terracotta"))r.enabled=false;
            }
            if(s=="B2H14_Wall")r.sharedMaterial=wall;
            if(s=="Int14_TubeGlow"||s=="Int14_FanCream"||s=="Int14_PlasticWhite")InsetLights(r);
            if(s=="Street__Road")r.sharedMaterial=Surface("Ngo mua","68686A",5,.49f);
            if(s=="Street__Water")r.enabled=false;
            if(s=="P1_Security__Limewash")r.sharedMaterial=wall;
            if(s=="P1_Security__Tube")r.sharedMaterial=tube;
            if(s=="Int14_Limewash"||s=="B2H14_Limewash")r.sharedMaterial=ceiling;
            if(s=="B2H14_GrilleGreen"||s=="Map14O_IronBar")r.sharedMaterial=Surface("Song sat","59736B",3,.33f);
            if(s=="Map14O_ShutterGreen")r.sharedMaterial=Surface("Chop xanh","425F51",3,.28f);
            if(s=="Map14O_ShutterBlue")r.sharedMaterial=Surface("Chop lam","4D646B",3,.28f);
            if(s=="Map14O_Frame")r.sharedMaterial=Surface("Vien","695446",3,.27f);
            if(s=="Stairs07__Concrete")r.sharedMaterial=Surface("Cau thang","97958B",5,.31f);
            if(s=="B2H14_BoardWood")r.sharedMaterial=Surface("Khung bang","735439",3,.19f);
            if(s.StartsWith("Door_Entry_")||s.StartsWith("Door_Inner_")||s.StartsWith("Door_Bath_")){
                var door=r.GetComponentInParent<ApartmentDoor>();
                if(!door||!r.enabled)continue;
                if(s.EndsWith("_Hardware")){r.sharedMaterial=Surface("Tay nam","BFB7A0",3,.57f);continue;}
                if(s.EndsWith("_Padlock")){r.sharedMaterial=Surface("Khoa","AA834B",3,.47f);continue;}
                if(s.EndsWith("_Glass"))continue;
                if(s.StartsWith("Door_Entry_")){
                    int.TryParse(door.roomNumber,out int room);
                    int i=(room/100*5+room%100*3)%paint.Length;
                    if(room==301)i=0;if(room==302)i=4;if(room==303)i=1;if(room==304)i=2;
                    r.sharedMaterial=Surface("Can ho "+i,paint[i],4,.36f,.167f*i);
                }else r.sharedMaterial=Surface("Cua trong","BAAD93",4,.27f);
            }
        }
    }
    static void LightRig() {
      foreach(var l in Object.FindObjectsByType<Light>()){
        if(!l.name.StartsWith("LIGHT_hall_"))continue;
        var p=l.transform.position;
        bool end=p.z>38,entry=p.z<28;
        int lev=Mathf.RoundToInt((p.y-2.84f)/3.35f);
        l.range=entry?5.45f:4.95f;
        l.color=Paint(end?"DFF6FA":entry?"E9F6EF":"FFF0D5");
        l.intensity=(entry?1.62f:end?1.28f:1.22f)*(1+.06f*Mathf.Sin(lev*37.1f));
        l.transform.position=new Vector3(p.x,.14f+3.35f*lev+2.50f,p.z);
        l.shadows=LightShadows.None;
      }
    }
    public static void Contact(Camera eye){
        var light=eye.GetComponent<B2Light>();
        if(!light)light=eye.gameObject.AddComponent<B2Light>();
        light.shader=AssetDatabase.LoadAssetAtPath<Shader>(Art+"AnhSang.shader");
        if(!light.shader || ShaderUtil.ShaderHasError(light.shader))throw new IOException("Kiểm tra AnhSang.shader");
        EditorUtility.SetDirty(light);
    }
    [MenuItem("NgoHem/B2/Hoàn thiện khu tập thể")]
    public static void Apply(){
      if(EditorSceneManager.GetActiveScene().path!=Map08Builder.ScenePath)throw new IOException("Mở HanoiMap08_Cast12 trước.");
      Textures();
      var old=Object.FindObjectsByType<Transform>().FirstOrDefault(t=>t.name==Root);
      if(old)Object.DestroyImmediate(old.gameObject);
      Ban14Map.AddDressing();DoorKit14.Run();
      Materials();LightRig();
      var root=new GameObject(Root);
      B2Joinery.Build(root);
      Contact(Object.FindAnyObjectByType<AlleyGame>().view.GetComponent<Camera>());
      var all=Object.FindObjectsByType<ApartmentDoor>();
      int count=0;
      foreach(var d in all) {
         var leaf=d.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r=>r.enabled&&r.name.StartsWith("Door_Entry_")&&!r.name.EndsWith("_Padlock")&&!r.name.EndsWith("_Hardware"));
         if(!leaf)continue;
         var b=leaf.bounds;
         if(b.size.y<2.19f||b.size.y>2.30f||b.size.x>.09f||b.size.z<1.03f)throw new IOException(d.name+" "+b);
         count++;
      }
      if(count!=32||all.Length!=96)throw new IOException("Kiểm tra số cửa "+count+"/"+all.Length);
      Debug.Log("B2 PASS "+count+" entries / "+all.Length+" doors");
      EditorSceneManager.MarkSceneDirty(root.scene);AssetDatabase.SaveAssets();
    }
    public static void Preview(){EditorSceneManager.OpenScene(Map08Builder.ScenePath);Apply();B2View.Render("test");}
    public static void Inspect(){EditorSceneManager.OpenScene(Map08Builder.ScenePath);B2View.Render("final");}
    public static void Publish(){
        EditorSceneManager.OpenScene(Map08Builder.ScenePath); Apply();
        if(!EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()))throw new IOException("HanoiMap08");
        EditorSceneManager.OpenScene(Map08Builder.ScenePath); B2View.Render("final");
        // Discard temporary preview camera and its changes before the release guard.
        EditorSceneManager.OpenScene(Map08Builder.ScenePath);
        Ngo13Release.Build();
    }
}

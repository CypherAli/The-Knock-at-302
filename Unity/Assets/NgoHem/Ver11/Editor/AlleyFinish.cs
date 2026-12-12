using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class AlleyFinish {
    public const string Folder = "Assets/NgoHem/Art/AlleyFinish/";
    const string Marker = "Ngo 13 - noi that va mat pho";
    public static Mesh SaveMesh(string name, Mesh mesh) {
        mesh.name=name;
        string path=Folder+name+".asset";
        if(!File.Exists(path)){AssetDatabase.CreateAsset(mesh,path);return mesh;}
        // Preserve the GUID and replace every serialized vertex stream, including its layout.
        string temp=AssetDatabase.GenerateUniqueAssetPath(Folder+"MeshWriting.asset");
        AssetDatabase.CreateAsset(mesh,temp);
        try {
            File.Copy(temp,path,true);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        } finally {AssetDatabase.DeleteAsset(temp);}
    }
    public static Material Mat(string name, Color color,float gloss) {
        var path=Folder+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}
        m.color=color;m.SetFloat("_Glossiness",gloss);m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
    }
    public static void Apply() {
        if(GameObject.Find(Marker)){StudyDesk();return;}
        GuardFinish.Apply();
        var anchors=Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None);
        var root=new GameObject(Marker);
        var enamel=Mat("PaintedTimber",new Color(.38f,.35f,.28f),.22f);
        var oak=Mat("ShelfWood",new Color(.47f,.34f,.22f),.24f);
        var bracket=Mat("ShelfIron",new Color(.17f,.20f,.19f),.28f);
        var drapes=new[]{Mat("LinenOat",new Color(.69f,.59f,.45f),.09f),Mat("LinenEucalyptus",new Color(.38f,.50f,.44f),.08f),Mat("LinenDenim",new Color(.34f,.42f,.50f),.08f)};
        var glazes=new[]{Mat("Celadon",new Color(.52f,.64f,.56f),.38f),Mat("Stoneware",new Color(.81f,.74f,.62f),.36f)};
        int windows=0, shelves=0;
        for(int floor=0;floor<8;floor++){
            var batch=new Surfaces();
            float baseY=.14f+3.35f*floor;
            var walls=anchors.Where(c=>c.name.StartsWith("COLL_50")&&Mathf.Abs(c.bounds.min.y-baseY)<.045f).ToArray();
            var party=new HashSet<Vector3Int>();
            foreach(var c in walls){
                var b=c.bounds;var p=b.center;
                if(c.name.EndsWith("_Window_spandrel")){
                    int room=(p.x < -16 ? 2:0)+(p.z>35?1:0);int layout=(floor+room*2)%5;
                    float dir=p.x>-16?-1:1;float x=p.x+dir*(b.extents.x+.076f);
                    int number=(floor+1)*100+(p.z>35?2:1)+(p.x < -16?2:0);
                    var clothRenderer=GameObject.Find("B2_"+number+"__Linen");
                    if(!clothRenderer)throw new InvalidDataException("Missing linen in apartment "+number);
                    float top=RemoveOldDrapes(clothRenderer.GetComponent<MeshFilter>(),b,number);
                    
                    batch.Box(enamel,new Vector3(x,b.max.y+.011f,p.z),new Vector3(.14f,.025f,b.size.z+.09f));

                    var cloth=drapes[(room+floor/2)%3];
                    batch.Curtain(cloth,x+dir*.038f,p.z-b.extents.z-.03f,layout==0?.88f:.47f,top,top-(layout==2?1.31f:1.49f),dir);
                    batch.Curtain(cloth,x+dir*.038f,p.z+b.extents.z+.03f-(layout==3?.85f:.36f),layout==3?.85f:.36f,top,top-1.48f,dir);
                    windows++;
                }
                if(c.name.EndsWith("_Party_wall")||c.name.EndsWith("_Bedroom_hall_wall")||c.name.EndsWith("_Private_zone_partition")||c.name.EndsWith("_Entrance")){
                    var key=Vector3Int.RoundToInt(p*100f);if(!party.Add(key))continue;
                    bool alongZ=b.size.z>b.size.x;
                    var size=alongZ?new Vector3(b.size.x+.032f,.086f,b.size.z):new Vector3(b.size.x,.086f,b.size.z+.032f);
                    batch.Box(enamel,new Vector3(p.x,baseY+.045f,p.z),size);
                }
            }
            // Three households with different working kitchens. Shelves sit above the existing backsplash.
            foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.name=="Kitchen06_101__M06_Tile"||r.name=="Kitchen06_302__M06_Tile"||r.name=="Kitchen06_403__M06_Tile")){
                var b=r.bounds;if(Mathf.Abs(b.center.y-baseY-1.19f)>.1f)continue;
                float dir=b.center.x>-16?1:-1;
                var p=b.center;p.x+=dir*(b.extents.x+.095f);p.y=b.max.y+.25f;
                bool tea=r.name.Contains("101");float span=tea?.94f:.68f;
                batch.Box(oak,p,new Vector3(.19f,.025f,span));
                foreach(float end in new[]{-.39f,.39f}){
                    var at=p+Vector3.forward*(span*end);batch.Box(bracket,at+Vector3.up*-.025f,new Vector3(.168f,.018f,.023f));
                    batch.Box(bracket,at+new Vector3(-dir*.077f,-.082f,0),new Vector3(.018f,.12f,.023f));
                }
                int bowls=tea?3:2;
                for(int i=0;i<bowls;i++){
                    var at=p+Vector3.up*.013f+Vector3.forward*((i-(bowls-1)*.5f)*.18f);
                    batch.Bowl(glazes[(i+(tea?0:1))%2],at,tea?.057f:.067f);
                }
                shelves++;
            }
            batch.Store(root.transform,floor);
        }
        var signs=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name=="Sign11").ToList();
        foreach(var item in new[]{("B2",new Vector3(-5.8f,2.75f,23.5f)),("Repair",new Vector3(2.81f,2.75f,16.5f)),("Tea",new Vector3(-6.5f,2.75f,11.16f)),("Tailor",new Vector3(18.5f,2.75f,21.16f))}){
            var board=signs.OrderBy(t=>(t.position-item.Item2).sqrMagnitude).First();
            if(Vector3.Distance(board.position,item.Item2)>1.0f)throw new InvalidDataException("Missing shopfront "+item.Item1);
            signs.Remove(board);var text=board.GetComponentInChildren<TextMesh>();if(text)text.gameObject.SetActive(false);
            var face=GameObject.CreatePrimitive(PrimitiveType.Quad);Object.DestroyImmediate(face.GetComponent<Collider>());
            face.name=item.Item1;face.transform.SetParent(board,false);face.transform.localPosition=Vector3.forward*.509f;face.transform.localRotation=Quaternion.Euler(0,180,0);
            face.transform.localScale=new Vector3(.995f,.985f,1);var m=Mat("Board"+item.Item1,Color.white,.16f);m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+item.Item1+".png");
            face.GetComponent<Renderer>().sharedMaterial=m;board.GetComponent<Renderer>().sharedMaterial=bracket;
        }
        var repair=GameObject.Find("Repair").transform.parent;
        var service=new Surfaces();
        var wall=repair.position;var n=repair.forward;var tangent=repair.right;
        var rubber=Mat("TyreRubber",new Color(.085f,.083f,.078f),.16f);
        var hose=Mat("AirHose",new Color(.51f,.27f,.12f),.20f);
        var wheel=wall+n*.11f+tangent*.08f+Vector3.down*1.09f;
        service.Ring(rubber,wheel,tangent,Vector3.up,.264f,.043f);
        service.Ring(bracket,wheel+n*.001f,tangent,Vector3.up,.23f,.014f);
        for(int i=0;i<18;i++){
            float a=i*2*Mathf.PI/18;
            service.Pipe(bracket,wheel+(tangent*Mathf.Cos(a+.4f)+Vector3.up*Mathf.Sin(a+.4f))*.033f,
                wheel+(tangent*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a))*.225f,.003f);
        }
        service.Pipe(bracket,wheel-n*.055f,wheel+n*.055f,.028f);
        var spool=wheel+tangent*.62f+Vector3.up*.08f;
        for(int i=0;i<3;i++)service.Ring(hose,spool+n*.018f*i,tangent,Vector3.up,.16f,.009f);
        service.Pipe(hose,spool+tangent*.16f+n*.035f,spool+tangent*.13f+n*.035f-Vector3.up*.38f,.008f);
        service.Pipe(bracket,wheel+Vector3.up*.25f-n*.11f,wheel+Vector3.up*.25f+n*.043f,.013f);
        service.Pipe(bracket,spool+Vector3.up*.15f-n*.11f,spool+Vector3.up*.15f+n*.055f,.013f);
        service.Store(root.transform,-1);
        foreach(var extra in signs)extra.gameObject.SetActive(false);
        if(windows!=32||shelves!=3)throw new InvalidDataException("Unexpected rooms: "+windows+" windows / "+shelves+" shelves");
        StudyDesk();
        Debug.Log("FINISH: "+windows+" window bays, "+shelves+" furnished kitchens, 4 authored signs.");
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    static void StudyDesk(){
        const string corner="Ban hoc can 101";
        if(GameObject.Find(corner))return;
        var expected=new Vector3(-6.55f,.54f,31f);
        var table=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
            .First(t=>t.name=="Table_P12_Wood" && Vector3.Distance(t.bounds.center,expected)<.1f);
        var top=table.bounds.center;top.y=table.bounds.max.y;
        var anchor=new GameObject(corner);
        anchor.transform.position=top;
        anchor.transform.SetParent(table.transform,true);
        var parts=new Surfaces();
        var brass=Mat("LampBrass",new Color(.55f,.45f,.28f),.42f);
        var green=Mat("LampEnamel",new Color(.20f,.38f,.33f),.38f);
        var lining=Mat("ShadeLining",new Color(.82f,.77f,.60f),.20f);
        var paper=Mat("NotebookPaper",new Color(.80f,.75f,.61f),.08f);
        var red=Mat("NotebookCover",new Color(.48f,.19f,.13f),.11f);
        Vector3 foot=new Vector3(.09f,.014f,.31f);
        parts.Box(green,foot,new Vector3(.16f,.028f,.14f));
        var hinge=foot+new Vector3(.015f,.24f,.016f);
        var cap=hinge+new Vector3(-.08f,.10f,-.12f);
        parts.Pipe(brass,foot,hinge,.009f);parts.Pipe(brass,hinge,cap,.009f);
        parts.Shade(green,lining,cap,new Vector3(-.39f,-.78f,-.49f).normalized);
        Vector3 book=new Vector3(-.02f,.004f,-.22f);
        parts.Box(red,book,new Vector3(.174f,.008f,.23f));
        parts.Box(paper,book+Vector3.up*.017f,new Vector3(.168f,.026f,.223f));
        parts.Box(red,book+Vector3.up*.032f,new Vector3(.174f,.005f,.23f));
        parts.Pipe(brass,book+new Vector3(-.060f,.041f,-.033f),book+new Vector3(.060f,.041f,.044f),.0038f);
        parts.Store(anchor.transform,0,"Study101_");
    }
    static float RemoveOldDrapes(MeshFilter f,Bounds bay,int number){
        var mesh=Object.Instantiate(f.sharedMesh);var pts=mesh.vertices.Select(f.transform.TransformPoint).ToArray();
        float top=float.MinValue;int removed=0;
        bool Panel(Vector3 v)=>Mathf.Abs(v.x-bay.center.x)<.55f && Mathf.Abs(v.z-bay.center.z)<bay.extents.z+.25f && v.y>bay.max.y-.35f;
        for(int sub=0;sub<mesh.subMeshCount;sub++){
            var src=mesh.GetTriangles(sub);var keep=new List<int>();
            for(int i=0;i<src.Length;i+=3){
                var a=pts[src[i]];var b=pts[src[i+1]];var c=pts[src[i+2]];
                if(Panel(a)&&Panel(b)&&Panel(c)){removed++;top=Mathf.Max(top,Mathf.Max(a.y,Mathf.Max(b.y,c.y)));}else{keep.Add(src[i]);keep.Add(src[i+1]);keep.Add(src[i+2]);}
            }
            mesh.SetTriangles(keep,sub);
        }
        if(removed==0){Object.DestroyImmediate(mesh);return bay.max.y+1.56f;}
        f.sharedMesh=SaveMesh("RoomLinen"+number,mesh);PrefabUtility.RecordPrefabInstancePropertyModifications(f);return top;
    }
    class Surfaces {
        class Part { public readonly List<Vector3> v=new List<Vector3>();public readonly List<int> t=new List<int>(); }
        readonly Dictionary<Material,Part> parts=new Dictionary<Material,Part>();
        void Quad(Material mat,Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool reverse=false){
            if(!parts.TryGetValue(mat,out var part))parts[mat]=part=new Part();int i=part.v.Count;
            part.v.AddRange(new[]{a,b,c,d});part.t.AddRange(reverse?new[]{i,i+2,i+1,i,i+3,i+2}:new[]{i,i+1,i+2,i,i+2,i+3});
        }
        public void Box(Material m,Vector3 p,Vector3 size){
            var h=size*.5f;
            Vector3 V(int x,int y,int z)=>p+Vector3.Scale(h,new Vector3(x,y,z));
            Quad(m,V(-1,-1,-1),V(-1,1,-1),V(1,1,-1),V(1,-1,-1));
            Quad(m,V(1,-1,1),V(1,1,1),V(-1,1,1),V(-1,-1,1));
            Quad(m,V(1,-1,-1),V(1,1,-1),V(1,1,1),V(1,-1,1));
            Quad(m,V(-1,-1,1),V(-1,1,1),V(-1,1,-1),V(-1,-1,-1));
            Quad(m,V(-1,1,-1),V(-1,1,1),V(1,1,1),V(1,1,-1));
            Quad(m,V(-1,-1,1),V(-1,-1,-1),V(1,-1,-1),V(1,-1,1));
        }
        public void Curtain(Material m,float x,float z,float width,float top,float bottom,float dir){
            Vector3 V(float u,float v){float wave=Mathf.Cos(u*Mathf.PI*8);return new Vector3(x+dir*(.027f+.021f*wave+.012f*v),Mathf.Lerp(top,bottom+.008f*wave,v),z+u*width+(u-.5f)*.042f*v);}
            for(int i=0;i<32;i++){float a=i/32f,b=(i+1)/32f;Quad(m,V(a,0),V(b,0),V(b,1),V(a,1));Quad(m,V(a,0),V(b,0),V(b,1),V(a,1),true);}
        }
        public void Ring(Material m,Vector3 center,Vector3 x,Vector3 y,float radius,float tube){
            var n=Vector3.Cross(x,y); Vector3 V(int i,int j){float a=i*Mathf.PI/20f,b=j*Mathf.PI/6f;var radial=x*Mathf.Cos(a)+y*Mathf.Sin(a);return center+radial*(radius+tube*Mathf.Cos(b))+n*(tube*Mathf.Sin(b));}
            for(int i=0;i<40;i++)for(int j=0;j<12;j++)Quad(m,V(i,j),V(i+1,j),V(i+1,j+1),V(i,j+1));
        }
        public void Pipe(Material m,Vector3 a,Vector3 b,float r){
            var axis=(b-a).normalized;var t=Vector3.Cross(axis,Mathf.Abs(axis.y)<.9f?Vector3.up:Vector3.right).normalized;
            var u=Vector3.Cross(axis,t);Vector3 V(int i)=>r*(t*Mathf.Cos(i*Mathf.PI/4)+u*Mathf.Sin(i*Mathf.PI/4));
            for(int i=0;i<8;i++)Quad(m,a+V(i),a+V(i+1),b+V(i+1),b+V(i));
        }
        public void Bowl(Material m,Vector3 p,float r){
            float[] rr={.38f,.46f,.83f,1,.9f,.44f,.01f};float[] yy={0,.1f,.48f,.67f,.66f,.22f,.21f};
            Vector3 V(int i,int j){float a=i*2*Mathf.PI/20;return p+new Vector3(Mathf.Cos(a)*rr[j],yy[j],Mathf.Sin(a)*rr[j])*r;}
            for(int i=0;i<20;i++)for(int j=0;j<rr.Length-1;j++)Quad(m,V(i,j),V(i,j+1),V(i+1,j+1),V(i+1,j));
        }
        public void Shade(Material outer,Material inner,Vector3 cap,Vector3 axis){
            Vector3 x=Vector3.Cross(Vector3.forward,axis).normalized,y=Vector3.Cross(axis,x);
            Vector3 V(int i,float depth,float r){
                float a=i*2*Mathf.PI/24;
                return cap+axis*depth+(x*Mathf.Cos(a)+y*Mathf.Sin(a))*r;
            }
            for(int i=0;i<24;i++){
                Quad(outer,V(i,0,.020f),V(i+1,0,.020f),V(i+1,.102f,.085f),V(i,.102f,.085f));
                Quad(inner,V(i,.002f,.018f),V(i+1,.002f,.018f),V(i+1,.100f,.083f),V(i,.100f,.083f),true);
                Quad(inner,V(i,.102f,.085f),V(i+1,.102f,.085f),V(i+1,.100f,.083f),V(i,.100f,.083f));
            }
        }
        public void Store(Transform parent,int floor,string prefix="B2_"){
            foreach(var kv in parts){string nm=prefix+(floor+1)+"_"+kv.Key.name;var mesh=new Mesh{name=nm};
                mesh.SetVertices(kv.Value.v);mesh.SetTriangles(kv.Value.t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
                mesh=SaveMesh(nm,mesh);
                var go=new GameObject(nm);go.transform.SetParent(parent,false);go.layer=floor<0?0:8+floor;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=kv.Key;
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

// Metric coordinates below are relative to each floor slab and the corridor axis.
public class B2Joinery {
    readonly List<Vector3> points=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<int> idx=new List<int>();
    static readonly Dictionary<string,Color> palette=new Dictionary<string,Color>();
    static Vector3 V(float a,float b,float c)=>new Vector3(a,b,c);
    static Color C(string hex){
        if(!palette.TryGetValue(hex,out var c))palette[hex]=c=B2Renovation.Paint(hex).linear;
        return c;
    }
    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint){
        int n=points.Count;points.Add(a);points.Add(b);points.Add(c);points.Add(d);
        for(int j=0;j<4;j++)colors.Add(tint);
        idx.Add(n);idx.Add(n+1);idx.Add(n+2);idx.Add(n);idx.Add(n+2);idx.Add(n+3);
    }
    void Box(Vector3 p,Vector3 size,string tint,float yaw=0,float tilt=0){
        var q=Quaternion.Euler(tilt,yaw,0);
        var x=q*Vector3.right*size.x*.5f; var y=q*Vector3.up*size.y*.5f; var z=q*Vector3.forward*size.z*.5f;
        Color c=C(tint);
        Quad(p-x-y+z,p+x-y+z,p+x+y+z,p-x+y+z,c);
        Quad(p+x-y-z,p-x-y-z,p-x+y-z,p+x+y-z,c);
        Quad(p+x-y+z,p+x-y-z,p+x+y-z,p+x+y+z,c);
        Quad(p-x-y-z,p-x-y+z,p-x+y+z,p-x+y-z,c);
        Quad(p-x+y+z,p+x+y+z,p+x+y-z,p-x+y-z,c*1.035f);
        Quad(p-x-y-z,p+x-y-z,p+x-y+z,p-x-y+z,c*.64f);
    }
    void Tube(Vector3 p,Vector3 end,float radius,string hex,int sides=8,float flared=1) {
        var c=C(hex);
        Vector3 dir=(end-p).normalized;
        var u=Vector3.Cross(dir,Mathf.Abs(dir.y)<.93f?Vector3.up:Vector3.right).normalized*radius;
        Vector3 v=Vector3.Cross(dir,u);
        Vector3 last=u;
        for(int j=1;j<=sides;j++){
            float angle=2*Mathf.PI*j/sides;
            var next=u*Mathf.Cos(angle)+v*Mathf.Sin(angle);
            Quad(p+last,p+next,end+next*flared,end+last*flared,c);
            last=next;
        }
    }
    void Cable(Vector3 a,Vector3 b,float sag,float radius,string hex,int steps=9) {
        var last=a;
        for(int k=1;k<=steps;k++){
            float t=(float)k/steps;
            Vector3 next=Vector3.Lerp(a,b,t)-Vector3.up*(4*sag*t*(1-t));
            Tube(last,next,radius,hex,5);last=next;
        }
    }
    void Services(int floor){
        foreach(float z in new[]{27.36f,35.44f,43.56f}){
            Box(V(0,3.017f,z),V(1.814f,.212f,.18f),"A99E85");
            Box(V(0,2.912f,z),V(1.81f,.014f,.173f),"8A8372");
            foreach(float s in new[]{-1,1}){
                Box(V(s*.872f,1.46f,z),V(.072f,2.9f,.168f),"C8B99F");
                Box(V(s*.835f,.081f,z),V(.022f,.127f,.189f),"66584B");
            }
        }
        foreach(float z in new[]{24.70f,33,41}){
            foreach(float t in new[]{-.422f,.422f}){
                Box(V(0,2.944f,z+t),V(.143f,.132f,.064f),"BCB495");
                Box(V(0,3.05f,z+t*.77f),V(.042f,.141f,.036f),"665F50");
            }
            Box(V(0,2.97f,z),V(.225f,.025f,1.015f),"A8A38D");
            Cable(V(0,3.08f,z-.29f),V(-.65f,2.98f,z-.5f),.056f,.007f,"413E36");
        }
        // Suspended pipework, socket collars and clips. Two runs stop at the end wall.
        for(int j=0;j<2;j++){
            float x=j==0?-.665f:-.78f, y=j==0?2.803f:2.853f, radius=j==0?.045f:.022f;
            string metal=j==0?"8C8878":"777767";
            Tube(V(x,y,27.15f),V(x,y,43.73f),radius,metal,12);
            Tube(V(x,y,27.19f),V(x,3.16f,27.19f),radius,metal,10);
            Tube(V(x,y,43.68f),V(x,3.16f,43.68f),radius,metal,10);
            for(int k=0;k<=8;k++){
                float z=27.49f+k*1.99f;
                Tube(V(x,y,z-.026f),V(x,y,z+.026f),radius+.005f,"57574C",12);
                if(j==0){
                    Box(V(-.721f,2.743f,z),V(.31f,.023f,.04f),"635746");
                    Tube(V(-.592f,2.74f,z),V(-.592f,3.118f,z),.006f,"56554B");
                    Tube(V(-.862f,2.74f,z),V(-.862f,3.118f,z),.006f,"56554B");
                    Tube(V(x,y,z+.36f),V(x,y,z+.472f),radius+.008f,"A29D8D",12);
                    Tube(V(x,y,z+.35f),V(x,y,z+.366f),radius+.011f,"79634C",12);
                }
            }
        }
        for(int k=0;k<6;k++){
            float z=27.38f+2.685f*k;
            Vector3 a=V(.834f,2.85f,z),b=V(.834f,2.85f,z+2.685f);
            Cable(a,b,.059f,.012f,"393A36");
            Cable(a+V(-.02f,.041f,0),b+V(-.02f,.041f,0),.082f+.085f*Mathf.Sin(k*23+floor),.006f,"5D5041");
            Cable(a+V(-.01f,-.02f,0),b+V(-.01f,-.02f,0),.14f+.078f*Mathf.Cos(k*13+floor),.007f,"2D2C28");
            Box(a+V(.027f,0,0),V(.096f,.093f,.046f),"787468");
        }
        for(int s=-1;s<=1;s+=2){
            foreach(var seg in new[]{V(27.26f,0,30.64f),V(31.96f,0,38.89f),V(40.21f,0,43.69f)}){
                Box(V(s*.895f,.088f,(seg.x+seg.z)/2),V(.027f,.134f,seg.z-seg.x),"685845");
                Box(V(s*.892f,.155f,(seg.x+seg.z)/2),V(.028f,.009f,seg.z-seg.x),"958670");
            }
        }
        // Ventilator in the rendered end wall, inside a cement reveal.
        Box(V(0,2.475f,43.67f),V(1.17f,.669f,.075f),"AC9D81");
        Box(V(0,2.478f,43.62f),V(1.087f,.597f,.04f),"282B28");
        for(int k=-3;k<=3;k++){
            Box(V(.156f*k,2.47f,43.579f),V(.023f,.614f,.055f),"A57556");
            for(int row=-1;row<=1;row++){
                var p=V(.156f*k,2.478f+row*.195f,43.559f);
                Box(p+V(0,.08f,0),V(.157f,.026f,.078f),"AA805F");
                Box(p+V(0,-.08f,0),V(.157f,.026f,.078f),"97694F");
                Tube(p+V(-.06f,-.07f,0),p+V(.06f,.07f,0),.019f,"BA8969",5);
                Tube(p+V(-.06f,.07f,0),p+V(.06f,-.07f,0),.019f,"AF7A59",5);
            }
        }
        Box(V(0,2.135f,43.604f),V(1.23f,.048f,.177f),"B8B09A");
    }
    void Entry(int floor,int unit){
        int s=unit<3?1:-1;int t=unit%2==1?-1:1;
        float z=t<0?31.30f:39.55f;
        string wood=(floor+unit)%3==0?"705848":"55463A";
        foreach(int sign in new[]{-1,1}){
            Box(V(s*.892f,1.154f,z+sign*.591f),V(.062f,2.26f,.083f),wood);
            Box(V(s*.855f,1.154f,z+sign*.62f),V(.018f,2.26f,.021f),"8D7962");
            Box(V(s*.91f,1.14f,z+sign*.548f),V(.122f,2.227f,.016f),"443A33");
        }
        Box(V(s*.897f,2.289f,z),V(.085f,.101f,1.276f),wood);
        Box(V(s*.845f,2.324f,z),V(.023f,.024f,1.31f),"907255");
        Box(V(s*.951f,.039f,z),V(.31f,.033f,1.105f),"958572");
        Box(V(s*.913f,2.55f,z),V(.021f,.199f,.36f),"374240");
        foreach(float sign in new[]{-1f,1f})
            Tube(V(s*.847f,2.548f,z+sign*.156f),V(s*.863f,2.548f,z+sign*.156f),.009f,"A79E85",6);
        foreach(float y in new[]{.27f,1.11f,1.86f}){
            var p=V(s*.842f,y,z-t*.578f);
            Tube(p,p+V(0,.112f,0),.014f,"7B644D");
            Box(p+V(s*.022f,.05f,0),V(.052f,.064f,.038f),"5F604D");
        }
        float meter=z+t*(.85f+((unit+floor)%3)*.056f);
        if((floor+unit)%3==0){
            Tube(V(s*.886f,2.865f,meter),V(s*.886f,1.23f,meter),.011f,"B5AC99");
            Box(V(s*.864f,1.24f,meter),V(.063f,.148f,.089f),"C9BA9F");
            Box(V(s*.827f,1.24f,meter),V(.013f,.054f,.045f),"695447");
            Box(V(s*.886f,2.45f,meter),V(.073f,.162f,.137f),"857D6B");
            Cable(V(s*.881f,2.47f,meter),V(s*.879f,2.83f,meter-.37f),.112f,.006f,"464339");
            return;
        }
        Tube(V(s*.884f,2.83f,meter),V(s*.884f,2.043f,meter),.014f,"B4AC95");
        Box(V(s*.883f,1.889f,meter),V(.055f,.395f,.241f),"716550");
        Box(V(s*.815f,1.904f,meter),V(.105f,.314f,.197f),"9B9B88");
        Box(V(s*.761f,1.93f,meter),V(.009f,.212f,.173f),"B3AE99");
        Box(V(s*.754f,1.97f,meter),V(.009f,.082f,.127f),"343E3B");
        for(int j=-2;j<=2;j++)
            Box(V(s*.748f,1.971f,meter+.019f*j),V(.004f,.025f,.008f),j==2?"A85A3D":"B2AC8F");
        Tube(V(s*.763f,1.858f,meter),V(s*.746f,1.858f,meter),.017f,"9F492F");
        for(int j=0;j<3;j++)Box(V(s*.761f,1.77f+j*.012f,meter),V(.007f,.005f,.115f),"515348");
        Cable(V(s*.842f,1.74f,meter),V(s*.878f,1.66f,meter-.08f),.078f,.005f,"33322C");
        Tube(V(s*.89f,1.697f,meter-.08f),V(s*.89f,1.44f,meter-.08f),.009f,"A19884");
        Tube(V(s*.89f,1.44f,meter-.08f),V(s*.89f,1.44f,z+t*.771f),.009f,"A19884");
        Tube(V(s*.89f,1.44f,z+t*.771f),V(s*.89f,1.201f,z+t*.771f),.009f,"A19884");
        Box(V(s*.875f,1.164f,z+t*.771f),V(.045f,.115f,.075f),"C8C3AD");
        Box(V(s*.848f,1.178f,z+t*.771f),V(.015f,.043f,.032f),"796F5E");
    }
    void Slipper(Vector3 p,float angle,string color,bool left){
        var rot=Quaternion.Euler(0,angle,0);
        Vector3 Pt(float x,float y,float z)=>p+rot*V(x,y,z);
        Color sole=C(color);
        const int segments=18;
        Vector3 node(int j,float y){
            float a=j*2*Mathf.PI/segments;
            float z=Mathf.Cos(a);
            return Pt(.053f*Mathf.Sin(a)*(1+.1f*z)+.005f*z*(left?-1:1),y+.008f*Mathf.Pow(Mathf.Max(0,z),3),.133f*z);
        }
        for(int i=0;i<segments;i++){
            var a=node(i,.017f); var b=node(i+1,.017f);
            Quad(node(i,0),node(i+1,0),b,a,sole*.56f);
            Quad(a,b,Pt(0,.016f,0),Pt(0,.016f,0),sole);
        }
        for(int j=0;j<9;j++){
            Vector3 arch(int i,float z)=>Pt(.053f*Mathf.Cos(i*Mathf.PI/9),.014f+.047f*Mathf.Sin(i*Mathf.PI/9),z);
            Quad(arch(j,.019f),arch(j,.085f),arch(j+1,.085f),arch(j+1,.019f),sole*1.43f);
            Quad(arch(j,.085f),arch(j,.019f),arch(j+1,.019f),arch(j+1,.085f),sole*.52f);
        }
    }
    void Rack(int s,float z){
        foreach(float y in new[]{.066f,.223f,.38f}){
            for(int j=-1;j<=1;j++)Box(V(s*.718f,y,z+j*.179f),V(.295f,.019f,.165f),"9D7957");
            Box(V(s*.563f,y-.01f,z),V(.016f,.037f,.551f),"815B3A");
        }
        foreach(float x in new[]{.588f,.848f})foreach(int t in new[]{-1,1})
            Box(V(s*x,.226f,z+t*.276f),V(.03f,.402f,.03f),"745438");
        for(int k=0;k<3;k++){
            string rubber=k==0?"39464A":k==1?"9E583A":"485B67";
            float u=k==1?.12f:-.125f;
            Slipper(V(s*.707f,.076f+k*.157f,z+u),89*s+4,rubber,false);
            Slipper(V(s*.704f,.076f+k*.157f,z+u+.12f),88*s-2,rubber,true);
        }
    }
    void Plant(int s,float z,float scale,int seed){
        Vector3 a=V(s*.701f,.023f,z);
        Tube(a,a+V(0,.24f,0)*scale,.101f*scale,"995834",17,1.41f);
        Tube(a+V(0,.222f,0)*scale,a+V(0,.256f,0)*scale,.149f*scale,"B17650",17);
        for(int k=0;k<18;k++){
            float t=k*2.4f+seed;
            var u=V(Mathf.Cos(t),0,Mathf.Sin(t));
            var normal=Vector3.Cross(u,Vector3.up);
            var b=a+V(0,.23f,0)*scale;
            Quad(b,b+u*.14f*scale,b+V(Mathf.Cos(t-.4f),0,Mathf.Sin(t-.4f))*.14f*scale,b,C("362B20"));
            Vector3 start=b+u*(.071f*scale);
            float length=(.19f+.19f*Mathf.Abs(Mathf.Sin(k*73)))*scale;
            float lean=.13f+.58f*(k%4)/3;
            if(s*u.x>.42f)lean*=.52f;
            Vector3 spot(float t,float side){
                return start+u*length*t*lean+Vector3.up*(length*(t*1.48f-t*t*lean*1.28f)-.009f*Mathf.Abs(side))+normal*(.038f*scale*Mathf.Sin(t*3.14f)*side);
            }
            Color col=C(k%3==1?"748349":k%3==2?"516730":"465B32");
            for(int i=0;i<5;i++){
                float t0=i*.2f,t1=t0+.2f;
                foreach(float sign in new[]{1f,-1f}){
                    var x=spot(t0,0);var y=spot(t0,sign);var z1=spot(t1,sign);var w=spot(t1,0);
                    Quad(x,y,z1,w,col*(.92f+sign*.18f));Quad(w,z1,y,x,col*.84f);
                }
            }
        }
    }
    void LivedIn(int floor){
        int s=floor%2==0?1:-1;
        Rack(s,30.23f);
        if(floor%3!=0)Rack(-s,40.81f);
        Plant(-s,37.46f,.94f,floor);
        if(floor%3==2)Plant(s,42.36f,1.1f,2);
        if(floor%2==1)Plant(-s,29.21f,.82f,5);
        Slipper(V(-s*.624f,.023f,30.22f),-s*66,"7E4B37",false);
        Slipper(V(-s*.659f,.023f,30.46f),-s*81,"7E4B37",true);
        if(floor!=2){
            Slipper(V(s*.539f,.023f,40.49f),s*91,"39464A",false);
            Slipper(V(s*.701f,.023f,40.76f),s*124,"39464A",true);
        }
        foreach(int t in new[]{s,-s}){
            float z=t==s?31.3f:39.55f;
            Box(V(t*.60f,.028f,z),V(.373f,.01f,.812f),"6E5140");
            Box(V(t*.60f,.034f,z),V(.301f,.005f,.732f),"957355");
            for(int j=-6;j<=6;j++)Box(V(t*.60f,.037f,z+.052f*j),V(.297f,.002f,.007f),"78614A");
        }
        // A straw broom beside the wall at the dead end, clear of the evidence outside 302.
        if(floor%3!=1){
            Tube(V(-.618f,.258f,42.88f),V(-.856f,1.43f,43.14f),.014f,"B0834B");
            for(int k=-11;k<=11;k++){
                Tube(V(-.576f,.024f,42.83f+.014f*k),V(-.628f,.341f,42.89f+.0018f*k),.011f,k%2==0?"98703D":"BC995A",5,.38f);
            }
            Tube(V(-.619f,.29f,42.879f),V(-.64f,.38f,42.9f),.029f,"664431");
        }
    }
    void Save(GameObject root,int floor){
        var go=new GameObject("B2_15 • Tầng "+(floor+1));
        go.transform.SetParent(root.transform,false);go.transform.position=V(-16,.14f+floor*3.35f,0);go.layer=8+floor;
        var mesh=new Mesh();
        if(points.Count>65534)mesh.indexFormat=IndexFormat.UInt32;
        mesh.SetVertices(points);mesh.SetColors(colors);mesh.subMeshCount=2;
        mesh.SetTriangles(idx,0);
        // Continuous finish plaster fills the notches left by the original wall posters.
        idx.Clear();
        for(int s=-1;s<=1;s+=2){
            void Patch(float z0,float z1,float y,float top){
               var a=V(s*.904f,y,z0);var b=V(s*.904f,y,z1);
               var dy=V(0,top-y,0);
               if(s>0)Quad(a,b,b+dy,a+dy,Color.white);
               else Quad(b,a,a+dy,b+dy,Color.white);
            }
            Patch(27.22f,30.72f,.09f,3.118f);Patch(31.88f,38.97f,.09f,3.118f);
            Patch(40.13f,43.725f,.09f,3.118f);
            Patch(30.72f,31.88f,2.27f,3.118f);Patch(38.97f,40.13f,2.27f,3.118f);
        }
        mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(idx,1);
        mesh.RecalculateBounds();mesh.RecalculateNormals();
        mesh.name="ChiTiet"+(floor+1);
        var path=B2Renovation.Art+mesh.name+".asset";
        var prior=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!prior)AssetDatabase.CreateAsset(mesh,path);
        else {EditorUtility.CopySerialized(mesh,prior); Object.DestroyImmediate(mesh);mesh=prior;EditorUtility.SetDirty(prior);}
        AssetDatabase.SaveAssetIfDirty(mesh);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
        go.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        var r=go.AddComponent<MeshRenderer>();
        r.sharedMaterials=new[]{B2Renovation.Surface("Son cu","FFFFFF",6,.29f),B2Renovation.Surface("Voi","D2BF9E",0)};
        r.shadowCastingMode=ShadowCastingMode.On;
        GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.OccludeeStatic);
    }
    public static void Build(GameObject root){
        for(int f=0;f<8;f++){
            var parts=new B2Joinery();
            parts.Services(f);for(int k=1;k<=4;k++)parts.Entry(f,k);
            parts.LivedIn(f);parts.Save(root,f);
        }
    }
}

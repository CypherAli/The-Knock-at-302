using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Text.RegularExpressions;

// Metric coordinates below are relative to each floor slab and the corridor axis.
public class B2Home16 {
    readonly List<Vector3> points=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<int> idx=new List<int>();
    static readonly Dictionary<string,Color> palette=new Dictionary<string,Color>();
    static Vector3 V(float a,float b,float c)=>new Vector3(a,b,c);
    static Color C(string hex){
        if(!palette.TryGetValue(hex,out var c)){
            c=B2Renovation.Paint(hex.Length==7?hex.Substring(1):hex).linear;
            c.a=hex.Length==7?(hex[0]-'0')*.1f:0;
            palette[hex]=c;
        }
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
        Quad(p-x+y+z,p+x+y+z,p+x+y-z,p-x+y-z,c);
        Quad(p-x-y-z,p+x-y-z,p+x-y+z,p-x-y+z,c);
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
    // Metric coordinates in apartment 302. The completed shell is mirrored for 03 and 04.
    readonly int style;
    readonly bool left,near;
    readonly float floor;
    readonly int number;
    string accent,cloth;
    B2Home16(int level,int flat){
        left=flat>2;near=flat%2==1;floor=.14f+level*3.35f;number=(level+1)*100+flat;
        style=(level*3+flat*5)%7;
        accent=new[]{"914B3D","375960","6C724F","724952","636A7C","805138","2B6869"}[style];
        cloth=new[]{"A73336","436E78","924737","8F303A","9B5B3C","4E6176","5A7554"}[style];
        if(number==302){cloth="9F3038";accent="416662";}
    }
    void B(float x,float y,float z,float w,float h,float d,string c,float yaw=0,float tilt=0)=>Box(V(x,y,z),V(w,h,d),c,yaw,tilt);
    void Rod(float x,float y,float z,float h,float r,string c,float ratio=1,int n=12){
        var a=V(x,y,z);var b=a+Vector3.up*h;
        Tube(a,b,r,c,n,ratio);
        Tube(b,b+Vector3.up*.0008f,r*ratio,c,n,.001f);
    }
    void Soft(Vector3 p,Vector3 size,string fabric,float turn=0,float lean=0){
        var q=Quaternion.Euler(lean,turn,0);
        float Curve(float f)=>Mathf.Sign(f)*Mathf.Pow(Mathf.Abs(f),.53f);
        Vector3 At(int i,int j){
            float u=i*Mathf.PI/8f,v=j*Mathf.PI/8f-Mathf.PI*.5f;
            float edge=Curve(Mathf.Cos(v));
            return p+q*Vector3.Scale(size*.5f,V(Curve(Mathf.Cos(u))*edge,Curve(Mathf.Sin(v)),Curve(Mathf.Sin(u))*edge));
        }
        for(int j=0;j<8;j++)for(int i=0;i<16;i++)
            Quad(At(i,j),At(i,j+1),At(i+1,j+1),At(i+1,j),C(fabric));
    }
    void Quilt(){
        Vector3 Fold(int i,int j){
            float a=i/24f,b=j/32f;
            float r=a*1.6f,s=b*1.97f;
            float e=Mathf.Max(.0f,.16f-s)+Mathf.Max(.0f,s-1.81f);
            float corner=Mathf.Max(.0f,.14f-r);
            float fall=e+corner;
            float crease=.010f*Mathf.Sin(34*r+6*s+style)+.012f*Mathf.Sin(17*s-3*r)+.007f*Mathf.Cos(37*s+5*r);
            float x=-8.845f+Mathf.Max(.11f,r)+Mathf.Min(.0f,r-.13f)*.69f+.047f*Mathf.Sin(s*5+style)*a*a;
            float z=36.418f+Mathf.Clamp(s,.14f,1.825f)+(.014f+.15f*fall)*Mathf.Sin(13*r+2*s)+Mathf.Sign(s-1)*e*.39f;
            float tuck=.038f*Mathf.Exp(-Mathf.Pow((r-1.405f+.028f*Mathf.Sin(s*4))/.084f,2));
            return V(x,.735f+crease+tuck-1.55f*fall,z);
        }
        for(int i=0;i<24;i++)for(int j=0;j<32;j++){
            var a=Fold(i,j);var b=Fold(i,j+1);var c=Fold(i+1,j+1);var d=Fold(i+1,j);
            string tint=i>=22?"4D8BE9D":"3"+cloth;
            Quad(a,b,c,d,C(tint));
            if(i==23){
                Quad(d,c,c-Vector3.up*.12f,d-Vector3.up*.12f,C("4BC8473"));
                Tube(c,d,.007f,"D8AC84",5);
            }
            if(i==0)Tube(a,b,.007f,"CC9A6E",5);
            if(j==0||j==31)Tube(j==0?a:b,j==0?d:c,.007f,"CC9A6E",5);
        }
    }
    const string oak="1815135",dark="1462F25",cream="5D6D0BB",metal="58A8880",brass="5AC8753",iron="443E36";
    void Bedroom(){
        Quilt();
        for(int i=0;i<2;i++){
            Soft(V(-7.057f,.694f,37+i*.78f),V(.51f,.214f,.735f),i==0?"4D9BF99":"4CEC3A5",i==0?-5:4);
        }
        // Slats and rails of the bed.
        for(int i=0;i<15;i++)B(-6.728f,.816f,36.61f+.112f*i,.039f,.416f,.082f,oak);
        B(-6.674f,1.094f,37.4f,.151f,.058f,1.81f,dark);
        for(int i=0;i<2;i++)B(-6.713f,.61f,36.54f+i*1.72f,.125f,1.11f,.113f,dark);
        int startFurniture=points.Count;
        B(-6.99f,.319f,38.644f,.565f,.572f,.543f,oak);
        B(-6.99f,.616f,38.644f,.61f,.039f,.58f,dark);
        for(int i=0;i<3;i++){
            B(-7.276f,.149f+.172f*i,38.644f,.034f,.154f,.495f,"18A5B3E");
            Tube(V(-7.302f,.144f+.172f*i,38.625f),V(-7.329f,.144f+.172f*i,38.625f),.018f,brass);
        }
        Rod(-6.93f,.637f,38.62f,.04f,.121f,brass);
        Rod(-6.93f,.677f,38.62f,.27f,.017f,brass);
        Rod(-6.93f,.912f,38.62f,.242f,.171f,"7F0B36F",.685f,20);
        for(int i=0;i<20;i++){
            float a=i*.314159f;
            var u=V(Mathf.Cos(a),0,Mathf.Sin(a));
            Tube(V(-6.93f,.912f,38.62f)+u*.17f,V(-6.93f,1.154f,38.62f)+u*.117f,.003f,"C79B62",4);
        }
        B(-7.169f,.656f,38.72f,.16f,.035f,.247f,"27384E",13);
        B(-7.169f,.668f,38.72f,.155f,.016f,.241f,"C7AF89",13);
        // The study desk is wider in odd-numbered flats.
        if(near)for(int i=startFurniture;i<points.Count;i++)points[i]+=V(-.181f,0,.025f);
        // Sliding wardrobe fronts with brass pulls.
        for(int i=0;i<2;i++){
            float z=35.962f+i*.628f;
            B(-9.212f,1.084f,z,.037f,1.959f,.609f,oak);
            B(-9.189f,1.302f,z,.021f,1.299f,.514f,"169412D");
            B(-9.189f,.373f,z,.021f,.389f,.514f,"169412D");
            B(-9.148f,.95f,z+(i==0?.23f:-.23f),.058f,.163f,.026f,brass);
        }
        B(-9.55f,2.125f,36.25f,.713f,.073f,1.38f,dark);
        B(-9.63f,2.295f,36.36f,.43f,.284f,.602f,"AC865C",3);
        B(-9.63f,2.305f,36.36f,.442f,.29f,.045f,"D8BB7F",3);
        if(style%2==0)Soft(V(-9.55f,2.27f,35.89f),V(.5f,.22f,.31f),"2"+accent,8);
        // Pleats hang inside the room, clear of the glass and the headboard.
        Tube(V(-6.32f,2.713f,36.606f),V(-6.32f,2.713f,39.713f),.017f,brass);
        for(int side=0;side<2;side++){
            Vector3 Drape(int i,int j){
                float a=i/27f,b=j/8f;
                float t=b*b*(3-2*b);
                float width=.485f+.072f*(style%4)+side*.112f;
                return V(-6.33f+.063f*Mathf.Sin(a*31.416f+b*.55f)-b*.032f,2.701f-2.12f*b+.017f*b*Mathf.Cos(a*24),
                    (side==0?36.627f:39.625f)+(side==0?1:-1)*(a*width+.074f*t*Mathf.Sin(b*6)));
            }
            for(int i=0;i<27;i++)for(int j=0;j<8;j++){
                var a=Drape(i,j);var b=Drape(i+1,j);var c=Drape(i+1,j+1);var d=Drape(i,j+1);
                var color=C(j==7?"4AD9171":style%2==0?"4C0B094":"4"+accent);
                Quad(a,b,c,d,color);Quad(d,c,b,a,color);
            }
        }
    }
    void Bottle(float x,float y,float z,float h,float r,string glass,string label){
        Rod(x,y,z,h*.73f,r,glass);Rod(x,y+h*.73f,z,h*.14f,r,glass,.4f);
        Rod(x,y+h*.87f,z,h*.12f,r*.4f,glass);Rod(x,y+h*.97f,z,h*.085f,r*.49f,iron);
        Rod(x,y+h*.23f,z,h*.345f,r+.002f,label);
    }
    void Kitchen(){
        // Corner return extends the worktop under the original enamel rice pot.
        B(-13.768f,.857f,43.211f,.714f,.044f,.718f,"54C524B");
        B(-13.765f,.431f,43.538f,.689f,.783f,.04f,oak);
        for(int i=0;i<2;i++){
            B(-14.087f+.654f*i,.433f,43.214f,.039f,.818f,.666f,oak);
            B(-13.766f,.167f+i*.359f,43.237f,.649f,.034f,.624f,oak);
        }
        for(int j=0;j<2;j++){
            Rod(-13.916f+.294f*j,.546f,43.146f,.201f,.103f,j==0?"58A5D38":"5677566",1.13f);
            Rod(-13.916f+.294f*j,.748f,43.146f,.021f,.12f,dark);
        }
        Bottle(-13.944f,.88f,43.35f,.276f,.061f,"562432E","C59550");
        Bottle(-13.831f,.88f,43.224f,.216f,.055f,"565712E","BFB185");
        // A rolled woven trivet and slatted vents on the back of the refrigerator.
        for(int j=0;j<7;j++)B(-12.922f,.24f+j*.031f,42.772f,.351f,.012f,.012f,"61594B");
        B(-12.991f,1.103f,42.767f,.698f,.014f,.02f,"888372");
        B(-13.311f,1.281f,42.753f,.03f,.207f,.038f,iron);
        B(-13.311f,.912f,42.753f,.03f,.264f,.038f,iron);
        // Enamel rack and tiled splashback above the existing sink.
        B(-14.78f,1.346f,42.303f,.051f,.793f,2.215f,"8D0D8BD");
        B(-14.59f,1.78f,42.3f,.42f,.042f,2.146f,oak);
        B(-14.59f,2.162f,42.3f,.42f,.043f,2.146f,oak);
        B(-14.483f,1.731f,42.16f,.045f,.035f,1.614f,"7FFE8BA");
        for(int j=0;j<3;j++){
            float z=41.3f+j*.99f;
            B(-14.728f,1.853f,z,.042f,.779f,.028f,iron);
            Tube(V(-14.715f,1.487f,z),V(-14.435f,1.76f,z),.012f,iron);
        }
        for(int j=0;j<4;j++){
            int count=2+(style+j)%3;
            for(int k=0;k<count;k++){
                float z=41.41f+j*.219f,y=1.806f+k*.036f;
                Rod(-14.57f,y,z,.068f,.044f,cream,2.09f);
                Rod(-14.57f,y+.059f,z,.007f,.091f,"5356479");
            }
        }
        for(int j=0;j<5;j++){
            float z=42.48f+j*.169f;
            Bottle(-14.57f,1.804f,z,.22f+Mathf.Sin(j*7+style)*.06f,.052f,j%2==0?"55B3923":"557622C",j%2==0?"B74A2C":"D2AE61");
        }
        for(int j=0;j<4;j++){
            float z=42.14f+j*.294f;
            Rod(-14.55f,2.184f,z,.18f,.102f,j==1?"5879A93":"5CAB695",.87f);
            Rod(-14.55f,2.366f,z,.025f,.096f,dark);
            Rod(-14.55f,2.393f,z,.021f,.026f,dark);
        }
        // A rail, dish towel, cabinet handles and scraps of paper on the fridge.
        for(int i=0;i<4;i++)B(-14.082f,.726f,41.473f+i*.55f,.048f,.023f,.18f,metal);
        B(-14.05f,.544f,41.51f,.023f,.411f,.226f,"4"+accent);
        B(-14.036f,.387f,41.51f,.005f,.015f,.226f,"DAC490");
        for(int j=0;j<2;j++){
            float x=-13.16f+j*.28f,y=1.465f-j*.194f,z=42.773f;
            B(x,y,z,.192f,.21f,.009f,j==1?"E7D9BC":"D1C9A0");
            B(x+.03f,y+.102f,z-.008f,.04f,.038f,.015f,j==1?"AA3F23":"315768");
            for(int l=0;l<4;l++)B(x-.008f,y+.04f-l*.026f,z-.007f,.104f+.027f*Mathf.Sin(l),.005f,.003f,"5B5551");
        }
        Rod(-13.12f,1.722f,43.01f,.137f,.134f,"578573F",1.21f);
        for(int k=0;k<6;k++)Rod(-13.12f,1.747f+.018f*k,43.01f,.006f,.145f+k*.004f,"19E7553");
        // Bath: wall-mounted soap shelf, pipe, wash basin, hot/cold taps and bath mat.
        B(-8.092f,1.276f,43.49f,.768f,.033f,.176f,metal);
        Tube(V(-8.477f,1.354f,43.406f),V(-7.708f,1.354f,43.406f),.009f,metal);
        for(int i=0;i<2;i++)B(-8.462f+.739f*i,1.305f,43.416f,.018f,.115f,.02f,metal);
        for(int i=0;i<4;i++)Bottle(-8.346f+.159f*i,1.296f,43.49f,.148f+.04f*(i%3),.042f,i%2==0?"5C5BC9F":"5578D86","DED9C6");
        Tube(V(-8.693f,.143f,43.58f),V(-8.693f,2.55f,43.58f),.024f,"5999184");
        Tube(V(-8.693f,2.55f,43.58f),V(-8.693f,2.55f,41.58f),.024f,"5999184");
        for(int i=0;i<2;i++){
            B(-6.151f,1.491f,42.90f+i*.665f,.057f,.884f,.031f,iron);
            B(-6.151f,1.061f+i*.85f,43.232f,.057f,.034f,.686f,iron);
        }
        B(-6.235f,1.954f,43.23f,.177f,.057f,.717f,"7D9E9DC");
        B(-6.294f,.455f,43.23f,.204f,.745f,.248f,cream);
        B(-6.37f,.902f,43.23f,.314f,.012f,.457f,"598A79F");
        Rod(-6.397f,.909f,43.23f,.006f,.031f,iron);
        Rod(-6.29f,.91f,43.42f,.115f,.043f,"5477771",1.12f);
        for(int i=0;i<2;i++)Tube(V(-6.29f,.964f,43.42f),V(-6.31f+i*.048f,1.128f,43.425f+i*.023f),.006f,i==0?"EDF0C8":"997475");
        B(-7.213f,.038f,42.777f,.713f,.016f,.544f,"4"+accent,4);
        Rod(-8.448f,.034f,42.733f,.014f,.206f,"546706F");
        Tube(V(-8.448f,.046f,42.733f),V(-8.448f,.216f,42.733f),.206f,"5568F88",20,1.136f);
        Tube(V(-8.448f,.216f,42.733f),V(-8.448f,.049f,42.733f),.225f,"5558482",20,.88f);
        Tube(V(-8.448f,.213f,42.733f),V(-8.448f,.228f,42.733f),.237f,"55A8785",20,1.01f);
        Tube(V(-8.448f,.227f,42.733f),V(-8.448f,.2272f,42.733f),.238f,"55A8785",20,.929f);
    }
    void Living(){
        // Clock, thin framed botanical prints and a hanging tear-off calendar.
        const float wall=-10.306f;
        float cy=2.14f,cz=(style%2==0?38.071f:38.537f)+style*.025f;
        Tube(V(wall+.042f,cy,cz),V(wall-.023f,cy,cz),.223f,dark,40);
        Tube(V(wall-.024f,cy,cz),V(wall-.04f,cy,cz),.216f,brass,40,.92f);
        Tube(V(wall-.041f,cy,cz),V(wall-.042f,cy,cz),.197f,"DDD6B4",40,0);
        for(int j=0;j<12;j++){
            float a=Mathf.PI*j/6;
            var r=V(0,Mathf.Cos(a),Mathf.Sin(a));var p=V(wall-.047f,cy,cz);
            Tube(p+r*.157f,p+r*.182f,.006f,iron);
        }
        Tube(V(wall-.057f,cy,cz),V(wall-.057f,cy+.118f,cz-.013f),.009f,iron);
        Tube(V(wall-.057f,cy,cz),V(wall-.057f,cy+.029f,cz-.153f),.006f,iron);
        int firstCalendar=points.Count;
        float z=37.178f;
        B(-10.29f,1.65f,z,.049f,.74f,.47f,"78342A");
        B(-10.334f,1.523f,z,.071f,.414f,.417f,"E2D6B6");
        B(-10.381f,1.531f,z+.09f,.016f,.207f,.031f,"9C3525");
        for(int i=0;i<3;i++)B(-10.381f,1.436f+i*.094f,z-.058f,.016f,.027f,.123f,"9C3525");
        B(-10.381f,1.531f,z-.116f,.016f,.193f,.026f,"9C3525");
        B(-10.324f,1.891f,z,.021f,.146f,.146f,"C0934B",0,45);
        if(left)for(int i=firstCalendar;i<points.Count;i++){var p=points[i];p.z=2*z-p.z;points[i]=p;}
        if(left)for(int i=0;i<idx.Count;i+=3)if(idx[i]>=firstCalendar){int k=idx[i];idx[i]=idx[i+1];idx[i+1]=k;}
        for(int i=0;i<(style%2==0?1:2);i++){
            float mid=39.442f+i*.664f;
            if(style%2==0)mid+=.197f;
            B(wall+.016f,1.53f,mid,.056f,.816f,.58f,dark);
            B(wall-.019f,1.53f,mid,.012f,.751f,.52f,"D4BC94");
            B(wall-.028f,1.53f,mid,.011f,.609f,.412f,i==0?"536D65":"A36D4A");
            Tube(V(wall-.037f,1.693f,mid-.079f),V(wall-.038f,1.693f,mid-.079f),.069f,"E2B574",18,0);
            for(int j=0;j<9;j++){
                var p=V(wall-.042f,1.244f,mid+.156f-.034f*j);
                var end=p+V(0,.256f+.13f*Mathf.Sin(j*.987f+style+i),.026f*Mathf.Cos(j));
                Tube(p,end,.009f,"2D423D",5);
                for(int k=0;k<4;k++){
                    var s=Vector3.Lerp(p,end,.47f+k*.121f);
                    Tube(s,s+V(0,.036f,k%2==0?.056f:-.05f),.016f,"263E37",5,0);
                }
            }
        }
        if(number==302){
            // One extra frame and a small return strip above the phone shelf.
            B(-10.289f,1.78f,38.61f,.034f,.311f,.234f,dark);
            B(-10.311f,1.78f,38.61f,.016f,.261f,.186f,"DFCCA3");
            B(-10.323f,1.78f,38.61f,.013f,.124f,.124f,"8D3227",0,45);
            Tube(V(-10.312f,.951f,38.919f),V(-10.55f,.951f,38.921f),.018f,"B68D6E");
        }
        // Short shelf with stacked books, a glazed flower vase and foliage.
        B(-10.42f,.907f,38.62f,.312f,.051f,2.681f,oak);
        for(int i=0;i<3;i++){
            float at=37.427f+i*1.199f;
            B(-10.293f,.743f,at,.038f,.318f,.037f,dark);
            Tube(V(-10.293f,.606f,at),V(-10.545f,.887f,at),.018f,iron);
        }
        if(style%2==0){
            for(int j=0;j<4;j++){
                B(-10.437f,.96f+j*.049f,38.106f,.216f,.042f,.306f,j==3?accent:"735442",j*5);
                B(-10.437f,.96f+j*.049f,38.106f,.217f,.029f,.302f,"D1B992",j*5);
            }
        }
        for(int i=0;i<5+style;i++){
            float at=37.461f+i*.041f;
            float h=.188f+.047f*Mathf.Sin(i*3.71f);
            B(-10.447f,.934f+h*.5f,at,.15f,h,.035f,new[]{"364F50","684536","AE8A54","744139","AB986C"}[i%5]);
            B(-10.524f,.976f,at,.004f,.011f,.031f,"D7B784");
        }
        Rod(-10.428f,.933f,39.643f,.163f,.072f,"5587770",1.36f);
        Rod(-10.428f,1.097f,39.643f,.111f,.098f,"5799590",.39f);
        for(int i=0;i<7;i++){
            var start=V(-10.428f,1.18f,39.643f);
            var end=start+V(-.114f*Mathf.Sin(i*4),.283f+.081f*Mathf.Sin(i*5.3f),.205f*Mathf.Cos(i*5));
            Tube(start,end,.005f,"44522D",4);
            Tube(Vector3.Lerp(start,end,.51f),end,.03f,i%2==0?"576838":"72824B",5,.0f);
        }
        if(number!=403)Soft(V(-12.791f,.773f,near?37.615f:37.515f),V(.251f,.354f,.457f),"4C69E77",-8,13);
        if(style==0||style==2||style==6||number==403){
            // Narrow row of wood hooks carrying a folded scarf and a woven bag.
            B(-11.65f,1.638f,43.557f,1.26f,.102f,.065f,oak);
            for(int i=0;i<5;i++){
                var p=V(-12.117f+i*.23f,1.642f,43.537f);
                Tube(p,p+V(0,.047f,-.108f),.019f,brass);
            }
            for(int i=0;i<9;i++)B(-12.18f+.022f*i,1.228f,43.444f+.012f*Mathf.Cos(i*2),.026f,.849f+.038f*Mathf.Sin(i),.035f,"4"+accent);
            Tube(V(-11.412f,1.681f,43.432f),V(-11.552f,1.377f,43.429f),.011f,dark);
            Tube(V(-11.412f,1.681f,43.432f),V(-11.303f,1.377f,43.429f),.011f,dark);
            Soft(V(-11.429f,1.181f,43.428f),V(.418f,.467f,.173f),"4A57B4C");
        }
    }
    void Tea(Transform table,int layer){
        // Porcelain tea set on the existing low table. Keep the movable mug clear.
        Rod(-13.79f,.479f,37.222f,.027f,.202f,oak,1.02f,20);
        Rod(-13.805f,.508f,37.221f,.098f,.075f,cream,1.19f);
        Rod(-13.805f,.607f,37.221f,.038f,.09f,cream,.54f);
        Rod(-13.805f,.646f,37.221f,.017f,.021f,brass);
        Tube(V(-13.799f,.554f,37.289f),V(-13.804f,.631f,37.372f),.031f,cream,10,.47f);
        for(int i=0;i<2;i++){
            Rod(-13.72f-.13f*i,.508f,37.094f,.064f,.03f,cream,1.29f);
            Rod(-13.72f-.13f*i,.572f,37.094f,.002f,.031f,"563A24");
        }
        var mesh=new Mesh{name="Tra "+number};
        var centre=table.GetComponent<MeshRenderer>().bounds;
        Vector3 target=V(centre.center.x,centre.max.y+.002f,centre.center.z);
        Vector3 refPt=World(V(-13.85f,.479f,37f));
        for(int i=0;i<points.Count;i++) points[i]=table.InverseTransformPoint(World(points[i])-refPt+target);
        if(left)for(int i=0;i<idx.Count;i+=3){int a=idx[i];idx[i]=idx[i+1];idx[i+1]=a;}
        mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(idx,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        string asset=path+"Tra"+number+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
        if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;EditorUtility.SetDirty(mesh);}
        else AssetDatabase.CreateAsset(mesh,asset);
        AssetDatabase.SaveAssetIfDirty(mesh);
        var tray=new GameObject("B2 tea "+number);
        tray.transform.SetParent(table,false);tray.layer=layer;
        tray.AddComponent<MeshFilter>().sharedMesh=mesh;
        tray.AddComponent<MeshRenderer>().sharedMaterial=Surface("FFFFFF",0);
    }
    const string path="Assets/NgoHem/Art/B2_16/";
    const string root="B2 16 - Can ho";
    static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
    static Material Surface(string tint,int kind){
        string key=kind+"_"+tint;
        if(materials.TryGetValue(key,out var cached))return cached;
        var shader=Shader.Find("NgoHem/B2/Noi that");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new System.Exception("Shader B2/Noi that");
        string asset=path+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(asset);
        if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,asset);}
        m.shader=shader;m.color=B2Renovation.Paint(tint);m.SetFloat("_Kind",kind);
        const string art="Assets/NgoHem/Art/";
        m.SetTexture("_Dust",AssetDatabase.LoadAssetAtPath<Texture>(art+"B2_15/scuffed_cement_Diffuse.jpg"));
        m.SetTexture("_Grain",AssetDatabase.LoadAssetAtPath<Texture>(art+"B2_15/scuffed_cement_nor_gl.jpg"));
        m.SetTexture("_Wood",AssetDatabase.LoadAssetAtPath<Texture>(art+"Map04/wood_albedo.png"));
        EditorUtility.SetDirty(m);materials.Add(key,m);return m;
    }
    Vector3 World(Vector3 p)=>V(left?-32-p.x:p.x,p.y+floor,p.z-(near?8.3f:0));
    static void Lamp(Transform holder,string name,Vector3 p,string hex,float power,float radius,int layer){
        var l=new GameObject(name).AddComponent<Light>();
        l.transform.SetParent(holder);l.transform.position=p;l.type=LightType.Point;
        l.cullingMask=(1<<layer)|(1<<28)|(1<<29);l.shadows=LightShadows.None;
        l.color=B2Renovation.Paint(hex);l.intensity=power;l.range=radius;
    }
    static MeshRenderer[] tables;
    void Save(Transform holder){
        int level=number/100-1;
        string code=number.ToString();
        Bedroom();Kitchen();Living();
        if(number==302){
            // Parallel marks with a slightly raised rough edge, visible over the joints.
            for(int j=0;j<4;j++){
                var start=V(-15.148f,.05f,40.12f+.051f*j);
                var tip=V(-15.49f-.058f*Mathf.Sin(j*7),.05f,40.04f+.049f*j);
                Tube(start,tip,.012f,"482A1E",6,.28f);
                Tube(start+V(0,-.002f,.013f),tip+V(0,0,.008f),.005f,"B4855D",5,.18f);
            }
        }
        var obj=new GameObject("Nha "+code);
        obj.transform.SetParent(holder,false);obj.layer=8+level;
        var mesh=new Mesh{name="Can "+code,indexFormat=points.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
        for(int i=0;i<points.Count;i++)points[i]=World(points[i]);
        if(left)for(int i=0;i<idx.Count;i+=3){int a=idx[i];idx[i]=idx[i+1];idx[i+1]=a;}
        mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(idx,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        // Smooth the connected quilt and pillows without rounding the hard furniture edges.
        var normals=mesh.normals;
        var joined=new Dictionary<Vector3,Vector3>();
        for(int j=0;j<points.Count;j++)if(colors[j].a>=74&&colors[j].a<=105) {
            joined.TryGetValue(points[j],out var n);joined[points[j]]=n+normals[j];
        }
        for(int j=0;j<points.Count;j++)if(joined.TryGetValue(points[j],out var n)&&n.sqrMagnitude>.0001f)normals[j]=n.normalized;
        mesh.normals=normals;
        string asset=path+"Can"+code+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
        if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;EditorUtility.SetDirty(mesh);}
        else AssetDatabase.CreateAsset(mesh,asset);
        AssetDatabase.SaveAssetIfDirty(mesh);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var ren=obj.AddComponent<MeshRenderer>();ren.sharedMaterial=Surface("FFFFFF",0);
        ren.lightProbeUsage=LightProbeUsage.Off;ren.reflectionProbeUsage=ReflectionProbeUsage.Off;
        var box=obj.AddComponent<BoxCollider>();box.center=World(V(near?-7.171f:-6.99f,.32f,near?38.669f:38.644f));box.size=V(.56f,.62f,.54f);
        var refPt=World(V(-13.85f,.24f,37));
        var table=tables.FirstOrDefault(m=>(m.bounds.center-refPt).sqrMagnitude<.1f);
        if(table)new B2Home16(level,number%100).Tea(table.transform,obj.layer);
        else Debug.Log("HOME16 no tea table "+code);
        var corner=obj.AddComponent<BoxCollider>();
        corner.center=World(V(-13.768f,.451f,43.224f));corner.size=V(.685f,.85f,.669f);
        Lamp(obj.transform,"Den doc "+code,World(V(-7.13f,1.22f,38.58f)),"FFC480",.87f,3.46f,obj.layer);
        Lamp(obj.transform,"Den bep "+code,World(V(-14.12f,1.61f,42.24f)),"FFEBBA",.72f,3.73f,obj.layer);
    }
    [MenuItem("NgoHem/B2 16 - Noi that")]
    public static void Apply(){
        if(EditorSceneManager.GetActiveScene().isDirty)throw new System.Exception("Save the scene first.");
        var scene=EditorSceneManager.OpenScene(Map08Builder.ScenePath);
        materials.Clear();var prior=GameObject.Find(root);if(prior)Object.DestroyImmediate(prior);
        var group=new GameObject(root).transform;
        foreach(var item in Object.FindObjectsByType<MeshRenderer>().Where(m=>m.name.StartsWith("B2 tea ")))Object.DestroyImmediate(item.gameObject);
        tables=Object.FindObjectsByType<MeshRenderer>().Where(r=>r.name=="Table_P12_Wood").ToArray();
        int wallCount=0;
        string[] wall={"E1CFAB","C6D0C3","C7CCC5","D6BC94","D4C8B0","E0D5BC","B6C8C2"};
        foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
            var n=r.name;
            if(n.StartsWith("Int14_Quilt")||n=="Int14_PillowWhite"||n=="Int14_NetWhite"||n.StartsWith("Int14_Curtain")){r.enabled=false;continue;}
            var match=Regex.Match(n,@"^(B2|Kitchen06)_(\d{3})__(.+)$");
            if(!match.Success)continue;
            int number=int.Parse(match.Groups[2].Value);string kind=match.Groups[3].Value;
            int variant=(number/100*3+number%10)%wall.Length;
            if(match.Groups[1].Value=="Kitchen06"){
                if(kind=="M06_Cabinet")r.sharedMaterial=Surface(variant%2==0?"71968C":"85785C",1);
                if(kind=="M06_Enamel")r.sharedMaterial=Surface("BEBDAA",5);
                if(kind=="M06_Tile")r.sharedMaterial=Surface("D9CFA7",8);
                continue;
            }
            if(r.bounds.size.x>7&&r.bounds.size.z>7&&r.bounds.size.y>2.9f){
                r.sharedMaterial=Surface(number==302?"D1CAB1":wall[variant],6);wallCount++;
            }else if(kind=="Wood")r.sharedMaterial=Surface("855235",1);
            else if(kind=="Walnut")r.sharedMaterial=Surface("65422E",1);
            else if(kind=="Linen")r.sharedMaterial=Surface("D1B996",4);
            else if(kind.StartsWith("Fabric"))r.sharedMaterial=Surface(kind=="FabricRust"?"964C3A":kind=="FabricSage"?"57736C":"556A77",2);
            else if(kind=="Tile"||kind=="RedTile")r.sharedMaterial=Surface(kind=="Tile"?"B5AF98":"B27555",9);
        }
        foreach(var l in Object.FindObjectsByType<Light>()){
            if(l.name.StartsWith("LIGHT_room_")){
                bool bath=l.name.Contains("Bath");
                l.color=B2Renovation.Paint(bath?"E4F4F6":"FFE4B8");
                l.intensity=bath?1.4f:1.7f;l.range=bath?4.45f:5.76f;
            }
            if(l.name=="Mirror practical / MIRROR_SURFACE"){l.color=B2Renovation.Paint("FFEBD8");l.intensity=1.67f;}
        }
        Lamp(group,"Hien nha",V(-2.69f,2.46f,17.1f),"FFD6A0",1.22f,4.27f,0);
        Lamp(group,"Cua so 403",V(-19.04f,11.99f,27.61f),"FFE6C9",.56f,2.32f,11);
        var game=Object.FindAnyObjectByType<AlleyGame>();
        var guide=game.GetComponent<PlaytestShortcuts05>();
        guide.mirror.position=new Vector3(-19.30f,10.19f,28.31f);
        var skin=AssetDatabase.LoadAssetAtPath<Material>("Assets/NgoHem/Guard08Materials/M_Guard06_Skin.mat");
        if(!skin)throw new System.Exception("Missing skin material");
        foreach(var neck in game.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.name=="Guard06_NeckSupport")){
        neck.sharedMaterial=skin;PrefabUtility.RecordPrefabInstancePropertyModifications(neck);}
        for(int level=0;level<8;level++)for(int flat=1;flat<=4;flat++)new B2Home16(level,flat).Save(group);
        Debug.Log("HOME16 walls="+wallCount+" rooms="+group.GetComponentsInChildren<MeshFilter>().Length);
        if(wallCount!=32)throw new System.Exception("Check wall selection, expected 32.");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");
    }
    public static void Publish(){Apply();Ngo13Release.Build();}
}

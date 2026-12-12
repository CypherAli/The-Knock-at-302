using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;

public static class GuardFinish {
    const string Folder = AlleyFinish.Folder;
    public static void Apply() {
        var root=PrefabUtility.LoadPrefabContents(Guard11Builder.PrefabPath);
        try {
            var renderers=root.GetComponentsInChildren<Renderer>(true).ToDictionary(r=>r.name);
            var neck=(SkinnedMeshRenderer)renderers["Guard06_NeckSupport"];
            var collar=(SkinnedMeshRenderer)renderers["Guard11_TurtleneckCollar"];
            var eyes=(renderers["Guard12_EyeBall_L"].bounds.center+renderers["Guard12_EyeBall_R"].bounds.center)*.5f;
            var forward=Vector3.ProjectOnPlane(eyes-renderers["Guard06_HeadMesh"].bounds.center,Vector3.up).normalized;
            var right=Vector3.Cross(Vector3.up,forward);
            Knit(collar,neck,root.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Neck),right,forward);
            foreach(string part in new[]{"Guard11_CoatYoke","Guard11_CoatSleeve_L","Guard11_CoatSleeve_R"}) {
                var sk=(SkinnedMeshRenderer)renderers[part];
                var original=AssetDatabase.LoadAllAssetsAtPath(Guard11Builder.Fbx).OfType<Mesh>().FirstOrDefault(m=>m.name==sk.sharedMesh.name);
                if(original) Tailor(sk,original,neck.bounds.center,right);
            }
            Mirror(renderers["Guard12_Lashes_R"],renderers["Guard12_Lashes_L"],eyes,right);
            Mirror(renderers["Guard06_LidRim_-1"],renderers["Guard06_LidRim_1"],eyes,right);
            var silver=AlleyFinish.Mat("AshSilver",new Color(.65f,.66f,.69f),.20f);
            var shade=AlleyFinish.Mat("AshRoots",new Color(.44f,.45f,.49f),.17f);
            var fine=AlleyFinish.Mat("SilverTips",new Color(.72f,.72f,.74f),.23f);
            foreach(var r in renderers.Values.Where(r=>r.name.StartsWith("Guard11_Hair"))) {
                r.sharedMaterials=r.sharedMaterials.Select(m=>m.name.Contains("Fine")?fine:m.name.Contains("Skin")?shade:silver).ToArray();
            }
            var lid=AlleyFinish.Mat("Eyelid",new Color(.56f,.39f,.34f),.19f);
            foreach(var r in renderers.Values.Where(r=>r.name.Contains("LidRim")))r.sharedMaterial=lid;
            var skin=renderers["Guard06_HeadMesh"].sharedMaterial;skin.SetFloat("_Glossiness",.22f);EditorUtility.SetDirty(skin);
            var iris=renderers["Guard12_EyeBall_R"].sharedMaterial;iris.color=new Color(.80f,.86f,.88f);iris.SetFloat("_Glossiness",.36f);EditorUtility.SetDirty(iris);
            PrefabUtility.SaveAsPrefabAsset(root,Guard11Builder.PrefabPath);
        } finally {PrefabUtility.UnloadPrefabContents(root);}
    }

    static void Mirror(Renderer src, Renderer dst, Vector3 center,Vector3 axis) {
        var mesh=Object.Instantiate(src.GetComponent<MeshFilter>().sharedMesh);
        var v=mesh.vertices;
        for(int i=0;i<v.Length;i++){
            var p=src.transform.TransformPoint(v[i]);p-=2*axis*Vector3.Dot(p-center,axis);v[i]=dst.transform.InverseTransformPoint(p);
        }
        mesh.vertices=v;
        for(int s=0;s<mesh.subMeshCount;s++){var t=mesh.GetTriangles(s);for(int i=0;i<t.Length;i+=3){int a=t[i];t[i]=t[i+1];t[i+1]=a;}mesh.SetTriangles(t,s);}
        mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.RecalculateTangents();
        dst.GetComponent<MeshFilter>().sharedMesh=AlleyFinish.SaveMesh(dst.name+"_matched",mesh);
    }

    static void Tailor(SkinnedMeshRenderer sk,Mesh src,Vector3 neck,Vector3 side) {
        var mesh=Object.Instantiate(src);var v=mesh.vertices;
        var bones=sk.bones;var bind=mesh.bindposes;var weights=mesh.boneWeights;
        var matrices=bones.Select((b,i)=>b.localToWorldMatrix*bind[i]).ToArray();
        for(int i=0;i<v.Length;i++){
            var w=weights[i];var mx=new Matrix4x4();
            for(int j=0;j<16;j++)mx[j]=matrices[w.boneIndex0][j]*w.weight0+matrices[w.boneIndex1][j]*w.weight1+matrices[w.boneIndex2][j]*w.weight2+matrices[w.boneIndex3][j]*w.weight3;
            var p=mx.MultiplyPoint3x4(v[i]);var x=Vector3.Dot(p-neck,side);
            float outer=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.25f,Mathf.Abs(x)));
            float cap=Mathf.SmoothStep(0,1,Mathf.InverseLerp(neck.y-.29f,neck.y-.10f,p.y));
            v[i]+=mx.inverse.MultiplyVector((-side*Mathf.Sign(x)*.022f-Vector3.up*.028f)*outer*cap);
        }
        mesh.vertices=v;mesh.RecalculateBounds();sk.sharedMesh=AlleyFinish.SaveMesh(sk.name+"_tailored",mesh);
    }

    static void Knit(SkinnedMeshRenderer old, SkinnedMeshRenderer support, Transform bone, Vector3 right, Vector3 front) {
        // Bản 14b: cổ lọ ÔM THEO HÌNH CỔ thay vì ống tròn bán kính cố định (trước: 6-7,8 cm quanh cổ ~5 cm -> "ống nhựa").
        // Cách làm: lấy đỉnh thật của ống đỡ cổ (BakeMesh), đo bán kính cổ theo từng góc ở từng độ cao,
        // rồi dựng vòng len = bán kính cổ + khe hở nhỏ; mép trên gập ra ngoài (cổ lọ gập), thân có gân len dọc.
        var previous=bone.Find("Guard13_KnitNeck");
        if(previous) Object.DestroyImmediate(previous.gameObject);
        var go=new GameObject("Guard13_KnitNeck");
        go.layer=old.gameObject.layer;
        go.transform.SetParent(bone,false);
        var b=support.bounds;
        Vector3 center=b.center;
        const int segments=96;
        // độ cao (so với tâm ống đỡ cổ) và khe hở len-cổ; 4 vòng cuối: mép gập lộn ra ngoài và rủ xuống
        float[] height={-.062f,-.048f,-.030f,-.010f,.010f,.024f,.033f,.037f,.033f,.024f};   // mép gập cao tới cằm, che mép ống đỡ cổ
        float[] gap   ={ .020f, .013f, .009f, .007f, .007f, .008f, .011f, .015f, .019f, .021f};
        // bán kính cổ theo góc: đo từ đỉnh ống đỡ cổ (thế giới)
        var baked=new Mesh(); support.BakeMesh(baked,true);
        var m=Matrix4x4.TRS(support.transform.position,support.transform.rotation,Vector3.one);
        var verts=baked.vertices; Object.DestroyImmediate(baked);
        float[,] neckR=new float[height.Length,segments];
        for(int j=0;j<height.Length;j++){
            float h=Mathf.Clamp(height[j],b.min.y-center.y+.004f,b.max.y-center.y-.004f);   // ngoài tầm ống đỡ cổ -> lấy mép gần nhất
            for(int i=0;i<segments;i++)neckR[j,i]=0;
            foreach(var lv in verts){
                var w=m.MultiplyPoint3x4(lv)-center; if(Mathf.Abs(w.y-h)>.009f)continue;
                float a=Mathf.Atan2(Vector3.Dot(w,front),Vector3.Dot(w,right)); if(a<0)a+=2*Mathf.PI;
                int k=Mathf.RoundToInt(a/(2*Mathf.PI)*segments)%segments;
                float r=new Vector2(Vector3.Dot(w,right),Vector3.Dot(w,front)).magnitude;
                for(int d=-2;d<=2;d++){int kk=(k+d+segments)%segments; neckR[j,kk]=Mathf.Max(neckR[j,kk],r);}
            }
            // góc không có mẫu: nội suy từ góc kề; cả vòng không có mẫu: dùng 4,8 cm
            float avg=0;int n=0;for(int i=0;i<segments;i++)if(neckR[j,i]>0){avg+=neckR[j,i];n++;}
            avg=n>0?avg/n:.048f; for(int i=0;i<segments;i++)if(neckR[j,i]<=0)neckR[j,i]=avg;
            // làm mượt theo góc để vòng len không gồ theo từng đỉnh lưới
            var tmp=new float[segments];for(int i=0;i<segments;i++){float s2=0;for(int d=-3;d<=3;d++)s2+=neckR[j,(i+d+segments)%segments];tmp[i]=s2/7;}
            for(int i=0;i<segments;i++)neckR[j,i]=tmp[i];
        }
        var points=new List<Vector3>();var tri=new List<int>();
        for(int j=0;j<height.Length;j++){
            for(int i=0;i<segments;i++){
                float angle=2*Mathf.PI*i/segments;
                float rib=j<=6?.0010f*Mathf.Cos(angle*56):0;     // gân len dọc (56 gân quanh cổ)
                float r=neckR[j,i]+gap[j]+rib;
                var radial=right*Mathf.Cos(angle)*r+front*Mathf.Sin(angle)*r;
                points.Add(go.transform.InverseTransformPoint(center+Vector3.up*height[j]+radial));
            }
        }
        for(int j=0;j<height.Length-1;j++)for(int i=0;i<segments;i++){
            int a=j*segments+i, b1=j*segments+(i+1)%segments;
            tri.AddRange(new[]{a,a+segments,b1+segments,a,b1+segments,b1});
        }
        var mesh=new Mesh();mesh.SetVertices(points);mesh.SetTriangles(tri,0);mesh.RecalculateBounds();mesh.RecalculateNormals();
        go.AddComponent<MeshFilter>().sharedMesh=AlleyFinish.SaveMesh("KnittedCollar",mesh);
        go.AddComponent<MeshRenderer>().sharedMaterial=AlleyFinish.Mat("KnitCharcoal",new Color(.18f,.185f,.19f),.11f);
        old.gameObject.SetActive(false);
    }
}

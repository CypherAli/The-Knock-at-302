using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static class GarmentJoints13 {
    public static void Apply(){
        var guard=PrefabUtility.LoadPrefabContents(Guard11Builder.PrefabPath);
        try {
            bool changed=GuardHairLod13.Apply(guard);
            var animator=guard.GetComponent<Animator>();
            foreach(var sk in guard.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                bool trousers=sk.name=="Guard11_WideTrousers";
                bool left=sk.name=="Guard11_CoatSleeve_L",right=sk.name=="Guard11_CoatSleeve_R";
                if(!trousers&&!left&&!right)continue;
                string name=sk.name+"_JointFalloff";
                if(AssetDatabase.GetAssetPath(sk.sharedMesh)==AlleyFinish.Folder+name+".asset")continue;
                var mesh=Object.Instantiate(sk.sharedMesh);
                var verts=mesh.vertices;var weights=mesh.boneWeights;
                int edits=0;
                void Smooth(HumanBodyBones first,HumanBodyBones pivot,HumanBodyBones next,float width,float strength){
                    var bones=sk.bones;
                    int a=Array.IndexOf(bones,animator.GetBoneTransform(first));
                    int b=Array.IndexOf(bones,animator.GetBoneTransform(pivot));
                    int c=Array.IndexOf(bones,animator.GetBoneTransform(next));
                    if(a<0||b<0||c<0)throw new InvalidOperationException("Missing bind pose: "+pivot);
                    var bind=mesh.bindposes;
                    Vector3 origin=bind[b].inverse.MultiplyPoint3x4(Vector3.zero);
                    Vector3 segment=bind[c].inverse.MultiplyPoint3x4(Vector3.zero)-origin;
                    for(int i=0;i<verts.Length;i++){
                        float t=Vector3.Dot(verts[i]-origin,segment)/segment.sqrMagnitude;
                        if(Mathf.Abs(t)>=width)continue;
                        var w=weights[i];
                        var influence=new Dictionary<int,float>();
                        void Add(int n,float v){if(v>0)influence[n]=v;}
                        Add(w.boneIndex0,w.weight0);Add(w.boneIndex1,w.weight1);
                        Add(w.boneIndex2,w.weight2);Add(w.boneIndex3,w.weight3);
                        influence.TryGetValue(a,out float proximal);influence.TryGetValue(b,out float distal);
                        float pair=proximal+distal;if(pair<.65f)continue;
                        float fade=1-Mathf.SmoothStep(0,1,Mathf.Abs(t)/width);
                        float ratio=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-width,width,t));
                        float newDistal=Mathf.Lerp(distal,pair*ratio,strength*fade);
                        if(Mathf.Abs(newDistal-distal)<.002f)continue;
                        influence[a]=pair-newDistal;influence[b]=newDistal;
                        var top=influence.Where(x=>x.Value>0).OrderByDescending(x=>x.Value).Take(4).ToArray();
                        float total=top.Sum(x=>x.Value);
                        var q=new BoneWeight();
                        q.boneIndex0=top[0].Key;q.weight0=top[0].Value/total;
                        if(top.Length>1){q.boneIndex1=top[1].Key;q.weight1=top[1].Value/total;}
                        if(top.Length>2){q.boneIndex2=top[2].Key;q.weight2=top[2].Value/total;}
                        if(top.Length>3){q.boneIndex3=top[3].Key;q.weight3=top[3].Value/total;}
                        weights[i]=q;edits++;
                    }
                }
                if(trousers){
                    Smooth(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,.26f,.45f);
                    Smooth(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,.26f,.45f);
                }else if(left){
                    Smooth(HumanBodyBones.LeftShoulder,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,.33f,.44f);
                    Smooth(HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,.28f,.45f);
                }else{
                    Smooth(HumanBodyBones.RightShoulder,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,.33f,.44f);
                    Smooth(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,.28f,.45f);
                }
                if(edits==0)throw new InvalidOperationException("No weights updated: "+sk.name);
                mesh.boneWeights=weights;
                // Bản 14: SaveMesh ghi đè file cũ rồi import lại, nên đối tượng mesh trong bộ nhớ bị huỷ.
                // Đọc số blend shape TRƯỚC khi lưu, nếu không dòng Debug.Log sẽ ném MissingReferenceException.
                int shapes=mesh.blendShapeCount;
                sk.sharedMesh=AlleyFinish.SaveMesh(name,mesh);changed=true;
                Debug.Log("GARMENT "+sk.name+" weight updates "+edits+" preserved shapes "+shapes);
            }
            changed|=Cuff(guard,animator,true);
            changed|=Cuff(guard,animator,false);
            if(changed)PrefabUtility.SaveAsPrefabAsset(guard,Guard11Builder.PrefabPath);
        } finally {PrefabUtility.UnloadPrefabContents(guard);}
    }
    static bool Cuff(GameObject guard,Animator animator,bool left){
        string name="GuardRolledCuff_"+(left?"Left":"Right");
        var skin=guard.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if(skin.Any(r=>r.name==name))return false;
        var sleeve=skin.Single(r=>r.name=="Guard11_CoatSleeve_"+(left?"L":"R"));
        var bones=sleeve.bones;var bind=sleeve.sharedMesh.bindposes;
        int Id(HumanBodyBones leftBone,HumanBodyBones rightBone)=>Array.IndexOf(bones,animator.GetBoneTransform(left?leftBone:rightBone));
        int elbow=Id(HumanBodyBones.LeftLowerArm,HumanBodyBones.RightLowerArm);
        int wrist=Id(HumanBodyBones.LeftHand,HumanBodyBones.RightHand);
        int index=Id(HumanBodyBones.LeftIndexProximal,HumanBodyBones.RightIndexProximal);
        int pinky=Id(HumanBodyBones.LeftLittleProximal,HumanBodyBones.RightLittleProximal);
        Vector3 BindPoint(int bone)=>bind[bone].inverse.MultiplyPoint3x4(Vector3.zero);
        Vector3 end=BindPoint(wrist),limb=end-BindPoint(elbow),axis=limb.normalized;
        Vector3 width=Vector3.ProjectOnPlane(BindPoint(index)-BindPoint(pinky),axis).normalized;
        Vector3 depth=Vector3.Cross(axis,width);
        // All lengths are relative to the source forearm. The folded edge narrows against the wrist.
        float[] length={-.32f,-.29f,-.10f,-.035f,.015f,.03f,.027f};
        float[] radius={.165f,.162f,.147f,.143f,.143f,.135f,.091f};
        float[] wristWeight={0,0,.12f,.37f,.63f,.79f,.82f};
        const int sides=24;
        var v=new List<Vector3>();var w=new List<BoneWeight>();var tri=new List<int>();
        for(int j=0;j<length.Length;j++)for(int i=0;i<sides;i++){
            float a=i*Mathf.PI*2/sides;
            v.Add(end+limb*length[j]+limb.magnitude*radius[j]*(width*Mathf.Cos(a)+depth*.84f*Mathf.Sin(a)));
            w.Add(new BoneWeight{boneIndex0=0,weight0=1-wristWeight[j],boneIndex1=1,weight1=wristWeight[j]});
            if(j+1<length.Length){int lo=j*sides+i,next=j*sides+(i+1)%sides;tri.AddRange(new[]{lo,next,next+sides,lo,next+sides,lo+sides});}
        }
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(tri,0);mesh.bindposes=new[]{bind[elbow],bind[wrist]};mesh.boneWeights=w.ToArray();
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        var go=new GameObject(name);go.layer=sleeve.gameObject.layer;go.transform.SetParent(sleeve.transform.parent,false);
        go.transform.localPosition=sleeve.transform.localPosition;go.transform.localRotation=sleeve.transform.localRotation;go.transform.localScale=sleeve.transform.localScale;
        var sk=go.AddComponent<SkinnedMeshRenderer>();sk.sharedMesh=AlleyFinish.SaveMesh(name,mesh);
        sk.bones=new[]{bones[elbow],bones[wrist]};sk.rootBone=sleeve.rootBone;sk.localBounds=sleeve.localBounds;
        sk.sharedMaterial=AlleyFinish.Mat("CuffJersey",new Color(.35f,.34f,.32f),.14f);
        return true;
    }
}


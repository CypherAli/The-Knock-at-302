using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

public static class GuardHairLod13 {
    // Simplify in the native mesh's bind space so both distances follow exactly the same skeleton.
    public static bool Apply(GameObject guard){
        bool edited=false;
        var skins=guard.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach(string name in new[]{"Guard11_HairDyn","Guard11_HairNape"}){
            var near=skins.Single(x=>x.name==name);var far=skins.Single(x=>x.name==name+"_Distance");
            string assetName=name+"_NativeDistance";
            if(AssetDatabase.GetAssetPath(far.sharedMesh)==AlleyFinish.Folder+assetName+".asset")continue;
            var mesh=near.sharedMesh;var v=mesh.vertices;
            var tris=Enumerable.Range(0,mesh.subMeshCount).Select(i=>mesh.GetTriangles(i)).ToArray();
            var parent=Enumerable.Range(0,v.Length).ToArray();
            int Root(int i){while(i!=parent[i]){parent[i]=parent[parent[i]];i=parent[i];}return i;}
            foreach(var sub in tris)for(int i=0;i<sub.Length;i+=3){
                int root=Root(sub[i]);parent[Root(sub[i+1])]=root;parent[Root(sub[i+2])]=root;
            }
            var island=Enumerable.Range(0,v.Length).Select(Root).ToArray();
            int count=tris.Sum(t=>t.Length)/3,target=count/2;
            int[] Map(float cell){
                var keys=new Dictionary<(int,Vector3Int),int>();
                var map=new int[v.Length];var min=mesh.bounds.min;
                for(int i=0;i<v.Length;i++){
                    var key=(island[i],Vector3Int.FloorToInt((v[i]-min)/cell));
                    if(!keys.TryGetValue(key,out int first))keys.Add(key,first=i);
                    map[i]=first;
                }
                return map;
            }
            int Count(int[] map){int ct=0;foreach(var s in tris)for(int i=0;i<s.Length;i+=3){
                int a=map[s[i]],b=map[s[i+1]],c=map[s[i+2]];if(a!=b&&b!=c&&a!=c)ct++;
            }return ct;}
            float hi=mesh.bounds.size.magnitude*.055f,lo=hi*.01f;
            int[] best=null;int error=int.MaxValue;
            for(int it=0;it<10;it++){
                float mid=(lo+hi)*.5f;var map=Map(mid);int ct=Count(map);
                if(Math.Abs(ct-target)<error){error=Math.Abs(ct-target);best=map;}
                if(ct>target)lo=mid;else hi=mid;
            }
            var outTris=new List<int>[tris.Length];var original=new List<int>();var used=new Dictionary<int,int>();
            int Id(int i){if(!used.TryGetValue(i,out int id)){id=original.Count;used.Add(i,id);original.Add(i);}return id;}
            for(int sub=0;sub<tris.Length;sub++){
                var dst=outTris[sub]=new List<int>();var src=tris[sub];
                for(int i=0;i<src.Length;i+=3){
                    int a=best[src[i]],b=best[src[i+1]],c=best[src[i+2]];
                    if(a==b||b==c||a==c)continue;
                    dst.Add(Id(a));dst.Add(Id(b));dst.Add(Id(c));
                }
            }
            var lod=new Mesh{name=assetName,indexFormat=mesh.indexFormat};
            T[] Select<T>(T[] src)=>original.Select(i=>src[i]).ToArray();
            lod.vertices=Select(v);if(mesh.normals.Length==v.Length)lod.normals=Select(mesh.normals);
            if(mesh.tangents.Length==v.Length)lod.tangents=Select(mesh.tangents);
            if(mesh.uv.Length==v.Length)lod.uv=Select(mesh.uv);
            lod.bindposes=mesh.bindposes;lod.boneWeights=Select(mesh.boneWeights);
            lod.subMeshCount=tris.Length;
            for(int sub=0;sub<tris.Length;sub++)lod.SetTriangles(outTris[sub],sub);
            lod.RecalculateBounds();
            far.sharedMesh=AlleyFinish.SaveMesh(assetName,lod);
            far.bones=near.bones;far.rootBone=near.rootBone;far.sharedMaterials=near.sharedMaterials;far.localBounds=near.localBounds;
            Debug.Log("HAIR LOD "+name+" triangles "+count+" -> "+outTris.Sum(t=>t.Count)/3);
            edited=true;
        }
        return edited;
    }
}


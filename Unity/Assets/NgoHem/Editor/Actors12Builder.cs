using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
public static class Actors12Builder {
 public static readonly string[] Names={"OldWoman","FemaleGhost","GirlGhost","Spider","BurnedShadow","Watcher"};
 const string Art="Assets/NgoHem/Art/Actors12/",Mats="Assets/NgoHem/Actors12Materials/",Prefabs="Assets/NgoHem/Prefabs/Cast12/";
 [Serializable]public class Info{public string actor;public float height;public int lod0Triangles,lod1Triangles,bones;public Mat[] materials;}
 [Serializable]public class Mat{public string name,texture,kind;public float[] color;public float roughness;public bool alpha;}
 public static void Build(){Directory.CreateDirectory(Mats);Directory.CreateDirectory(Prefabs);
  foreach(string n in Names){
   var data=JsonUtility.FromJson<Info>(File.ReadAllText(Art+n+".json"));var imp=(ModelImporter)AssetImporter.GetAtPath(Art+n+".fbx");imp.animationType=ModelImporterAnimationType.Generic;imp.importAnimation=false;imp.isReadable=false;imp.addCollider=false;imp.importNormals=ModelImporterNormals.Import;imp.importTangents=ModelImporterTangents.CalculateMikk;imp.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;imp.SaveAndReimport();
   var mats=new Dictionary<string,Material>();foreach(var m in data.materials){string path=Mats+m.name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);string shader=m.kind=="ash"?"NgoHem/NPCShadow12":m.kind=="cloth"?"NgoHem/NPCFabric12":m.alpha?"NgoHem/HairCutout12":"Standard";if(!material){material=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(material,path);}else material.shader=Shader.Find(shader);material.color=new Color(m.color[0],m.color[1],m.color[2]);material.SetFloat("_Glossiness",1-m.roughness);if(material.HasProperty("_Pattern"))material.SetFloat("_Pattern",n=="OldWoman"&&m.name.EndsWith("Blouse")?1:0);if(material.HasProperty("_Rim"))material.SetFloat("_Rim",n=="Watcher"?0:.012f);
    if(!string.IsNullOrEmpty(m.texture)){var ti=(TextureImporter)AssetImporter.GetAtPath(Art+m.texture);if(ti){ti.maxTextureSize=m.kind=="skin"?2048:1024;ti.textureCompression=TextureImporterCompression.Compressed;ti.alphaIsTransparency=m.alpha;ti.anisoLevel=2;ti.SaveAndReimport();}material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+m.texture);}if(m.alpha)material.SetFloat("_Cutoff",.30f);EditorUtility.SetDirty(material);mats[m.name]=material;
   }
   var root=new GameObject(n);var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art+n+".fbx"));PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);model.transform.SetParent(root.transform,false);
   var nodes = model.GetComponentsInChildren<Transform>(true);
   var marker = nodes.FirstOrDefault(t => t.name == "NPC12_Forward");
   Vector3 direction;
   if (marker) direction = marker.position - marker.parent.position;
   else if (n == "Spider") direction = nodes.Single(t => t.name == "SpiderHead").position - nodes.Single(t => t.name == "SpiderRoot").position;
   else throw new InvalidDataException("Missing forward marker on " + n);
   direction.y = 0;
   if (direction.sqrMagnitude > 1e-8f) model.transform.rotation = Quaternion.FromToRotation(direction.normalized, Vector3.forward) * model.transform.rotation;
   var anim=model.GetComponent<Animator>();if(anim)UnityEngine.Object.DestroyImmediate(anim);
   var renderers=model.GetComponentsInChildren<SkinnedMeshRenderer>();foreach(var r in renderers){r.sharedMaterials=r.sharedMaterials.Select(m=>m&&mats.TryGetValue(m.name,out var material)?material:m).ToArray();r.updateWhenOffscreen=false;r.quality=SkinQuality.Bone2;r.skinnedMotionVectors=false;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;}
   var lod0=renderers.Where(r=>!r.name.EndsWith("_LOD1")).Cast<Renderer>().ToArray();var lod1=renderers.Where(r=>r.name.EndsWith("_LOD1")).Cast<Renderer>().ToArray();var group=root.AddComponent<LODGroup>();group.SetLODs(new[]{new LOD(.12f,lod0),new LOD(.018f,lod1)});group.RecalculateBounds();var actor=root.AddComponent<NPCActor12>();actor.role=n;actor.TriangleBudget=data.lod0Triangles;
   PrefabUtility.SaveAsPrefabAsset(root,Prefabs+n+".prefab");UnityEngine.Object.DestroyImmediate(root);
  }AssetDatabase.SaveAssets();Debug.Log("ACTORS12_PREFABS_READY");
 }
 public static GameObject Spawn(string n,Vector3 p,Quaternion q,Transform parent=null){var o=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+n+".prefab"));o.transform.SetParent(parent,true);o.transform.SetPositionAndRotation(p,q);return o;}
}

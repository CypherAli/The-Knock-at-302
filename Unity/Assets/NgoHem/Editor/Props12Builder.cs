using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
public static class Props12Builder {
 const string Art="Assets/NgoHem/Art/Props12/",Mats="Assets/NgoHem/Props12Materials/";
 static Material Mat(string name){string path=Mats+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m)return m;m=new Material(Shader.Find(name.Contains("Wood")?"NgoHem/Wood12":"Standard"));m.name=name;m.color=name.Contains("Wood")?new Color(.24f,.13f,.065f):name.Contains("Glaze")?new Color(.72f,.76f,.70f):new Color(.028f,.027f,.025f);m.SetFloat("_Glossiness",name.Contains("Glaze")?.70f:name.Contains("Wood")?.30f:.08f);AssetDatabase.CreateAsset(m,path);return m;}
 static GameObject Model(string kind){string path=Art+kind+".fbx";var imp=(ModelImporter)AssetImporter.GetAtPath(path);if(!imp)throw new System.Exception("Missing prop "+path);imp.importAnimation=false;imp.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;imp.SaveAndReimport();var o=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));PrefabUtility.UnpackPrefabInstance(o,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);foreach(var r in o.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>Mat(m.name)).ToArray();return o;}
 public static void Replace(){Directory.CreateDirectory(Mats);var kinds=new[]{"Chair","Table","Bowl","Mug"};var prototypes=kinds.ToDictionary(k=>k,k=>Model(k));int count=0;
  foreach(var prop in Object.FindObjectsByType<PhysicsProp05>(FindObjectsSortMode.None)){
   string kind=prop.name.StartsWith("Furniture07_")?(prop.name.Contains("Chair")?"Chair":"Table"):prop.name.StartsWith("Movable ceramic / ")?"Ceramic":null;if(kind==null)continue;
   var old=prop.GetComponentsInChildren<Renderer>();if(old.Length==0)continue;Bounds bounds=old[0].bounds;foreach(var r in old)bounds.Encapsulate(r.bounds);if(kind=="Ceramic")kind=bounds.size.y>.09f?"Mug":"Bowl";
   var model=Object.Instantiate(prototypes[kind]);model.name="Detailed12 / "+kind;model.transform.SetParent(prop.transform,false);model.transform.rotation=Quaternion.identity;
   if(kind=="Chair")model.transform.rotation=Quaternion.FromToRotation(Vector3.back,Vector3.right*(prop.transform.position.x>-16?1:-1));
   var rr=model.GetComponentsInChildren<Renderer>();Bounds b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);var size=b.size;var target=bounds.size;model.transform.localScale=new Vector3(target.x/Mathf.Max(.001f,size.x),target.y/Mathf.Max(.001f,size.y),target.z/Mathf.Max(.001f,size.z));b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);model.transform.position+=bounds.center-b.center;
   foreach(var r in rr){r.gameObject.layer=prop.gameObject.layer;r.gameObject.isStatic=false;}foreach(var r in old)r.enabled=false;count++;
  }foreach(var o in prototypes.Values)Object.DestroyImmediate(o);Debug.Log("PROPS12_REPLACED "+count);
 }
}


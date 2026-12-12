using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
public static class Map08Builder {
 public const string ScenePath="Assets/NgoHem/Scenes/HanoiMap08_Cast12.unity";
 public static void BuildScene(){try{
  Directory.SetCurrentDirectory(Path.GetFullPath(Application.dataPath+"/.."));if(EditorApplication.isPlaying||EditorSceneManager.GetActiveScene().isDirty)throw new Exception("Preserve unsaved scene.");
  var scene=EditorSceneManager.OpenScene("Assets/NgoHem/Scenes/HanoiMap07_Guard10.unity",OpenSceneMode.Single);EditorSceneManager.SaveScene(scene,ScenePath);Actors12Builder.Build();Props12Builder.Replace();
  var game=UnityEngine.Object.FindAnyObjectByType<AlleyGame>();var story=game.guard;var cast=new GameObject("Cast12 / story actors").transform;
  var old=Actors12Builder.Spawn("OldWoman",new Vector3(-3.2f,.12f,18.0f),Quaternion.Euler(0,140,0),cast);var capsule=old.AddComponent<CapsuleCollider>();capsule.center=new Vector3(0,.72f,0);capsule.height=1.44f;capsule.radius=.23f;old.AddComponent<WarningNPC12>();
  Vector3 pos=story.apparition.transform.position;UnityEngine.Object.DestroyImmediate(story.apparition);story.apparition=Actors12Builder.Spawn("FemaleGhost",pos,Quaternion.LookRotation(story.door302.position-pos),cast);story.apparition.transform.rotation=Quaternion.Euler(0,90,0);story.apparition.GetComponent<NPCActor12>().headBang=true;story.apparition.SetActive(false);
  var director=cast.gameObject.AddComponent<NPCDirector12>();director.story=story;
  director.girl=Actors12Builder.Spawn("GirlGhost",new Vector3(-16.0f,6.84f,35.5f),Quaternion.Euler(0,180,0),cast);director.girl.SetActive(false);
  director.spider=Actors12Builder.Spawn("Spider",new Vector3(-16,20.25f,30),Quaternion.identity,cast);director.spider.SetActive(false);
  director.burned=Actors12Builder.Spawn("BurnedShadow",new Vector3(-16,23.60f,38),Quaternion.Euler(0,180,0),cast);director.burned.SetActive(false);
  // Watchers remain faceless silhouettes; only the investigation cue reveals them.
  var watchers=new GameObject("Opposite windows / dormant shadows12");watchers.transform.SetParent(cast);director.watchers=watchers;
  for(int i=0;i<3;i++){var t=Actors12Builder.Spawn("Watcher",new Vector3(3.48f,10.23f+i*3.10f,29.3f),Quaternion.Euler(0,-90,0),watchers.transform);t.transform.localScale=Vector3.one*.88f;}
  watchers.SetActive(false);Gallery(game);
  PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=800;PlayerSettings.runInBackground=true;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;QualitySettings.vSyncCount=0;
  EditorSceneManager.SaveScene(scene,ScenePath);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};AssetDatabase.SaveAssets();File.WriteAllText(Path.Combine(Path.GetFullPath(Application.dataPath + "/../.."),"Verification/map08-scene.json"),"{\"actors\":6,\"source\":\"Map07\",\"guard\":\"Guard08\",\"humanoidRetarget\":false,\"gallery\":\"F5\"}");Debug.Log("MAP08_SCENE_READY");
 }catch(Exception e){File.WriteAllText(Path.Combine(Path.GetFullPath(Application.dataPath + "/../.."),"Verification/map08-error.txt"),e.ToString());Debug.LogException(e);}}
 static void Gallery(AlleyGame game){
  var room=new GameObject("Cast12 / model inspection room");Vector3 origin=new Vector3(105,0,105);var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Gallery12 floor";floor.transform.SetParent(room.transform);floor.transform.position=origin+new Vector3(0,-.10f,3);floor.transform.localScale=new Vector3(11,.2f,12);floor.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/NgoHem/Map05Materials/Concrete.mat");
  string[] labels={"BA LAO / CANH BAO","NU AO DO","BE GAI","NHEN / 48 MAT","BONG CHAY / GAY","WATCHER / BONG"};
  for(int i=0;i<6;i++){var p=origin+new Vector3((i%3-1)*3.1f,.03f,2.5f+(i/3)*3.6f);var actor=Actors12Builder.Spawn(Actors12Builder.Names[i],p,Quaternion.Euler(0,180,0),room.transform);if(i==3)actor.transform.localScale=Vector3.one*.72f;
   var o=new GameObject("Label12 / "+Actors12Builder.Names[i]);o.transform.SetParent(room.transform);o.transform.position=p+new Vector3(0,.08f,-.65f);o.transform.rotation=Quaternion.Euler(72,180,0);var text=o.AddComponent<TextMesh>();text.text=labels[i];text.anchor=TextAnchor.MiddleCenter;text.fontSize=48;text.characterSize=.075f;text.color=new Color(.8f,.83f,.78f);Lift07Builder.WorldText(text);
   var l=new GameObject("Gallery12 soft key").AddComponent<Light>();l.transform.SetParent(room.transform);l.transform.position=p+new Vector3(-.8f,2.2f,-1.0f);l.type=LightType.Point;l.range=3.3f;l.intensity=1.4f;l.color=new Color(.91f,.94f,1);l.shadows=LightShadows.None;
  }
  var view=new GameObject("Gallery12 viewpoint").transform;view.position=origin+new Vector3(0,.025f,-1.6f);view.rotation=Quaternion.identity;var gallery=game.gameObject.AddComponent<CastGallery12>();gallery.game=game;gallery.room=room;gallery.viewingPoint=view;room.SetActive(false);
 }
}

using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
public static class LoopRunAudit {
 static readonly string[] bones={"thigh_l","calf_l","foot_l","ball_l","thigh_r","calf_r","foot_r","ball_r"};
 static Transform Bone(GameObject g,string n){return g.GetComponentsInChildren<Transform>(true).Single(t=>t.name==n);}
 static AnimationClip Clip(string p){return AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));}
 static string Q(Quaternion q){return string.Join(",",new[]{q.x,q.y,q.z,q.w}.Select(v=>v.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));}
 static void Sample(string path, string target, string phase, StreamWriter w){
  var clip=Clip(path); var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(target);
  foreach(float fraction in new[]{0f,.25f,.5f,.75f}){
   var g=UnityEngine.Object.Instantiate(prefab);g.name="Audit";
   var anim=g.GetComponent<Animator>();if(anim!=null)anim.applyRootMotion=false;
   clip.SampleAnimation(g,clip.length*fraction);
   foreach(var b in bones){var t=Bone(g,b); w.WriteLine(string.Join("	",new[]{Path.GetFileName(path),Path.GetFileName(target),phase,fraction.ToString(),b,Q(t.localRotation),Q(t.rotation)}));}
   if(fraction==0f && phase.EndsWith("target")) Render(g,Path.GetFileNameWithoutExtension(path)+"-"+phase);
   UnityEngine.Object.DestroyImmediate(g);
  }
 }
 static void Render(GameObject g,string label){
  Directory.CreateDirectory("renders");
  var material=new Material(Shader.Find("Standard"));material.color=new Color(.65f,.72f,.8f);material.SetFloat("_Glossiness",.15f);
  foreach(var r in g.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>material).ToArray();
  var lightObj=new GameObject("AuditLight");var light=lightObj.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.1f;lightObj.transform.rotation=Quaternion.Euler(35,-25,0);
  RenderSettings.ambientLight=new Color(.4f,.4f,.4f);
  var camObj=new GameObject("AuditCamera");var cam=camObj.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.12f,.13f,.16f);
  cam.orthographic=true;cam.orthographicSize=.45f;cam.nearClipPlane=.01f;cam.farClipPlane=20f;
  var center=(Bone(g,"foot_l").position+Bone(g,"foot_r").position)*.5f;
  foreach(var view in new[]{"below","above"}){
   camObj.transform.position=center+new Vector3(.1f,view=="below"?-.6f:.65f,1.3f);camObj.transform.LookAt(center);
   var rt=new RenderTexture(800,800,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
   var tex=new Texture2D(800,800,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,800,800),0,0);tex.Apply();
   File.WriteAllBytes("renders/"+label+"-"+view+".png",tex.EncodeToPNG());
   cam.targetTexture=null;RenderTexture.active=null;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);
  }
  UnityEngine.Object.DestroyImmediate(camObj);UnityEngine.Object.DestroyImmediate(lightObj);UnityEngine.Object.DestroyImmediate(material);
 }
 public static void ValidateFinal(){
  using(var w=new StreamWriter("final-validation.tsv"))
  using(var log=new StreamWriter("final-validation.txt")){
   w.WriteLine("clip\ttarget\tphase\tfraction\tbone\tlocalRotation\tworldRotation");
   foreach(var p in Directory.GetFiles("Assets/Models","LoopRun.FBX").Where(p=>!p.Contains("_Generic")&&!p.Contains("_Rest"))){
    var imp=(ModelImporter)AssetImporter.GetAtPath(p);var before=imp.humanDescription;
    imp.SaveAndReimport();imp.SaveAndReimport();
    var after=imp.humanDescription;
    if(Quaternion.Angle(before.skeleton.Single(b=>b.name=="foot_r").rotation,after.skeleton.Single(b=>b.name=="foot_r").rotation)>.01f)throw new Exception("Foot reference changed");
    if(after.human.Single(h=>h.humanName=="RightToes").boneName!="ball_r")throw new Exception("Toes mapping changed");
    foreach(var target in new[]{p,"Assets/Models/Unity SK_Mannequin 1.fbx","Assets/Models/SK_Mannequin.FBX"})Sample(p,target,"validated",w);
    log.WriteLine(p+" PASS: mapping/reference persisted after 2 reimports; sampled source and both target models.");
   }
  }
 }
 public static void Run(){
  var files=Directory.GetFiles("Assets/Models","LoopRun.FBX").Where(p=>!p.Contains("_Generic")&&!p.Contains("_Rest")).ToArray();
  using(var w=new StreamWriter("samples.tsv"))
  using(var log=new StreamWriter("audit.txt")){
   w.WriteLine("clip	target	phase	fraction	bone	localRotation	worldRotation");
   foreach(var p in files){
    string gen=p.Replace(".FBX","_Generic.FBX");
    if(!File.Exists(gen)) AssetDatabase.CopyAsset(p,gen);
    var gi=(ModelImporter)AssetImporter.GetAtPath(gen);gi.animationType=ModelImporterAnimationType.Generic;gi.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;gi.SaveAndReimport();
    var gp=AssetDatabase.LoadAssetAtPath<GameObject>(gen);
    var imp=(ModelImporter)AssetImporter.GetAtPath(p);var hd=imp.humanDescription;
    string rest=p.Replace(".FBX","_Rest.FBX");
    if(!File.Exists(rest))AssetDatabase.CopyAsset(gen,rest);
    var ri=(ModelImporter)AssetImporter.GetAtPath(rest);ri.importAnimation=false;ri.SaveAndReimport();
    var rp=AssetDatabase.LoadAssetAtPath<GameObject>(rest);
    var rawRotation=Bone(rp,"foot_r").localRotation;
    log.WriteLine(p+" raw foot_r="+Q(rawRotation));
    var sk=hd.skeleton;
    log.WriteLine("before foot_r="+Q(sk.Single(b=>b.name=="foot_r").rotation));
    Sample(gen,gen,"generic",w);Sample(p,p,"before-source",w);
    Sample(p,"Assets/Models/Unity SK_Mannequin 1.fbx","before-target",w);
    for(int i=0;i<sk.Length;i++)if(sk[i].name=="foot_r")sk[i].rotation=rawRotation;
    hd.skeleton=sk;
    var human=hd.human.ToList();
    if(!human.Any(h=>h.humanName=="RightToes"))human.Add(new HumanBone{boneName="ball_r",humanName="RightToes",limit=new HumanLimit{useDefaultValues=true}});
    hd.human=human.ToArray();imp.humanDescription=hd;imp.SaveAndReimport();
    Sample(p,p,"after-source",w);Sample(p,"Assets/Models/Unity SK_Mannequin 1.fbx","after-target",w);
    imp.SaveAndReimport();hd=imp.humanDescription;
    log.WriteLine("after reimport foot_r="+Q(hd.skeleton.Single(b=>b.name=="foot_r").rotation)+" toes="+hd.human.Single(h=>h.humanName=="RightToes").boneName);
    var av=AssetDatabase.LoadAllAssetsAtPath(p).OfType<Avatar>().First();log.WriteLine("avatar valid="+av.isValid+" human="+av.isHuman);
    w.Flush();log.Flush();
   }
  }
 }
}

if(Application.isPlaying)throw new System.Exception("Stop Play Mode first");
var notes=new System.Collections.Generic.List<string>();
var cap=UnityEngine.Object.FindFirstObjectByType<Mavis.CappuccinoEnemy>();
var blade=cap.GetComponentsInChildren<SkinnedMeshRenderer>().First(s=>s.name=="Katana");
const string assetRoot="Assets/Resources/Equipment/Capri";
System.IO.Directory.CreateDirectory(assetRoot);UnityEditor.AssetDatabase.Refresh();
var source=blade.sharedMesh;var vertices=source.vertices;var normals=source.normals;var uv=source.uv;var weights=source.boneWeights;var triangles=source.triangles;
Mesh Extract(int bone,HumanBodyBones human,string name)
{
    var binding=cap.motionRig.bindings.First(b=>b.sourceBone==human);
    var correction=Matrix4x4.Rotate(Quaternion.Inverse(binding.sourceReferenceRotation)*binding.targetReferenceRotation);
    var matrix=correction*source.bindposes[bone];
    var points=new System.Collections.Generic.List<Vector3>();var ns=new System.Collections.Generic.List<Vector3>();var tex=new System.Collections.Generic.List<Vector2>();var indices=new System.Collections.Generic.List<int>();
    var map=new System.Collections.Generic.Dictionary<int,int>();
    for(int i=0;i<vertices.Length;i++)if(weights[i].boneIndex0==bone){map[i]=points.Count;points.Add(matrix.MultiplyPoint3x4(vertices[i]));ns.Add(matrix.MultiplyVector(normals[i]).normalized);tex.Add(uv[i]);}
    for(int i=0;i<triangles.Length;i+=3)if(map.ContainsKey(triangles[i])&&map.ContainsKey(triangles[i+1])&&map.ContainsKey(triangles[i+2])){indices.Add(map[triangles[i]]);indices.Add(map[triangles[i+1]]);indices.Add(map[triangles[i+2]]);}
    var mesh=new Mesh{name=name};mesh.SetVertices(points);mesh.SetNormals(ns);mesh.SetUVs(0,tex);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
    string path=assetRoot+"/"+name+".asset";var old=UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(path);
    if(old){UnityEditor.EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else UnityEditor.AssetDatabase.CreateAsset(mesh,path);
    notes.Add(name+" vertices="+mesh.vertexCount+" bounds="+mesh.bounds);return mesh;
}
var left=Extract(4,HumanBodyBones.LeftHand,"CapriLeftBlade");var right=Extract(7,HumanBodyBones.RightHand,"CapriRightBlade");
var model=new GameObject("Capri Twin Blades");
void AddBlade(Mesh mesh,string name,float x,float tilt)
{
    var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(model.transform,false);
    obj.GetComponent<MeshFilter>().sharedMesh=mesh;obj.GetComponent<MeshRenderer>().sharedMaterials=blade.sharedMaterials;
    float length=Mathf.Max(mesh.bounds.size.x,Mathf.Max(mesh.bounds.size.y,mesh.bounds.size.z));
    Vector3 axis=mesh.bounds.size.x>mesh.bounds.size.y&&mesh.bounds.size.x>mesh.bounds.size.z?Vector3.right:mesh.bounds.size.y>mesh.bounds.size.z?Vector3.up:Vector3.forward;
    obj.transform.localScale=Vector3.one*(1.8f/length);obj.transform.localRotation=Quaternion.Euler(0,0,tilt)*Quaternion.FromToRotation(axis,Vector3.up);obj.transform.localPosition=new Vector3(x,-.7f,0);
}
AddBlade(left,"Left blade",-.3f,-25);AddBlade(right,"Right blade",.3f,25);
var modelPrefab=UnityEditor.PrefabUtility.SaveAsPrefabAsset(model,assetRoot+"/CapriTwinBlades.prefab");UnityEngine.Object.DestroyImmediate(model);
var item=UnityEditor.AssetDatabase.LoadAssetAtPath<Mavis.EquipmentItem>(assetRoot+"/CapriTwinBlades.asset");
if(!item){item=ScriptableObject.CreateInstance<Mavis.EquipmentItem>();UnityEditor.AssetDatabase.CreateAsset(item,assetRoot+"/CapriTwinBlades.asset");}
item.id="capri_twin_blades";item.displayName="Capri Twin Blades";item.slot=Mavis.SahurLoadoutUI.EquipmentSlot.Weapon;item.worldModel=modelPrefab;UnityEditor.EditorUtility.SetDirty(item);
var clip=UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>(assetRoot+"/CapriSlash.anim");
if(!clip){clip=UnityEngine.Object.Instantiate(cap.attackClip);clip.name="CapriSlash";UnityEditor.AssetDatabase.CreateAsset(clip,assetRoot+"/CapriSlash.anim");}
var clipSettings=UnityEditor.AnimationUtility.GetAnimationClipSettings(clip);clipSettings.loopTime=false;clipSettings.loopBlendPositionXZ=true;clipSettings.loopBlendPositionY=true;clipSettings.loopBlendOrientation=true;UnityEditor.AnimationUtility.SetAnimationClipSettings(clip,clipSettings);UnityEditor.AnimationUtility.SetAnimationEvents(clip,new AnimationEvent[0]);
var controller=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/Game/Prefabs/Characters/Sahur/Animations/SahurGrounded.controller");
var machine=controller.layers[0].stateMachine;var idle=machine.states.First(s=>s.state.name=="Locomotion").state;
foreach(string name in new[]{"Capri Combo 1","Capri Combo 2","Capri Combo 3","Capri Heavy","Capri Charge","Capri Jump Slash"})
{
    var state=machine.states.FirstOrDefault(s=>s.state.name==name).state??machine.AddState(name);
    state.motion=clip;state.speed=name=="Capri Combo 3"?1.65f:1.8f;state.mirror=name=="Capri Combo 2";
    state.timeParameterActive=name=="Capri Charge";state.timeParameter="ChargePhase";
    if(name!="Capri Charge"&&!state.transitions.Any(t=>t.destinationState==idle))
    {
        var exit=state.AddTransition(idle);exit.hasExitTime=true;exit.exitTime=1;exit.hasFixedDuration=true;exit.duration=.1f;
    }
    UnityEditor.EditorUtility.SetDirty(state);notes.Add("State "+name+" uses Capri's humanoid slash (mirror="+state.mirror+")");
}
UnityEditor.EditorUtility.SetDirty(controller);
void Tune(GameObject root)
{
    var nail=root.GetComponent<Mavis.NailongAttack>();if(nail){UnityEditor.Undo.RecordObject(nail,"Increase Nailong damage");nail.damage=14;UnityEditor.EditorUtility.SetDirty(nail);}
    var croc=root.GetComponent<Mavis.BombardinoBoss>();if(croc){UnityEditor.Undo.RecordObject(croc,"Expand crocodile airspace");croc.cruiseAltitude=55;croc.engageDistance=100;croc.leashRadius=160;croc.patrolRadius=32;UnityEditor.EditorUtility.SetDirty(croc);}
}
foreach(string path in new[]{"Assets/Game/Prefabs/Bosses/Nailong/Nailong.prefab","Assets/Game/Prefabs/Bosses/BombardinoCrocodilo/BombardinoCrocodilo.prefab"})
{
    System.IO.File.Copy(path,"ProjectRepairBackups/CapriWeapons-20261007/"+System.IO.Path.GetFileName(path),true);
    var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);try{Tune(root);UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path);}finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
}
foreach(var n in UnityEngine.Object.FindObjectsByType<Mavis.NailongAttack>(FindObjectsSortMode.None)){Tune(n.gameObject);UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(n);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(n.gameObject.scene);}
foreach(var c in UnityEngine.Object.FindObjectsByType<Mavis.BombardinoBoss>(FindObjectsSortMode.None)){Tune(c.gameObject);UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(c);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(c.gameObject.scene);}
UnityEditor.AssetDatabase.SaveAssets();
var enemyScene=UnityEngine.SceneManagement.SceneManager.GetSceneByName("Enemies");if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(enemyScene))throw new System.Exception("Enemies save failed");
notes.Add("Saved Enemies only; Environment pending edits remain");
System.IO.File.WriteAllLines("ProjectRepairBackups/CapriWeapons-20261007/setup.txt",notes);
return notes;

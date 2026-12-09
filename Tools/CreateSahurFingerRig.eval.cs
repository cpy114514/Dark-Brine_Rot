if(Application.isPlaying)throw new System.Exception("Stop Play Mode before authoring the rig");
var player=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerHealth>();
var renderer=player.GetComponentInChildren<SkinnedMeshRenderer>();
var source=renderer.sharedMesh;
if(source.name=="Sahur Finger Skinned Mesh")throw new System.Exception("Use original model mesh as authoring source");
var weights=source.boneWeights;var vertices=source.vertices;
var poses=new System.Collections.Generic.List<Matrix4x4>(source.bindposes);
var definitions=new System.Collections.Generic.List<Mavis.SahurHandRigData.FingerBone>();
int originalCount=renderer.bones.Length;
var chainInfo=new System.Collections.Generic.List<(int hand,int[] starts,float[] centers,float[] lengths,float side)>();
foreach(var handName in new[]{"LeftHand","RightHand"})
{
    int hand=System.Array.FindIndex(renderer.bones,b=>b.name==handName);
    float side=handName=="RightHand"?1f:-1f;
    float palmX=side>0?-.013f:.019f;
    var centers=new[]{-.037f,0f,.034f,.065f};
    var names=new[]{"Index","Middle","Ring","Little","Thumb"};
    var starts=new int[5];var lengths=new float[5];
    for(int finger=0;finger<5;finger++)
    {
        starts[finger]=poses.Count;
        if(finger<4)
        {
            float tip=.17f;
            for(int i=0;i<vertices.Length;i++)
            {
                if(weights[i].boneIndex0!=hand || weights[i].weight0<.7f)continue;
                var v=source.bindposes[hand].MultiplyPoint3x4(vertices[i]);
                if(Mathf.Abs(v.z-centers[finger])<.015f)tip=Mathf.Max(tip,v.y);
            }
            lengths[finger]=(tip-.108f)/3f;
        }
        else lengths[finger]=.03f;
        Vector3 previous=Vector3.zero;
        for(int joint=0;joint<3;joint++)
        {
            Vector3 absolute=finger<4 ? new Vector3(palmX,.108f+lengths[finger]*joint,centers[finger]) :
                new Vector3(palmX-side*.008f*joint,.078f+.027f*joint,-.055f-.023f*joint);
            int parent=joint==0?hand:poses.Count-1;
            Quaternion closed=finger<4 ? Quaternion.AngleAxis(side*new[]{25f,65f,70f}[joint],Vector3.forward) :
                Quaternion.AngleAxis(side*new[]{30f,30f,25f}[joint],Vector3.up);
            definitions.Add(new Mavis.SahurHandRigData.FingerBone{
                name=handName+"_"+names[finger]+"_"+(joint+1),parentIndex=parent,
                localPosition=joint==0?absolute:absolute-previous,closedRotation=closed});
            poses.Add(Matrix4x4.Translate(-absolute)*source.bindposes[hand]);
            previous=absolute;
        }
    }
    chainInfo.Add((hand,starts,centers,lengths,side));
}
int affected=0;
for(int i=0;i<vertices.Length;i++)
{
    var w=weights[i];
    foreach(var info in chainInfo)
    {
        float handWeight=(w.boneIndex0==info.hand?w.weight0:0)+(w.boneIndex1==info.hand?w.weight1:0)+
            (w.boneIndex2==info.hand?w.weight2:0)+(w.boneIndex3==info.hand?w.weight3:0);
        if(handWeight<.5f)continue;
        var v=source.bindposes[info.hand].MultiplyPoint3x4(vertices[i]);
        int finger;float progress,strength;
        if(v.z<-.057f && v.y>.07f)
        {
            finger=4;progress=Mathf.Clamp((-v.z-.055f)/.023f,0,2);
            strength=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.055f,-.07f,v.z));
        }
        else if(v.z>=-.057f && v.y>.108f)
        {
            finger=0;float distance=float.PositiveInfinity;
            for(int f=0;f<4;f++)if(Mathf.Abs(v.z-info.centers[f])<distance){distance=Mathf.Abs(v.z-info.centers[f]);finger=f;}
            progress=Mathf.Clamp((v.y-.108f)/info.lengths[finger],0,2);
            strength=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.108f,.129f,v.y));
        }
        else continue;
        if(strength<.0001f)continue;
        int joint=Mathf.Min(1,Mathf.FloorToInt(progress));float blend=progress-joint;
        var values=new System.Collections.Generic.Dictionary<int,float>();
        void Add(int bone,float value){if(value<=.00001f)return;values[bone]=values.TryGetValue(bone,out float old)?old+value:value;}
        Add(w.boneIndex0,w.boneIndex0==info.hand?w.weight0*(1-strength):w.weight0);
        Add(w.boneIndex1,w.boneIndex1==info.hand?w.weight1*(1-strength):w.weight1);
        Add(w.boneIndex2,w.boneIndex2==info.hand?w.weight2*(1-strength):w.weight2);
        Add(w.boneIndex3,w.boneIndex3==info.hand?w.weight3*(1-strength):w.weight3);
        Add(info.starts[finger]+joint,handWeight*strength*(1-blend));
        Add(info.starts[finger]+joint+1,handWeight*strength*blend);
        var sorted=values.OrderByDescending(x=>x.Value).Take(4).ToArray();float total=sorted.Sum(x=>x.Value);
        var next=new BoneWeight();
        if(sorted.Length>0){next.boneIndex0=sorted[0].Key;next.weight0=sorted[0].Value/total;}
        if(sorted.Length>1){next.boneIndex1=sorted[1].Key;next.weight1=sorted[1].Value/total;}
        if(sorted.Length>2){next.boneIndex2=sorted[2].Key;next.weight2=sorted[2].Value/total;}
        if(sorted.Length>3){next.boneIndex3=sorted[3].Key;next.weight3=sorted[3].Value/total;}
        weights[i]=next;affected++;break;
    }
}
var dir="Assets/Game/Prefabs/Weapons/CapriTwinBlades/";
var mesh=UnityEngine.Object.Instantiate(source);mesh.name="Sahur Finger Skinned Mesh";mesh.bindposes=poses.ToArray();mesh.boneWeights=weights;
UnityEditor.AssetDatabase.CreateAsset(mesh,dir+"SahurFingerSkinnedMesh.asset");
var rig=ScriptableObject.CreateInstance<Mavis.SahurHandRigData>();rig.name="SahurHandRig";
rig.sourceMesh=source;rig.skinnedMesh=mesh;rig.originalBoneCount=originalCount;rig.fingers=definitions.ToArray();
UnityEditor.AssetDatabase.CreateAsset(rig,dir+"SahurHandRig.asset");
var weaponPath=dir+"CapriTwinBlades.prefab";var weapon=UnityEditor.PrefabUtility.LoadPrefabContents(weaponPath);
try{var eq=weapon.GetComponent<Mavis.CapriTwinBladeEquipment>();eq.handRig=rig;eq.handGripMesh=null;UnityEditor.PrefabUtility.SaveAsPrefabAsset(weapon,weaponPath);}
finally{UnityEditor.PrefabUtility.UnloadPrefabContents(weapon);}
// Author the same real finger bones in the reusable player prefab for inspection/editing.
var playerPath="Assets/Game/Prefabs/Characters/Sahur/SahurPlayer.prefab";
var root=UnityEditor.PrefabUtility.LoadPrefabContents(playerPath);
try
{
    var skin=root.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.sharedMesh==source);
    var bones=new System.Collections.Generic.List<Transform>(skin.bones);
    foreach(var definition in rig.fingers)
    {
        var bone=new GameObject(definition.name);bone.transform.SetParent(bones[definition.parentIndex],false);
        bone.transform.localPosition=definition.localPosition;bones.Add(bone.transform);
    }
    skin.bones=bones.ToArray();skin.sharedMesh=mesh;
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,playerPath);
}
finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText("ProjectRepairBackups/SahurFingerRig-20261007/rig-authoring.txt",
    "Original bones="+originalCount+"; finger bones="+definitions.Count+"; weighted hand vertices="+affected+"; unchanged geometry and UVs");
return "Added "+definitions.Count+" actual finger bones; weighted "+affected+" hand vertices. Reusable Sahur prefab updated.";

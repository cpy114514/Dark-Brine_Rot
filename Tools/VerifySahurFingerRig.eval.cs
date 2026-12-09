if(!Application.isPlaying)throw new System.Exception("Play Mode required");
foreach(var menu in UnityEngine.Object.FindObjectsByType<PauseSettingsMenu>(FindObjectsSortMode.None)){if(PauseSettingsMenu.IsOpen)menu.Resume();menu.enabled=false;}
Time.timeScale=0;
var notes=new System.Collections.Generic.List<string>();
void Check(bool ok,string text){if(!ok)throw new System.Exception(text);notes.Add("PASS "+text);}
foreach(var script in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
    if(script.GetType().Name=="FirstIslandArrival"){script.StopAllCoroutines();script.enabled=false;}
var player=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerHealth>();
var move=player.GetComponent<ThirdPersonPlayerController>();var attack=player.GetComponent<Mavis.SahurAttack>();
var weapons=player.GetComponent<Mavis.SahurWeaponLoadout>();var animator=attack.animator;
move.enabled=true;move.ExternalControlLock=false;move.ExternalMovementLock=true;attack.enabled=false;Cursor.lockState=CursorLockMode.None;
var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Finger rig verification floor";
floor.transform.position=new Vector3(0,499.5f,0);floor.transform.localScale=new Vector3(300,1,300);
move.RestoreSavedPose(new Vector3(0,500,0),Quaternion.identity);move.ExternalMovementLock=true;Physics.SyncTransforms();
var skin=player.GetComponentInChildren<SkinnedMeshRenderer>();var grip=player.GetComponent<Mavis.SahurTwinBladeHandGrip>();
var rig=Resources.Load<Mavis.EquipmentItem>("Equipment/Capri/CapriTwinBlades").worldModel.GetComponent<Mavis.CapriTwinBladeEquipment>().handRig;
Check(animator.isHuman&&animator.avatar.isValid,"Original humanoid body avatar stays valid");
Check(grip.FingerBoneCount==30&&skin.bones.Length==53&&skin.sharedMesh.bindposes.Length==53,"Both hands have five fingers with three real joints each");
Check(skin.sharedMesh.blendShapeCount==0,"Finger grip uses bone skinning instead of the rigid hand shape");
var original=rig.sourceMesh;Check(skin.sharedMesh.vertices.SequenceEqual(original.vertices)&&skin.sharedMesh.uv.SequenceEqual(original.uv),"Model geometry and UVs are unchanged");
var sourceWeights=original.boneWeights;var rigWeights=skin.sharedMesh.boneWeights;int handVertices=0;
for(int i=0;i<sourceWeights.Length;i++)
{
    var w=rigWeights[i];
    if(w.boneIndex0>=rig.originalBoneCount||w.boneIndex1>=rig.originalBoneCount||w.boneIndex2>=rig.originalBoneCount||w.boneIndex3>=rig.originalBoneCount)handVertices++;
    if(Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1)>.001f)throw new System.Exception("Unnormalized skin weights");
}
Check(handVertices>15000,"Real finger bones skin "+handVertices+" hand vertices with normalized weights");
Check(!weapons.HasTwinBlades,"Fresh game still starts without blades");
player.GetComponent<Mavis.EquipmentInventory>().Collect(Resources.Load<Mavis.EquipmentItem>("Equipment/Capri/CapriTwinBlades"));
var bones=Enumerable.Range(0,(int)HumanBodyBones.LastBone).Select(i=>(HumanBodyBones)i).Where(b=>animator.GetBoneTransform(b)).ToArray();
var pose=player.GetComponent<Mavis.SahurTwinBladeReadyPose>();
var snapshots=new System.Collections.Generic.List<Quaternion[]>();
var controller=animator.runtimeAnimatorController;
float Speed(int frame)=>frame<10?0:frame<35?move.moveSpeed*(frame-9)/25f:frame<60?move.moveSpeed*move.sprintMultiplier:frame<75?move.moveSpeed:0;
animator.Play("Locomotion",0,0);animator.Update(0);
for(int frame=0;frame<90;frame++)
{
    animator.SetFloat("Speed",Speed(frame));animator.Update(1f/30);pose.Apply(1f/30);
    snapshots.Add(bones.Select(b=>animator.GetBoneTransform(b).localRotation).ToArray());
}
Check(weapons.TryEquip(Mavis.SahurWeaponLoadout.Weapon.CapriTwinBlades),"Equip unlocked blades");
animator.Play("Locomotion",0,0);animator.Update(0);
float maxMovingDifference=0;float previousPhase=-1;int advancingFrames=0;
for(int frame=0;frame<90;frame++)
{
    float speed=Speed(frame);animator.SetFloat("Speed",speed);player.GetComponent<Mavis.SahurTwinBladeLocomotion>().Refresh();
    animator.Update(1f/30);pose.Apply(1f/30);grip.Apply(1f/30);
    if(animator.runtimeAnimatorController!=controller)throw new System.Exception("Controller changed during movement");
    float phase=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
    if(phase>previousPhase+.0001f)advancingFrames++;previousPhase=phase;
    if(speed>.15f)for(int i=0;i<bones.Length;i++)maxMovingDifference=Mathf.Max(maxMovingDifference,
        Quaternion.Angle(snapshots[frame][i],animator.GetBoneTransform(bones[i]).localRotation));
}
Check(maxMovingDifference<.08f,"All body bones match stick locomotion through acceleration, walk and sprint; max difference="+maxMovingDifference);
Check(advancingFrames==90,"Animation phase advances continuously for all 90 frames without graph reset");
Check(skin.bones.Skip(rig.originalBoneCount).All(b=>Quaternion.Angle(b.localRotation,Quaternion.identity)>10),"All 30 finger joints curl independently around the handles");
Check(weapons.TryEquip(Mavis.SahurWeaponLoadout.Weapon.Stick),"Switch to stick");grip.Apply(.2f);
Check(skin.bones.Skip(rig.originalBoneCount).All(b=>Quaternion.Angle(b.localRotation,Quaternion.identity)<.01f),"Finger bones return to original open hand pose for the stick");
Check(weapons.TryEquip(Mavis.SahurWeaponLoadout.Weapon.CapriTwinBlades),"Switch back to twin blades");grip.Apply(.2f);
player.transform.position=new Vector3(0,500,0);player.transform.rotation=Quaternion.identity;
animator.SetFloat("Speed",0);animator.Play("Locomotion",0,.35f);animator.Update(0);pose.Apply(.2f);
var baked=new Mesh();skin.BakeMesh(baked);float bottom=float.PositiveInfinity;
foreach(var v in baked.vertices)bottom=Mathf.Min(bottom,skin.transform.TransformPoint(v).y);
player.transform.position+=Vector3.up*(500-bottom+.02f);UnityEngine.Object.Destroy(baked);Physics.SyncTransforms();
var camera=Camera.main;camera.transform.position=new Vector3(3,503,7.5f);camera.transform.LookAt(new Vector3(0,502.7f,0));
foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
    if(canvas.name.Contains("Arrival")||canvas.sortingOrder>200)canvas.gameObject.SetActive(false);
System.IO.File.WriteAllLines("ProjectRepairBackups/SahurFingerRig-20261007/verification.txt",notes);return notes;

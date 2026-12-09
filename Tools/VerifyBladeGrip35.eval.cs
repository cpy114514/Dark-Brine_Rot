if(!Application.isPlaying)throw new System.Exception("Play Mode required");
Time.timeScale=0;
var notes=new System.Collections.Generic.List<string>();
void Check(bool ok,string description){if(!ok)throw new System.Exception(description);notes.Add("PASS "+description);}
foreach(var script in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
    if(script.GetType().Name=="FirstIslandArrival"){script.StopAllCoroutines();script.enabled=false;}
var player=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerHealth>();
var move=player.GetComponent<ThirdPersonPlayerController>();var body=player.GetComponent<CharacterController>();
var attack=player.GetComponent<Mavis.SahurAttack>();var weapons=player.GetComponent<Mavis.SahurWeaponLoadout>();
move.enabled=true;move.ExternalControlLock=false;move.ExternalMovementLock=false;attack.enabled=false;Cursor.lockState=CursorLockMode.None;
Check(!weapons.HasTwinBlades&&weapons.CurrentWeapon==Mavis.SahurWeaponLoadout.Weapon.Stick,"Fresh game starts with stick and no twin-blade ownership");
Check(!weapons.TryEquip(Mavis.SahurWeaponLoadout.Weapon.CapriTwinBlades),"Cannot equip blades before Capri's drop");
var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Grip verification floor";
floor.transform.position=new Vector3(0,499.5f,0);floor.transform.localScale=new Vector3(100,1,100);
var original=UnityEngine.Object.FindFirstObjectByType<Mavis.CappuccinoEnemy>();
var boss=UnityEngine.Object.Instantiate(original.gameObject,new Vector3(0,500,0),Quaternion.identity);
boss.GetComponent<Mavis.CappuccinoAI>().enabled=false;
var health=boss.GetComponent<Mavis.Health>();var loot=boss.GetComponent<Mavis.CappuccinoWeaponLoot>();
Check(loot.Drop()==null,"Living Capri never drops blades");
health.ApplyDamage(health.currentHealth+1,boss.transform.position);
var drops=UnityEngine.Object.FindObjectsByType<Mavis.EquipmentPickup>(FindObjectsSortMode.None).Where(x=>x.Item.id=="capri_twin_blades").ToArray();
Check(loot.HasDropped&&drops.Length==1,"Defeated Capri drops one twin-blade item");
Check(!weapons.HasTwinBlades,"Defeat alone does not grant ownership before pickup");
Check(loot.Drop()==null,"Cannot duplicate the drop");
var drop=drops[0];float offset=body.bounds.min.y-player.transform.position.y;
player.transform.position=new Vector3(drop.transform.position.x,500-offset,drop.transform.position.z);Physics.SyncTransforms();
Check(drop.TryCollect(player.GetComponent<Mavis.EquipmentInventory>()),"Sahur collects Capri's real drop");
Check(weapons.HasTwinBlades&&weapons.TryEquip(Mavis.SahurWeaponLoadout.Weapon.CapriTwinBlades),"Picked-up blades can be equipped");
boss.gameObject.SetActive(false);player.transform.position=new Vector3(0,500-offset,0);player.transform.rotation=Quaternion.identity;
move.ExternalMovementLock=true;Physics.SyncTransforms();
var animator=attack.animator;animator.SetFloat("Speed",0);animator.Play("Locomotion",0,.3f);animator.Update(.1f);
var pose=player.GetComponent<Mavis.SahurTwinBladeReadyPose>();pose.Apply(.2f);
foreach(var side in new[]{-1f,1f})
{
    var hand=animator.GetBoneTransform(side<0?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
    var shaft=hand.TransformDirection(Mavis.SahurWeaponLoadout.GripShaft(side));
    float elevation=Mathf.Asin(Vector3.Dot(shaft.normalized,player.transform.up))*Mathf.Rad2Deg;
    Check(Mathf.Abs(elevation-35)<.05f,(side<0?"Left":"Right")+" blade tip elevation is "+elevation.ToString("F2")+" degrees");
    var blade=hand.Find(side<0?"Left blade":"Right blade");
    Check(blade&&blade.GetComponent<MeshRenderer>().sharedMaterial.name=="Katana","Blade retains Capri material");
    Check(!blade.GetComponent<Collider>().enabled,"No idle damage collider");
}
var visual=player.GetComponentInChildren<SkinnedMeshRenderer>();var index=visual.sharedMesh.GetBlendShapeIndex("Capri handle grip");
Check(index>=0,"Dedicated finger grip shape exists");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var grip=player.GetComponent<Mavis.SahurTwinBladeHandGrip>();
typeof(Mavis.SahurTwinBladeHandGrip).GetMethod("LateUpdate",flags).Invoke(grip,null);
Check(visual.GetBlendShapeWeight(index)==100,"Both hands close while holding blades");
Check(weapons.TryEquip(Mavis.SahurWeaponLoadout.Weapon.Stick),"Switch back to stick works");
typeof(Mavis.SahurTwinBladeHandGrip).GetMethod("LateUpdate",flags).Invoke(grip,null);
Check(visual.GetBlendShapeWeight(index)==0,"Stick restores original hand shape");
Check(weapons.TryEquip(Mavis.SahurWeaponLoadout.Weapon.CapriTwinBlades),"Switch back to unlocked blades works");
animator.Play("Capri Combo 1",0,.4f);animator.Update(.1f);
typeof(Mavis.SahurAttack).GetMethod("StartComboStage",flags).Invoke(attack,new object[]{0});
var wrist=animator.GetBoneTransform(HumanBodyBones.RightHand);var authored=wrist.rotation;
pose.Apply(.2f);Check(Quaternion.Angle(authored,wrist.rotation)<.01f,"35 degree ready pose yields to authored attack");
typeof(Mavis.SahurAttack).GetMethod("CancelForMovement",flags).Invoke(attack,null);
animator.Play("Locomotion",0,.3f);animator.Update(.1f);pose.Apply(.2f);
typeof(Mavis.SahurTwinBladeHandGrip).GetMethod("LateUpdate",flags).Invoke(grip,null);
var camera=Camera.main;camera.transform.position=new Vector3(3,503,6);camera.transform.LookAt(new Vector3(0,503,0));
foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
    if(canvas.name.Contains("Arrival")||canvas.sortingOrder>200)canvas.gameObject.SetActive(false);
System.IO.File.WriteAllLines("ProjectRepairBackups/BladeGrip35-20261007/verification.txt",notes);return notes;

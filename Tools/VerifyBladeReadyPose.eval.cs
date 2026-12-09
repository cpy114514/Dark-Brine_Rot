if(!Application.isPlaying)throw new System.Exception("Play Mode required");
Time.timeScale=0;
var notes=new System.Collections.Generic.List<string>();
void Check(bool pass,string message){if(!pass)throw new System.Exception(message);notes.Add("PASS "+message);}
foreach(var script in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))if(script.GetType().Name=="FirstIslandArrival"){script.StopAllCoroutines();script.enabled=false;}
var player=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerHealth>();var movement=player.GetComponent<ThirdPersonPlayerController>();var attack=player.GetComponent<Mavis.SahurAttack>();
movement.enabled=true;movement.ExternalControlLock=false;movement.ExternalMovementLock=false;attack.enabled=true;
var body=player.GetComponent<CharacterController>();body.enabled=true;
var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Ready stance verification floor";floor.transform.position=new Vector3(0,499.5f,0);floor.transform.localScale=new Vector3(100,1,100);
float offset=Mavis.NailongSize.Feet(player.transform).y-player.transform.position.y;player.transform.position=new Vector3(0,500-offset,0);player.transform.rotation=Quaternion.identity;Physics.SyncTransforms();
var inventory=player.GetComponent<Mavis.EquipmentInventory>();inventory.Collect(Resources.Load<Mavis.EquipmentItem>("Equipment/Capri/CapriTwinBlades"));
var weapons=player.GetComponent<Mavis.SahurWeaponLoadout>();Check(weapons.TryEquip(Mavis.SahurWeaponLoadout.Weapon.CapriTwinBlades),"Equip Capri blades for stance check");
var pose=player.GetComponent<Mavis.SahurTwinBladeReadyPose>();Check(pose,"Ready stance component is initialized");
attack.animator.Play("Locomotion",0,0);attack.animator.Update(0);pose.Apply(.2f);Physics.SyncTransforms();
foreach(var name in new[]{"Left blade","Right blade"})
{
    var blade=player.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name==name);
    Check(blade.bounds.min.y>500.5f,name+" clears the floor in ready stance by "+(blade.bounds.min.y-500).ToString("F2")+" m");
    Check(!blade.GetComponent<Collider>().enabled,name+" has no active damage volume while standing");
}
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
typeof(Mavis.SahurAttack).GetMethod("StartComboStage",flags).Invoke(attack,new object[]{0});attack.animator.Play("Capri Combo 1",0,.4f);attack.animator.Update(0);
var hand=attack.animator.GetBoneTransform(HumanBodyBones.RightHand);Quaternion authored=hand.rotation;pose.Apply(.2f);
Check(Quaternion.Angle(authored,hand.rotation)<.01f,"Ready pose fully yields to Capri's authored attack");
typeof(Mavis.SahurAttack).GetMethod("CancelForMovement",flags).Invoke(attack,null);attack.animator.Play("Locomotion",0,0);attack.animator.Update(0);pose.Apply(.2f);
Check(!attack.IsCombatMotionActive,"Cancelled attack returns to the raised ready stance");
var nail=UnityEngine.Object.FindFirstObjectByType<Mavis.NailongHealth>();
Check(nail.currentHealth==300&&nail.maxHealth==300&&nail.GetComponent<Mavis.NailongAttack>().damage==20,"Actual Nailong starts with 300 HP and 20 base damage");
var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Bosses/Nailong/Nailong.prefab");Check(prefab.GetComponent<Mavis.NailongHealth>().maxHealth==300&&prefab.GetComponent<Mavis.NailongAttack>().damage==20,"Nailong prefab stores the same 300/20 tuning");
var camera=Camera.main;camera.transform.position=new Vector3(0,503,10);camera.transform.LookAt(new Vector3(0,502.5f,0));
foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))if(canvas.name.Contains("Arrival")||canvas.sortingOrder>200)canvas.gameObject.SetActive(false);
System.IO.File.WriteAllLines("ProjectRepairBackups/BladeReadyNailong-20261007/verification.txt",notes);return notes;

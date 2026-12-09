if(!Application.isPlaying)throw new System.Exception("Play mode required");
var path=System.IO.Path.Combine(Application.persistentDataPath,"dark-brine-rot-save.json");
var original=System.IO.File.Exists(path)?System.IO.File.ReadAllBytes(path):null;
if(original!=null)System.IO.File.WriteAllBytes("ProjectRepairBackups/Submission-20261011/PlayerSave-before-test.json",original);
var player=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerHealth>();
var movement=player.GetComponent<ThirdPersonPlayerController>();
var oldPosition=player.transform.position;var oldRotation=player.transform.rotation;
var oldExcluded=player.GetComponent<Mavis.GameSaveExcluded>();
var arrival=player.GetComponent<FirstIslandArrival>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var report=new System.Collections.Generic.List<string>();GameObject clone=null;
void Check(bool ok,string text){if(!ok)throw new System.Exception(text);report.Add("PASS "+text);}
try
{
    if(arrival){arrival.StopAllCoroutines();arrival.RestoreProgress(true,true);}
    if(oldExcluded)UnityEngine.Object.DestroyImmediate(oldExcluded);
    movement.enabled=true;movement.ExternalControlLock=false;movement.ExternalMovementLock=false;player.currentHealth=player.maxHealth;
    player.GetComponent<CharacterController>().enabled=true;
    movement.RestoreSavedPose(new Vector3(2400,500,2400),Quaternion.identity);
    var ui=player.GetComponent<Mavis.SahurLoadoutUI>();if(ui)ui.SetOpen(false);
    typeof(Mavis.SahurLoadoutUI).GetField("consumedFrame",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).SetValue(null,-1);
    var weapons=player.GetComponent<Mavis.SahurWeaponLoadout>();weapons.Restore(true,Mavis.SahurWeaponLoadout.Weapon.CapriTwinBlades);
    Check(weapons.HasTwinBlades&&weapons.UsesTwinBlades,"Unlocked blades restore and equip");
    Check(Mavis.GameSaveManager.SaveCurrentGame(),"Full player save succeeds");
    var type=typeof(Mavis.GameSaveManager).GetNestedType("SaveData",System.Reflection.BindingFlags.NonPublic);
    var data=JsonUtility.FromJson(System.IO.File.ReadAllText(path),type);
    Check((bool)type.GetField("hasWeaponState").GetValue(data)&&(bool)type.GetField("ownsTwinBlades").GetValue(data)&&(int)type.GetField("selectedWeapon").GetValue(data)==1,"Save records ownership and selected blades");
    Check(!System.IO.File.Exists(path+".tmp"),"Atomic save committed without leaving a temporary file");
    weapons.TryEquip(Mavis.SahurWeaponLoadout.Weapon.Stick);
    Check(Mavis.GameSaveManager.SaveCurrentGame(),"Existing save is replaced successfully");
    data=JsonUtility.FromJson(System.IO.File.ReadAllText(path),type);
    Check((bool)type.GetField("ownsTwinBlades").GetValue(data)&&(int)type.GetField("selectedWeapon").GetValue(data)==0,"Stick selection preserves unlocked blades");
    clone=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Characters/Sahur/SahurPlayer.prefab"),new Vector3(2400,500,2400),Quaternion.identity);
    var clonedMove=clone.GetComponent<ThirdPersonPlayerController>();clonedMove.enabled=true;clonedMove.ExternalControlLock=true;
    var clonedWeapons=clone.GetComponent<Mavis.SahurWeaponLoadout>();clonedWeapons.Restore(true,Mavis.SahurWeaponLoadout.Weapon.CapriTwinBlades);
    Check(clonedWeapons.HasTwinBlades&&!clonedWeapons.UsesTwinBlades,"Arrival/control lock defers saved blade selection");
    clonedMove.ExternalControlLock=false;
    typeof(Mavis.SahurWeaponLoadout).GetMethod("Update",flags).Invoke(clonedWeapons,null);
    Check(clonedWeapons.UsesTwinBlades,"Saved selection equips after control lock clears");
    clonedWeapons.Restore(true,Mavis.SahurWeaponLoadout.Weapon.CapriTwinBlades);
    Check(clone.GetComponent<Mavis.EquipmentInventory>().Count(Resources.Load<Mavis.EquipmentItem>("Equipment/Capri/CapriTwinBlades"))==1,"Repeated restore does not duplicate inventory");
    var canSave=typeof(Mavis.GameSaveManager).GetMethod("CanSavePlayer",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
    Check(!(bool)canSave.Invoke(null,new object[]{clonedMove}),"Prologue/non-island player cannot overwrite island progress");
    System.IO.File.WriteAllText(path,"{\"version\":1,\"playerPosition\":{\"x\":1,\"y\":2,\"z\":3},\"playerRotation\":{\"x\":0,\"y\":0,\"z\":0,\"w\":1},\"hasHealth\":true,\"health\":80}");
    Check(Mavis.GameSaveManager.HasSave,"Legacy version-one save remains readable");
    System.IO.File.WriteAllText(path,"{\"version\":1,\"playerRotation\":{\"w\":1},\"hasWeaponState\":true,\"selectedWeapon\":99}");
    Check(!Mavis.GameSaveManager.HasSave,"Invalid saved weapon is rejected");
}
finally
{
    if(clone)UnityEngine.Object.DestroyImmediate(clone);
    if(movement)movement.RestoreSavedPose(oldPosition,oldRotation);
    if(player&&!player.GetComponent<Mavis.GameSaveExcluded>())player.gameObject.AddComponent<Mavis.GameSaveExcluded>();
    if(original!=null)System.IO.File.WriteAllBytes(path,original);else if(System.IO.File.Exists(path))System.IO.File.Delete(path);
}
System.IO.File.WriteAllLines("ProjectRepairBackups/Submission-20261011/save-verification.txt",report);
return string.Join("\n",report);

if(!Application.isPlaying)throw new System.Exception("Play required");
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
object Field(object o,string n)=>o.GetType().GetField(n,f).GetValue(o);
void Set(object o,string n,object v)=>o.GetType().GetField(n,f).SetValue(o,v);
void Call(object o,string n)=>o.GetType().GetMethod(n,f).Invoke(o,null);
var p=UnityEngine.Object.FindFirstObjectByType<ThirdPersonPlayerController>();var o=p.GetComponent<Mavis.FirstIslandObjectives>();
var attack=p.GetComponent<Mavis.SahurAttack>();var lockOn=p.GetComponent<Mavis.EnemyLockOn>();var healing=p.GetComponent<Mavis.SahurHealingPacks>();
var health=p.GetComponent<Mavis.PlayerHealth>();var sp=p.GetComponent<Mavis.PlayerStamina>();var ui=p.GetComponent<Mavis.SahurLoadoutUI>();
var label=(UnityEngine.UI.Text)Field(o,"label");var panel=(GameObject)Field(o,"panel");
var checks=new System.Collections.Generic.List<string>();
void Check(bool ok,string name){if(!ok)throw new System.Exception(name);checks.Add(name);}
void Refresh(){Set(o,"nextRefresh",-1f);Call(o,"Update");}
ui.SetOpen(false);p.enabled=true;p.ExternalControlLock=p.ExternalMovementLock=false;Time.timeScale=1;Cursor.lockState=CursorLockMode.Locked;
p.GetComponent<FirstIslandArrival>().RestoreProgress(true,true);p.GetComponent<Mavis.SahurWeaponLoadout>().TryEquip(Mavis.SahurWeaponLoadout.Weapon.Stick);
health.currentHealth=health.maxHealth;health.GrantProtection(3600);sp.currentStamina=sp.maxStamina;
var shore=UnityEngine.Object.FindObjectsByType<Mavis.IslandSupplyCache>(FindObjectsSortMode.None).Single(c=>c.supportsMelee);
var point=shore.transform.position-Vector3.forward*6;
var ground=Physics.RaycastAll(point+Vector3.up*100,Vector3.down,200,~0,QueryTriggerInteraction.Ignore).Where(h=>h.collider.GetComponentInParent<ProceduralIsland>()).OrderByDescending(h=>h.point.y).First();
p.RestoreSavedPose(ground.point-Vector3.up*p.LowestFootWorldOffset+Vector3.up*.02f,Quaternion.identity);Physics.SyncTransforms();p.GetComponent<CharacterController>().Move(Vector3.down*.1f);
var target=new GameObject("Onboarding lock practice");target.tag="Enemy";target.transform.position=p.transform.position+Vector3.forward*5;target.AddComponent<Mavis.Health>();
var camera=Camera.main;camera.transform.position=p.transform.position+Vector3.up*2-Vector3.forward*5;camera.transform.LookAt(target.transform.position+Vector3.up);Physics.SyncTransforms();
var encounter=new BossHudPanel(target.transform,"Onboarding enemy bar");
try
{
    o.Restore(new Mavis.FirstIslandObjectives.Progress{stage=4});Refresh();
    Check(o.Capture().combatLesson==0 && label.text.StartsWith("1 / 4"),"First combat lesson teaches only lock-on");
    Refresh();Check(o.Capture().combatLesson==0,"Elapsed time alone does not complete lesson");
    encounter.Refresh(true,1,1,100,100,"Practice enemy",.1f);Refresh();
    Check(panel.activeSelf && !label.text.Contains("Island bosses"),"Combat retains short lesson while other boss tasks stay folded");
    Check(lockOn.Toggle(camera) && lockOn.LocksAcquired>0,"Actual target acquisition records successful lock");
    Refresh();Check(o.Capture().combatLesson==1 && label.text.Contains(GameInputSettings.Get(GameInputSettings.Action.Dodge).ToString()),"Successful lock advances to rebound dodge key");
    attack.SuspendForSwimming();Set(p,"rollTimer",0f);Set(p,"rollCooldownTimer",0f);Set(p,"verticalSpeed",-2f);Set(p,"dodgeBufferUntil",Time.time+.12f);
    Call(p,"Update");Check(p.DodgesPerformed>0,"Controller performs real grounded dodge");
    Refresh();Check(o.Capture().combatLesson==2 && label.text.StartsWith("3 / 4"),"Dodge advances to charged strike lesson");
    Set(p,"rollTimer",0f);sp.currentStamina=sp.maxStamina;attack.SuspendForSwimming();
    Call(attack,"StartCharge");Call(attack,"ReleaseCharge");Refresh();
    Check(o.Capture().combatLesson==2,"A tap does not satisfy holding a charged strike");
    attack.SuspendForSwimming();Call(attack,"StartCharge");Set(attack,"chargeStartedAt",Time.time-.75f);Call(attack,"ReleaseCharge");
    Check(attack.ChargedAttacksPerformed>0,"Charged release records after hold and stamina payment");
    Refresh();Check(o.Capture().combatLesson==3 && label.text.Contains(GameInputSettings.Get(GameInputSettings.Action.Heal).ToString()),"Charged strike advances to rebound healing key");
    var saved=JsonUtility.FromJson<Mavis.FirstIslandObjectives.Progress>(JsonUtility.ToJson(o.Capture()));o.Restore(saved);Refresh();
    Check(o.Capture().combatLesson==3,"Lesson progress survives JSON save and restore");
    int packs=healing.Remaining;health.currentHealth=health.maxHealth;Check(!healing.TryUse() && healing.Remaining==packs,"Full-health healing practice consumes no pack");
    Refresh();Check(o.Capture().combatLesson==4 && label.text.StartsWith("Island bosses"),"Healing attempt completes lessons and restores objectives");
    Refresh();Check(!panel.activeSelf,"Completed lessons keep exploration objectives folded in combat");
    o.Restore(new Mavis.FirstIslandObjectives.Progress{stage=4,combatLesson=2});ui.SetOpen(true);Refresh();Check(!panel.activeSelf,"Equipment modal hides tutorial");ui.SetOpen(false);
    var legacy=JsonUtility.FromJson<Mavis.FirstIslandObjectives.Progress>("{\"stage\":4}");o.Restore(legacy);Check(o.Capture().combatLesson==0,"Legacy save without lesson field loads safely");
    System.IO.File.WriteAllText(System.IO.Path.GetFullPath("Temp/Onboarding-20261020/tutorial-verification.json"),Newtonsoft.Json.JsonConvert.SerializeObject(checks,Newtonsoft.Json.Formatting.Indented));
    o.Restore(new Mavis.FirstIslandObjectives.Progress{stage=4,combatLesson=0});Refresh();
    return checks;
}
finally{encounter.Dispose();lockOn.Clear();UnityEngine.Object.Destroy(target);ui.SetOpen(false);}

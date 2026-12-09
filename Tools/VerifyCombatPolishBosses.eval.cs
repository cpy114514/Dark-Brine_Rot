if(!Application.isPlaying)throw new System.Exception("Play required");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
void Set(object obj,string name,object value)=>obj.GetType().GetField(name,flags).SetValue(obj,value);
object Read(object obj,string name)=>obj.GetType().GetField(name,flags).GetValue(obj);
object Call(object obj,string name,params object[] args)=>obj.GetType().GetMethod(name,flags).Invoke(obj,args);
var notes=new System.Collections.Generic.List<string>();
void Check(bool ok,string label){notes.Add((ok?"PASS ":"FAIL ")+label);if(!ok)throw new System.Exception(label);}
Time.timeScale=0;Cursor.lockState=CursorLockMode.Locked;
var player=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerHealth>();
var move=player.GetComponent<ThirdPersonPlayerController>();var attack=player.GetComponent<Mavis.SahurAttack>();
var animator=attack.animator;var weapons=player.GetComponent<Mavis.SahurWeaponLoadout>();
move.enabled=true;attack.enabled=true;animator.enabled=true;weapons.enabled=true;
var dummy=GameObject.Find("Combat verification target");
// The first verification target is inactive; find it through loaded objects.
if(dummy==null)dummy=Resources.FindObjectsOfTypeAll<GameObject>().First(g=>g.name=="Combat verification target");
dummy.SetActive(true);var hp=dummy.GetComponent<Mavis.Health>();
dummy.transform.position=player.GetComponent<CharacterController>().bounds.center+Vector3.forward*2.5f;
player.GetComponent<Mavis.EquipmentInventory>().Collect(Resources.Load<Mavis.EquipmentItem>("Equipment/Capri/CapriTwinBlades"));
Check(weapons.TryEquip(Mavis.SahurWeaponLoadout.Weapon.CapriTwinBlades),"Defeated-boss pickup can equip twin blades");
for(int step=0;step<3;step++)
{
    Call(attack,"StartComboStage",step);float before=hp.currentHealth;
    animator.Play("Base Layer.Capri Combo "+(step+1),0,.4f);animator.Update(0);
    player.GetComponent<Mavis.SahurTwinBladeMotion>().SendMessage("LateUpdate",SendMessageOptions.DontRequireReceiver);
    Call(attack,"UpdateHitbox");Call(attack,"UpdateHitbox");
    float expected=attack.damage*(step==0?1:step==1?attack.comboTwoDamageMultiplier:attack.comboThreeDamageMultiplier);
    Check(Mathf.Abs(before-hp.currentHealth-expected)<.01f,"Twin blade stage "+(step+1)+" hits once, including two active blades on finisher");
}
Call(attack,"CancelForMovement");dummy.SetActive(false);animator.Play("Locomotion",0,0);animator.Update(0);

var capri=UnityEngine.Object.FindFirstObjectByType<Mavis.CappuccinoAI>();var capriBody=capri.GetComponent<CharacterController>();
capri.transform.position=new Vector3(0,500.06f-(capriBody.center.y-capriBody.height*.5f)*capri.transform.lossyScale.y,5);
capri.transform.rotation=Quaternion.LookRotation(Vector3.back);capri.target=player.transform;Set(capri,"targetHealth",player);
capri.GetComponent<Mavis.Health>().currentHealth=capri.GetComponent<Mavis.Health>().maxHealth;
Physics.SyncTransforms();Set(player,"protectedUntil",0f);player.currentHealth=100;
float now=Time.time;Call(capri,"BeginWindup",Mavis.CappuccinoAI.AttackKind.TwinSlash,now);
float windup=capri.telegraphSeconds;
float attackTime=now+windup+.002f;
Call(capri,"TickWindup",Vector3.back,1f/30,attackTime);
Check(capri.CurrentState==Mavis.CappuccinoAI.State.Attack,"Capri leaves its windup before strike verification");
Vector3 start=capri.transform.position;
for(int frame=1;frame<=51;frame++)Call(capri,"TickAttack",1f/30,attackTime+frame/30f);
Check(capri.CurrentState==Mavis.CappuccinoAI.State.Recover && !capri.DamageWindowActive,"Capri completes the two-cut sequence and stops damage during recovery");
Check(Mathf.Abs(100-player.currentHealth-capri.damage*.75f*2)<.01f,"Capri twin cut applies one hit per cut");
Check(Vector3.Distance(start,capri.transform.position)>.1f && Vector3.Distance(start,capri.transform.position)<2,"Capri advances with a bounded, collision-aware slash step");
Call(capri,"BeginWindup",Mavis.CappuccinoAI.AttackKind.TwinSlash,now);
Call(capri,"TickWindup",Vector3.back,1f/30,attackTime);
Call(capri,"TickAttack",1f/30,attackTime+.3f);
var capriAnimator=capri.GetComponent<Mavis.CappuccinoEnemy>().animator;capriAnimator.Update(0);capriAnimator.enabled=false;

var nail=UnityEngine.Object.FindFirstObjectByType<Mavis.NailongAI>();Set(nail,"target",player.transform);
var patternType=nail.GetType().GetNestedType("AttackPattern",System.Reflection.BindingFlags.NonPublic);
foreach(var patternName in new[]{"ScoldingSpit","ClawFlurry","GroundSlam"})
{
    var pattern=System.Enum.Parse(patternType,patternName);
    Call(nail,"BeginAttack",pattern);Call(nail,"FinishAttack");
    float recovery=(float)Read(nail,"nextActionTime")-Time.time;
    Check(recovery>=.44f && nail.CurrentState==Mavis.NailongAI.State.Recover,"Nailong "+pattern+" leaves a visible recovery ("+recovery.ToString("F2")+" s)");
}
nail.transform.position=new Vector3(-12,503,12);nail.transform.rotation=Quaternion.LookRotation((player.transform.position-nail.transform.position).normalized);
var motion=nail.GetComponent<Mavis.NailongAttackMotion>();Call(nail,"BeginAttack",System.Enum.Parse(patternType,"ScoldingSpit"));
Set(motion,"startedAt",Time.time-nail.spitWindup);
var nailAnimator=nail.GetComponentInChildren<Animator>();nailAnimator.Update(0);Call(motion,"LateUpdate");motion.enabled=false;nailAnimator.enabled=false;
player.currentHealth=100;
System.IO.File.WriteAllLines("ProjectRepairBackups/CombatPolish-20261007/boss-and-blade-verification.txt",notes);
return notes;

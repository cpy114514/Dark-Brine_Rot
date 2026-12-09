if(!Application.isPlaying)throw new System.Exception("Play Mode required");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
object Read(object obj,string name)=>obj.GetType().GetField(name,flags).GetValue(obj);
void Set(object obj,string name,object value)=>obj.GetType().GetField(name,flags).SetValue(obj,value);
object Call(object obj,string name,params object[] args)=>obj.GetType().GetMethod(name,flags).Invoke(obj,args);
var notes=new System.Collections.Generic.List<string>();
void Check(bool ok,string label){notes.Add((ok?"PASS ":"FAIL ")+label);if(!ok)throw new System.Exception(label);}
foreach(var menu in UnityEngine.Object.FindObjectsByType<PauseSettingsMenu>(FindObjectsSortMode.None)){if(PauseSettingsMenu.IsOpen)menu.Resume();menu.enabled=false;}
foreach(var script in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
    if(script.GetType().Name=="FirstIslandArrival"){script.StopAllCoroutines();script.enabled=false;}
Time.timeScale=0;Cursor.lockState=CursorLockMode.Locked;
var player=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerHealth>();
var move=player.GetComponent<ThirdPersonPlayerController>();var attack=player.GetComponent<Mavis.SahurAttack>();
var animator=attack.animator;var weapons=player.GetComponent<Mavis.SahurWeaponLoadout>();
var capri=UnityEngine.Object.FindFirstObjectByType<Mavis.CappuccinoAI>();
var nail=UnityEngine.Object.FindFirstObjectByType<Mavis.NailongAI>();
var croc=UnityEngine.Object.FindFirstObjectByType<Mavis.BombardinoBoss>();
capri.enabled=nail.enabled=croc.enabled=false;
move.ExternalControlLock=false;move.ExternalMovementLock=true;
move.enabled=true;attack.enabled=true;animator.enabled=true;weapons.enabled=true;
player.GetComponent<CharacterController>().enabled=true;
Check(!weapons.HasTwinBlades,"New game starts without Capri's weapons");
Check(nail.GetComponent<Mavis.NailongHealth>().maxHealth==300 && nail.GetComponent<Mavis.NailongAttack>().damage==20,"Nailong keeps 300 HP and 20 base damage");
Check(nail.transform.localScale==Vector3.one*5 && croc.transform.localScale==Vector3.one*3,"User's enlarged boss scales are preserved");
var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Combat polish review floor";
floor.transform.position=new Vector3(0,499.5f,0);floor.transform.localScale=new Vector3(300,1,300);
move.RestoreSavedPose(new Vector3(0,503.5f,0),Quaternion.identity);move.ExternalMovementLock=true;
var body=player.GetComponent<CharacterController>();Physics.SyncTransforms();
player.transform.position+=Vector3.up*(500.04f-body.bounds.min.y);Physics.SyncTransforms();
var camera=Camera.main;camera.transform.position=new Vector3(7,505,-12);camera.transform.LookAt(new Vector3(0,502,0));
foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
    if(canvas.name.Contains("Arrival")||canvas.sortingOrder>200)canvas.gameObject.SetActive(false);

// Exercise the real attack queries against an enemy with several colliders.
var dummy=GameObject.CreatePrimitive(PrimitiveType.Cube);dummy.name="Combat verification target";dummy.tag="Enemy";
dummy.transform.position=body.bounds.center+Vector3.forward*2.5f;dummy.transform.localScale=Vector3.one;
var hp=dummy.AddComponent<Mavis.Health>();hp.maxHealth=hp.currentHealth=1000;
dummy.AddComponent<SphereCollider>().radius=.65f;
for(int step=0;step<3;step++)
{
    Call(attack,"StartComboStage",step);
    string state=step==0?"Combo 1":step==1?"Combo 2":"Combo 3";
    var window=step==0?attack.comboOneHitWindow:step==1?attack.comboTwoHitWindow:attack.comboThreeHitWindow;
    animator.Play("Base Layer."+state,0,(window.x+window.y)*.5f);animator.Update(0);
    float before=hp.currentHealth;Call(attack,"UpdateHitbox");Call(attack,"UpdateHitbox");
    float expected=attack.damage*(step==0?1:step==1?attack.comboTwoDamageMultiplier:attack.comboThreeDamageMultiplier);
    Check(Mathf.Abs(before-hp.currentHealth-expected)<.01f,"Stick combo stage "+(step+1)+" deals one hit despite multiple enemy colliders");
}
Call(attack,"StartComboStage",2);
animator.Play("Base Layer.Combo 3",0,.27f);animator.Update(0);Call(attack,"UpdateHitbox");
float skippedBefore=hp.currentHealth;
animator.Play("Base Layer.Combo 3",0,.63f);animator.Update(0);Call(attack,"UpdateHitbox");
Check(hp.currentHealth<skippedBefore && !attack.stickHitbox.enabled,"Crossing the entire finisher window still hits once and closes the trigger");
Call(attack,"CancelForMovement");
float cancelledBefore=hp.currentHealth;Call(attack,"UpdateHitbox");
Check(!attack.IsCombatMotionActive && hp.currentHealth==cancelledBefore,"Cancelled attack immediately stops damage");
dummy.SetActive(false);

// Fire uses feet height; Sahur's imported pivot sits above the ground.
Set(player,"protectedUntil",0f);player.currentHealth=100;
var fireObject=new GameObject("Verification fire");fireObject.transform.position=new Vector3(player.transform.position.x,500.1f,player.transform.position.z);
var fire=fireObject.AddComponent<Mavis.BombardinoOrdnance>();fire.Launch(croc,Mavis.BombardinoOrdnance.Kind.Fire,Vector3.down,player.transform,fireObject.transform.position,8,9);
Call(fire,"Blast",8f,false);
Check(player.currentHealth==92,"Ground fire damages Sahur when feet touch fire despite elevated model pivot");
player.transform.position+=Vector3.up*4;Physics.SyncTransforms();Call(fire,"Blast",8f,false);
Check(player.currentHealth==92,"Ground fire cannot hit Sahur four metres above the surface");
player.transform.position-=Vector3.up*4;Physics.SyncTransforms();fireObject.SetActive(false);

var payloadA=new GameObject("Material verification A").AddComponent<Mavis.BombardinoOrdnance>();
var payloadB=new GameObject("Material verification B").AddComponent<Mavis.BombardinoOrdnance>();
payloadA.Launch(croc,Mavis.BombardinoOrdnance.Kind.Missile,Vector3.forward,null,Vector3.zero,1,1);
payloadB.Launch(croc,Mavis.BombardinoOrdnance.Kind.Missile,Vector3.forward,null,Vector3.zero,1,1);
Check(payloadA.GetComponentInChildren<MeshRenderer>().sharedMaterial==payloadB.GetComponentInChildren<MeshRenderer>().sharedMaterial,"Missiles reuse the same textured material");
payloadA.gameObject.SetActive(false);payloadB.gameObject.SetActive(false);
for(int round=0;round<12;round++)
{
    foreach(var p in UnityEngine.Object.FindObjectsByType<Mavis.BossImpactEmitter>(FindObjectsSortMode.None))Set(p,"remaining",0f);
    Mavis.BossCombatVfx.Burst(new Vector3(0,502,0),Vector3.up,Color.gray,8,2);
    Mavis.BossCombatVfx.Burst(new Vector3(0,502,0),Vector3.up,Color.white,8,2,true);
}
Check(Mavis.BossCombatVfx.ImpactEmitterCount==4,"Repeated dust/fire impacts reuse four prewarmed particle emitters");

croc.target=player.transform;Set(croc,"targetHealth",player);Set(croc,"home",new Vector3(0,500,0));Set(croc,"heading",Vector3.forward);
Set(croc,"<FightActive>k__BackingField",true);croc.transform.position=new Vector3(0,540,-35);
Call(croc,"SetState",Mavis.BombardinoBoss.State.Exposed);
Vector3 anchor=(Vector3)Read(croc,"exposureLanding");int ticks=0;
while(croc.CurrentState==Mavis.BombardinoBoss.State.Exposed && ticks++<360)
{
    player.transform.position=new Vector3(Mathf.Sin(ticks*.08f)*10,player.transform.position.y,Mathf.Cos(ticks*.08f)*10);
    Physics.SyncTransforms();croc.Tick(1f/30);
    Check((Vector3)Read(croc,"exposureLanding")==anchor,"Landing stays committed while player moves — tick "+ticks);
}
notes.RemoveAll(n=>n.Contains("— tick"));
Check(ticks<360 && croc.CurrentState==Mavis.BombardinoBoss.State.Telegraph,"Crocodile completes its counterattack opening even if the player keeps moving ("+(ticks/30f).ToString("F2")+" s incl. descent)");
Call(croc,"ClearHazards");
move.RestoreSavedPose(new Vector3(0,503.5f,0),Quaternion.identity);move.ExternalMovementLock=true;Physics.SyncTransforms();
player.transform.position+=Vector3.up*(500.04f-body.bounds.min.y);Physics.SyncTransforms();
animator.Play("Locomotion",0,0);animator.Update(0);player.currentHealth=100;
System.IO.File.WriteAllLines("ProjectRepairBackups/CombatPolish-20261007/verification.txt",notes);
return notes;

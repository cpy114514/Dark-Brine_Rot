var notes=new System.Collections.Generic.List<string>();
if(!Application.isPlaying)throw new System.Exception("Play Mode required");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var scene=UnityEngine.SceneManagement.SceneManager.CreateScene("Boss polish isolated checks");
var old=UnityEngine.SceneManagement.SceneManager.GetActiveScene();UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
GameObject floor=null,nail=null,croc=null,player=null;
try
{
    floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Verification floor";floor.transform.position=new Vector3(0,499.5f,0);floor.transform.localScale=new Vector3(180,1,180);
    player=new GameObject("Verification victim");player.tag="Player";player.transform.position=new Vector3(0,500,2.5f);
    var body=player.AddComponent<CharacterController>();body.height=2;body.center=Vector3.up;body.radius=.3f;
    var hp=player.AddComponent<Mavis.PlayerHealth>();hp.maxHealth=hp.currentHealth=1000;
    nail=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Bosses/Nailong/Nailong.prefab"),new Vector3(0,500,0),Quaternion.identity);
    var ai=nail.GetComponent<Mavis.NailongAI>();ai.enabled=false;
    var attack=nail.GetComponent<Mavis.NailongAttack>();var effects=nail.GetComponent<Mavis.NailongCombatEffects>();
    typeof(Mavis.NailongAI).GetField("target",flags).SetValue(ai,player.transform);
    var pattern=typeof(Mavis.NailongAI).GetNestedType("AttackPattern",System.Reflection.BindingFlags.NonPublic);
    void Begin(string move)=>typeof(Mavis.NailongAI).GetMethod("BeginAttack",flags).Invoke(ai,new[]{System.Enum.Parse(pattern,move)});
    void Tick(float elapsed){typeof(Mavis.NailongAI).GetField("attackStartedAt",flags).SetValue(ai,Time.time-elapsed);typeof(Mavis.NailongAI).GetMethod("TickAttack",flags).Invoke(ai,null);}
    void Require(bool pass,string message){if(!pass)throw new System.Exception(message);notes.Add("PASS "+message);}
    Physics.SyncTransforms();Begin("ClawFlurry");Tick(ai.flurryWindup-.02f);Require(hp.currentHealth==1000,"Flurry does no damage before cue");
    for(int i=0;i<ai.flurryCount;i++){Tick(ai.flurryWindup+i*ai.flurryInterval+.01f);Tick(ai.flurryWindup+i*ai.flurryInterval+.02f);}
    Require(Mathf.Abs(1000-hp.currentHealth-attack.damage*ai.flurryDamageMultiplier*ai.flurryCount)<.01f,"Each claw hits once: "+(1000-hp.currentHealth));
    Tick(8);hp.currentHealth=1000;player.transform.position=new Vector3(0,500,8);Physics.SyncTransforms();
    var saliva=effects.Spit(player.transform,ai.spitSpeed,attack.damage*ai.spitDamageMultiplier);
    for(int i=0;i<80&&!saliva.HasImpacted;i++)saliva.Simulate(.02f);
    Require(saliva.HasImpacted&&hp.currentHealth<1000,"Ballistic spit reaches moving-scale hurtbox and damages");
    hp.currentHealth=1000;player.transform.position=new Vector3(0,500,3);Physics.SyncTransforms();
    Begin("GroundSlam");Tick(ai.slamWindup-.02f);Require(hp.currentHealth==1000,"Slam respects windup");Tick(ai.slamWindup+.01f);
    var waves=UnityEngine.Object.FindObjectsByType<Mavis.NailongGroundSlam>(FindObjectsSortMode.None);var wave=waves.First(w=>w.gameObject.scene==scene);
    for(int i=0;i<7;i++)wave.Tick(.1f);
    Require(Mathf.Abs(1000-hp.currentHealth-attack.damage*ai.slamDamageMultiplier)<.01f,"Slam wave hits each victim once");
    hp.currentHealth=1000;player.transform.position=new Vector3(0,501.2f,3);Physics.SyncTransforms();
    var jumpWave=new GameObject("Jump check").AddComponent<Mavis.NailongGroundSlam>();jumpWave.transform.position=nail.transform.position;jumpWave.Initialize(attack,6,1.65f);
    for(int i=0;i<7;i++)jumpWave.Tick(.1f);Require(hp.currentHealth==1000,"Jump clears ground wave");
    nail.SetActive(false);player.transform.position=new Vector3(0,500,12);Physics.SyncTransforms();
    croc=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Bosses/BombardinoCrocodilo/BombardinoCrocodilo.prefab"),new Vector3(0,524,0),Quaternion.identity);
    var aircraft=croc.GetComponent<Mavis.BombardinoBoss>();aircraft.Initialize();
    var bombObject=new GameObject("Bomb check");bombObject.transform.position=new Vector3(0,524,0);
    var bomb=bombObject.AddComponent<Mavis.BombardinoOrdnance>();bomb.Launch(aircraft,Mavis.BombardinoOrdnance.Kind.Bomb,Vector3.down,player.transform,player.transform.position,28,4.3f);
    for(int i=0;i<100&&bomb;i++)bomb.Tick(.04f);
    Require(hp.currentHealth<1000,"Gravity bomb lands near aim from actual release position");
    hp.currentHealth=1000;
    var missileObject=new GameObject("Missile check");missileObject.transform.position=new Vector3(0,506,-8);
    var missile=missileObject.AddComponent<Mavis.BombardinoOrdnance>();var aim=body.bounds.center;
    missile.Launch(aircraft,Mavis.BombardinoOrdnance.Kind.Missile,aim-missileObject.transform.position,player.transform,aim,23,3.5f);
    for(int i=0;i<80&&missile;i++)missile.Tick(.025f);
    Require(hp.currentHealth<1000,"Accelerating missile hits unobstructed victim");
    hp.currentHealth=1000;
    var fireObject=new GameObject("Fire check");fireObject.transform.position=player.transform.position+Vector3.up*.1f;
    var fire=fireObject.AddComponent<Mavis.BombardinoOrdnance>();fire.Launch(aircraft,Mavis.BombardinoOrdnance.Kind.Fire,Vector3.down,player.transform,player.transform.position,8,2.8f);
    fire.Tick(.1f);Require(hp.currentHealth==992,"Ground flames do damage at contact");fire.Tick(.1f);Require(hp.currentHealth==992,"Fire damage uses cooldown");
    hp.currentHealth=1000;player.transform.position+=Vector3.up*4;Physics.SyncTransforms();fire.Tick(.8f);for(int i=0;i<8;i++)fire.Tick(.1f);Require(hp.currentHealth==1000,"Ground flames cannot hit a victim far above them");
    for(int i=0;i<60;i++)if(fire)fire.Tick(.1f);
    Require(fire.GetComponentsInChildren<ParticleSystem>().Length==0,"Fire emission detaches on expiry");
    notes.Add("Missile mesh vertices="+Mavis.BombardinoPayloadMesh.Get(true).vertexCount);
}
finally
{
    UnityEngine.SceneManagement.SceneManager.SetActiveScene(old);
    UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
}
System.IO.File.WriteAllLines("ProjectRepairBackups/BossCombatPolish-20261006/verification.txt",notes);
return notes;

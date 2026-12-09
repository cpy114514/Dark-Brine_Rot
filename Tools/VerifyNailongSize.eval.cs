if(!Application.isPlaying)throw new System.Exception("Play Mode required");
float oldTimeScale=Time.timeScale;Time.timeScale=0;
var notes=new System.Collections.Generic.List<string>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var live=UnityEngine.Object.FindFirstObjectByType<Mavis.NailongAI>();
var scene=UnityEngine.SceneManagement.SceneManager.CreateScene("Nailong size isolated checks");
var old=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
void Check(bool pass,string message){if(!pass)throw new System.Exception(message);notes.Add("PASS "+message);}
try
{
    Check(live.transform.localScale==Vector3.one*7,"Authored 7x size retained");
    int solids=live.GetComponentsInChildren<Collider>().Count(c=>c.enabled&&!c.isTrigger&&c.name.StartsWith("BodyHitbox_"));
    Check(solids==16,"All 16 authored solid body hitboxes retained");
    var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(0,499.5f,0);floor.transform.localScale=new Vector3(180,1,180);
    var player=new GameObject("Verification victim");player.tag="Player";
    var body=player.AddComponent<CharacterController>();body.height=2;body.center=Vector3.up;body.radius=.3f;
    var hp=player.AddComponent<Mavis.PlayerHealth>();hp.maxHealth=hp.currentHealth=1000;
    var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Bosses/Nailong/Nailong.prefab");
    foreach(float size in new[]{1f,7f})
    {
        var nail=UnityEngine.Object.Instantiate(size==7?live.gameObject:prefab,new Vector3(0,502,0),Quaternion.identity);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(nail,scene);
        nail.transform.localScale=Vector3.one*size;
        var ai=nail.GetComponent<Mavis.NailongAI>();ai.enabled=false;
        var motor=nail.GetComponent<Mavis.NailongGroundMotor>();if(!motor)motor=nail.AddComponent<Mavis.NailongGroundMotor>();
        player.transform.position=new Vector3(40,500,0);Physics.SyncTransforms();motor.Initialize();Physics.SyncTransforms();
        var attack=nail.GetComponent<Mavis.NailongAttack>();var effects=nail.GetComponent<Mavis.NailongCombatEffects>();
        typeof(Mavis.NailongAI).GetField("target",flags).SetValue(ai,player.transform);
        var pattern=typeof(Mavis.NailongAI).GetNestedType("AttackPattern",System.Reflection.BindingFlags.NonPublic);
        void Begin(string move)=>typeof(Mavis.NailongAI).GetMethod("BeginAttack",flags).Invoke(ai,new[]{System.Enum.Parse(pattern,move)});
        void Tick(float elapsed){typeof(Mavis.NailongAI).GetField("attackStartedAt",flags).SetValue(ai,Time.time-elapsed);typeof(Mavis.NailongAI).GetMethod("TickAttack",flags).Invoke(ai,null);}
        Check(Mathf.Abs(ai.EffectiveAttackReach-ai.attackReach*Mathf.Sqrt(size))<.001f,size+"x range adapts without changing authored fields");
        Vector3 before=nail.transform.position;
        for(int i=0;i<20;i++){motor.Move(Vector3.right*.1f);Physics.SyncTransforms();}
        Check(nail.transform.position.x-before.x>1.5f,size+"x collision motor can move without self-blocking");
        Check(Mathf.Abs(Mavis.NailongSize.Feet(nail.transform).y-500)<.15f,size+"x feet stay on the ground");
        nail.transform.position=new Vector3(0,nail.transform.position.y,0);nail.transform.rotation=Quaternion.identity;
        player.transform.position=new Vector3(0,500,ai.EffectiveAttackRange*.9f);hp.currentHealth=1000;Physics.SyncTransforms();
        Check(attack.HasLineOfSight(player.transform),size+"x mouth-to-player line of sight is unobstructed");
        Begin("ClawFlurry");Tick(ai.flurryWindup-.02f);Check(hp.currentHealth==1000,size+"x claws respect windup");
        for(int i=0;i<ai.flurryCount;i++){Tick(ai.flurryWindup+i*ai.flurryInterval+.01f);Tick(ai.flurryWindup+i*ai.flurryInterval+.02f);}
        Check(Mathf.Abs(1000-hp.currentHealth-attack.damage*ai.flurryDamageMultiplier*ai.flurryCount)<.01f,size+"x all four claws damage once per cue");
        Tick(8);hp.currentHealth=1000;player.transform.position=new Vector3(0,500,ai.EffectiveSpitRange*.7f);Physics.SyncTransforms();
        var saliva=effects.Spit(player.transform,ai.EffectiveSpitSpeed,attack.damage*ai.spitDamageMultiplier);
        Check(Mathf.Abs(saliva.transform.localScale.x-.18f*Mathf.Sqrt(size))<.001f,size+"x saliva visual size matches collision radius");
        for(int i=0;i<100&&!saliva.HasImpacted;i++)saliva.Simulate(.02f);
        Check(saliva.HasImpacted&&Mathf.Abs(1000-hp.currentHealth-attack.damage*ai.spitDamageMultiplier)<.01f,size+"x ballistic spit hits once at scaled range");
        hp.currentHealth=1000;player.transform.position=new Vector3(0,500,ai.EffectiveSlamRadius*.75f);Physics.SyncTransforms();
        effects.GroundSlam(attack,ai.EffectiveSlamRadius,ai.slamDamageMultiplier);
        var wave=UnityEngine.Object.FindObjectsByType<Mavis.NailongGroundSlam>(FindObjectsSortMode.None).Single(w=>w.gameObject.scene==scene);
        Check(Mathf.Abs(wave.transform.position.y-500)<.1f,size+"x slam starts on the floor rather than at root height");
        for(int i=0;i<7;i++)wave.Tick(.1f);
        Check(Mathf.Abs(1000-hp.currentHealth-attack.damage*ai.slamDamageMultiplier)<.01f,size+"x expanding slam hits once");
        UnityEngine.Object.DestroyImmediate(wave.gameObject);
        hp.currentHealth=1000;player.transform.position+=Vector3.up*1.2f;Physics.SyncTransforms();
        effects.GroundSlam(attack,ai.EffectiveSlamRadius,ai.slamDamageMultiplier);
        wave=UnityEngine.Object.FindObjectsByType<Mavis.NailongGroundSlam>(FindObjectsSortMode.None).Single(w=>w.gameObject.scene==scene);
        for(int i=0;i<7;i++)wave.Tick(.1f);
        Check(hp.currentHealth==1000,size+"x jumping still clears the ground wave");
        UnityEngine.Object.DestroyImmediate(wave.gameObject);
        nail.transform.localScale=Vector3.one*10;
        Check(Mathf.Abs(ai.EffectiveAttackReach-ai.attackReach*Mathf.Sqrt(10))<.001f,"Runtime resize recalculates range without cumulative scaling");
        UnityEngine.Object.DestroyImmediate(nail);
    }
    notes.Add("Live ranges: melee "+live.EffectiveAttackReach.ToString("F2")+", spit "+live.EffectiveSpitRange.ToString("F2")+", slam "+live.EffectiveSlamRadius.ToString("F2"));
}
finally
{
    Time.timeScale=oldTimeScale;
    UnityEngine.SceneManagement.SceneManager.SetActiveScene(old);
    UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
}
System.IO.File.WriteAllLines("ProjectRepairBackups/NailongSize-20261006/verification.txt",notes);
return notes;

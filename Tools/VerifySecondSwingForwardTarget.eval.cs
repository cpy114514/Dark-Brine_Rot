var actor=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Game/Prefabs/Characters/Sahur/SahurPlayer.prefab"),new UnityEngine.Vector3(2000,500,2000),UnityEngine.Quaternion.identity);
var target=new UnityEngine.GameObject("Fixed forward second-swing target");
try
{
    foreach(var b in actor.GetComponentsInChildren<UnityEngine.MonoBehaviour>())b.enabled=false;
    var attack=actor.GetComponent<Mavis.SahurAttack>();attack.enemyTag="";attack.hitMask=~0;
    var hp=target.AddComponent<Mavis.Health>();var body=target.AddComponent<UnityEngine.BoxCollider>();body.size=new UnityEngine.Vector3(1.2f,6f,1.2f);
    var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
    void Set(string name,object value)=>typeof(Mavis.SahurAttack).GetField(name,flags).SetValue(attack,value);
    var hits=(System.Collections.Generic.HashSet<Mavis.IDamageable>)typeof(Mavis.SahurAttack).GetField("hitThisSwing",flags).GetValue(attack);
    int hash=UnityEngine.Animator.StringToHash("Base Layer.Combo 2");
    Set("attacking",true);Set("comboStep",1);Set("activeAttackHash",hash);Set("swingDamage",attack.damage*attack.comboTwoDamageMultiplier);
    float Run(UnityEngine.Vector3 offset,UnityEngine.Vector2 window)
    {
        hp.currentHealth=100;hits.Clear();Set("hasWeaponSample",false);Set("observedAttackPhase",-1f);
        attack.comboTwoHitWindow=window;target.transform.position=actor.transform.position+offset;
        for(int i=0;i<=95;i++)
        {
            attack.animator.Play(hash,0,i/100f);attack.animator.Update(0);UnityEngine.Physics.SyncTransforms();
            typeof(Mavis.SahurAttack).GetMethod("UpdateHitbox",flags).Invoke(attack,null);
        }
        return 100-hp.currentHealth;
    }
    var native=attack.comboTwoHitWindow;
    float before=Run(UnityEngine.Vector3.forward*3,new UnityEngine.Vector2(.34f,.75f));
    float after=Run(UnityEngine.Vector3.forward*3,native);
    if(before!=0 || UnityEngine.Mathf.Abs(after-30)>.01f)throw new System.Exception("Forward regression: before="+before+", after="+after);
    var rows=new System.Collections.Generic.List<string>{"Fixed forward target at 3m: old window 0 damage; corrected window 30 damage"};
    foreach(float distance in new[]{1.5f,2.5f,3.5f})
    {
        float damage=Run(UnityEngine.Vector3.forward*distance,native);
        if(UnityEngine.Mathf.Abs(damage-30)>.01f)throw new System.Exception("Forward miss/double hit at "+distance+"m: "+damage);
        rows.Add(distance+"m forward: one 30-damage hit");
    }
    if(Run(UnityEngine.Vector3.forward*7,native)!=0 || Run(UnityEngine.Vector3.back*3,native)!=0)throw new System.Exception("Distant/backwards false positive");
    rows.Add("Distant and behind targets: no damage");return rows;
}
finally{UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(actor);}

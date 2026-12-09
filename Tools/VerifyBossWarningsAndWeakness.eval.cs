if(!UnityEditor.EditorApplication.isPlaying)throw new System.Exception("Play mode required");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var holder=new UnityEngine.GameObject("Temporary boss warning regression");holder.transform.position=new UnityEngine.Vector3(2000,500,2000);
var created=new System.Collections.Generic.List<UnityEngine.GameObject>();
var report=new System.Collections.Generic.List<string>();
void Check(bool ok,string message){if(!ok)throw new System.Exception(message);}
try
{
    var player=new UnityEngine.GameObject("Temporary glasses wearer");player.transform.SetParent(holder.transform,false);
    player.AddComponent<Mavis.PlayerHealth>();var inventory=player.AddComponent<Mavis.EquipmentInventory>();var glasses=player.AddComponent<Mavis.WeaknessGlasses>();
    Check(!glasses.Equip(),"Unowned glasses equipped");
    var item=UnityEngine.Resources.Load<Mavis.EquipmentItem>(Mavis.WeaknessGlasses.ItemPath);
    Check(item && item.worldModel,"Glasses item/model missing");inventory.Collect(item);Check(glasses.Equip(),"Equip failed");
    Check(glasses.Activate(),"Activation failed");Check(glasses.ActiveRemaining>29.9f && glasses.CooldownRemaining>899.9f,"Wrong timers");Check(!glasses.Activate(),"Cooldown bypass");
    glasses.Restore(true,true,0,800);Check(!glasses.IsActive && !glasses.Activate(),"Expired vision or restored cooldown broken");
    glasses.Restore(true,true,0,0);Check(glasses.Activate(),"Cooldown completion failed");report.Add("Glasses: ownership/equip, 30s duration, 900s cooldown, expiry and restore passed");
    string[] paths={"Assets/Game/Prefabs/Bosses/Nailong/Nailong.prefab","Assets/Game/Prefabs/Bosses/CappuccinoAssassino/CappuccinoAssassino.prefab","Assets/Game/Prefabs/Bosses/BombardinoCrocodilo/BombardinoCrocodilo.prefab"};
    foreach(var path in paths)
    {
        var go=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path),holder.transform.position+UnityEngine.Vector3.right*(30+created.Count*40),UnityEngine.Quaternion.identity);created.Add(go);
        foreach(var behaviour in go.GetComponentsInChildren<UnityEngine.MonoBehaviour>())behaviour.enabled=false;
        go.GetComponent<Mavis.BossWeaknessSetup>().Initialize();UnityEngine.Physics.SyncTransforms();
        var weak=go.GetComponentsInChildren<Mavis.BossWeakPoint>();Check(weak.Length>0,"Missing weak points "+path);
        var nailong=go.GetComponent<Mavis.NailongHealth>();var health=go.GetComponent<Mavis.Health>();
        Mavis.IDamageable target=nailong!=null?(Mavis.IDamageable)nailong:health;
        float Before()=>nailong!=null?nailong.currentHealth:health.currentHealth;
        float before=Before();Mavis.CombatHitFeedback.Apply(player,target,10,weak[0].Volume.bounds.center,Mavis.CombatHitKind.ComboOne);Check(UnityEngine.Mathf.Abs(before-Before()-15)<.01f,"Weak damage multiplier failed "+path);
        before=Before();Mavis.CombatHitFeedback.Apply(player,target,10,go.transform.position+UnityEngine.Vector3.up*100,Mavis.CombatHitKind.ComboOne);Check(UnityEngine.Mathf.Abs(before-Before()-10)<.01f,"Ordinary hit multiplied "+path);
        report.Add(go.name+": physical weak point and 1.5x/1x damage passed");
        if(nailong)
        {
            var ai=go.GetComponent<Mavis.NailongAI>();typeof(Mavis.NailongAI).GetField("target",flags).SetValue(ai,player.transform);
            var pattern=typeof(Mavis.NailongAI).GetNestedType("AttackPattern",System.Reflection.BindingFlags.NonPublic);
            foreach(string name in new[]{"GroundSlam","ClawFlurry","Roar","ScoldingSpit","Slap","CryingBurst","ShamelessCharge","UnreasonableTantrum"})
            {
                typeof(Mavis.NailongAI).GetField("state",flags).SetValue(ai,Mavis.NailongAI.State.Idle);
                typeof(Mavis.NailongAI).GetMethod("BeginAttack",flags).Invoke(ai,new[]{System.Enum.Parse(pattern,name)});
                Check(go.GetComponent<Mavis.BossAttackWarning>().GetComponentInChildren<UnityEngine.LineRenderer>().enabled,"Missing Nailong warning "+name);
            }
            report.Add("Nailong: all eight attack warnings passed");
            var loot=go.GetComponent<Mavis.NailongLoot>();Check(loot.drops.Contains(item),"Glasses missing from death drops");
            var existing=new System.Collections.Generic.HashSet<Mavis.EquipmentPickup>(UnityEngine.Object.FindObjectsByType<Mavis.EquipmentPickup>(UnityEngine.FindObjectsSortMode.None));
            nailong.currentHealth=0;loot.Drop();
            var dropped=UnityEngine.Object.FindObjectsByType<Mavis.EquipmentPickup>(UnityEngine.FindObjectsSortMode.None).Where(p=>!existing.Contains(p)).ToArray();
            try{Check(dropped.Count(p=>p.Item==item)==1 && loot.Drop()==0,"Death drop missing or duplicated");report.Add("Nailong death: exactly one glasses drop, no duplicate drops");}
            finally{foreach(var pickup in dropped)UnityEngine.Object.DestroyImmediate(pickup.gameObject);}
        }
        var capri=go.GetComponent<Mavis.CappuccinoAI>();
        if(capri)
        {
            foreach(var kind in new[]{Mavis.CappuccinoAI.AttackKind.TwinSlash,Mavis.CappuccinoAI.AttackKind.DashThrust,Mavis.CappuccinoAI.AttackKind.Whirlwind})
            {
                typeof(Mavis.CappuccinoAI).GetMethod("BeginWindup",flags).Invoke(capri,new object[]{kind,UnityEngine.Time.time});
                typeof(Mavis.CappuccinoAI).GetMethod("TickWindup",flags).Invoke(capri,new object[]{UnityEngine.Vector3.forward,.016f,UnityEngine.Time.time});
                Check(go.GetComponent<Mavis.BossAttackWarning>().GetComponentInChildren<UnityEngine.LineRenderer>().enabled,"Missing Capri warning");
            }
            report.Add("Capri: slash, dash and whirlwind warnings passed");
        }
        var croc=go.GetComponent<Mavis.BombardinoBoss>();
        if(croc)
        {
            croc.target=player.transform;
            foreach(var kind in new[]{Mavis.BombardinoBoss.AttackKind.HighBombing,Mavis.BombardinoBoss.AttackKind.Missiles,Mavis.BombardinoBoss.AttackKind.SpeedRun,Mavis.BombardinoBoss.AttackKind.FlameRun})
            {
                typeof(Mavis.BombardinoBoss).GetMethod("StartAttack",flags).Invoke(croc,new object[]{kind});
                Check(go.GetComponentsInChildren<UnityEngine.LineRenderer>().Any(l=>l.enabled),"Missing Croc warning");
            }
            report.Add("Bombardino: bombing, missile, rush and flame warnings passed");
        }
    }
    var actor=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Game/Prefabs/Characters/Sahur/SahurPlayer.prefab"),holder.transform.position,UnityEngine.Quaternion.identity);created.Add(actor);
    foreach(var b in actor.GetComponentsInChildren<UnityEngine.MonoBehaviour>())b.enabled=false;
    var melee=actor.GetComponent<Mavis.SahurAttack>();melee.enemyTag="";melee.hitMask=~0;melee.stickHitbox.enabled=true;
    void SetAttack(string name,object value)=>typeof(Mavis.SahurAttack).GetField(name,flags).SetValue(melee,value);
    SetAttack("attacking",true);SetAttack("comboStep",0);SetAttack("swingDamage",10f);
    var volume=new object[]{UnityEngine.Vector3.zero,UnityEngine.Vector3.zero,0f};
    typeof(Mavis.SahurAttack).GetMethod("GetWeaponVolume",flags).Invoke(melee,volume);
    var dummy=new UnityEngine.GameObject("Temporary weak contact target");dummy.transform.SetParent(holder.transform,true);dummy.transform.position=((UnityEngine.Vector3)volume[0]+(UnityEngine.Vector3)volume[1])*.5f;
    var hp=dummy.AddComponent<Mavis.Health>();dummy.AddComponent<UnityEngine.SphereCollider>().radius=.5f;
    Mavis.BossWeakPoint.Create(dummy.transform,UnityEngine.Vector3.zero,.3f);UnityEngine.Physics.SyncTransforms();
    typeof(Mavis.SahurAttack).GetMethod("ScanWeaponSegment",flags).Invoke(melee,volume);
    typeof(Mavis.SahurAttack).GetMethod("ScanWeaponSegment",flags).Invoke(melee,volume);
    Check(hp.currentHealth==85,"Actual melee weak point priority/dedup failed");report.Add("Real melee overlap: weak point wins over body, one 1.5x hit per swing");
    return report;
}
catch(System.Exception error){return new{report,error=error.ToString()};}
finally
{
    foreach(var go in created)if(go)UnityEngine.Object.DestroyImmediate(go);
    UnityEngine.Object.DestroyImmediate(holder);
}

var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Game/Prefabs/Characters/Sahur/SahurPlayer.prefab");
var actor = UnityEngine.Object.Instantiate(prefab, new UnityEngine.Vector3(2000, 500, 2000), UnityEngine.Quaternion.identity);
var target = new UnityEngine.GameObject("Temporary combo hit target");
try
{
    foreach (var behaviour in actor.GetComponentsInChildren<UnityEngine.MonoBehaviour>()) behaviour.enabled = false;
    var attack = actor.GetComponent<Mavis.SahurAttack>();
    var animator = attack.animator;
    animator.applyRootMotion = false;
    var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    void Set(string name, object value) => typeof(Mavis.SahurAttack).GetField(name, flags).SetValue(attack, value);
    void Scan() => typeof(Mavis.SahurAttack).GetMethod("UpdateHitbox", flags).Invoke(attack, null);
    var hits = (System.Collections.Generic.HashSet<Mavis.IDamageable>)typeof(Mavis.SahurAttack).GetField("hitThisSwing", flags).GetValue(attack);
    var health = target.AddComponent<Mavis.Health>();
    var collider = target.AddComponent<UnityEngine.SphereCollider>();
    collider.radius = .12f;
    attack.enemyTag = "";
    attack.hitMask = ~0;
    Set("attacking", true);
    Set("swingDamage", 10f);
    var report = new System.Collections.Generic.List<string>();
    float[] phases = { .76f, .2f, .35f };
    for (int stage = 0; stage < 3; stage++)
    {
        int hash = UnityEngine.Animator.StringToHash("Base Layer.Combo " + (stage + 1));
        Set("comboStep", stage); Set("activeAttackHash", hash);
        Set("hasWeaponSample", false); Set("observedAttackPhase", -1f);
        animator.Play(hash, 0, phases[stage]); animator.Update(0);
        var args = new object[] { UnityEngine.Vector3.zero, UnityEngine.Vector3.zero, 0f };
        typeof(Mavis.SahurAttack).GetMethod("GetWeaponVolume", flags).Invoke(attack, args);
        target.transform.position = ((UnityEngine.Vector3)args[0] + (UnityEngine.Vector3)args[1]) * .5f;
        health.currentHealth = 100; hits.Clear(); UnityEngine.Physics.SyncTransforms();
        Scan(); Scan();
        if (health.currentHealth != 90) throw new System.Exception("Contact/dedup failed for combo " + (stage + 1));
        health.currentHealth = 100; hits.Clear();
        target.transform.position += UnityEngine.Vector3.up * 20;
        UnityEngine.Physics.SyncTransforms(); Scan();
        if (health.currentHealth != 100) throw new System.Exception("Distant target hit");
        animator.Play(hash, 0, .95f); animator.Update(0);
        Set("observedAttackPhase", -1f); Set("hasWeaponSample", false);
        Scan();
        if (attack.stickHitbox.enabled) throw new System.Exception("Recovery hitbox remains enabled");
        report.Add("Combo " + (stage + 1) + ": restored-window contact, one hit per swing, distant miss and recovery gate passed");
    }
    return report;
}
finally
{
    UnityEngine.Object.DestroyImmediate(target);
    UnityEngine.Object.DestroyImmediate(actor);
}

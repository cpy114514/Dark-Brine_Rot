if(!Application.isPlaying)throw new System.Exception("Play Mode required");
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
object Field(object o,string n)=>o.GetType().GetField(n,f).GetValue(o);
void Set(object o,string n,object v)=>o.GetType().GetField(n,f).SetValue(o,v);
var p=UnityEngine.Object.FindFirstObjectByType<ThirdPersonPlayerController>();
var g=p.GetComponent<Mavis.SahurSupplyGuidance>();var hp=p.GetComponent<Mavis.PlayerHealth>();var sp=p.GetComponent<Mavis.PlayerStamina>();
var ui=p.GetComponent<Mavis.SahurLoadoutUI>();var healing=p.GetComponent<Mavis.SahurHealingPacks>();var inventory=p.GetComponent<Mavis.EquipmentInventory>();var rifle=p.GetComponent<Mavis.SahurRifleCombat>();
var shore=UnityEngine.Object.FindObjectsByType<Mavis.IslandSupplyCache>(FindObjectsSortMode.None).Single(c=>c.supportsMelee);
var other=UnityEngine.Object.FindObjectsByType<Mavis.IslandSupplyCache>(FindObjectsSortMode.None).First(c=>!c.supportsMelee);
var message=(UnityEngine.UI.Text)Field(g,"message");var destination=(UnityEngine.UI.Text)Field(g,"destination");
var checks=new System.Collections.Generic.List<string>();
void Check(bool condition,string name){if(!condition)throw new System.Exception(name);checks.Add(name);}
void Refresh(){Set(g,"selectAt",0f);Set(g,"textAt",0f);g.GetType().GetMethod("Refresh",f).Invoke(g,null);}
void Stand(Mavis.IslandSupplyCache c){var body=p.GetComponent<CharacterController>();p.RestoreSavedPose(c.transform.position+c.transform.forward*2-Vector3.up*(body.bounds.min.y-p.transform.position.y),Quaternion.identity);Physics.SyncTransforms();}
p.GetComponent<FirstIslandArrival>().RestoreProgress(true,true);p.ExternalControlLock=p.ExternalMovementLock=false;p.enabled=true;Time.timeScale=1;hp.GrantProtection(3600);ui.SetOpen(false);
inventory.ClearForRestore();shore.RestoreRemaining(0);Stand(shore);Mavis.HealingPackSupply.StartNewGame();
try
{
    hp.currentHealth=hp.maxHealth*.39f;Refresh();
    Check(g.CurrentGuidance==Mavis.SahurSupplyGuidance.GuidanceKind.Recovery && g.Target==shore && g.IsVisible,"Low-health melee player receives real recovery camp guidance");
    Check(!((RectTransform)Field(g,"marker")).gameObject.activeSelf && message.text.Contains("Press F"),"Nearby camp hides marker to avoid overlapping interaction text");
    p.RestoreSavedPose(shore.transform.position+Vector3.forward*15,Quaternion.identity);Physics.SyncTransforms();Refresh();Check(((RectTransform)Field(g,"marker")).gameObject.activeSelf && message.text.Contains("Follow the square"),"Distant recovery camp restores directional marker");
    Stand(shore);Refresh();
    Check(message.text.Contains(GameInputSettings.Get(GameInputSettings.Action.Heal).ToString()) && message.text.Contains("2 packs"),"Recovery reminder includes current heal key and pack count");
    hp.currentHealth=hp.maxHealth*.55f;Refresh();Check(g.CurrentGuidance==Mavis.SahurSupplyGuidance.GuidanceKind.Recovery,"Guidance persists above trigger threshold without flicker");
    hp.currentHealth=hp.maxHealth*.75f;Refresh();Check(!g.IsVisible,"Recovery reminder clears at 75 percent HP");
    hp.currentHealth=hp.maxHealth*.4f;shore.RestoreRemaining(17);Refresh();Check(g.Target==shore && message.text.Contains("restocks in 17s"),"Cooling recovery camp shows its real restock time");
    other.supportsMelee=true;other.RestoreRemaining(0);Set(g,"scanAt",Time.unscaledTime+100);Set(g,"supplyCaches",new[]{shore,other});Refresh();
    Check(g.Target==other,"Ready recovery camp takes priority over cooling camp");
    other.supportsMelee=false;Refresh();Check(g.Target==shore,"Ammo-only point is excluded from recovery choices");
    hp.currentHealth=hp.maxHealth*.1f;Check(healing.TryUse(),"First real healing use succeeds");hp.currentHealth=hp.maxHealth*.1f;Check(healing.TryUse(),"Second real healing use succeeds");hp.currentHealth=hp.maxHealth*.2f;Refresh();
    Check(message.text.Contains("No healing packs") && !message.text.Contains("press"),"Empty healing supply gives camp guidance without unusable heal instruction");
    ui.SetOpen(true);Refresh();Check(!g.IsVisible,"Equipment modal suppresses recovery marker");ui.SetOpen(false);typeof(Mavis.SahurLoadoutUI).GetField("consumedFrame",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).SetValue(null,-1);Refresh();Check(g.IsVisible,"Closing equipment restores contextual guidance");
    p.ExternalControlLock=true;Refresh();Check(!g.IsVisible,"Cinematic control lock suppresses guidance");p.ExternalControlLock=false;
    hp.currentHealth=0;Refresh();Check(!g.IsVisible,"Dead player receives no guidance");hp.currentHealth=hp.maxHealth*.2f;
    shore.enabled=false;Refresh();Check(!g.IsVisible,"Disabled recovery camp is not offered");shore.enabled=true;
    shore.RestoreRemaining(0);Stand(shore);hp.currentHealth=hp.maxHealth-5;sp.currentStamina=sp.maxStamina-3;
    Check(shore.TryRefill(p) && shore.Feedback=="Received: HP +5 · SP +3 · Ammo +0","Camp feedback reports actual capped HP and SP gains");
    shore.RestoreRemaining(0);Check(!shore.TryRefill(p) && shore.IsAvailable && shore.Feedback.Contains("Nothing consumed"),"Full state confirms no resources or cooldown consumed");
    inventory.Collect(Resources.Load<Mavis.EquipmentItem>(Mavis.SahurWeaponLoadout.M4ItemPath));rifle.RestoreAmmo(30,Mavis.SahurRifleCombat.ReserveCapacity-4);Stand(other);other.RestoreRemaining(0);sp.currentStamina=sp.maxStamina;
    Check(other.TryRefill(p) && other.Feedback=="Received: HP +0 · SP +0 · Ammo +4","Ammo feedback reports reserve-cap-limited amount");
    hp.currentHealth=hp.maxHealth;rifle.RestoreAmmo(0,0);Refresh();Check(g.CurrentGuidance==Mavis.SahurSupplyGuidance.GuidanceKind.Ammo,"Healthy rifle player retains low-ammo guidance");
    hp.currentHealth=hp.maxHealth*.2f;Refresh();Check(g.CurrentGuidance==Mavis.SahurSupplyGuidance.GuidanceKind.Recovery,"Urgent recovery takes priority over low ammo");
    float height=message.cachedTextGeneratorForLayout.GetPreferredHeight(message.text,message.GetGenerationSettings(message.rectTransform.rect.size))/message.pixelsPerUnit;
    Check(height<=message.rectTransform.rect.height,"Two-line recovery reminder fits its panel");
    System.IO.File.WriteAllText(System.IO.Path.GetFullPath("Temp/RecoveryGuidance-20261020/verification.json"),Newtonsoft.Json.JsonConvert.SerializeObject(checks,Newtonsoft.Json.Formatting.Indented));
    shore.RestoreRemaining(0);Stand(shore);hp.currentHealth=hp.maxHealth*.2f;sp.currentStamina=sp.maxStamina;Refresh();
    return checks;
}
finally{shore.enabled=true;other.supportsMelee=false;ui.SetOpen(false);p.ExternalControlLock=false;}

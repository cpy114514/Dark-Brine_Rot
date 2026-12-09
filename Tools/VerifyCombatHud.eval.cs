// Run in a disposable First Island Play session; save files must be backed up first.
if (!Application.isPlaying) throw new System.Exception("Play Mode required");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
object Field(object target,string name)=>target.GetType().GetField(name,flags).GetValue(target);
void Call(object target,string name)=>target.GetType().GetMethod(name,flags).Invoke(target,null);
var checks=new System.Collections.Generic.List<string>();
void Check(bool ok,string name){if(!ok)throw new System.Exception(name);checks.Add(name);}
var player=UnityEngine.Object.FindFirstObjectByType<ThirdPersonPlayerController>();
player.GetComponent<FirstIslandArrival>().RestoreProgress(true,true);
player.ExternalControlLock=false;player.ExternalMovementLock=false;player.enabled=true;
player.GetComponent<Mavis.PlayerHealth>().GrantProtection(3600);
var loadout=player.GetComponent<Mavis.SahurLoadoutUI>();
var objectives=player.GetComponent<Mavis.FirstIslandObjectives>();
objectives.Restore(new Mavis.FirstIslandObjectives.Progress { stage=4, combatLesson=4 });
var vitals=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerVitalsHUD>();
var weapon=(UnityEngine.UI.Text)Field(loadout,"weaponHint");
var quest=(GameObject)Field(objectives,"panel");
void Refresh(){Call(loadout,"RefreshVisibility");objectives.GetType().GetField("nextRefresh",flags).SetValue(objectives,-1f);Call(objectives,"Update");Call(vitals,"Update");}
var panels=(System.Collections.IEnumerable)typeof(BossHudPanel).GetField("panels",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).GetValue(null);
foreach(BossHudPanel item in panels)item.Hide();
var owner=new GameObject("HUD regression encounter");
var encounter=new BossHudPanel(owner.transform,"HUD regression panel");
try
{
    Refresh();Check(weapon.gameObject.activeSelf && quest.activeSelf,"Exploration restores weapon details and objectives");
    encounter.Refresh(true,1,1,100,100,"Current enemy",.1f);Refresh();
    Check(BossHudPanel.HasActiveEncounter && !weapon.gameObject.activeSelf && !quest.activeSelf,"Encounter folds both exploration panels");
    Check(encounter.IsVisible,"Current enemy health remains visible");
    Check(((CanvasGroup)Field(vitals,"canvasGroup")).alpha==1,"Player HP and stamina remain visible");
    loadout.SetOpen(true);Refresh();Check(Mavis.SahurLoadoutUI.IsOpen && ((GameObject)Field(loadout,"panel")).activeSelf,"Full equipment menu remains accessible during combat");
    loadout.SetOpen(false);encounter.Refresh(true,1,.8f,80,100,"Current enemy",.1f);Refresh();
    Check(!weapon.gameObject.activeSelf && !quest.activeSelf,"Closing equipment returns to compact combat HUD");
    owner.SetActive(false);Refresh();Check(!BossHudPanel.HasActiveEncounter && weapon.gameObject.activeSelf && quest.activeSelf,"Disabled enemy restores exploration HUD");
    owner.SetActive(true);encounter.Refresh(true,1,.5f,50,100,"Current enemy",.1f);Refresh();
    Check(!weapon.gameObject.activeSelf && !quest.activeSelf,"Re-entering encounter folds HUD again");
    encounter.Hide();Refresh();Check(weapon.gameObject.activeSelf && quest.activeSelf,"Encounter end restores panels");
    encounter.Dispose();Refresh();Check(!BossHudPanel.HasActiveEncounter,"Disposed encounter clears compact HUD state");
    System.IO.File.WriteAllText(System.IO.Path.GetFullPath("Temp/CombatHud-20261020/verification.json"),Newtonsoft.Json.JsonConvert.SerializeObject(checks,Newtonsoft.Json.Formatting.Indented));
    return checks;
}
finally{loadout.SetOpen(false);encounter.Dispose();UnityEngine.Object.Destroy(owner);}

// Controlled First Island runtime checks. Back up saves before running.
if(!Application.isPlaying)throw new System.Exception("Play Mode required");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
object Field(object target,string name)=>target.GetType().GetField(name,flags).GetValue(target);
var checks=new System.Collections.Generic.List<string>();
void Check(bool ok,string name){if(!ok)throw new System.Exception(name);checks.Add(name);}
var player=UnityEngine.Object.FindFirstObjectByType<ThirdPersonPlayerController>();
var arrival=player.GetComponent<FirstIslandArrival>();
var weapons=player.GetComponent<Mavis.SahurWeaponLoadout>();
var ui=player.GetComponent<Mavis.SahurLoadoutUI>();
var hint=(UnityEngine.UI.Text)Field(ui,"weaponHint");
player.ExternalControlLock=false;player.ExternalMovementLock=false;player.enabled=true;
player.GetComponent<Mavis.PlayerHealth>().GrantProtection(3600);
arrival.RestoreProgress(true,true);weapons.TryEquip(Mavis.SahurWeaponLoadout.Weapon.Stick);
arrival.RestoreProgress(true,false);
Check(weapons.WeaponMissing && weapons.WeaponName=="Weapon lost" && weapons.ShortName=="Weapon lost","Lost stick drives weapon status");
Check(hint.text.StartsWith("Weapon lost\n") && hint.text.Contains("Sahur stick · Weapon lost"),"HUD immediately reports weapon lost");
Check(!weapons.Owns(Mavis.SahurWeaponLoadout.Weapon.Stick) && !weapons.TryEquip(Mavis.SahurWeaponLoadout.Weapon.Stick),"Missing stick cannot be equipped");
ui.SetOpen(true);
ui.SelectEquipment(Mavis.SahurLoadoutUI.EquipmentSlot.Weapon);
Check(((UnityEngine.UI.Text)Field(ui,"selectionStatus")).text=="Weapon lost","Equipment journal reports missing stick");
Check(!((UnityEngine.UI.Button)Field(ui,"equipButton")).interactable,"Journal disables equipping missing stick");
Check(((UnityEngine.UI.Text)Field(ui,"actionText")).text=="Recover your lost stick","Journal gives recovery action instead of boss unlock");
ui.SetOpen(false);
arrival.RestoreProgress(true,true);
Check(!weapons.WeaponMissing && weapons.Owns(Mavis.SahurWeaponLoadout.Weapon.Stick) && hint.text.StartsWith("Current weapon  Sahur stick"),"Recovery immediately restores HUD without manual refresh");
var caches=UnityEngine.Object.FindObjectsByType<Mavis.IslandSupplyCache>(FindObjectsSortMode.None);
Check(caches.Length==3 && caches.All(c=>c.DisplayName==(c.supportsMelee?"Recovery & ammo supply point":"Ammo supply point")),"All three authored caches identify their actual supply category");
var signs=UnityEngine.Object.FindObjectsByType<Mavis.IslandLandmark>(FindObjectsSortMode.None).Where(s=>s.destination && s.destination.GetComponent<Mavis.IslandSupplyCache>()).ToArray();
foreach(var sign in signs)sign.GetType().GetMethod("Refresh",flags).Invoke(sign,null);
Check(signs.Length==3 && signs.All(s=>s.caption.text.StartsWith(s.destination.GetComponent<Mavis.IslandSupplyCache>().supportsMelee?"Recovery / ammo\n":"Ammo supply point\n")),"All three physical signs identify their actual supply category");
Check(Mavis.GameLocalization.Text("▣ Supply camps")=="▣ Ammo supply points","Legacy map label resolves to ammo supply points");
System.IO.File.WriteAllText(System.IO.Path.GetFullPath("Temp/TruthfulHints-20261020/verification.json"),Newtonsoft.Json.JsonConvert.SerializeObject(checks,Newtonsoft.Json.Formatting.Indented));
return checks;




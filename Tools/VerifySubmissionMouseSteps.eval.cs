// Run once per Editor frame/tool call so UI layout settles between clicks.
var go=UnityEngine.GameObject.Find("Temporary mouse loadout QA");
var ui=go.GetComponent<Mavis.SahurLoadoutUI>();
var weapons=go.GetComponent<Mavis.SahurWeaponLoadout>();
var inventory=go.GetComponent<Mavis.EquipmentInventory>();
var glasses=go.GetComponent<Mavis.WeaknessGlasses>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
T Field<T>(string name)=>(T)typeof(Mavis.SahurLoadoutUI).GetField(name,flags).GetValue(ui);
var root=Field<UnityEngine.GameObject>("root");
var canvas=root.GetComponent<UnityEngine.Canvas>();
void Check(bool ok,string message){if(!ok)throw new System.Exception(message);}
void Click(UnityEngine.UI.Button button)
{
    UnityEngine.Canvas.ForceUpdateCanvases();
    var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){button=UnityEngine.EventSystems.PointerEventData.InputButton.Left,position=UnityEngine.RectTransformUtility.WorldToScreenPoint(canvas.renderMode==UnityEngine.RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,button.transform.position)};
    var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
    UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);
    var hit=hits.Select(r=>r.gameObject.GetComponentInParent<UnityEngine.UI.Button>()).FirstOrDefault(b=>b!=null);
    Check(hit==button,"Pointer raycast did not reach button "+button.name);
    UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
}
var categories=Field<UnityEngine.UI.Text[]>("equipmentLabels");
var cards=Field<System.Collections.Generic.List<UnityEngine.GameObject>>("itemRows");
var action=Field<UnityEngine.UI.Button>("equipButton");
int step=UnityEditor.SessionState.GetInt("MouseLoadoutQA.Step",0);
string result="";
switch(step)
{
    case 0: Click(categories[4].transform.parent.GetComponent<UnityEngine.UI.Button>()); result="Weapon category"; break;
    case 1: Click(cards[1].GetComponent<UnityEngine.UI.Button>()); result="Inspect locked blades"; break;
    case 2: Check(!action.interactable,"Unowned blades can be equipped"); inventory.Collect(UnityEngine.Resources.Load<Mavis.EquipmentItem>("Equipment/Capri/CapriTwinBlades")); result="Locked blades blocked; collect blades"; break;
    case 3: Click(cards[1].GetComponent<UnityEngine.UI.Button>()); result="Inspect owned blades"; break;
    case 4: Click(action); result="Equip blades"; break;
    case 5: Check(weapons.UsesTwinBlades,"Mouse blade equip failed"); Click(cards[0].GetComponent<UnityEngine.UI.Button>()); result="Blades equipped; inspect stick"; break;
    case 6: Click(action); result="Equip stick"; break;
    case 7: Check(!weapons.UsesTwinBlades,"Mouse stick equip failed"); inventory.Collect(UnityEngine.Resources.Load<Mavis.EquipmentItem>(Mavis.WeaknessGlasses.ItemPath)); result="Stick equipped; collect glasses"; break;
    case 8: Click(categories[0].transform.parent.GetComponent<UnityEngine.UI.Button>()); result="Head category"; break;
    case 9: Check(!glasses.Equipped,"Browsing category auto-equipped glasses"); Click(cards.First(r=>r.GetComponentInChildren<UnityEngine.UI.Text>().text.Contains(UnityEngine.Resources.Load<Mavis.EquipmentItem>(Mavis.WeaknessGlasses.ItemPath).LocalizedName)).GetComponent<UnityEngine.UI.Button>()); result="Browsing has no equip side effect; inspect glasses"; break;
    case 10: Click(action); result="Equip glasses"; break;
    case 11: Check(glasses.Equipped,"Mouse glasses equip failed"); UnityEditor.SessionState.SetFloat("MouseLoadoutQA.Cooldown",glasses.CooldownRemaining); Click(Field<UnityEngine.UI.Button>("unequipButton")); result="Glasses equipped; unequip"; break;
    case 12: Check(!glasses.Equipped&&!Mavis.WeaknessGlasses.AnyActive,"Unequip failed"); Check(UnityEngine.Mathf.Abs(glasses.CooldownRemaining-UnityEditor.SessionState.GetFloat("MouseLoadoutQA.Cooldown",-1))<.01f,"Unequip reset cooldown"); Click(categories[0].transform.parent.GetComponent<UnityEngine.UI.Button>()); result="Glasses unequipped; cooldown retained; head category"; break;
    case 13: Click(categories[1].transform.parent.GetComponent<UnityEngine.UI.Button>()); result="Body category"; break;
    case 14: Check(Field<int>("editingEquipment")==1,"Body category failed"); Click(categories[2].transform.parent.GetComponent<UnityEngine.UI.Button>()); result="Legs category"; break;
    case 15: Check(Field<int>("editingEquipment")==2,"Legs category failed"); Click(categories[3].transform.parent.GetComponent<UnityEngine.UI.Button>()); result="Feet category"; break;
    case 16: Check(Field<int>("editingEquipment")==3,"Feet category failed"); Click(categories[4].transform.parent.GetComponent<UnityEngine.UI.Button>()); result="Weapon category"; break;
    case 17: Check(Field<int>("editingEquipment")==4,"Weapon category failed"); Check(UnityEngine.Time.timeScale==0&&UnityEngine.Cursor.visible&&UnityEngine.Cursor.lockState==UnityEngine.CursorLockMode.None,"Menu pause/cursor failed"); Click(root.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.GetComponentInChildren<UnityEngine.UI.Text>().text=="关闭  ×")); result="All categories and pause/cursor passed; mouse close"; break;
    case 18: Check(!Mavis.SahurLoadoutUI.IsOpen&&UnityEngine.Time.timeScale>0,"Mouse close did not resume game"); result="PASS: pointer raycasts, weapon switching, glasses equip/unequip, categories and closing"; break;
    default: return "All steps already passed";
}
UnityEditor.SessionState.SetInt("MouseLoadoutQA.Step",step+1);
return new {step,result};

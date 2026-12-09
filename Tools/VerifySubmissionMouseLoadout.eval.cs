object Run()
{
var go=UnityEngine.GameObject.Find("Temporary mouse loadout QA");
var ui=go.GetComponent<Mavis.SahurLoadoutUI>();var weapons=go.GetComponent<Mavis.SahurWeaponLoadout>();var inventory=go.GetComponent<Mavis.EquipmentInventory>();var glasses=go.GetComponent<Mavis.WeaknessGlasses>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
T Field<T>(string name)=>(T)typeof(Mavis.SahurLoadoutUI).GetField(name,flags).GetValue(ui);
var root=Field<UnityEngine.GameObject>("root");var canvas=root.GetComponent<UnityEngine.Canvas>();
var rows=new System.Collections.Generic.List<string>();
void Check(bool ok,string message){if(!ok)throw new System.Exception(message);}
void Click(UnityEngine.UI.Button button)
{
    UnityEngine.Canvas.ForceUpdateCanvases(); foreach(var mask in root.GetComponentsInChildren<UnityEngine.UI.RectMask2D>())mask.PerformClipping();
    var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){button=UnityEngine.EventSystems.PointerEventData.InputButton.Left,position=UnityEngine.RectTransformUtility.WorldToScreenPoint(canvas.renderMode==UnityEngine.RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,button.transform.position)};
    var results=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
    UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,results);
    var hit=results.Select(r=>r.gameObject.GetComponentInParent<UnityEngine.UI.Button>()).FirstOrDefault(b=>b!=null);
    Check(hit==button,"Pointer raycast did not reach button "+button.name);
    UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
    
}
var categories=Field<UnityEngine.UI.Text[]>("equipmentLabels");
var cards=Field<System.Collections.Generic.List<UnityEngine.GameObject>>("itemRows");
var action=Field<UnityEngine.UI.Button>("equipButton");
Click(categories[4].transform.parent.GetComponent<UnityEngine.UI.Button>());
Click(cards[1].GetComponent<UnityEngine.UI.Button>());Check(!action.interactable,"Unowned blades selectable for equip");
inventory.Collect(UnityEngine.Resources.Load<Mavis.EquipmentItem>("Equipment/Capri/CapriTwinBlades"));

Click(cards[1].GetComponent<UnityEngine.UI.Button>());Click(action);Check(weapons.UsesTwinBlades,"Mouse blade equip failed");
Click(cards[0].GetComponent<UnityEngine.UI.Button>());Click(action);Check(!weapons.UsesTwinBlades,"Mouse stick equip failed");rows.Add("Pointer raycasts: locked blades blocked; collected blades and stick switch correctly");
inventory.Collect(UnityEngine.Resources.Load<Mavis.EquipmentItem>(Mavis.WeaknessGlasses.ItemPath));
Click(categories[0].transform.parent.GetComponent<UnityEngine.UI.Button>());Check(!glasses.Equipped,"Browsing head category auto-equipped glasses");
Click(cards.First(r=>r.GetComponentInChildren<UnityEngine.UI.Text>().text.Contains(UnityEngine.Resources.Load<Mavis.EquipmentItem>(Mavis.WeaknessGlasses.ItemPath).LocalizedName)).GetComponent<UnityEngine.UI.Button>());Click(action);Check(glasses.Equipped,"Mouse glasses equip failed");
float ready=glasses.CooldownRemaining;Click(Field<UnityEngine.UI.Button>("unequipButton"));Check(!glasses.Equipped && glasses.CooldownRemaining==ready,"Unequip failed/reset cooldown");rows.Add("Glasses: browsing has no side effect; mouse equip and unequip work");
for(int i=0;i<5;i++){Click(categories[i].transform.parent.GetComponent<UnityEngine.UI.Button>());Check(Field<int>("editingEquipment")==i,"Category click failed");}
Check(UnityEngine.Time.timeScale==0 && UnityEngine.Cursor.visible && UnityEngine.Cursor.lockState==UnityEngine.CursorLockMode.None,"Menu pause/cursor failed");
Click(root.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.GetComponentInChildren<UnityEngine.UI.Text>().text=="关闭  ×"));
Check(!Mavis.SahurLoadoutUI.IsOpen && UnityEngine.Time.timeScale>0,"Mouse close did not resume game");rows.Add("All five categories, mouse close, pause and cursor state passed");
ui.SetOpen(true);return rows;
}
return Run();

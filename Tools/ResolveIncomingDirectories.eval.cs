if(Application.isPlaying)throw new System.Exception("Stop Play Mode before merging");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var window=Resources.FindObjectsOfTypeAll<EditorWindow>().First(w=>w.GetType().Name=="UVCSWindow");
var switcher=window.GetType().GetField("mViewSwitcher",flags).GetValue(window);
var tab=switcher.GetType().GetProperty("IncomingChangesTab",flags).GetValue(switcher);
var tree=tab.GetType().GetField("mMergeChangesTree",flags).GetValue(tab);
var categories=(System.Collections.IEnumerable)tree.GetType().GetMethod("GetNodes",flags).Invoke(tree,null);
var conflicts=new System.Collections.Generic.List<object>();
foreach(var category in categories)
 foreach(var change in (System.Collections.IEnumerable)category.GetType().GetMethod("GetChanges",flags).Invoke(category,null))
  if(change.GetType().GetProperty("CategoryType",flags).GetValue(change).ToString()=="DirectoryConflicts")conflicts.Add(change);
var expected=new[]{"/Assets/Scripts/Effects/BossWeaponTrails.cs","/Assets/Game/Prefabs/Bosses/Nailong/Scripts/NailongSize.cs","/Assets/Game/Prefabs/Bosses/BombardinoCrocodilo/Scripts/BombardinoPayloadMesh.cs","/Assets/Game/Prefabs/Bosses/BombardinoCrocodilo/Scripts/BombardinoFlameJet.cs"};
if(conflicts.Count!=4 || conflicts.Any(c=>!expected.Contains((string)c.GetType().GetMethod("GetPath",flags).Invoke(c,null))))throw new System.Exception("Conflict scope has changed");
foreach(string path in expected)
 if(!System.IO.File.Exists("ProjectRepairBackups/Merge-20261008/merged"+path))throw new System.Exception("Missing reviewed merge content");
var add=tab.GetType().GetMethod("AddConflictResolution",flags|System.Reflection.BindingFlags.Static);
var args=add.GetParameters();
var resolutions=System.Activator.CreateInstance(args[3].ParameterType);
var keepSource=System.Enum.Parse(args[1].ParameterType,"KeepSource");
var table=tab.GetType().GetField("mMergeTreeView",flags).GetValue(tab);
foreach(var change in conflicts)
{
 add.Invoke(null,new object[]{change,keepSource,null,resolutions});
 var meta=table.GetType().GetMethod("GetMetaChange",flags).Invoke(table,new[]{change});
 if(meta!=null)add.Invoke(null,new object[]{meta,keepSource,null,resolutions});
}
var logic=tab.GetType().GetField("mMergeViewLogic",flags).GetValue(tab);
logic.GetType().GetMethod("ResolveDirectoryConflicts",flags).Invoke(logic,new[]{resolutions});
return "Resolved four evil-twin pairs using source item identities; reviewed local content will be restored after update. No duplicate _dst scripts created.";

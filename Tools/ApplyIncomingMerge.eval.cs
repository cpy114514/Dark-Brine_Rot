if(Application.isPlaying)throw new System.Exception("Stop Play Mode before merging");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var window=Resources.FindObjectsOfTypeAll<EditorWindow>().First(w=>w.GetType().Name=="UVCSWindow");
var switcher=window.GetType().GetField("mViewSwitcher",flags).GetValue(window);
var tab=switcher.GetType().GetProperty("IncomingChangesTab",flags).GetValue(switcher);
if((int)tab.GetType().GetField("mDirectoryConflictCount",flags).GetValue(tab)!=0)throw new System.Exception("Resolve directory conflicts first");
var tree=tab.GetType().GetField("mMergeChangesTree",flags).GetValue(tab);
var categories=(System.Collections.IEnumerable)tree.GetType().GetMethod("GetNodes",flags).Invoke(tree,null);
var paths=new System.Collections.Generic.List<string>();
foreach(var category in categories)
 foreach(var change in (System.Collections.IEnumerable)category.GetType().GetMethod("GetChanges",flags).Invoke(category,null))
  if(change.GetType().GetProperty("CategoryType",flags).GetValue(change).ToString()=="FileConflicts")paths.Add((string)change.GetType().GetMethod("GetPath",flags).Invoke(change,null));
var expected=new[]{"/Assets/Game/Prefabs/Characters/Sahur/Scripts/ThirdPersonPlayerController.cs","/Assets/Game/Prefabs/Characters/Sahur/Scripts/SahurAttack.cs"};
if(paths.Count!=2||paths.Any(p=>!expected.Contains(p)))throw new System.Exception("File conflict scope changed");
foreach(string path in expected)
 if(!System.IO.File.Exists("ProjectRepairBackups/Merge-20261008/merged"+path))throw new System.Exception("Missing reviewed merge result");
var method=tab.GetType().GetMethods(flags).Single(m=>m.Name=="ProcessMerges"&&!m.IsStatic&&m.GetParameters().Length==4);
var contributor=System.Enum.Parse(method.GetParameters()[3].ParameterType,"KeepSource");
AssetDatabase.DisallowAutoRefresh();EditorApplication.LockReloadAssemblies();
try{method.Invoke(tab,new object[]{paths,null,null,contributor});}
catch{EditorApplication.UnlockReloadAssemblies();AssetDatabase.AllowAutoRefresh();throw;}
return "Incoming update started. Two file conflicts use source as the VCS baseline; apply reviewed six merged scripts before releasing import/reload locks.";

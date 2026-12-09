if(!UnityEngine.Application.isPlaying)throw new System.Exception("Play Mode required");
UnityEngine.Time.timeScale=0;
foreach(var camera in UnityEngine.Object.FindObjectsByType<UnityEngine.Camera>(UnityEngine.FindObjectsSortMode.None))
{camera.enabled=false;if(camera.CompareTag("MainCamera"))camera.tag="Untagged";}
foreach(var canvas in UnityEngine.Object.FindObjectsByType<UnityEngine.Canvas>(UnityEngine.FindObjectsSortMode.None))canvas.enabled=false;
var old=UnityEngine.GameObject.Find("Temporary weakpoint visibility QA");if(old)UnityEngine.Object.DestroyImmediate(old);
var holder=new UnityEngine.GameObject("Temporary weakpoint visibility QA");
var player=new UnityEngine.GameObject("Temporary glasses visibility wearer");player.transform.SetParent(holder.transform);
player.AddComponent<Mavis.PlayerHealth>();player.AddComponent<Mavis.EquipmentInventory>();
player.AddComponent<Mavis.WeaknessGlasses>().Restore(true,true,30,900);
// An unequipped second wearer must not overwrite the first wearer's active state.
var extra=new UnityEngine.GameObject("Temporary inactive glasses wearer");extra.transform.SetParent(holder.transform);extra.AddComponent<Mavis.WeaknessGlasses>();
int index=UnityEditor.SessionState.GetInt("WeakPointVisibilityQA.Boss",0);
var paths=new[]{"Assets/Game/Prefabs/Bosses/Nailong/Nailong.prefab","Assets/Game/Prefabs/Bosses/CappuccinoAssassino/CappuccinoAssassino.prefab","Assets/Game/Prefabs/Bosses/BombardinoCrocodilo/BombardinoCrocodilo.prefab"};
var go=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(paths[index]),new UnityEngine.Vector3(3000,500,3000),UnityEngine.Quaternion.identity);
go.name="Temporary visibility boss";go.transform.SetParent(holder.transform);
foreach(var behaviour in go.GetComponentsInChildren<UnityEngine.MonoBehaviour>())behaviour.enabled=false;
go.GetComponent<Mavis.BossWeaknessSetup>().Initialize();UnityEngine.Physics.SyncTransforms();
var model=go.GetComponentsInChildren<UnityEngine.Renderer>().First(r=>!r.GetComponent<Mavis.BossWeakPoint>());
var cameraObject=new UnityEngine.GameObject("Temporary weakpoint camera");cameraObject.transform.SetParent(holder.transform);
var preview=cameraObject.AddComponent<UnityEngine.Camera>();cameraObject.tag="MainCamera";
preview.clearFlags=UnityEngine.CameraClearFlags.SolidColor;preview.backgroundColor=new UnityEngine.Color(.045f,.07f,.09f);preview.fieldOfView=42;
float distance=UnityEngine.Mathf.Max(18,model.bounds.extents.magnitude*2.5f);
preview.transform.position=model.bounds.center+UnityEngine.Vector3.forward*distance+(index==2?UnityEngine.Vector3.down*distance*.45f:UnityEngine.Vector3.zero);
preview.transform.LookAt(model.bounds.center);
return new {index,active=Mavis.WeaknessGlasses.AnyActive,labels=go.GetComponentsInChildren<Mavis.BossWeakPoint>().Select(w=>w.LocationLabel).ToArray()};

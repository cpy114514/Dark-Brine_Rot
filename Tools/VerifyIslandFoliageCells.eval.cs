if(!Application.isPlaying)throw new System.Exception("Play Mode required");
var arrival=UnityEngine.Object.FindFirstObjectByType<FirstIslandArrival>();if(arrival!=null){arrival.StopAllCoroutines();arrival.enabled=false;}
var player=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerHealth>();player.GrantProtection(10000);
UnityEngine.Object.FindFirstObjectByType<ThirdPersonPlayerController>().enabled=false;Time.timeScale=0;
var perf=Resources.FindObjectsOfTypeAll<Mavis.WorldPerformanceManager>().First(p=>p.gameObject.scene.IsValid());
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var next=perf.GetType().GetField("nextUpdate",f);var late=perf.GetType().GetMethod("LateUpdate",f);
var foliage=((System.Collections.IEnumerable)perf.GetType().GetField("foliage",f).GetValue(perf)).Cast<object>().ToArray();
var results=new System.Collections.Generic.List<object>();var camera=Camera.main;
System.Func<object,string,object> get=(obj,name)=>obj.GetType().GetField(name).GetValue(obj);
int checkedItems=0;
foreach(var pos in new[]{new Vector3(348.89f,7.03f,294.81f),new Vector3(150,55,650),new Vector3(20,40,868),new Vector3(10000,10000,10000),new Vector3(150,55,650),new Vector3(348.89f,7.03f,294.81f)}){
 camera.transform.position=pos;camera.transform.LookAt(new Vector3(135,35,680));var ms=new double[30];
 for(int i=0;i<35;i++){next.SetValue(perf,0f);var w=System.Diagnostics.Stopwatch.StartNew();late.Invoke(perf,null);w.Stop();if(i>=5)ms[i-5]=w.Elapsed.TotalMilliseconds;}
 int expectedInstances=0;
 foreach(var item in foliage){
  var bounds=(Bounds)get(item,"bounds");float d=bounds.SqrDistance(pos);bool grass=(bool)get(item,"grass"),legacy=(bool)get(item,"legacy"),batchable=(bool)get(item,"batchable");float cutoff=grass?110:legacy?260:550;
  bool hidden=(bool)get(item,"forced")||(bool)get(item,"duplicate")||d>cutoff*cutoff;var r=(MeshRenderer)get(item,"renderer");if(r==null)continue;
  if(r.forceRenderingOff!=(hidden||batchable))throw new System.Exception("Visibility mismatch: "+r.name+" at "+pos);
  if(hidden)continue;
  if(batchable&&r.enabled&&r.gameObject.activeInHierarchy)expectedInstances++;
  var detail=(Mavis.FoliageMeshLibrary.Entry)get(item,"detail");var filter=(MeshFilter)get(item,"filter");var original=(Mesh)get(item,"original");
  if(detail!=null){float transition=grass?28:65;var wanted=detail.fullDetailDistance>0&&d<detail.fullDetailDistance*detail.fullDetailDistance?(detail.close!=null?detail.close:original):d>transition*transition?detail.far:detail.near;if(wanted!=null&&filter.sharedMesh!=wanted)throw new System.Exception("Detail mismatch: "+r.name);}
  checkedItems++;
 }
 int instances=0,batches=0;foreach(var b in (System.Collections.IEnumerable)perf.GetType().GetField("activeGrassBatches",f).GetValue(perf)){instances+=(int)get(b,"count");batches++;}
 if(instances!=expectedInstances)throw new System.Exception("Grass batch coverage mismatch: "+instances+" vs "+expectedInstances);
 System.Array.Sort(ms);results.Add(new{position=pos.ToString(),medianMs=ms[15],meanMs=ms.Average(),p95Ms=ms[28],instances,batches});
}
var report=new{success=true,managed=foliage.Length,checkedItems,positions=results};
System.IO.File.WriteAllText("ProjectRepairBackups/IslandAudit-20261008/performance-after.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
return report;

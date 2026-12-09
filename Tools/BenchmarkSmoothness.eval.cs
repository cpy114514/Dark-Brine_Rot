if(!Application.isPlaying)throw new System.Exception("Play mode required");
string label=System.IO.File.Exists("Temp/SmoothnessBenchmarkLabel.txt")?System.IO.File.ReadAllText("Temp/SmoothnessBenchmarkLabel.txt").Trim():"before";
var oldScale=Time.timeScale;
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var camera=Camera.main;var position=camera.transform.position;var rotation=camera.transform.rotation;
var perf=Resources.FindObjectsOfTypeAll<Mavis.WorldPerformanceManager>().First(p=>p.gameObject.scene.IsValid());
var next=perf.GetType().GetField("nextUpdate",flags);var late=perf.GetType().GetMethod("LateUpdate",flags);
var refresh=perf.GetType().GetMethod("RefreshFoliage",flags);
var foliage=((System.Collections.IEnumerable)perf.GetType().GetField("foliage",flags).GetValue(perf)).Cast<object>().ToArray();
if(foliage.Length<1000)throw new System.Exception("World foliage cache is not ready; wait until additive loading completes");
object Get(object item,string name)=>item.GetType().GetField(name).GetValue(item);
var results=new System.Collections.Generic.List<object>();
GameObject warningObject=null;
try
{
    Time.timeScale=0;
    foreach(var point in new[]{new Vector3(348.89f,7.03f,294.81f),new Vector3(250,48,390),new Vector3(150,55,650),new Vector3(10000,10000,10000),position})
    {
        camera.transform.position=point;var times=new double[40];long allocated=0;
        for(int i=0;i<45;i++)
        {
            long bytes=System.GC.GetAllocatedBytesForCurrentThread();var watch=System.Diagnostics.Stopwatch.StartNew();refresh.Invoke(perf,new object[]{point});watch.Stop();
            if(i>=5){times[i-5]=watch.Elapsed.TotalMilliseconds;allocated+=System.GC.GetAllocatedBytesForCurrentThread()-bytes;}
        }
        int expected=0;
        foreach(var item in foliage)
        {
            var r=(MeshRenderer)Get(item,"renderer");if(!r)continue;
            var bounds=(Bounds)Get(item,"bounds");float squared=bounds.SqrDistance(point);
            bool grass=(bool)Get(item,"grass"),legacy=(bool)Get(item,"legacy"),batchable=(bool)Get(item,"batchable");
            float cutoff=grass?110:legacy?260:550;
            bool hidden=(bool)Get(item,"forced")||(bool)Get(item,"duplicate")||squared>cutoff*cutoff;
            if(r.forceRenderingOff!=(hidden||batchable))throw new System.Exception("Foliage visibility changed: "+r.name);
            if(hidden)continue;
            if(batchable&&r.enabled&&r.gameObject.activeInHierarchy)expected++;
            var detail=(Mavis.FoliageMeshLibrary.Entry)Get(item,"detail");var filter=(MeshFilter)Get(item,"filter");
            if(detail!=null)
            {
                var wanted=detail.fullDetailDistance>0&&squared<detail.fullDetailDistance*detail.fullDetailDistance?
                    detail.close!=null?detail.close:(Mesh)Get(item,"original"):squared>(grass?28*28:65*65)?detail.far:detail.near;
                if(wanted&&filter.sharedMesh!=wanted)throw new System.Exception("Foliage detail changed: "+r.name);
            }
        }
        int actual=0;foreach(var batch in (System.Collections.IEnumerable)perf.GetType().GetField("activeGrassBatches",flags).GetValue(perf))actual+=(int)Get(batch,"count");
        if(actual!=expected)throw new System.Exception("Grass coverage changed: "+actual+" vs "+expected);
        System.Array.Sort(times);results.Add(new{kind="foliage-refresh",position=point.ToString(),meanMs=times.Average(),p95Ms=times[38],bytesPerRefresh=allocated/40,instances=actual});
    }
    warningObject=new GameObject("Temporary warning performance benchmark");
    var warning=warningObject.AddComponent<Mavis.BossAttackWarning>();
    var geometry=typeof(Mavis.BossAttackWarning).GetField("nextGeometry",flags);
    var center=new Vector3(348,5,310);
    foreach(string kind in new[]{"circle","sector","lane"})
    {
        var times=new double[100];long allocated=0;
        for(int i=0;i<110;i++)
        {
            geometry.SetValue(warning,float.NegativeInfinity);
            long bytes=System.GC.GetAllocatedBytesForCurrentThread();var watch=System.Diagnostics.Stopwatch.StartNew();
            if(kind=="circle")warning.Circle(center,4.3f,2);
            else if(kind=="sector")warning.Sector(center,Vector3.forward,8,110,2);
            else warning.Lane(center,center+Vector3.forward*30,2.6f,2);
            watch.Stop();if(i>=10){times[i-10]=watch.Elapsed.TotalMilliseconds;allocated+=System.GC.GetAllocatedBytesForCurrentThread()-bytes;}
            var line=warning.GetComponentInChildren<LineRenderer>();
            if(!line.enabled||line.positionCount!=(kind=="circle"?65:kind=="sector"?67:5))throw new System.Exception("Warning outline changed: "+kind);
            for(int p=0;p<line.positionCount;p++)if(float.IsNaN(line.GetPosition(p).y))throw new System.Exception("Invalid warning ground projection");
        }
        System.Array.Sort(times);results.Add(new{kind="warning-"+kind,meanMs=times.Average(),p95Ms=times[95],bytesPerRefresh=allocated/100});
    }
}
finally
{
    if(warningObject)UnityEngine.Object.DestroyImmediate(warningObject);
    camera.transform.SetPositionAndRotation(position,rotation);next.SetValue(perf,0f);late.Invoke(perf,null);Time.timeScale=oldScale;
}
System.IO.File.WriteAllText("Temp/Smoothness-"+label+".json",Newtonsoft.Json.JsonConvert.SerializeObject(new{label,managed=foliage.Length,checksPassed=true,results},Newtonsoft.Json.Formatting.Indented));
return Newtonsoft.Json.JsonConvert.SerializeObject(results);

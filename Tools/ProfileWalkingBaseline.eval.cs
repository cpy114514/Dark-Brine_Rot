if(!Application.isPlaying)throw new System.Exception("Play mode required");
var oldRate=Application.targetFrameRate;var oldSync=QualitySettings.vSyncCount;
Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var boss=UnityEngine.Object.FindFirstObjectByType<Mavis.BombardinoBoss>();bool bossEnabled=boss&&boss.enabled;
var world=UnityEngine.Object.FindFirstObjectByType<Mavis.WorldPerformanceManager>();bool worldEnabled=world&&world.enabled;
var managed=new System.Collections.Generic.List<(Renderer renderer,bool forced)>();
if(world)
{
    var list=(System.Collections.IEnumerable)typeof(Mavis.WorldPerformanceManager).GetField("foliage",flags).GetValue(world);
    foreach(var item in list){var r=(Renderer)item.GetType().GetField("renderer").GetValue(item);if(r)managed.Add((r,r.forceRenderingOff));}
}
var names=new[]{"CPU Main Thread Frame Time","CPU Render Thread Frame Time","Main Thread","BehaviourUpdate","LateBehaviourUpdate","Physics.Simulate","Physics.SyncTransforms","Physics.RaycastNonAlloc","Physics.RaycastAll","GC Allocated In Frame","Gfx.WaitForPresentOnGfxThread","Gfx.WaitForRenderThread","RenderPipelineManager.DoRenderLoop_Internal"};
var handles=new System.Collections.Generic.List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(handles);
var counters=new System.Collections.Generic.Dictionary<string,Unity.Profiling.ProfilerRecorder>();
foreach(var h in handles)
{
    var d=Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h);
    if(!names.Contains(d.Name)||counters.ContainsKey(d.Name))continue;
    var r=Unity.Profiling.ProfilerRecorder.StartNew(d.Category,d.Name,1);
    if(r.Valid)counters.Add(d.Name,r);
}
var labels=new[]{"baseline","crocodile-script-off","foliage-rendering-off","baseline-restored"};
var reports=new System.Collections.Generic.List<object>();
var frames=new System.Collections.Generic.List<double>();
var samples=counters.Keys.ToDictionary(k=>k,k=>new System.Collections.Generic.List<double>());
int stage=0,lastFrame=-1,warmup=0;double batches=0,triangles=0,gpu=0;int gpuSamples=0;
var timing=new FrameTiming[1];double started=UnityEditor.EditorApplication.timeSinceStartup;
System.Action restore=()=>
{
    if(boss)boss.enabled=bossEnabled;
    foreach(var item in managed)if(item.renderer)item.renderer.forceRenderingOff=item.forced;
    if(world)world.enabled=worldEnabled;
    Application.targetFrameRate=oldRate;QualitySettings.vSyncCount=oldSync;
    foreach(var r in counters.Values)r.Dispose();
};
UnityEditor.EditorApplication.CallbackFunction tick=null;
tick=()=>
{
    try
    {
        if(!Application.isPlaying){UnityEditor.EditorApplication.update-=tick;restore();return;}
        if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
        FrameTimingManager.CaptureFrameTimings();
        if(warmup++<15)return;
        frames.Add(Time.unscaledDeltaTime*1000);batches+=UnityEditor.UnityStats.batches;triangles+=UnityEditor.UnityStats.triangles;
        foreach(var c in counters)samples[c.Key].Add(c.Value.LastValue);
        if(FrameTimingManager.GetLatestTimings(1,timing)>0&&timing[0].gpuFrameTime>0){gpu+=timing[0].gpuFrameTime;gpuSamples++;}
        if(UnityEditor.EditorApplication.timeSinceStartup-started<6||frames.Count<30)return;
        var sorted=frames.OrderBy(x=>x).ToArray();
        reports.Add(new{stage=labels[stage],frames=frames.Count,frameMs=frames.Average(),p95Ms=sorted[(int)((sorted.Length-1)*.95)],batches=batches/frames.Count,triangles=triangles/frames.Count,gpuMs=gpuSamples>0?gpu/gpuSamples:0,markers=samples.Select(s=>new{name=s.Key,average=s.Value.Average(),p95=s.Value.OrderBy(v=>v).ElementAt((int)((s.Value.Count-1)*.95))}).ToArray()});
        System.IO.File.WriteAllText("Temp/WalkingPerformanceProfile.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{completed=stage==3,reports},Newtonsoft.Json.Formatting.Indented));
        stage++;
        if(stage==labels.Length){UnityEditor.EditorApplication.update-=tick;restore();return;}
        if(stage==1&&boss)boss.enabled=false;
        if(stage==2)
        {
            if(boss)boss.enabled=bossEnabled;
            if(world)world.enabled=false;
            foreach(var item in managed)if(item.renderer)item.renderer.forceRenderingOff=true;
        }
        if(stage==3)
        {
            foreach(var item in managed)if(item.renderer)item.renderer.forceRenderingOff=item.forced;
            if(world)world.enabled=worldEnabled;
        }
        frames.Clear();foreach(var s in samples.Values)s.Clear();batches=triangles=gpu=0;gpuSamples=0;warmup=0;started=UnityEditor.EditorApplication.timeSinceStartup;
    }
    catch(System.Exception ex)
    {
        UnityEditor.EditorApplication.update-=tick;restore();
        System.IO.File.WriteAllText("Temp/WalkingPerformanceProfile-error.txt",ex.ToString());
    }
};
UnityEditor.EditorApplication.update+=tick;
return "Sampling four six-second stages without changing saved scenes; output Temp/WalkingPerformanceProfile.json";

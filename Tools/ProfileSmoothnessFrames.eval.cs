if(!Application.isPlaying)throw new System.Exception("Play mode required");
var source=Camera.main;var oldRate=Application.targetFrameRate;var oldSync=QualitySettings.vSyncCount;
var go=new GameObject("Temporary smoothness frame camera");var camera=go.AddComponent<Camera>();camera.CopyFrom(source);
var data=source.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
if(data)UnityEditor.EditorUtility.CopySerialized(data,go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>());
source.enabled=false;source.tag="Untagged";go.tag="MainCamera";
var player=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerHealth>();player.GrantProtection(1000);
if(!player.GetComponent<Mavis.GameSaveExcluded>())player.gameObject.AddComponent<Mavis.GameSaveExcluded>();
var movement=player.GetComponent<ThirdPersonPlayerController>();bool movementEnabled=movement.enabled;movement.enabled=false;
var arrival=player.GetComponent<FirstIslandArrival>();if(arrival){arrival.StopAllCoroutines();arrival.enabled=false;}
var playerPosition=player.transform.position;var boss=UnityEngine.Object.FindFirstObjectByType<Mavis.BombardinoBoss>();
var ground=boss.Ground(boss.transform.position);
Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;
var labels=new[]{"dense-foliage-moving-view","crocodile-combat"};
var cpu=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,"CPU Main Thread Frame Time",1);
var gc=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory,"GC Allocated In Frame",1);
var samples=new System.Collections.Generic.List<double>();var cpuSamples=new System.Collections.Generic.List<double>();var gcSamples=new System.Collections.Generic.List<double>();
var reports=new System.Collections.Generic.List<object>();var timings=new FrameTiming[1];double gpu=0;int gpuCount=0;
int stage=0,frame=-1,warmup=0;double started=UnityEditor.EditorApplication.timeSinceStartup;
System.Action restore=()=>{if(go)UnityEngine.Object.DestroyImmediate(go);if(source){source.enabled=true;source.tag="MainCamera";}if(player)player.transform.position=playerPosition;if(movement)movement.enabled=movementEnabled;Application.targetFrameRate=oldRate;QualitySettings.vSyncCount=oldSync;cpu.Dispose();gc.Dispose();};
UnityEditor.EditorApplication.CallbackFunction tick=null;
tick=()=>
{
    try
    {
        if(!Application.isPlaying){UnityEditor.EditorApplication.update-=tick;restore();return;}
        if(frame==Time.frameCount)return;frame=Time.frameCount;
        float elapsed=(float)(UnityEditor.EditorApplication.timeSinceStartup-started);
        if(stage==0){camera.transform.position=new Vector3(250+elapsed*3,48,390);camera.transform.rotation=Quaternion.LookRotation(new Vector3(-100,-6,200));}
        else{camera.transform.position=ground+new Vector3(25,35,-60);camera.transform.LookAt(ground+Vector3.up*20);}
        FrameTimingManager.CaptureFrameTimings();if(warmup++<30)return;
        samples.Add(Time.unscaledDeltaTime*1000);cpuSamples.Add(cpu.LastValue/1e6);gcSamples.Add(gc.LastValue);
        if(FrameTimingManager.GetLatestTimings(1,timings)>0&&timings[0].gpuFrameTime>0){gpu+=timings[0].gpuFrameTime;gpuCount++;}
        if(elapsed<(stage==0?7:17))return;
        var sorted=samples.OrderBy(x=>x).ToArray();reports.Add(new{label=labels[stage],frames=samples.Count,frameMs=samples.Average(),p95Ms=sorted[(int)((sorted.Length-1)*.95)],cpuMs=cpuSamples.Average(),gpuMs=gpuCount>0?gpu/gpuCount:0,gcBytesPerFrame=gcSamples.Average()});
        System.IO.File.WriteAllText("Temp/SmoothnessFrames-after.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{completed=stage==1,reports},Newtonsoft.Json.Formatting.Indented));
        if(stage==1){UnityEditor.EditorApplication.update-=tick;restore();return;}
        stage=1;player.transform.position=ground+Vector3.up*.2f;Physics.SyncTransforms();
        samples.Clear();cpuSamples.Clear();gcSamples.Clear();warmup=0;gpu=0;gpuCount=0;started=UnityEditor.EditorApplication.timeSinceStartup;
    }
    catch(System.Exception ex){UnityEditor.EditorApplication.update-=tick;restore();System.IO.File.WriteAllText("Temp/SmoothnessFrames-error.txt",ex.ToString());}
};
UnityEditor.EditorApplication.update+=tick;
return "Sampling a moving forest view and 17 seconds of crocodile combat; all temporary camera/frame settings restore automatically";

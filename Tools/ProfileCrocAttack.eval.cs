if(!Application.isPlaying)throw new System.Exception("Play Mode required");
Time.timeScale=1;
var boss=UnityEngine.Object.FindFirstObjectByType<Mavis.BombardinoBoss>();var hp=boss.GetComponent<Mavis.Health>();
var player=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerHealth>();player.GrantProtection(100);
var motion=player.GetComponent<ThirdPersonPlayerController>();bool oldEnabled=motion.enabled;motion.enabled=false;
var attack=player.GetComponent<Mavis.SahurAttack>();
var camera=Camera.main;var ground=boss.Ground(boss.transform.position);
player.transform.position=ground+new Vector3(0,.1f,-6);player.transform.rotation=Quaternion.identity;
camera.transform.position=ground+new Vector3(23,16,-34);camera.transform.LookAt(ground+Vector3.up*10);
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
typeof(Mavis.BombardinoBoss).GetMethod("SetState",flags).Invoke(boss,new object[]{Mavis.BombardinoBoss.State.Exposed});
typeof(Mavis.BombardinoBoss).GetField("age",flags).SetValue(boss,-100f);
Physics.SyncTransforms();
var cpu=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,"CPU Main Thread Frame Time",1);
var render=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,"CPU Render Thread Frame Time",1);
var gpu=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,"GPU Frame Time",1);
var sync=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Physics,"Physics.SyncTransforms",1);
var idle=new System.Collections.Generic.List<double>();var attacking=new System.Collections.Generic.List<double>();var gpuTimes=new System.Collections.Generic.List<double>();var syncTimes=new System.Collections.Generic.List<double>();
float start=Time.time,lastAttack=-100;int frames=0;float oldHP=hp.currentHealth;
UnityEditor.EditorApplication.CallbackFunction tick=null;tick=()=>{
 try{
    if(!Application.isPlaying||!boss){UnityEditor.EditorApplication.update-=tick;cpu.Dispose();render.Dispose();gpu.Dispose();sync.Dispose();return;}
    frames++;double ms=cpu.LastValue/1e6;double g=gpu.LastValue/1e6;double s=sync.LastValue/1e6;
    if(frames>10){if(Time.time-start<1.8f)idle.Add(ms);else attacking.Add(ms);gpuTimes.Add(g);syncTimes.Add(s);}
    if(Time.time-start>=1.8f&&Time.time-lastAttack>.85f){typeof(Mavis.SahurAttack).GetMethod("StartLightAttack",flags).Invoke(attack,null);lastAttack=Time.time;}
    if(Time.time-start>5.5f){UnityEditor.EditorApplication.update-=tick;var lines=new[]{"Scale="+boss.transform.localScale,"Frames="+frames,"Idle CPU avg ms="+(idle.Count>0?idle.Average():0),"Attack CPU avg ms="+(attacking.Count>0?attacking.Average():0),"Attack CPU max ms="+(attacking.Count>0?attacking.Max():0),"GPU avg ms="+(gpuTimes.Count>0?gpuTimes.Average():0),"Physics sync avg ms="+(syncTimes.Count>0?syncTimes.Average():0),"Damage dealt="+(oldHP-hp.currentHealth),"Mesh vertices="+boss.visual.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount};System.IO.File.WriteAllLines("ProjectRepairBackups/CrocHitPerformance-20261006/frame-profile-latest.txt",lines);Debug.Log(string.Join("\n",lines));cpu.Dispose();render.Dispose();gpu.Dispose();sync.Dispose();motion.enabled=oldEnabled;}
    else UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
 }catch(System.Exception ex){UnityEditor.EditorApplication.update-=tick;cpu.Dispose();render.Dispose();gpu.Dispose();sync.Dispose();motion.enabled=oldEnabled;Debug.LogException(ex);}
};UnityEditor.EditorApplication.update+=tick;UnityEditor.EditorApplication.QueuePlayerLoopUpdate();return "Sampling idle vs real attack frames at the current 3x scale for 5.5 seconds";

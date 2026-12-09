if(!Application.isPlaying)throw new System.Exception("Play required");
foreach(var wave in UnityEngine.Object.FindObjectsByType<Mavis.NailongGroundSlam>(FindObjectsSortMode.None))wave.gameObject.SetActive(false);
var player=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerHealth>();var move=player.GetComponent<ThirdPersonPlayerController>();
move.enabled=true;move.ExternalMovementLock=false;move.ExternalControlLock=false;
player.GetComponent<Mavis.SahurAttack>().enabled=true;
move.RestoreSavedPose(new Vector3(6,503.5f,0),Quaternion.identity);Physics.SyncTransforms();
var body=player.GetComponent<CharacterController>();player.transform.position+=Vector3.up*(500.02f-body.bounds.min.y);Physics.SyncTransforms();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
typeof(Mavis.PlayerHealth).GetField("protectedUntil",flags).SetValue(player,0f);player.currentHealth=100;
var source=UnityEngine.Object.FindFirstObjectByType<Mavis.NailongAttack>();
var go=new GameObject("Live jump sonar verification");go.transform.position=new Vector3(0,500,0);
var sonar=go.AddComponent<Mavis.NailongGroundSlam>();sonar.Initialize(source,12,3,1,2.4f,.4f);
var triggered=new bool[3];int frames=0,lastFrame=-1,jumpPresses=0;float peak=0;
float startTime=Time.time;double wallStart=UnityEditor.EditorApplication.timeSinceStartup;
Cursor.lockState=CursorLockMode.Locked;Time.timeScale=1;
UnityEditor.EditorApplication.CallbackFunction tick=null;
tick=()=>
{
    try
    {
        if(!Application.isPlaying){UnityEditor.EditorApplication.update-=tick;return;}
        if(Time.frameCount==lastFrame){UnityEditor.EditorApplication.QueuePlayerLoopUpdate();return;}
        lastFrame=Time.frameCount;frames++;
        float elapsed=Time.time-startTime;bool press=false;
        for(int i=0;i<3;i++)if(!triggered[i] && elapsed>=.78f+i){triggered[i]=true;press=true;jumpPresses++;}
        if(UnityEngine.InputSystem.Keyboard.current!=null)
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,
                press?new UnityEngine.InputSystem.LowLevel.KeyboardState(GameInputSettings.Get(GameInputSettings.Action.Jump)):
                new UnityEngine.InputSystem.LowLevel.KeyboardState());
        peak=Mathf.Max(peak,body.bounds.min.y-500);
        if(elapsed<3.6f && UnityEditor.EditorApplication.timeSinceStartup-wallStart<12){UnityEditor.EditorApplication.QueuePlayerLoopUpdate();return;}
        UnityEditor.EditorApplication.update-=tick;
        if(UnityEngine.InputSystem.Keyboard.current!=null)UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState());
        bool passed=jumpPresses==3 && player.currentHealth==100 && sonar && sonar.JumpDodges==3 && sonar.DamageHits==0 && peak>.7f;
        var report=(passed?"PASS ":"FAIL ")+"Actual jump inputs="+jumpPresses+"; dodged rings="+(sonar?sonar.JumpDodges:-1)+
            "; damage hits="+(sonar?sonar.DamageHits:-1)+"; HP="+player.currentHealth+"; peak foot clearance="+peak.ToString("F2")+
            " m; game frames="+frames+"; elapsed="+elapsed.ToString("F2")+" s";
        System.IO.File.WriteAllText("ProjectRepairBackups/NailongSonar-20261007/live-jumps.txt",report);
        if(sonar)sonar.gameObject.SetActive(false);move.ExternalMovementLock=true;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;
    }
    catch(System.Exception error)
    {
        UnityEditor.EditorApplication.update-=tick;
        if(UnityEngine.InputSystem.Keyboard.current!=null)UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState());
        Time.timeScale=0;
        System.IO.File.WriteAllText("ProjectRepairBackups/NailongSonar-20261007/live-jumps.txt","FAIL "+error);
    }
};
UnityEditor.EditorApplication.update+=tick;
return "Started three actual player jumps timed against travelling sonar rings";

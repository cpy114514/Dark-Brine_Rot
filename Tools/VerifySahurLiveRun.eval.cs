if(!Application.isPlaying)throw new System.Exception("Play required");
var player=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerHealth>();
var move=player.GetComponent<ThirdPersonPlayerController>();var animator=player.GetComponent<Mavis.SahurAttack>().animator;
move.ExternalMovementLock=false;move.ExternalControlLock=false;move.enabled=true;
Cursor.lockState=CursorLockMode.Locked;Time.timeScale=1;Physics.SyncTransforms();
var controller=animator.runtimeAnimatorController;
var start=player.transform.position;var started=UnityEditor.EditorApplication.timeSinceStartup;
int frames=0,phases=0,swingFrames=0;float lastPhase=-1,minSpeed=float.PositiveInfinity,maxSpeed=0;
int lastGameFrame=-1;
Vector3 lastHand=player.transform.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.RightHand).position);
UnityEditor.EditorApplication.CallbackFunction tick=null;
tick=()=>
{
    try
    {
        if(!Application.isPlaying){UnityEditor.EditorApplication.update-=tick;return;}
        if(Time.frameCount==lastGameFrame){UnityEditor.EditorApplication.QueuePlayerLoopUpdate();return;}
        lastGameFrame=Time.frameCount;
        if(UnityEngine.InputSystem.Keyboard.current!=null)
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,
                new UnityEngine.InputSystem.LowLevel.KeyboardState(GameInputSettings.Get(GameInputSettings.Action.Forward),GameInputSettings.Get(GameInputSettings.Action.Sprint)));
        frames++;
        float speed=animator.GetFloat("Speed");maxSpeed=Mathf.Max(maxSpeed,speed);
        if(frames>8)
        {
            minSpeed=Mathf.Min(minSpeed,speed);
            float phase=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            if(phase>lastPhase+.00001f)phases++;lastPhase=phase;
            var hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
            var relativeHand=player.transform.InverseTransformPoint(hand.position);
            if(Vector3.Distance(relativeHand,lastHand)>.00001f)swingFrames++;lastHand=relativeHand;
        }
        if(animator.runtimeAnimatorController!=controller)throw new System.Exception("Animator controller changed in live run");
        if(frames<90 && UnityEditor.EditorApplication.timeSinceStartup-started<5){UnityEditor.EditorApplication.QueuePlayerLoopUpdate();return;}
        UnityEditor.EditorApplication.update-=tick;
        if(UnityEngine.InputSystem.Keyboard.current!=null)
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState());
        float travelled=Vector3.Distance(start,player.transform.position);
        var report="Live frames="+frames+"; phase-advancing frames="+phases+"; moving-hand frames="+swingFrames+"; speed="+minSpeed+".."+maxSpeed+"; travel="+travelled;
        bool passed=frames>20&&phases>10&&swingFrames>10&&maxSpeed>move.moveSpeed&&travelled>2;
        System.IO.File.WriteAllText("ProjectRepairBackups/SahurFingerRig-20261007/live-run.txt",(passed?"PASS ":"FAIL ")+report);
        move.ExternalMovementLock=true;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;
    }
    catch(System.Exception error)
    {
        UnityEditor.EditorApplication.update-=tick;
        if(UnityEngine.InputSystem.Keyboard.current!=null)
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState());
        System.IO.File.WriteAllText("ProjectRepairBackups/SahurFingerRig-20261007/live-run.txt","FAIL "+error);
        Time.timeScale=0;move.ExternalMovementLock=true;
    }
};
UnityEditor.EditorApplication.update+=tick;
return "Started short live run verification with normal player input, physics and Animator updates.";

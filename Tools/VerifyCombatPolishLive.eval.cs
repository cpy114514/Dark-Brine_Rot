if(!Application.isPlaying)throw new System.Exception("Play required");
var player=UnityEngine.Object.FindFirstObjectByType<Mavis.PlayerHealth>();
var move=player.GetComponent<ThirdPersonPlayerController>();var attack=player.GetComponent<Mavis.SahurAttack>();
var animator=attack.animator;var weapons=player.GetComponent<Mavis.SahurWeaponLoadout>();
move.enabled=attack.enabled=animator.enabled=weapons.enabled=true;
move.ExternalMovementLock=false;move.ExternalControlLock=false;
move.RestoreSavedPose(new Vector3(0,503.5f,0),Quaternion.identity);
var body=player.GetComponent<CharacterController>();body.enabled=true;Physics.SyncTransforms();
player.transform.position+=Vector3.up*(500.04f-body.bounds.min.y);Physics.SyncTransforms();
Cursor.lockState=CursorLockMode.Locked;Time.timeScale=1;
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var controller=animator.runtimeAnimatorController;Vector3 start=player.transform.position;
int frames=0,lastFrame=-1,advancing=0,movingHand=0;float lastPhase=-1,maxSpeed=0;
bool attackStarted=false,cancelled=false;float cancelTime=0;
Vector3 lastHand=player.transform.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.RightHand).position);
double began=UnityEditor.EditorApplication.timeSinceStartup;
UnityEditor.EditorApplication.CallbackFunction tick=null;
tick=()=>
{
    try
    {
        if(!Application.isPlaying){UnityEditor.EditorApplication.update-=tick;return;}
        if(Time.frameCount==lastFrame){UnityEditor.EditorApplication.QueuePlayerLoopUpdate();return;}
        lastFrame=Time.frameCount;frames++;
        var forward=GameInputSettings.Get(GameInputSettings.Action.Forward);
        var sprint=GameInputSettings.Get(GameInputSettings.Action.Sprint);
        var left=GameInputSettings.Get(GameInputSettings.Action.Left);
        if(UnityEngine.InputSystem.Keyboard.current!=null)
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,
                frames>=28 && frames<=40?new UnityEngine.InputSystem.LowLevel.KeyboardState(forward,sprint,left):
                new UnityEngine.InputSystem.LowLevel.KeyboardState(forward,sprint));
        if(frames==20)
        {
            typeof(Mavis.SahurAttack).GetMethod("StartComboStage",flags).Invoke(attack,new object[]{0});
            attackStarted=attack.IsCombatMotionActive;
        }
        if(frames==28)cancelTime=Time.time;
        if(frames>=29 && frames<=32 && !attack.IsCombatMotionActive)cancelled=true;
        float speed=animator.GetFloat("Speed");maxSpeed=Mathf.Max(maxSpeed,speed);
        if(frames>40)
        {
            float phase=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            if(phase>lastPhase+.00001f)advancing++;lastPhase=phase;
            Vector3 hand=player.transform.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.RightHand).position);
            if(Vector3.Distance(hand,lastHand)>.00001f)movingHand++;lastHand=hand;
        }
        if(animator.runtimeAnimatorController!=controller)throw new System.Exception("Locomotion graph changed while running");
        if(frames<90 && UnityEditor.EditorApplication.timeSinceStartup-began<8){UnityEditor.EditorApplication.QueuePlayerLoopUpdate();return;}
        UnityEditor.EditorApplication.update-=tick;
        if(UnityEngine.InputSystem.Keyboard.current!=null)UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState());
        float travel=Vector3.Distance(start,player.transform.position);
        bool passed=frames>=50 && attackStarted && cancelled && advancing>10 && movingHand>10 && maxSpeed>move.moveSpeed && travel>3;
        var report=(passed?"PASS ":"FAIL ")+"Live game frames="+frames+"; attack started="+attackStarted+"; WASD cancelled="+cancelled+
            "; locomotion phase advancing="+advancing+"; moving hand frames="+movingHand+"; sprint speed="+maxSpeed.ToString("F2")+"; travel="+travel.ToString("F2")+" m";
        System.IO.File.WriteAllText("ProjectRepairBackups/CombatPolish-20261007/live-movement.txt",report);
        Time.timeScale=0;move.ExternalMovementLock=true;Cursor.lockState=CursorLockMode.None;
    }
    catch(System.Exception error)
    {
        UnityEditor.EditorApplication.update-=tick;
        if(UnityEngine.InputSystem.Keyboard.current!=null)UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState());
        Time.timeScale=0;
        System.IO.File.WriteAllText("ProjectRepairBackups/CombatPolish-20261007/live-movement.txt","FAIL "+error);
    }
};
UnityEditor.EditorApplication.update+=tick;
return "Started live twin-blade sprint, attack cancellation, and continuous animation verification";

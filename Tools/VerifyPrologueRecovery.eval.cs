// Run in a disposable Story1 Play session. Does not write scenes or animation assets.
if(!Application.isPlaying)throw new System.InvalidOperationException("Story1 Play Mode required");
var output=System.IO.Path.Combine(Application.dataPath,"../Temp/PrologueFix-20261020/recovery-regression.json");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var checks=new System.Collections.Generic.List<string>();
Story1WreckBattle battle=null;ThirdPersonPlayerController player=null;
var definition=Resources.Load<Story1EncounterDefinition>("Encounter/v006/EncounterDefinition");
var originalBeats=definition.beats;
int stage=0,lastFrame=-1;double started=UnityEditor.EditorApplication.timeSinceStartup,stageAt=started;
Vector3 movementStart=Vector3.zero;
UnityEditor.EditorApplication.CallbackFunction tick=null;
void Check(bool condition,string label){if(!condition)throw new System.Exception(label);checks.Add(label);}
void Input(params UnityEngine.InputSystem.Key[] keys)
{
    if(UnityEngine.InputSystem.Keyboard.current!=null)
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState(keys));
}
void Restored(string label)
{
    Check(battle.FinaleRecoveryAvailable && battle.CurrentPhase==Story1WreckBattle.Phase.Fighting,label+": recovery state");
    Check(player.enabled && player.GetComponent<CharacterController>().enabled && !player.ExternalControlLock && !player.ExternalMovementLock,label+": controller restored");
    Check(player.GetComponent<Mavis.SahurAttack>().enabled && !player.GetComponent<Mavis.SahurAttack>().CinematicHandoffPending && player.GetComponent<Mavis.SahurBoomerang>().enabled,label+": combat restored");
    Check(player.Motion.Owner==null,label+": cinematic ownership released");
}
tick=()=>
{
    try
    {
        if(!Application.isPlaying)throw new System.Exception("Play stopped during regression");
        double now=UnityEditor.EditorApplication.timeSinceStartup;
        if(now-started>180)throw new System.Exception("Regression timeout");
        if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
        if(stage==0)
        {
            battle=UnityEngine.Object.FindFirstObjectByType<Story1WreckBattle>();
            if(battle==null || battle.CurrentPhase!=Story1WreckBattle.Phase.Fighting)return;
            player=UnityEngine.Object.FindFirstObjectByType<ThirdPersonPlayerController>();
            Check(Story1WreckFinale.MissingResources(player.CharacterAnimator).Length==0,"Installed finale preflight passes");
            var bad=(Story1EncounterBeat[])originalBeats.Clone();bad[0].clip="RegressionMissingAnimation_v999";
            try
            {
                definition.beats=bad;
                Check(Story1WreckFinale.MissingResources(player.CharacterAnimator).Contains("RegressionMissingAnimation_v999"),"Missing timeline resource detected before handoff");
                typeof(Story1WreckBattle).GetMethod("BeginFinale",flags).Invoke(battle,null);
                Restored("Missing animation");
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../Temp/PrologueFix-20261020/recovery-prompt.png"));
            }
            finally{definition.beats=originalBeats;}
            movementStart=player.transform.position;stage=1;stageAt=now;
        }
        else if(stage==1)
        {
            Input(now-stageAt<.35?new[]{GameInputSettings.Get(GameInputSettings.Action.Forward)}:new UnityEngine.InputSystem.Key[0]);
            if(now-stageAt<.6)return;
            Check(Vector3.Distance(movementStart,player.transform.position)>.05f,"Movement responds after failed handoff");
            Input(UnityEngine.InputSystem.Key.R);
            stage=2;stageAt=now;
        }
        else if(stage==2)
        {
            Input();
            if(now-stageAt<.6)return;
            Check(!battle.FinaleRecoveryAvailable && battle.Finale!=null && battle.CurrentPhase==Story1WreckBattle.Phase.Finale,"R input retries the real finale");
            // Expire only the watchdog, without changing animation or story clocks.
            typeof(Story1WreckBattle).GetField("phaseAge",flags).SetValue(battle,121f);
            stage=3;stageAt=now;
        }
        else if(stage==3)
        {
            if(now-stageAt<.4)return;
            Restored("Expired asynchronous preparation");
            Check(battle.Finale==null,"Partial film released after watchdog");
            var field=typeof(Story1WreckBattle).GetField("sharkAnimator",flags);var shark=field.GetValue(battle);
            try
            {
                field.SetValue(battle,null);
                Check(!battle.RetryFinale(),"Unexpected initialization exception caught after control handoff");
                Restored("Unexpected initialization exception");
            }
            finally{field.SetValue(battle,shark);}
            stage=4;stageAt=now;
        }
        else if(stage==4)
        {
            if(now-stageAt<.4)return;
            Input(UnityEngine.InputSystem.Key.Enter);stage=5;stageAt=now;
        }
        else if(stage==5)
        {
            Input();
            var arrival=UnityEngine.Object.FindFirstObjectByType<FirstIslandArrival>();
            if(arrival==null || !arrival.IsAwake)return;
            var actor=arrival.GetComponent<ThirdPersonPlayerController>();
            Check(actor.gameObject.scene.path=="Assets/Scenes/First Island/Gameplay.unity" && actor.enabled && !actor.ExternalControlLock,"Enter recovery route loads island and returns controls");
            UnityEditor.EditorApplication.update-=tick;
            System.IO.File.WriteAllText(output,Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=true,checks},Newtonsoft.Json.Formatting.Indented));
        }
    }
    catch(System.Exception error)
    {
        definition.beats=originalBeats;Input();UnityEditor.EditorApplication.update-=tick;
        System.IO.File.WriteAllText(output,Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=false,checks,error=error.ToString()},Newtonsoft.Json.Formatting.Indented));
    }
};
UnityEditor.EditorApplication.update+=tick;
return "Scheduled missing-resource, movement recovery, retry, watchdog, unexpected-init and Enter-to-shore regressions";

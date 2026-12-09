// Fixed gameplay-camera comparisons in a disposable Play session, not a playthrough.
if(!Application.isPlaying)throw new System.Exception("Play Mode required");
string label=UnityEditor.SessionState.GetString("CombatGrass.CaptureLabel","before");
string folder=System.IO.Path.Combine(Application.dataPath,"../Temp/CombatReadability-20261020");
var centers=new[]{new Vector3(238.95f,0,498.18f),new Vector3(18,0,868),new Vector3(108.6f,0,635.9f)};
var names=new[]{"capri","nailong","bombardino"};
int index=0,stage=0;double began=UnityEditor.EditorApplication.timeSinceStartup,at=began;
ThirdPersonPlayerController player=null;
UnityEditor.EditorApplication.CallbackFunction tick=null;
tick=()=>
{
    try
    {
        if(!Application.isPlaying){UnityEditor.EditorApplication.update-=tick;return;}
        double now=UnityEditor.EditorApplication.timeSinceStartup;
        if(now-began>100)throw new System.Exception("Capture timeout");
        if(stage==0)
        {
            player=UnityEngine.Object.FindFirstObjectByType<ThirdPersonPlayerController>();
            if(player==null || !(player.GetComponent<FirstIslandArrival>()?.IsAwake??false))return;
            foreach(var ai in UnityEngine.Object.FindObjectsByType<Mavis.CappuccinoAI>(FindObjectsSortMode.None))ai.enabled=false;
            foreach(var ai in UnityEngine.Object.FindObjectsByType<Mavis.NailongAI>(FindObjectsSortMode.None))ai.enabled=false;
            foreach(var ai in UnityEngine.Object.FindObjectsByType<Mavis.BombardinoBoss>(FindObjectsSortMode.None))ai.enabled=false;
            player.GetComponent<Mavis.PlayerHealth>().GrantProtection(3600);
            player.GetComponent<FirstIslandArrival>().RestoreProgress(true,true);
            stage=1;
        }
        if(stage==1)
        {
            Time.timeScale=1;player.enabled=true;
            Vector3 point=centers[index]-Vector3.forward*12;
            var hits=Physics.RaycastAll(point+Vector3.up*300,Vector3.down,500,~0,QueryTriggerInteraction.Ignore);
            var ground=hits.Where(h=>h.collider.GetComponentInParent<ProceduralIsland>()!=null).OrderByDescending(h=>h.point.y).First();
            point.y=ground.point.y+.08f-player.LowestFootWorldOffset;
            player.RestoreSavedPose(point,Quaternion.identity);player.cameraDistance=8.4f;
            player.ExternalControlLock=player.ExternalMovementLock=false;
            at=now;stage=2;
        }
        else if(stage==2 && now-at>.6)
        {
            Time.timeScale=0;player.enabled=false;
            var view=Camera.main;Vector3 feet=player.transform.position+Vector3.up*player.LowestFootWorldOffset;
            Vector3 focus=feet+Vector3.up*2.4f;Quaternion rotation=Quaternion.Euler(10,0,0);
            view.fieldOfView=60;view.transform.SetPositionAndRotation(focus-rotation*Vector3.forward*8.4f,rotation);
            at=now;stage=3;
        }
        else if(stage==3 && now-at>.25)
        {
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,label+"-"+names[index]+".png"));
            at=now;stage=4;
        }
        else if(stage==4 && now-at>.3)
        {
            index++;
            if(index==centers.Length)
            {
                UnityEditor.EditorApplication.update-=tick;
                System.IO.File.WriteAllText(System.IO.Path.Combine(folder,label+"-capture-done.txt"),"Captured all three fixed gameplay views; player/boss state was staged only for comparison.");
            }
            else stage=1;
        }
    }
    catch(System.Exception error)
    {
        UnityEditor.EditorApplication.update-=tick;
        System.IO.File.WriteAllText(System.IO.Path.Combine(folder,label+"-capture-error.txt"),error.ToString());
    }
};
UnityEditor.EditorApplication.update+=tick;
return "Scheduled three fixed before/after combat views";

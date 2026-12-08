using System.Collections.Generic;
using Mavis;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent, DefaultExecutionOrder(350)]
public sealed class SnowcapChairlift : MonoBehaviour
{
    [Min(.2f)] public float cableSpeed=4;
    [Min(2)] public float boardingDistance=14;
    public float seatDrop=7.8f;
    public float stationPause=12;
    public bool Riding=>rider>=0;
    readonly List<Transform> chairs=new List<Transform>();
    readonly List<float> distances=new List<float>();
    readonly List<float> initialHeadings=new List<float>();
    readonly List<Vector3> route=new List<Vector3>();
    readonly List<float> lengths=new List<float>();
    readonly List<Transform> poseBones=new List<Transform>();
    readonly List<Quaternion> poseRotations=new List<Quaternion>();
    ThirdPersonPlayerController player;
    CharacterController body;
    PlayerHealth health;
    SahurWeaponLoadout weapons;
    SahurSwimmingWeapon stick;
    Animator animator;
    Transform pelvis;
    Canvas canvas;
    GameObject card;
    Text label;
    float total,wait,reboardAt,travelSinceBoard,nextLookup;
    int rider=-1,nearest=-1;
    bool movementLock,bodyEnabled,previousStickStow,previousStickActive;
    float standingFootOffset;
    Transform oldFocus;
    Vector3 lastPassenger;
    Vector3 riderVelocity;
    float previousStation;
    public Vector3 LowerStation=>transform.TransformPoint(new Vector3(0,-68,-205));
    public Vector3 UpperStation=>transform.TransformPoint(new Vector3(0,0,0));

    void Start()
    {
        BuildRoute();
        for(int i=1;i<=10;i++)
        {
            var seat=transform.Find(i.ToString("00"));
            var clamp=transform.Find("D"+i.ToString("00"));
            if(!seat)continue;
            var rig=new GameObject("Chair "+i.ToString("00")+" carriage").transform;
            rig.SetParent(transform,false);
            rig.localPosition=seat.localPosition;
            seat.SetParent(rig,true);
            if(clamp)clamp.SetParent(rig,true);
            chairs.Add(rig);
            float nearestDistance=0,best=float.MaxValue;
            for(int n=0;n<route.Count;n++)
            {float d=(route[n]-rig.localPosition).sqrMagnitude;if(d<best){best=d;nearestDistance=lengths[n];}}
            distances.Add(nearestDistance);
            initialHeadings.Add(Heading(nearestDistance));
            // The passenger capsule cannot collide with its own moving seat.
            foreach(var collider in rig.GetComponentsInChildren<Collider>())collider.enabled=false;
        }
        wait=stationPause;
        BuildUi();
    }
    float CableHeight(float z)
    {
        float[] zs={-230,-194.7f,-171,-144.4f,-125,-94.4f,-69,-35,-10,25};
        float[] ys={-57,-57,-50.25f,-28.68f,-12.3f,1.23f,4.29f,9.03f,11.61f,11.56f};
        for(int i=1;i<zs.Length;i++)if(z<=zs[i])return Mathf.Lerp(ys[i-1],ys[i],Mathf.InverseLerp(zs[i-1],zs[i],z));
        return ys[^1];
    }
    void BuildRoute()
    {
        // Two cable lanes, with rounded terminal turns. Coordinates follow the supplied lift.
        for(int n=0;n<=128;n++){float z=Mathf.Lerp(-230,25,n/128f);route.Add(new Vector3(7.52f,CableHeight(z),z));}
        for(int n=1;n<=24;n++){float a=n/24f*Mathf.PI;route.Add(new Vector3(Mathf.Cos(a)*7.52f,11.56f,25+Mathf.Sin(a)*7.52f));}
        for(int n=1;n<=128;n++){float z=Mathf.Lerp(25,-230,n/128f);route.Add(new Vector3(-7.52f,CableHeight(z),z));}
        for(int n=1;n<24;n++){float a=n/24f*Mathf.PI;route.Add(new Vector3(-Mathf.Cos(a)*7.52f,-57,-230-Mathf.Sin(a)*7.52f));}
        lengths.Add(0);
        for(int n=1;n<route.Count;n++)lengths.Add(lengths[^1]+Vector3.Distance(route[n-1],route[n]));
        total=lengths[^1]+Vector3.Distance(route[^1],route[0]);
    }
    float Heading(float distance)
    {
        var direction=Sample(distance+.5f)-Sample(distance);
        return Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
    }
    Vector3 Sample(float distance)
    {
        distance=Mathf.Repeat(distance,total);
        int lo=0,hi=route.Count-1;
        while(lo<hi){int mid=(lo+hi+1)/2;if(lengths[mid]<=distance)lo=mid;else hi=mid-1;}
        int next=(lo+1)%route.Count;
        float end=next==0?total:lengths[next];
        return Vector3.Lerp(route[lo],route[next],Mathf.InverseLerp(lengths[lo],end,distance));
    }
    void BuildUi()
    {
        var go=new GameObject("Snowcap lift controls",typeof(RectTransform),typeof(Canvas));
        go.transform.SetParent(transform,false);
        canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=87;
        GameUITheme.Scale(canvas);
        var panel=GameUITheme.Rect(go.transform,"Lift controls",new Vector2(1,0),new Vector2(390,145));
        panel.pivot=new Vector2(1,0);panel.anchoredPosition=new Vector2(-26,130);
        GameUITheme.Image(panel,GameUITheme.Surface);
        label=GameUITheme.Label(panel,"Instructions",21,new Vector2(-178,-72),new Vector2(355,128),TextAnchor.MiddleLeft);
        card=panel.gameObject;card.SetActive(false);
    }
    void Update()
    {
        if(!player && Time.unscaledTime>=nextLookup)
        {
            nextLookup=Time.unscaledTime+1;
            player=FindFirstObjectByType<ThirdPersonPlayerController>();
            if(player){body=player.GetComponent<CharacterController>();health=player.GetComponent<PlayerHealth>();}
        }
        if(!player||!body||chairs.Count==0)return;
        bool dead=!health||health.currentHealth<=0||PlayerDeathRespawn.IsOpen;
        if(Riding&&dead)Leave(false,false);
        bool blocked=Time.timeScale<=0||PauseSettingsMenu.IsOpen||GameUITheme.ModalOpen||SecondIslandAwakening.BlocksInputFor(player)||player.ExternalControlLock;
        if(!blocked)
        {
            wait=Mathf.Max(0,wait-Time.deltaTime);
            if(wait<=0)
            for(int i=0;i<chairs.Count;i++)
            {
                var before=Sample(distances[i]);
                float slow=Mathf.SmoothStep(.25f,1,Mathf.Clamp01(Mathf.Min(Mathf.Abs(before.z-25),Mathf.Abs(before.z+230))/25));
                float delta=cableSpeed/Mathf.Max(.1f,transform.lossyScale.x)*slow*Time.deltaTime;
                distances[i]=Mathf.Repeat(distances[i]+delta,total);
                var at=Sample(distances[i]);
                chairs[i].localPosition=at;
                chairs[i].localRotation=Quaternion.Euler(0,Heading(distances[i])-initialHeadings[i],0);
                if(i==rider)
                {
                    travelSinceBoard+=delta;
                    if(travelSinceBoard>35 && (at.z>18 || at.z<-220))Leave(false,true);
                }
            }
        }
        nearest=-1;float best=boardingDistance*boardingDistance;
        if(!Riding&&!blocked&&!dead&&!player.ExternalMovementLock&&body.enabled&&Time.time>=reboardAt)
        for(int i=0;i<chairs.Count;i++)
        {
            var local=chairs[i].localPosition;
            bool atStation=local.z> -15 || local.z< -178;
            if(!atStation)continue;
            float distance=(Seat(i)-player.transform.position-Vector3.up*2).sqrMagnitude;
            if(distance<best){best=distance;nearest=i;}
        }
        bool nearby=(player.transform.position-LowerStation).sqrMagnitude<65*65 ||
            (player.transform.position-UpperStation).sqrMagnitude<65*65;
        card.SetActive(!blocked&&!dead&&(Riding||nearby));
        if(card.activeSelf)
            label.text=Riding ? "SNOWCAP CHAIRLIFT\nF  Leave the chair\nSpace  Jump off at any time\nYou step off at the next station." :
                "SNOWCAP CHAIRLIFT\n"+(nearest>=0?"F  Sit on the passing chair":"Wait beside the boarding lane.")+
                (wait>0?$"\nDeparting in {Mathf.CeilToInt(wait)}s":"\nChairs slow down at each station.");
        if(blocked||Cursor.lockState!=CursorLockMode.Locked||dead)return;
        if(Riding)
        {
            if(GameInputSettings.PressedThisFrame(GameInputSettings.Action.Jump))Leave(true,false);
            else if(GameControls.Down(GameControls.Command.Interact))Leave(false,false);
        }
        else if(nearest>=0&&GameControls.Down(GameControls.Command.Interact))Board(nearest);
    }
    Vector3 Seat(int index)=>chairs[index].TransformPoint(Vector3.down*seatDrop);
    void Board(int index)
    {
        movementLock=player.ExternalMovementLock;bodyEnabled=body.enabled;oldFocus=player.ExternalCameraFocus;
        standingFootOffset=body.bounds.min.y-player.transform.position.y;
        player.RestoreSavedPose(player.transform.position,player.transform.rotation);
        player.ExternalMovementLock=true;body.enabled=false;
        weapons=player.GetComponent<SahurWeaponLoadout>();weapons?.SetSkyboardStowed(true);
        stick=player.GetComponent<SahurSwimmingWeapon>();
        if(stick){previousStickStow=stick.SkyboardStow;stick.SkyboardStow=true;
            if(stick.stick){previousStickActive=stick.stick.gameObject.activeSelf;stick.stick.gameObject.SetActive(false);}}
        animator=player.CharacterAnimator;
        pelvis=animator&&animator.isHuman?animator.GetBoneTransform(HumanBodyBones.Hips):null;
        poseBones.Clear();poseRotations.Clear();
        if(animator&&animator.isHuman)
        {
            foreach(var bone in new[]{HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg,HumanBodyBones.LeftLowerLeg,
                HumanBodyBones.RightLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot})
            {var t=animator.GetBoneTransform(bone);if(t){poseBones.Add(t);poseRotations.Add(t.localRotation);}}
        }
        rider=index;travelSinceBoard=0;lastPassenger=Seat(index);riderVelocity=Vector3.zero;
        wait=Mathf.Max(wait,4);
        Carry();
    }
    void LateUpdate(){if(Riding&&player){Carry();}}
    void Carry()
    {
        var chair=chairs[rider];
        Vector3 forward=transform.TransformDirection(Quaternion.Euler(0,Heading(distances[rider]),0)*Vector3.forward);
        player.transform.rotation=Quaternion.LookRotation(forward,Vector3.up);
        if(animator)animator.SetFloat("Speed",0);
        if(animator&&animator.isHuman)
        {
            PoseLeg(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.LeftToes,forward);
            PoseLeg(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,HumanBodyBones.RightToes,forward);
            PoseArm(HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,forward);
            PoseArm(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,forward);
        }
        Vector3 seat=Seat(rider);
        Vector3 offset=pelvis?pelvis.position-player.transform.position:Vector3.up*3;
        player.transform.position=seat+Vector3.up*.65f+forward*1.05f-offset;
        if(Time.deltaTime>0)riderVelocity=(seat-lastPassenger)/Time.deltaTime;
        lastPassenger=seat;
    }

    void AimBone(HumanBodyBones bone,HumanBodyBones child,Vector3 direction)
    {
        var a=animator.GetBoneTransform(bone);var b=animator.GetBoneTransform(child);
        if(a&&b&&(b.position-a.position).sqrMagnitude>.0001f)
            a.rotation=Quaternion.FromToRotation(b.position-a.position,direction.normalized)*a.rotation;
    }
    void PoseLeg(HumanBodyBones thigh,HumanBodyBones calf,HumanBodyBones foot,HumanBodyBones toes,Vector3 forward)
    {
        AimBone(thigh,calf,forward+Vector3.up*.12f);
        AimBone(calf,foot,-Vector3.up+forward*.08f);
        AimBone(foot,toes,forward);
    }
    void PoseArm(HumanBodyBones arm,HumanBodyBones forearm,HumanBodyBones hand,Vector3 forward)
    {
        AimBone(arm,forearm,-Vector3.up+forward*.28f);
        AimBone(forearm,hand,forward-Vector3.up*.25f);
    }

    void Leave(bool jumping,bool station)
    {
        if(!Riding)return;
        var chair=chairs[rider];
        Vector3 position=player.transform.position;
        Quaternion facing=player.transform.rotation;
        if(station)
        {
            Vector3 side=transform.right*(chair.localPosition.x>0?16:-16);
            Vector3 candidate=Seat(rider)+side;
            float bestY=float.NegativeInfinity;
            foreach(var hit in Physics.RaycastAll(candidate+Vector3.up*40,Vector3.down,140))
                if(!hit.collider.isTrigger&&!hit.collider.transform.IsChildOf(transform)&&
                    !hit.collider.transform.IsChildOf(player.transform)&&hit.normal.y>.55f&&hit.point.y>bestY)
                {bestY=hit.point.y;position=hit.point+Vector3.up*(.25f-standingFootOffset);}
        }
        else position+=player.transform.forward*2;
        rider=-1;reboardAt=Time.time+3;
        if(player)
        {
            player.ExternalMovementLock=movementLock;player.ExternalCameraFocus=oldFocus;
            player.RestoreSavedPose(position,facing);
        }
        if(body)body.enabled=bodyEnabled;
        weapons?.SetSkyboardStowed(false);
        if(stick){stick.SkyboardStow=previousStickStow;if(stick.stick)stick.stick.gameObject.SetActive(previousStickActive);}
        if(player&&body&&body.enabled&&!station)
        {
            player.LeaveMovingPlatform(riderVelocity,jumping);
            if(jumping)player.TryCandySpring(3);
        }
        if(animator)animator.CrossFadeInFixedTime(station?"Locomotion":"Jump Loop",.15f);
    }
    void OnDisable(){if(Riding)Leave(false,false);if(card)card.SetActive(false);}
    void OnDestroy(){if(canvas)Destroy(canvas.gameObject);}
}

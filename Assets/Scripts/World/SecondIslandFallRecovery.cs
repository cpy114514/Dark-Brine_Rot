using UnityEngine;

/// <summary>Returns Sahur to his last outdoor footing if he falls off the floating island.</summary>
[DisallowMultipleComponent]
public sealed class SecondIslandFallRecovery : MonoBehaviour
{
    ThirdPersonPlayerController actor;
    CharacterController body;
    Collider terrain;
    SkyboardReward board;
    MarshmallowHopRecovery course;
    FriendlyMarshmallowVillage village;
    Vector3 lastFooting;
    Quaternion lastFacing;
    float nextProbe, nextLookup;
    bool hasFooting;

    void Start()
    {
        actor=GetComponent<ThirdPersonPlayerController>();
        body=GetComponent<CharacterController>();
        var world=GetComponent<MarshmallowIslandExperience>();
        terrain=world&&world.surface?world.surface.GetComponent<Collider>():null;
        lastFooting=transform.position;
        lastFacing=transform.rotation;
    }

    void LateUpdate()
    {
        if(!terrain||!actor||!body||!body.enabled||!actor.enabled||Time.deltaTime<=0||
            actor.ExternalControlLock||actor.ExternalMovementLock||MarshmallowHollowEntrance.Contains(actor)||
            SkyboardRingRally.IsRacing(actor))return;
        if(Time.time>=nextLookup&&(!board||!village))
        {
            nextLookup=Time.time+2f;
            if(!board){board=FindFirstObjectByType<SkyboardReward>();if(board)course=board.GetComponent<MarshmallowHopRecovery>();}
            if(!village)village=FindFirstObjectByType<FriendlyMarshmallowVillage>();
        }
        if(board&&board.Flying||course&&course.RecoveryArmed||village&&village.InGrove)return;
        if(Time.time<nextProbe)return;
        nextProbe=Time.time+.16f;
        Vector3 feet=body.bounds.center-Vector3.up*body.bounds.extents.y;
        if(body.isGrounded&&terrain.Raycast(new Ray(feet+Vector3.up*.45f,Vector3.down),out var hit,1.2f)&&hit.normal.y>.55f)
        {
            lastFooting=transform.position;
            lastFacing=transform.rotation;
            hasFooting=true;
            return;
        }
        float fallLimit=hasFooting?lastFooting.y-42f:terrain.bounds.min.y+130f;
        if(body.isGrounded||feet.y>=fallLimit||actor.VerticalSpeed>=0f)return;
        if(terrain.Raycast(new Ray(feet+Vector3.up*.12f,Vector3.down),out var landing,45f)&&landing.normal.y>.52f)return;
        actor.RestoreSavedPose(lastFooting,lastFacing);
    }
}


using UnityEngine;

/// <summary>Places the wristband beside Sahur's awakening spot.</summary>
public sealed class SecondIslandArrivalTrail : MonoBehaviour
{
    static readonly Vector2 WristbandSite = new Vector2(-150.45f, 1615.20f);
    [SerializeField] Transform wristbandPoint;

    public bool HasAuthoredOpening => wristbandPoint;

    public static void Build(GravityWristbandReward reward, ThirdPersonPlayerController player)
    {
        var opening = FindFirstObjectByType<SecondIslandArrivalTrail>();
        if (opening && opening.wristbandPoint)
        {
            reward.transform.position = opening.wristbandPoint.position;
            return;
        }
        var experience = player.GetComponent<MarshmallowIslandExperience>();
        var surface = experience && experience.surface ? experience.surface.GetComponent<Collider>() : null;
        if (!surface) return;
        var b = surface.bounds;
        if (surface.Raycast(new Ray(new Vector3(WristbandSite.x, b.max.y + 2f, WristbandSite.y), Vector3.down),
            out var ground, b.size.y + 4f)) reward.transform.position = ground.point;
    }
}

using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ChristmasCompanion : MonoBehaviour
{
    public Transform owner;
    [SerializeField] float followSpeed = 7f;
    readonly List<Transform> joints = new List<Transform>();
    readonly List<Quaternion> rest = new List<Quaternion>();
    Quaternion modelRotation;
    Vector3 velocity;
    Transform ring;
    float phase;

    void Awake()
    {
        modelRotation = transform.localRotation;
        foreach (var joint in GetComponentsInChildren<Transform>(true))
        {
            string n = joint.name;
            if (n.Contains("Armature_tail") || n.Contains("Armature_Hand") || n.EndsWith("Armature_Top"))
            { joints.Add(joint); rest.Add(joint.localRotation); }
            if (n == "Link-circle") ring = joint;
        }
        phase = Random.value * 6.28f;
    }

    public void Bind(Transform target)
    {
        owner = target;
        transform.position = FollowPoint();
        velocity = Vector3.zero;
    }

    Vector3 FollowPoint() => owner.position + owner.right * 2.4f - owner.forward * 2f + Vector3.up * .7f;

    void LateUpdate()
    {
        if (!owner) return;
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        phase += dt;
        Vector3 target = FollowPoint();
        target.y += Mathf.Sin(phase * 2.2f) * .22f;
        // Keep the flight path on the player's side of a wall.
        Vector3 from = owner.position + Vector3.up * .7f;
        Vector3 ray = target - from;
        if (Physics.SphereCast(from, .35f, ray.normalized, out var hit, ray.magnitude, ~0, QueryTriggerInteraction.Ignore)
            && !hit.collider.transform.IsChildOf(owner))
            target = hit.point + hit.normal * .55f;
        float gap = Vector3.Distance(transform.position, target);
        if (gap > 28f) { transform.position = target; velocity = Vector3.zero; }
        else transform.position = Vector3.SmoothDamp(transform.position, target, ref velocity, .24f,
            Mathf.Max(followSpeed, gap * 2f), dt);
        Vector3 direction = Vector3.ProjectOnPlane(velocity, Vector3.up);
        if (direction.sqrMagnitude < .25f) direction = owner.forward;
        float bank = Mathf.Clamp(Vector3.Dot(owner.right, velocity) * -2f, -12f, 12f);
        var facing = Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(0, 0, bank) * modelRotation;
        transform.rotation = Quaternion.Slerp(transform.rotation, facing, 1f - Mathf.Exp(-5f * dt));
        float flight = Mathf.Clamp01(velocity.magnitude / 8f);
        for (int i = 0; i < joints.Count; i++)
        {
            var joint = joints[i];
            bool hand = joint.name.Contains("Hand");
            float wave = Mathf.Sin(phase * (hand ? 5.5f : 3.6f) - i * .48f);
            float amount = hand ? 12f + flight * 12f : 5f + flight * 7f;
            joint.localRotation = rest[i] * Quaternion.Euler(wave * amount, hand ? 0 : wave * 4f, hand ? wave * 8f : 0);
        }
        if (ring) ring.Rotate(Vector3.forward, dt * (16f + flight * 18f), Space.Self);
    }
}

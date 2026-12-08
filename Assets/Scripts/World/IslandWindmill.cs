using UnityEngine;

public sealed class IslandWindmill : MonoBehaviour
{
    [SerializeField] float degreesPerSecond = 17f;

    void Update() => transform.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime, Space.Self);
}

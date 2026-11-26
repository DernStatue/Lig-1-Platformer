using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ParkourLaunchPad : MonoBehaviour
{
    [Header("Launch")]
    public float launchVelocity = 11f;
    public float forwardBoost = 2f;
    public bool onlyLaunchPlayer = true;

    private void Reset()
    {
        Collider c = GetComponent<Collider>();
        c.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlatformerController movement = other.GetComponentInParent<PlatformerController>();
        if (movement == null && onlyLaunchPlayer) return;
        if (movement != null)
        {
            movement.SetVerticalVelocity(launchVelocity);
            if (forwardBoost > 0f)
            {
                Vector3 forward = transform.forward;
                forward.y = 0f;
                movement.AddHorizontalVelocity(forward.normalized * forwardBoost);
            }
        }
    }
}

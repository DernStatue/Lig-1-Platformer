using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ParkourCheckpoint : MonoBehaviour
{
    private static bool hasActiveCheckpoint;
    private static Vector3 activePosition;
    private static Quaternion activeRotation;

    public static bool TryGetActiveCheckpoint(out Vector3 position, out Quaternion rotation)
    {
        position = activePosition;
        rotation = activeRotation;
        return hasActiveCheckpoint;
    }

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlatformerController player = other.GetComponentInParent<PlatformerController>();
        if (player == null) return;

        activePosition = transform.position + Vector3.up * 1.25f;
        activeRotation = player.transform.rotation;
        hasActiveCheckpoint = true;
        Debug.Log("Checkpoint activated: " + name);
    }

    public static void ClearActiveCheckpoint()
    {
        hasActiveCheckpoint = false;
    }
}

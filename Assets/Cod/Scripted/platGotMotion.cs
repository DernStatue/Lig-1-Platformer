using UnityEngine;

public abstract class PlatformMotion : MonoBehaviour
{
    public abstract Vector3 LastDelta { get; protected set; }
    public abstract Quaternion LastRotationDelta { get; protected set; }
}
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class MovingPlatform : PlatformMotion
{
    [Header("Movement")]
    public Transform[] waypoints;
    public float speed = 3f;
    public float waitTime = 0.5f;

    public override Vector3 LastDelta { get; protected set; }
    public override Quaternion LastRotationDelta { get; protected set; } = Quaternion.identity;

    private int targetIndex;
    private float waitTimer;
    private Vector3 previousPosition;
    private Quaternion previousRotation;

    void Start()
    {
        previousPosition = transform.position;
        previousRotation = transform.rotation;

        if (waypoints == null || waypoints.Length == 0)
            return;

        targetIndex = waypoints.Length > 1 ? 1 : 0;
    }

    void Update()
    {
        if (waypoints == null || waypoints.Length < 2)
        {
            LastDelta = Vector3.zero;
            LastRotationDelta = Quaternion.identity;
            return;
        }

        if (waitTimer > 0f)
        {
            waitTimer -= Time.deltaTime;
        }
        else
        {
            Transform target = waypoints[targetIndex];
            float step = speed * Time.deltaTime;

            transform.position = Vector3.MoveTowards(
                transform.position,
                target.position,
                step
            );

            if ((transform.position - target.position).sqrMagnitude <= 0.0001f)
            {
                transform.position = target.position;
                targetIndex = (targetIndex + 1) % waypoints.Length;
                waitTimer = waitTime;
            }
        }

        RecordMovement();
    }

    void RecordMovement()
    {
        LastDelta = transform.position - previousPosition;
        LastRotationDelta = transform.rotation * Quaternion.Inverse(previousRotation);

        previousPosition = transform.position;
        previousRotation = transform.rotation;
    }
}
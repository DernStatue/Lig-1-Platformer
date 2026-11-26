using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generates a finite, seeded parkour course in chunks.
/// The obstacle patterns are authored archetypes; dimensions, spacing, heights,
/// movement paths and archetype order are procedurally varied.
/// </summary>
[DefaultExecutionOrder(100)]
public class ParkourGenerator : MonoBehaviour
{
    public enum SectionType { SteppingStones, BalanceBeam, MovingPlatforms, RotatingPlatforms, Mixed }

    [Header("References")]
    public Transform player;
    public Transform generatedParent;

    [Header("Course")]
    [Min(1)] public int seed = 0;
    [Min(1)] public int chunksAhead = 4;
    [Min(12f)] public float chunkLength = 24f;
    [Min(0)] public int totalChunks = 12;
    public Vector3 startPosition = Vector3.zero;
    public bool generateOnStart = true;
    public bool showDebugGizmos = true;

    [Header("Reachability - tune to your controller")]
    [Min(0.5f)] public float maxHorizontalJumpDistance = 5.2f;
    [Min(0.1f)] public float maxVerticalStep = 1.15f;
    [Min(1.2f)] public float minimumPlatformSize = 1.8f;
    [Min(1.2f)] public float maximumPlatformSize = 3.2f;
    [Range(0f, 1f)] public float difficultyRamp = 0.65f;

    [Header("Visuals")]
    public Material platformMaterial;
    public Material accentMaterial;

    private readonly Queue<GameObject> pooledRoots = new Queue<GameObject>();
    private readonly List<GameObject> activeRoots = new List<GameObject>();
    private System.Random random;
    private int nextChunkIndex;
    private float furthestGeneratedZ;
    private float previousExitHeight;
    private bool initialized;

    public int CurrentSeed { get; private set; }
    public int GeneratedChunkCount => nextChunkIndex;

    private void Start()
    {
        if (generateOnStart)
            GenerateCourse();
    }

    private void Update()
    {
        if (!initialized || player == null)
            return;

        while (nextChunkIndex < totalChunks &&
               furthestGeneratedZ - player.position.z < chunksAhead * chunkLength)
        {
            GenerateNextChunk();
        }

        RecycleChunksBehindPlayer();
    }

    public void GenerateCourse()
    {
        ClearCourse();
        CurrentSeed = seed == 0 ? Random.Range(1, int.MaxValue) : seed;
        random = new System.Random(CurrentSeed);
        nextChunkIndex = 0;
        furthestGeneratedZ = startPosition.z;
        previousExitHeight = 0f;
        ParkourCheckpoint.ClearActiveCheckpoint();
        initialized = true;

        CreateRoot("Course Start", startPosition);
        BuildPlatform(activeRoots[0].transform, "Starting Platform",
            new Vector3(0f, 0f, 0f), new Vector3(5f, 0.8f, 5f));

        for (int i = 0; i < Mathf.Min(chunksAhead, totalChunks); i++)
            GenerateNextChunk();

        Debug.Log("Parkour course generated. Seed: " + CurrentSeed);
    }

    public void RegenerateWithSeed(int newSeed)
    {
        seed = newSeed;
        GenerateCourse();
    }

    public void GenerateRandomCourse()
    {
        seed = 0;
        GenerateCourse();
    }

    private void GenerateNextChunk()
    {
        if (nextChunkIndex >= totalChunks)
            return;

        int index = nextChunkIndex++;
        float difficulty = totalChunks <= 1 ? 1f :
            Mathf.Lerp(0.15f, 1f, (float)index / (totalChunks - 1)) * difficultyRamp + (1f - difficultyRamp) * 0.15f;

        Vector3 origin = new Vector3(startPosition.x, startPosition.y, startPosition.z + index * chunkLength + 5f);
        GameObject root = CreateRoot("Parkour Chunk " + (index + 1), origin);
        SectionType type = ChooseSection(index);
        previousExitHeight = BuildSection(root.transform, type, difficulty, previousExitHeight);
        furthestGeneratedZ = origin.z + chunkLength;

        if (index > 0 && (index + 1) % 4 == 0 && index < totalChunks - 1)
            BuildCheckpoint(root.transform, index + 1);

        if (index == totalChunks - 1)
            BuildFinish(root.transform);
    }

    private SectionType ChooseSection(int index)
    {
        if (index == 0) return SectionType.SteppingStones;
        if (index % 4 == 3) return SectionType.Mixed;
        return (SectionType)random.Next(0, 4);
    }

    private float BuildSection(Transform root, SectionType type, float difficulty, float entryHeight)
    {
        float platformSize = Mathf.Lerp(maximumPlatformSize, minimumPlatformSize, difficulty * 0.55f);
        float heightVariation = Mathf.Lerp(0.25f, maxVerticalStep * 0.7f, difficulty);
        float y = entryHeight;

        // Stable entry platform connects every generated section.
        BuildPlatform(root, "Entry", new Vector3(0f, y, 0f),
            new Vector3(3.4f, 0.8f, 2.8f));
        int obstacleCount = 6;
        for (int i = 0; i < obstacleCount; i++)
        {
            float stepY = RandomRange(-heightVariation, heightVariation);
            y = Mathf.Clamp(y + stepY, -maxVerticalStep, maxVerticalStep);
            float lateralLimit = Mathf.Min(1.1f, maxHorizontalJumpDistance * 0.2f);
            float x = RandomRange(-lateralLimit, lateralLimit);
            float size = RandomRange(platformSize * 0.82f, platformSize);
            float progress = obstacleCount <= 1 ? 0f : (float)i / (obstacleCount - 1);
            float z = Mathf.Lerp(3.0f, chunkLength - 5.5f, progress) + RandomRange(-0.2f, 0.2f);
            Vector3 local = new Vector3(x, y, z);

            switch (type)
            {
                case SectionType.SteppingStones:
                    BuildPlatform(root, "Stepping Stone", local,
                        new Vector3(size, 0.65f, size));
                    break;
                case SectionType.BalanceBeam:
                    BuildPlatform(root, "Balance Beam", local,
                        new Vector3(RandomRange(0.85f, 1.25f), 0.55f, RandomRange(2.8f, 3.4f)));
                    break;
                case SectionType.MovingPlatforms:
                    BuildMovingPlatform(root, local, size, difficulty);
                    break;
                case SectionType.RotatingPlatforms:
                    BuildRotatingPlatform(root, local, size, difficulty);
                    break;
                case SectionType.Mixed:
                    int choice = random.Next(0, 4);
                    if (choice == 0) BuildMovingPlatform(root, local, size, difficulty);
                    else if (choice == 1) BuildRotatingPlatform(root, local, size, difficulty);
                    else if (choice == 2) BuildPlatform(root, "Narrow Step", local,
                        new Vector3(size * 0.65f, 0.55f, size * 0.9f));
                    else BuildLaunchPad(root, local, size);
                    break;
            }

        }

        // Exit is deliberately generous to make chunk-to-chunk transitions readable.
        BuildPlatform(root, "Exit", new Vector3(0f, y, chunkLength - 1.5f),
            new Vector3(4.2f, 0.8f, 3.2f));
        return y;
    }

    private void BuildMovingPlatform(Transform root, Vector3 local, float size, float difficulty)
    {
        GameObject platform = BuildPlatform(root, "Moving Platform", local,
            new Vector3(size, 0.7f, size));
        MovingPlatform mover = platform.AddComponent<MovingPlatform>();
        Transform a = CreateWaypoint(platform.transform, "Waypoint A", local + new Vector3(-1.1f, 0f, 0f));
        Transform b = CreateWaypoint(platform.transform, "Waypoint B", local + new Vector3(1.1f, 0f, 0f));
        mover.waypoints = new Transform[] { a, b };
        mover.speed = Mathf.Lerp(1.4f, 3.2f, difficulty);
        mover.waitTime = Mathf.Lerp(0.8f, 0.2f, difficulty);
    }

    private void BuildRotatingPlatform(Transform root, Vector3 local, float size, float difficulty)
    {
        GameObject platform = BuildPlatform(root, "Rotating Platform", local,
            new Vector3(size * 1.25f, 0.65f, size * 0.8f));
        RotatingPlatform rotating = platform.AddComponent<RotatingPlatform>();
        rotating.localRotationAxis = Vector3.up;
        rotating.rotationSpeed = RandomRange(22f, 45f) * (0.75f + difficulty * 0.6f) * (random.Next(0, 2) == 0 ? 1f : -1f);
    }

    private void BuildLaunchPad(Transform root, Vector3 local, float size)
    {
        GameObject pad = BuildPlatform(root, "Launch Pad", local,
            new Vector3(size, 0.45f, size));
        GameObject trigger = new GameObject("Launch Trigger");
        trigger.transform.SetParent(root, false);
        trigger.transform.localPosition = local + Vector3.up * 0.8f;
        BoxCollider triggerCollider = trigger.AddComponent<BoxCollider>();
        triggerCollider.isTrigger = true;
        triggerCollider.size = new Vector3(0.9f, 1.2f, 0.9f);
        trigger.AddComponent<ParkourLaunchPad>();
        if (accentMaterial != null) pad.GetComponent<Renderer>().sharedMaterial = accentMaterial;
    }

    private void BuildCheckpoint(Transform root, int sectionNumber)
    {
        GameObject checkpoint = GameObject.CreatePrimitive(PrimitiveType.Cube);
        checkpoint.name = "Checkpoint " + sectionNumber;
        checkpoint.transform.SetParent(root, false);
        checkpoint.transform.localPosition = new Vector3(0f, 0.65f, chunkLength - 1.5f);
        checkpoint.transform.localScale = new Vector3(2.2f, 0.25f, 1.8f);
        Collider collider = checkpoint.GetComponent<Collider>();
        collider.isTrigger = true;
        checkpoint.AddComponent<ParkourCheckpoint>();
        if (accentMaterial != null)
            checkpoint.GetComponent<Renderer>().sharedMaterial = accentMaterial;
    }

    private void BuildFinish(Transform root)
    {
        Vector3 finishLocal = new Vector3(0f, 0f, chunkLength + 2.5f);
        BuildPlatform(root, "Finish Platform", finishLocal,
            new Vector3(7f, 1f, 7f));
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "Finish Marker";
        marker.transform.SetParent(root, false);
        marker.transform.localPosition = finishLocal + Vector3.up * 1.5f;
        marker.transform.localScale = new Vector3(1.8f, 0.15f, 1.8f);
        if (accentMaterial != null) marker.GetComponent<Renderer>().sharedMaterial = accentMaterial;
        Collider c = marker.GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
        marker.AddComponent<ParkourFinish>();
    }

    private GameObject BuildPlatform(Transform parent, string objectName, Vector3 localPosition,
        Vector3 scale)
    {
        GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
        platform.name = objectName;
        platform.transform.SetParent(parent, false);
        platform.transform.localPosition = localPosition;
        platform.transform.localScale = scale;
        if (platformMaterial != null)
            platform.GetComponent<Renderer>().sharedMaterial = platformMaterial;
        return platform;
    }

    private Transform CreateWaypoint(Transform parent, string waypointName, Vector3 localPosition)
    {
        GameObject waypoint = new GameObject(waypointName);
        waypoint.transform.SetParent(parent.parent, false);
        waypoint.transform.localPosition = localPosition;
        waypoint.hideFlags = HideFlags.HideInHierarchy;
        return waypoint.transform;
    }

    private GameObject CreateRoot(string rootName, Vector3 position)
    {
        GameObject root;
        if (pooledRoots.Count > 0)
        {
            root = pooledRoots.Dequeue();
            root.name = rootName;
            root.transform.SetParent(generatedParent != null ? generatedParent : transform, false);
            root.transform.position = position;
            root.SetActive(true);
        }
        else
        {
            root = new GameObject(rootName);
            root.transform.SetParent(generatedParent != null ? generatedParent : transform, false);
            root.transform.position = position;
        }
        activeRoots.Add(root);
        return root;
    }

    private void RecycleChunksBehindPlayer()
    {
        if (player == null) return;
        for (int i = activeRoots.Count - 1; i >= 0; i--)
        {
            GameObject root = activeRoots[i];
            if (root == null) { activeRoots.RemoveAt(i); continue; }
            if (root.transform.position.z + chunkLength < player.position.z - chunkLength)
            {
                // Destroy generated children, retain the root object for reuse.
                for (int c = root.transform.childCount - 1; c >= 0; c--)
                    Destroy(root.transform.GetChild(c).gameObject);
                root.SetActive(false);
                pooledRoots.Enqueue(root);
                activeRoots.RemoveAt(i);
            }
        }
    }

    private void ClearCourse()
    {
        for (int i = 0; i < activeRoots.Count; i++)
            if (activeRoots[i] != null) Destroy(activeRoots[i]);
        activeRoots.Clear();
        while (pooledRoots.Count > 0)
        {
            GameObject old = pooledRoots.Dequeue();
            if (old != null) Destroy(old);
        }
    }

    private float RandomRange(float min, float max)
    {
        return (float)(min + random.NextDouble() * (max - min));
    }

    private void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i <= totalChunks; i++)
        {
            Vector3 p = startPosition + Vector3.forward * (i * chunkLength);
            Gizmos.DrawWireCube(p + Vector3.forward * (chunkLength * 0.5f),
                new Vector3(8f, 0.1f, chunkLength));
        }
    }
}

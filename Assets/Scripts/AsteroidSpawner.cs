using UnityEngine;

// Spawns space objects just outside the left, right or top edge of the screen and sends
// them across it. Which object spawns is a weighted random pick. Spawns get faster over
// time to ramp up difficulty.
public class AsteroidSpawner : MonoBehaviour
{
    [System.Serializable]
    private class SpawnEntry
    {
        public SpaceObject prefab;
        [Tooltip("Relative chance. An entry with weight 4 spawns 4x as often as one with weight 1.")]
        [Min(0f)] public float weight = 1f;
        [Tooltip("Seconds into the round before this object can start spawning.")]
        [Min(0f)] public float unlockTime = 0f;
        [Tooltip("Multiplies this object's speed. 1 = normal, 2.5 = two and a half times as fast.")]
        [Min(0.1f)] public float speedMultiplier = 1f;
    }

    [SerializeField] private SpawnEntry[] spawnTable;

    [Header("Spawn Timing")]
    [Tooltip("Seconds between spawns at the start of a round.")]
    [SerializeField] private float startInterval = 1.2f;
    [Tooltip("Fastest the spawner is allowed to get.")]
    [SerializeField] private float minInterval = 0.35f;
    [Tooltip("Seconds taken to go from startInterval to minInterval.")]
    [SerializeField] private float rampDuration = 40f;

    [Header("Movement")]
    [SerializeField] private float minSpeed = 1.5f;
    [SerializeField] private float maxSpeed = 3f;
    [Tooltip("How far outside the screen edge objects appear.")]
    [SerializeField] private float edgeMargin = 1f;
    [Tooltip("Objects aim at a random point inside this fraction of the screen, so they cross it.")]
    [Range(0f, 1f)]
    [SerializeField] private float targetArea = 0.6f;

    private Camera cam;
    private float elapsed;
    private float nextSpawnTime;

    private void Start()
    {
        cam = Camera.main;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;

        if (elapsed >= nextSpawnTime)
        {
            SpawnEntry entry = PickEntry();
            if (entry != null)
            {
                Spawn(entry);
            }

            float t = Mathf.Clamp01(elapsed / rampDuration);
            nextSpawnTime = elapsed + Mathf.Lerp(startInterval, minInterval, t);
        }
    }

    // Weighted random pick among the entries that are unlocked at the current time.
    private SpawnEntry PickEntry()
    {
        float totalWeight = 0f;
        foreach (SpawnEntry entry in spawnTable)
        {
            if (IsAvailable(entry))
            {
                totalWeight += entry.weight;
            }
        }

        float roll = Random.Range(0f, totalWeight);
        foreach (SpawnEntry entry in spawnTable)
        {
            if (!IsAvailable(entry))
            {
                continue;
            }

            roll -= entry.weight;
            if (roll <= 0f)
            {
                return entry;
            }
        }

        return null;
    }

    private bool IsAvailable(SpawnEntry entry)
    {
        return entry.prefab != null && entry.weight > 0f && elapsed >= entry.unlockTime;
    }

    private void Spawn(SpawnEntry entry)
    {
        // Recomputed every spawn so it stays correct on any aspect ratio.
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector2 center = cam.transform.position;

        Vector2 spawnPos;
        switch (Random.Range(0, 3))
        {
            case 0: // left
                spawnPos = new Vector2(-halfWidth - edgeMargin, Random.Range(-halfHeight * 0.2f, halfHeight));
                break;
            case 1: // right
                spawnPos = new Vector2(halfWidth + edgeMargin, Random.Range(-halfHeight * 0.2f, halfHeight));
                break;
            default: // top
                spawnPos = new Vector2(Random.Range(-halfWidth, halfWidth), halfHeight + edgeMargin);
                break;
        }
        spawnPos += center;

        Vector2 target = center + new Vector2(
            Random.Range(-halfWidth, halfWidth) * targetArea,
            Random.Range(-halfHeight, halfHeight) * targetArea);

        // An entry left at 0 would spawn asteroids that never move, so treat that as normal speed.
        float multiplier = entry.speedMultiplier > 0f ? entry.speedMultiplier : 1f;
        float speed = Random.Range(minSpeed, maxSpeed) * multiplier;
        Vector2 velocity = (target - spawnPos).normalized * speed;

        SpaceObject spawned = Instantiate(entry.prefab, spawnPos, Quaternion.identity);
        spawned.Launch(velocity);
    }
}

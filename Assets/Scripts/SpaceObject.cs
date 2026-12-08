using UnityEngine;

// Any object that drifts across the screen (asteroids, antimatter, ...).
// Removes itself once it has left the camera view.
[RequireComponent(typeof(Rigidbody2D))]
public class SpaceObject : MonoBehaviour
{
    [Tooltip("How far past the screen edge (in world units) before the object is destroyed.")]
    [SerializeField] private float despawnMargin = 2f;

    [Tooltip("Random spin range in degrees per second.")]
    [SerializeField] private float maxSpin = 90f;

    [Tooltip("Mass the black hole gains when it swallows this object.")]
    [SerializeField] private float mass = 2f;

    [Tooltip("Minimum impact speed for a flicked object to pass its flick on to an object it bumps into.")]
    [SerializeField] private float minBumpSpeed = 2f;

    public float Mass => mass;

    // How this object got flicked: 0 = swiped by the player, 1 = bumped by a swiped object,
    // 2 = bumped by that one, and so on. -1 = not flicked yet.
    public int BumpDepth { get; private set; } = -1;

    // True once the player has swiped this object, or it was bumped by a flicked one.
    // Only flicked objects should count when they reach the black hole.
    public bool IsFlicked => BumpDepth >= 0;

    private Rigidbody2D rb;
    private Camera cam;
    private TrailRenderer trail;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        cam = Camera.main;

        // Optional. Leave "Emitting" off on the prefab so only flicked objects leave a trail.
        trail = GetComponent<TrailRenderer>();
    }

    // Called by the spawner right after Instantiate.
    public void Launch(Vector2 velocity)
    {
        rb.linearVelocity = velocity;
        rb.angularVelocity = Random.Range(-maxSpin, maxSpin);
    }

    // Called by the SwipeController when the player swipes across this object.
    public void Flick(Vector2 velocity)
    {
        rb.linearVelocity = velocity;
        SetBumpDepth(0);
    }

    // Both objects in a collision get this. The flicked one sees an unflicked partner and does
    // nothing; the unflicked one picks up the flick and becomes part of the chain.
    private void OnCollisionEnter2D(Collision2D collision)
    {
        SpaceObject other = collision.collider.GetComponentInParent<SpaceObject>();
        if (other == null || !other.IsFlicked || collision.relativeVelocity.magnitude < minBumpSpeed)
        {
            return;
        }

        // If it gets hit more than once, keep the shortest chain.
        int depth = other.BumpDepth + 1;
        if (!IsFlicked || depth < BumpDepth)
        {
            SetBumpDepth(depth);
        }
    }

    private void SetBumpDepth(int depth)
    {
        bool wasFlicked = IsFlicked;
        BumpDepth = depth;

        if (trail != null && !wasFlicked)
        {
            // Drop any points from before the flick so the trail starts where the object was hit.
            trail.Clear();
            trail.emitting = true;
        }
    }

    private void Update()
    {
        if (IsOffScreen())
        {
            Destroy(gameObject);
        }
    }

    private bool IsOffScreen()
    {
        float halfHeight = cam.orthographicSize + despawnMargin;
        float halfWidth = cam.orthographicSize * cam.aspect + despawnMargin;
        Vector2 offset = (Vector2)(transform.position - cam.transform.position);
        return Mathf.Abs(offset.x) > halfWidth || Mathf.Abs(offset.y) > halfHeight;
    }
}

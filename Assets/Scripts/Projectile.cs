using UnityEngine;

// A shot fired by the planet's defense guns. Flies straight and destroys the first asteroid it
// touches, then disappears. Moves itself and checks its whole path each frame, so it can't skip
// through a small asteroid at high speed, and it needs no Rigidbody2D or Collider2D.
// The shield and the planet are ignored; only asteroids (SpaceObjects) are hit.
//
// Setup: make a prefab with a SpriteRenderer (particle.png works well) and this script.
public class Projectile : MonoBehaviour
{
    [Tooltip("Size of the shot for hitting asteroids, in world units.")]
    [Min(0.01f)]
    [SerializeField] private float radius = 0.1f;

    [Tooltip("Removed after this many seconds if it hasn't hit anything.")]
    [Min(0.1f)]
    [SerializeField] private float lifetime = 3f;

    [Tooltip("Optional. Spawned where an asteroid is destroyed (a small burst, for example).")]
    [SerializeField] private GameObject hitEffect;

    private Vector2 velocity;
    private float age;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[8];
    private ContactFilter2D filter;

    private void Awake()
    {
        filter = new ContactFilter2D();
        filter.NoFilter();
    }

    // Called by the turret right after Instantiate.
    public void Launch(Vector2 startVelocity)
    {
        velocity = startVelocity;
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (age > lifetime)
        {
            Destroy(gameObject);
            return;
        }

        Vector2 from = transform.position;
        Vector2 step = velocity * Time.deltaTime;
        float distance = step.magnitude;

        if (distance > 0f && CheckHit(from, step / distance, distance))
        {
            return;
        }

        transform.position = from + step;
    }

    // Sweeps the shot along this frame's movement and destroys the first asteroid in the way.
    private bool CheckHit(Vector2 from, Vector2 direction, float distance)
    {
        int count = Physics2D.CircleCast(from, radius, direction, filter, hits, distance);

        SpaceObject closest = null;
        float closestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            SpaceObject asteroid = hits[i].collider.GetComponentInParent<SpaceObject>();
            if (asteroid != null && asteroid.gameObject.activeInHierarchy && hits[i].distance < closestDistance)
            {
                closest = asteroid;
                closestDistance = hits[i].distance;
            }
        }

        if (closest == null)
        {
            return false;
        }

        if (hitEffect != null)
        {
            Instantiate(hitEffect, closest.transform.position, Quaternion.identity);
        }

        // Turn both off right away so nothing else can hit them before Destroy finishes.
        closest.gameObject.SetActive(false);
        Destroy(closest.gameObject);
        gameObject.SetActive(false);
        Destroy(gameObject);
        return true;
    }
}

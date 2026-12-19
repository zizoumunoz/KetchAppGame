using System.Collections.Generic;
using UnityEngine;

// Pulls nearby asteroids towards itself like a small gravity well, bending their paths.
// Asteroids close in curve sharply or slingshot around it; ones near the edge of the pull
// radius only drift a little. Other antimatter, the shield and the planet aren't affected.
// Asteroids are never destroyed by it.
[RequireComponent(typeof(SpaceObject))]
public class Antimatter : MonoBehaviour
{
    [Header("Attraction")]
    [Tooltip("How far the pull reaches, in world units.")]
    [Min(0.1f)]
    [SerializeField] private float pullRadius = 3f;

    [Tooltip("Pull strength right next to the antimatter, as acceleration (units per second, per second). " +
             "It fades to nothing at the edge of the pull radius.")]
    [Min(0f)]
    [SerializeField] private float pullStrength = 8f;

    [Tooltip("Asteroids being pulled can't go faster than this, so they don't fling off at crazy speeds. " +
             "0 = no limit.")]
    [Min(0f)]
    [SerializeField] private float maxPulledSpeed = 8f;

    [Header("Black Hole Game")]
    [Tooltip("Mass the black hole loses when it swallows this antimatter.")]
    [SerializeField] private float massLoss = 5f;

    public float MassLoss => massLoss;

    // Reused every physics step so the search doesn't create garbage.
    private readonly List<Collider2D> nearby = new List<Collider2D>();
    private readonly HashSet<Rigidbody2D> pulledThisStep = new HashSet<Rigidbody2D>();
    private ContactFilter2D filter;

    private void Awake()
    {
        // Find triggers too, in case an asteroid's collider is ever a trigger.
        filter = new ContactFilter2D { useTriggers = true };
        filter.NoFilter();
    }

    private void FixedUpdate()
    {
        Vector2 center = transform.position;
        nearby.Clear();
        pulledThisStep.Clear();
        Physics2D.OverlapCircle(center, pullRadius, filter, nearby);

        foreach (Collider2D other in nearby)
        {
            Rigidbody2D body = other.attachedRigidbody;

            // Only moving asteroids: skips the shield (kinematic), the planet (no rigidbody),
            // this antimatter itself, and an object counted twice for having two colliders.
            if (body == null || body.bodyType != RigidbodyType2D.Dynamic
                || body.gameObject == gameObject || !pulledThisStep.Add(body))
            {
                continue;
            }

            SpaceObject asteroid = body.GetComponent<SpaceObject>();
            if (asteroid == null || asteroid.GetComponent<Antimatter>() != null)
            {
                continue;
            }

            Pull(body, center);
        }
    }

    private void Pull(Rigidbody2D body, Vector2 center)
    {
        Vector2 toCenter = center - body.position;
        float distance = toCenter.magnitude;
        if (distance < 0.01f)
        {
            return;
        }

        // Strongest up close, fading smoothly to zero at the edge of the radius.
        float falloff = 1f - Mathf.Clamp01(distance / pullRadius);
        Vector2 acceleration = toCenter / distance * (pullStrength * falloff);

        // Same pull on every asteroid no matter its Rigidbody mass.
        body.AddForce(acceleration * body.mass);

        if (maxPulledSpeed > 0f && body.linearVelocity.sqrMagnitude > maxPulledSpeed * maxPulledSpeed)
        {
            body.linearVelocity = body.linearVelocity.normalized * maxPulledSpeed;
        }
    }

    // Shows the pull radius when the antimatter is selected in the Scene view.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, pullRadius);
    }
}

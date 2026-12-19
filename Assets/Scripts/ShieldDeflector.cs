using System;
using UnityEngine;

// Deflects asteroids that touch the shield so they glance off and head away from the planet.
// The part of the asteroid's motion that was heading at the planet is flipped outward, and its
// sideways motion is kept, so asteroids curve off to the side. Direct hits go straight back out,
// glancing hits barely change course.
//
// Setup: on the Shield, next to ShieldController. The Shield's Collider2D must have
// "Is Trigger" ticked, so asteroids aren't stopped by a solid wall and this script decides
// where they go instead. The Physics Material 2D isn't needed any more.
[RequireComponent(typeof(ShieldController))]
public class ShieldDeflector : MonoBehaviour
{
    [Tooltip("Overall speed after a deflection, as a multiple of the speed before. " +
             "Above 1 makes deflections feel punchy.")]
    [Min(0f)]
    [SerializeField] private float speedMultiplier = 1.3f;

    [Tooltip("How much of the asteroid's sideways motion it keeps. 1 = all of it (natural glance), " +
             "0 = none (every asteroid goes straight out from the planet).")]
    [Range(0f, 1f)]
    [SerializeField] private float keepSideways = 1f;

    [Tooltip("Every deflected asteroid leaves at least this fast away from the planet, " +
             "so even a slow, glancing hit clearly gets sent away.")]
    [Min(0f)]
    [SerializeField] private float minOutwardSpeed = 2f;

    // Raised for every deflection, with the asteroid that was deflected. Handy for score,
    // sounds or screen shake later.
    public event Action<Rigidbody2D> Deflected;

    private ShieldController controller;

    private void Awake()
    {
        controller = GetComponent<ShieldController>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDeflect(other);
    }

    // Also checked while overlapping, in case the shield is swung onto an asteroid that was
    // already touching it.
    private void OnTriggerStay2D(Collider2D other)
    {
        TryDeflect(other);
    }

    private void TryDeflect(Collider2D other)
    {
        Rigidbody2D asteroid = other.attachedRigidbody;
        if (asteroid == null || asteroid.bodyType != RigidbodyType2D.Dynamic || controller.Planet == null)
        {
            return;
        }

        // Outward direction: from the planet's centre through the asteroid.
        Vector2 outward = asteroid.position - (Vector2)controller.Planet.position;
        if (outward.sqrMagnitude < 0.0001f)
        {
            return;
        }
        outward.Normalize();

        Vector2 velocity = asteroid.linearVelocity;
        float inwardSpeed = -Vector2.Dot(velocity, outward);

        // Already heading away from the planet (for example, it was just deflected):
        // leave it alone. This is also what stops one asteroid being deflected twice.
        if (inwardSpeed <= 0f)
        {
            return;
        }

        Vector2 sideways = velocity + outward * inwardSpeed;
        float outwardSpeed = Mathf.Max(inwardSpeed * speedMultiplier, minOutwardSpeed);

        asteroid.linearVelocity = sideways * (keepSideways * speedMultiplier) + outward * outwardSpeed;

        Deflected?.Invoke(asteroid);
    }
}

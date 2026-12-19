using System;
using System.Collections.Generic;
using UnityEngine;

// The "Defense Guns" upgrade: the planet automatically shoots projectiles at incoming asteroids.
// Does nothing until the upgrade is bought. Every level fires faster.
// Aims ahead of moving asteroids so shots actually land.
//
// Setup: on the Planet. Drag a projectile prefab (an object with Projectile.cs) into Projectile.
public class PlanetTurret : MonoBehaviour
{
    public const string UpgradeName = "DefenseGuns";

    [Tooltip("What gets fired. Needs a Projectile component.")]
    [SerializeField] private Projectile projectilePrefab;

    [Tooltip("Seconds between shots at each upgrade level. Element 0 = level 1, element 1 = level 2, " +
             "and so on. Levels beyond the list use the last value.")]
    [SerializeField] private float[] secondsBetweenShots = { 2f, 1.5f, 1.1f, 0.8f, 0.55f };

    [Tooltip("Only asteroids closer than this get targeted, in world units.")]
    [Min(0.5f)]
    [SerializeField] private float range = 7f;

    [Tooltip("Projectiles appear this far from the planet's centre, so they start at its surface.")]
    [Min(0f)]
    [SerializeField] private float muzzleDistance = 0.85f;

    [Tooltip("Projectile speed in world units per second. Also used to aim ahead of moving asteroids.")]
    [Min(0.1f)]
    [SerializeField] private float projectileSpeed = 10f;

    // Raised every time a projectile is fired (for sound effects and the like).
    public event Action Fired;

    private readonly List<Collider2D> nearby = new List<Collider2D>();
    private ContactFilter2D filter;
    private int level;
    private float cooldown;

    private void Awake()
    {
        filter = new ContactFilter2D();
        filter.NoFilter();
    }

    private void OnEnable()
    {
        Upgrades.Changed += OnUpgradeChanged;
        level = Upgrades.GetLevel(UpgradeName);
    }

    private void OnDisable()
    {
        Upgrades.Changed -= OnUpgradeChanged;
    }

    private void OnUpgradeChanged(string upgrade, int newLevel)
    {
        if (upgrade == UpgradeName)
        {
            level = newLevel;
        }
    }

    private void Update()
    {
        if (level <= 0 || projectilePrefab == null)
        {
            return;
        }

        cooldown -= Time.deltaTime;
        if (cooldown > 0f)
        {
            return;
        }

        Rigidbody2D target = FindTarget();
        if (target == null)
        {
            // Nothing to shoot yet: stay ready, so it fires the moment something comes in range.
            cooldown = 0f;
            return;
        }

        Fire(target);
        cooldown = CurrentInterval();
    }

    private float CurrentInterval()
    {
        if (secondsBetweenShots == null || secondsBetweenShots.Length == 0)
        {
            return 1f;
        }
        int index = Mathf.Clamp(level - 1, 0, secondsBetweenShots.Length - 1);
        return Mathf.Max(0.05f, secondsBetweenShots[index]);
    }

    // The closest asteroid that's heading towards the planet. Ones already flying away
    // (deflected, or passing by) are ignored, so shots aren't wasted on them.
    private Rigidbody2D FindTarget()
    {
        Vector2 center = transform.position;
        nearby.Clear();
        Physics2D.OverlapCircle(center, range, filter, nearby);

        Rigidbody2D best = null;
        float bestDistance = float.MaxValue;

        foreach (Collider2D other in nearby)
        {
            Rigidbody2D body = other.attachedRigidbody;
            if (body == null || body.bodyType != RigidbodyType2D.Dynamic
                || body.GetComponent<SpaceObject>() == null)
            {
                continue;
            }

            Vector2 toPlanet = center - body.position;
            bool incoming = Vector2.Dot(body.linearVelocity, toPlanet) > 0f;
            float distance = toPlanet.magnitude;
            if (incoming && distance < bestDistance)
            {
                best = body;
                bestDistance = distance;
            }
        }

        return best;
    }

    private void Fire(Rigidbody2D target)
    {
        Vector2 center = transform.position;
        Vector2 aimPoint = PredictIntercept(center, target.position, target.linearVelocity);
        Vector2 direction = (aimPoint - center).normalized;

        Vector2 muzzle = center + direction * muzzleDistance;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        Projectile projectile = Instantiate(projectilePrefab, muzzle, Quaternion.Euler(0f, 0f, angle));
        projectile.Launch(direction * projectileSpeed);

        Fired?.Invoke();
    }

    // Where to aim so a projectile fired now meets the asteroid, assuming it keeps its course.
    // Falls back to aiming straight at it when it can't be caught.
    private Vector2 PredictIntercept(Vector2 shooter, Vector2 targetPos, Vector2 targetVel)
    {
        Vector2 offset = targetPos - shooter;
        float a = Vector2.Dot(targetVel, targetVel) - projectileSpeed * projectileSpeed;
        float b = 2f * Vector2.Dot(offset, targetVel);
        float c = Vector2.Dot(offset, offset);

        float time;
        if (Mathf.Abs(a) < 0.0001f)
        {
            time = Mathf.Abs(b) > 0.0001f ? -c / b : 0f;
        }
        else
        {
            float discriminant = b * b - 4f * a * c;
            if (discriminant < 0f)
            {
                return targetPos;
            }
            float root = Mathf.Sqrt(discriminant);
            float t1 = (-b - root) / (2f * a);
            float t2 = (-b + root) / (2f * a);
            time = Mathf.Min(t1, t2);
            if (time < 0f)
            {
                time = Mathf.Max(t1, t2);
            }
        }

        return time > 0f ? targetPos + targetVel * time : targetPos;
    }

    // Shows the targeting range when the planet is selected in the Scene view.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, range);
    }
}

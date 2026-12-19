using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Moves the shield around the planet to wherever the player's finger is. The shield stays at a
// fixed distance from the planet (its orbit) and turns so it always faces outward, like a wall
// between the planet and the finger. Works with a mouse in the Editor too.
//
// Setup: put this on the Shield, then drag the Planet into the "Planet" slot.
// The shield sprite should be drawn upright (taller than wide), as if sitting to the right of
// the planet. That's how the Shield prefab is set up.
//
// To make asteroids bounce off, also give the Shield a Collider2D with a bouncy Physics
// Material 2D (Bounciness 1, Friction 0) and a Rigidbody2D. The Rigidbody2D is switched to
// Kinematic here and moved through physics, so collisions stay solid even when the shield
// is swung quickly.
public class ShieldController : MonoBehaviour
{
    [Tooltip("The planet the shield orbits.")]
    [SerializeField] private Transform planet;

    [Tooltip("Distance from the planet's centre to the shield. 0 = keep the distance it starts at.")]
    [Min(0f)]
    [SerializeField] private float orbitRadius = 0f;

    [Tooltip("How fast the shield turns towards the finger, in degrees per second. " +
             "0 = it jumps straight to the finger.")]
    [Min(0f)]
    [SerializeField] private float maxTurnSpeed = 0f;

    [Tooltip("Ignore touches that start on a UI button, so pressing pause doesn't move the shield.")]
    [SerializeField] private bool ignoreTouchesOnUI = true;

    // The planet being orbited, for other shield scripts (e.g. ShieldDeflector).
    public Transform Planet => planet;

    private Camera cam;
    private Rigidbody2D body;
    private float angle;
    private float targetAngle;
    private bool pressing;
    private bool ignoringPress;

    private void Awake()
    {
        // Optional. Without one the shield still moves, but nothing collides with it.
        body = GetComponent<Rigidbody2D>();
        if (body != null)
        {
            // Kinematic: moved by this script, pushes asteroids, never pushed back by them.
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
    }

    private void Start()
    {
        cam = Camera.main;

        if (planet == null)
        {
            Debug.LogError("ShieldController: drag the Planet into the Planet slot.", this);
            enabled = false;
            return;
        }

        // Start from wherever the shield was placed in the scene.
        Vector2 offset = transform.position - planet.position;
        if (orbitRadius <= 0f)
        {
            orbitRadius = offset.magnitude > 0.01f ? offset.magnitude : 1.5f;
        }
        angle = offset.sqrMagnitude > 0.0001f ? Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg : 0f;
        targetAngle = angle;

        // Place it right away, before physics takes over.
        GetPose(out Vector2 position, out float rotation);
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, rotation));
    }

    // Input is read every frame so it never misses a touch.
    private void Update()
    {
        ReadFinger();

        if (body == null)
        {
            Turn(Time.deltaTime);
            GetPose(out Vector2 position, out float rotation);
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, rotation));
        }
    }

    // With a Rigidbody2D, the shield moves in step with physics so asteroids hit it properly.
    private void FixedUpdate()
    {
        if (body == null)
        {
            return;
        }

        Turn(Time.fixedDeltaTime);
        GetPose(out Vector2 position, out float rotation);
        body.MovePosition(position);
        body.MoveRotation(rotation);
    }

    private void Turn(float deltaTime)
    {
        angle = maxTurnSpeed > 0f
            ? Mathf.MoveTowardsAngle(angle, targetAngle, maxTurnSpeed * deltaTime)
            : targetAngle;
    }

    private void ReadFinger()
    {
        // Pointer covers the primary touch on a phone and the mouse in the Editor.
        Pointer pointer = Pointer.current;
        if (pointer == null || !pointer.press.isPressed)
        {
            pressing = false;
            ignoringPress = false;
            return;
        }

        if (!pressing)
        {
            pressing = true;
            ignoringPress = ignoreTouchesOnUI
                && EventSystem.current != null
                && EventSystem.current.IsPointerOverGameObject();
        }

        if (ignoringPress)
        {
            return;
        }

        Vector2 finger = cam.ScreenToWorldPoint(pointer.position.ReadValue());
        Vector2 offset = finger - (Vector2)planet.position;

        // Right on top of the planet's centre there's no clear direction, so keep the last one.
        if (offset.sqrMagnitude > 0.0001f)
        {
            targetAngle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
        }
    }

    // Where the shield should be for the current angle.
    private void GetPose(out Vector2 position, out float rotation)
    {
        float radians = angle * Mathf.Deg2Rad;
        Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

        position = (Vector2)planet.position + direction * orbitRadius;
        // Rotated by the orbit angle, an upright sprite always faces away from the planet.
        rotation = angle;
    }
}

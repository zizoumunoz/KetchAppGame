using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Reads touch swipes (or the mouse, for testing in the Editor) and flicks any space object
// the finger passes over. The object goes in the direction of the swipe, at a speed
// proportional to how fast the finger was moving.
public class SwipeController : MonoBehaviour
{
    [Header("Hit Detection")]
    [Tooltip("Extra radius around the finger path, in world units, so swipes don't need to be pixel perfect.")]
    [SerializeField] private float fingerRadius = 0.3f;

    [Header("Flick Strength")]
    [Tooltip("Flick speed = swipe speed x this value.")]
    [SerializeField] private float flickMultiplier = 0.8f;
    [Tooltip("Even a slow drag sends the object off at least this fast.")]
    [SerializeField] private float minFlickSpeed = 2f;
    [Tooltip("Caps very fast swipes so objects stay controllable.")]
    [SerializeField] private float maxFlickSpeed = 18f;

    [Header("Swipe Speed Measurement")]
    [Tooltip("Swipe speed is averaged over this many seconds of finger movement. Smooths out jittery touch input.")]
    [SerializeField] private float velocityWindow = 0.08f;

    private Camera cam;
    private bool isSwiping;
    private Vector2 lastWorldPos;
    private readonly List<(float time, Vector2 pos)> samples = new List<(float, Vector2)>();
    private readonly HashSet<SpaceObject> flickedThisSwipe = new HashSet<SpaceObject>();

    private void Start()
    {
        cam = Camera.main;
    }

    // Forget any swipe in progress when disabled (pause, game over), so the first touch after
    // re-enabling starts a fresh swipe instead of flicking along a line from the old position.
    private void OnDisable()
    {
        isSwiping = false;
    }

    private void Update()
    {
        // Pointer covers both the primary touch on a phone and the mouse in the Editor.
        Pointer pointer = Pointer.current;
        if (pointer == null)
        {
            return;
        }

        if (!pointer.press.isPressed)
        {
            isSwiping = false;
            return;
        }

        Vector2 worldPos = cam.ScreenToWorldPoint(pointer.position.ReadValue());

        if (!isSwiping)
        {
            BeginSwipe(worldPos);
            return;
        }

        AddSample(worldPos);

        Vector2 delta = worldPos - lastWorldPos;
        if (delta.sqrMagnitude > 0f)
        {
            FlickAlongPath(lastWorldPos, delta);
        }

        lastWorldPos = worldPos;
    }

    private void BeginSwipe(Vector2 worldPos)
    {
        isSwiping = true;
        lastWorldPos = worldPos;
        samples.Clear();
        flickedThisSwipe.Clear();
        AddSample(worldPos);
    }

    // Finds every space object touched by the finger's movement this frame and flicks it.
    private void FlickAlongPath(Vector2 from, Vector2 delta)
    {
        RaycastHit2D[] hits = Physics2D.CircleCastAll(from, fingerRadius, delta.normalized, delta.magnitude);

        foreach (RaycastHit2D hit in hits)
        {
            SpaceObject spaceObject = hit.collider.GetComponentInParent<SpaceObject>();

            // Each object can only be flicked once per swipe, otherwise it would keep getting
            // re-flicked while the finger moves along with it.
            if (spaceObject == null || !flickedThisSwipe.Add(spaceObject))
            {
                continue;
            }

            spaceObject.Flick(GetFlickVelocity(delta));
        }
    }

    private Vector2 GetFlickVelocity(Vector2 frameDelta)
    {
        Vector2 swipeVelocity = GetSwipeVelocity();

        // A very slow drag has no reliable velocity, so fall back to this frame's direction.
        Vector2 direction = swipeVelocity.sqrMagnitude > 0.01f ? swipeVelocity.normalized : frameDelta.normalized;
        float speed = Mathf.Clamp(swipeVelocity.magnitude * flickMultiplier, minFlickSpeed, maxFlickSpeed);

        return direction * speed;
    }

    private void AddSample(Vector2 worldPos)
    {
        samples.Add((Time.time, worldPos));

        while (samples.Count > 2 && Time.time - samples[0].time > velocityWindow)
        {
            samples.RemoveAt(0);
        }
    }

    // Average finger velocity (world units per second) over the recent sample window.
    private Vector2 GetSwipeVelocity()
    {
        if (samples.Count < 2)
        {
            return Vector2.zero;
        }

        var oldest = samples[0];
        var newest = samples[samples.Count - 1];
        float elapsed = newest.time - oldest.time;

        return elapsed > 0f ? (newest.pos - oldest.pos) / elapsed : Vector2.zero;
    }
}

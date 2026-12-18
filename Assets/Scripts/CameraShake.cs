using UnityEngine;
using UnityEngine.Rendering;

// Trauma-based screen shake. Call AddTrauma to shake; the shake fades out on its own.
// The offset is only applied while the camera renders and is undone right after, so
// gameplay code (spawning, despawning, swipe hit detection) always sees the real camera
// position and swipes never jitter.
[RequireComponent(typeof(Camera))]
public class CameraShake : MonoBehaviour
{
    [Tooltip("Largest offset in world units, reached at full trauma.")]
    [SerializeField] private float maxOffset = 0.35f;
    [Tooltip("Largest roll in degrees, reached at full trauma.")]
    [SerializeField] private float maxAngle = 2.5f;
    [Tooltip("How fast the shake wobbles. Higher = more violent.")]
    [SerializeField] private float frequency = 25f;
    [Tooltip("Trauma lost per second. 1.5 means a full-strength shake lasts about 0.7s.")]
    [SerializeField] private float decay = 1.5f;

    private Camera cam;
    private float trauma;
    private float seed;
    private bool applied;
    private Vector3 savedPosition;
    private Quaternion savedRotation;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        seed = Random.value * 100f;
    }

    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += ApplyShake;
        RenderPipelineManager.endCameraRendering += RemoveShake;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= ApplyShake;
        RenderPipelineManager.endCameraRendering -= RemoveShake;
        RemoveShake(default, cam);
    }

    // amount is 0..1. Trauma stacks, so several hits in a row shake harder.
    public void AddTrauma(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    private void Update()
    {
        // Unscaled so a shake started right before pausing still finishes.
        trauma = Mathf.MoveTowards(trauma, 0f, decay * Time.unscaledDeltaTime);
    }

    private void ApplyShake(ScriptableRenderContext context, Camera renderingCamera)
    {
        if (renderingCamera != cam || trauma <= 0f || applied)
        {
            return;
        }

        // Squaring makes small hits subtle and big hits punchy.
        float shake = trauma * trauma;
        float t = Time.unscaledTime * frequency;

        Vector3 offset = new Vector3(
            maxOffset * shake * Noise(seed, t),
            maxOffset * shake * Noise(seed + 1f, t),
            0f);
        float angle = maxAngle * shake * Noise(seed + 2f, t);

        savedPosition = transform.localPosition;
        savedRotation = transform.localRotation;
        transform.localPosition = savedPosition + offset;
        transform.localRotation = savedRotation * Quaternion.Euler(0f, 0f, angle);
        applied = true;
    }

    private void RemoveShake(ScriptableRenderContext context, Camera renderingCamera)
    {
        if (renderingCamera != cam || !applied)
        {
            return;
        }

        transform.localPosition = savedPosition;
        transform.localRotation = savedRotation;
        applied = false;
    }

    // Smooth random value in -1..1.
    private static float Noise(float x, float y)
    {
        return Mathf.PerlinNoise(x, y) * 2f - 1f;
    }
}

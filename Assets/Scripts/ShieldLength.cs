using UnityEngine;

// Makes the shield longer for every level of the "ShieldLength" upgrade bought in the shop.
// Both the sprite and its collider grow, so the longer shield really does block more.
// Applies straight away when an upgrade is bought, even mid-round.
//
// Setup: on the Shield, next to its SpriteRenderer and BoxCollider2D.
public class ShieldLength : MonoBehaviour
{
    public const string UpgradeName = "ShieldLength";

    [Tooltip("Shield length with no upgrades, in world units.")]
    [Min(0.1f)]
    [SerializeField] private float baseLength = 1f;

    [Tooltip("Extra length per upgrade level, in world units. 0.25 = level 5 is 2.25 long.")]
    [Min(0f)]
    [SerializeField] private float lengthPerLevel = 0.25f;

    private SpriteRenderer spriteRenderer;
    private BoxCollider2D box;
    private Vector3 baseScale;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        box = GetComponent<BoxCollider2D>();
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        Upgrades.Changed += OnUpgradeChanged;
        Apply(Upgrades.GetLevel(UpgradeName));
    }

    private void OnDisable()
    {
        Upgrades.Changed -= OnUpgradeChanged;
    }

    private void OnUpgradeChanged(string upgrade, int level)
    {
        if (upgrade == UpgradeName)
        {
            Apply(level);
        }
    }

    // The shield's length runs along its local Y axis (it's an upright bar).
    private void Apply(int level)
    {
        float length = baseLength + lengthPerLevel * level;

        if (spriteRenderer != null && spriteRenderer.drawMode != SpriteDrawMode.Simple)
        {
            // Sliced/tiled sprite: change its size, so the ends don't stretch.
            Vector2 size = spriteRenderer.size;
            size.y = length;
            spriteRenderer.size = size;

            if (box != null)
            {
                Vector2 boxSize = box.size;
                boxSize.y = length;
                box.size = boxSize;
            }
        }
        else
        {
            // Simple sprite: stretch the whole object. The collider stretches with it.
            Vector3 scale = baseScale;
            scale.y = baseScale.y * (length / baseLength);
            transform.localScale = scale;
        }
    }
}

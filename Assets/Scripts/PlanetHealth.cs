using System;
using System.Collections;
using UnityEngine;

// Gives the planet health. Every asteroid that reaches the planet costs one health and is
// destroyed, and the planet's sprite switches to a more cracked one. At zero health the planet
// shows its most broken sprite for a moment, then disappears. Died is raised right away
// (PlanetGameManager listens for it to end the game).
//
// Setup: on the Planet, together with a CircleCollider2D that has "Is Trigger" ticked and is
// sized to the planet's sprite.
public class PlanetHealth : MonoBehaviour
{
    [Tooltip("How many asteroid hits the planet can take.")]
    [Min(1)]
    [SerializeField] private int maxHealth = 3;

    [Header("Cracks")]
    [Tooltip("Optional. The planet's SpriteRenderer. Found on this object if left empty.")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [Tooltip("The planet's look at each amount of damage. Element 0 = undamaged, then one more " +
             "crack per hit. The last one is shown when the planet is destroyed. With 3 health: " +
             "planet, planet_crack1, planet_crack2, planet_crack3.")]
    [SerializeField] private Sprite[] damageSprites;
    [Tooltip("Seconds the fully cracked planet stays on screen before it disappears.")]
    [Min(0f)]
    [SerializeField] private float destroyedSpriteTime = 0.4f;

    [Tooltip("Optional. Spawned where the planet was when it disappears (an explosion, for example).")]
    [SerializeField] private GameObject destroyedEffect;

    public int Health { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsDead => Health <= 0;

    // Current health, after every change.
    public event Action<int> HealthChanged;
    public event Action Died;

    private void Awake()
    {
        Health = maxHealth;
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
        UpdateSprite();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Only asteroids (anything with a SpaceObject) hurt the planet. The shield doesn't.
        SpaceObject asteroid = other.GetComponentInParent<SpaceObject>();
        if (asteroid == null || IsDead)
        {
            return;
        }

        // Turn it off right away so it can't hit twice before Destroy finishes.
        asteroid.gameObject.SetActive(false);
        Destroy(asteroid.gameObject);

        TakeDamage(1);
    }

    public void TakeDamage(int amount)
    {
        if (IsDead)
        {
            return;
        }

        Health = Mathf.Max(Health - amount, 0);
        UpdateSprite();
        HealthChanged?.Invoke(Health);

        if (Health == 0)
        {
            // Raised straight away so spawning and the shield stop while the cracked planet is shown.
            Died?.Invoke();
            StartCoroutine(Disappear());
        }
    }

    private IEnumerator Disappear()
    {
        yield return new WaitForSeconds(destroyedSpriteTime);

        if (destroyedEffect != null)
        {
            Instantiate(destroyedEffect, transform.position, Quaternion.identity);
        }
        gameObject.SetActive(false);
    }

    // One step further into damageSprites for every point of health lost.
    private void UpdateSprite()
    {
        if (spriteRenderer == null || damageSprites == null || damageSprites.Length == 0)
        {
            return;
        }

        int damage = maxHealth - Health;
        Sprite sprite = damageSprites[Mathf.Clamp(damage, 0, damageSprites.Length - 1)];
        if (sprite != null)
        {
            spriteRenderer.sprite = sprite;
        }
    }
}

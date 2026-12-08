using UnityEngine;

// Annihilates any regular space junk it touches. Other antimatter is left alone.
// Needs a Collider2D set to "Is Trigger" on the same object.
[RequireComponent(typeof(SpaceObject))]
public class Antimatter : MonoBehaviour
{
    [Tooltip("Optional particle effect spawned where the junk is erased.")]
    [SerializeField] private GameObject annihilationEffect;

    [Tooltip("Mass the black hole loses when it swallows this antimatter.")]
    [SerializeField] private float massLoss = 5f;

    public float MassLoss => massLoss;

    private void OnTriggerEnter2D(Collider2D other)
    {
        SpaceObject junk = other.GetComponentInParent<SpaceObject>();
        if (junk == null || junk.GetComponent<Antimatter>() != null)
        {
            return;
        }

        if (annihilationEffect != null)
        {
            Instantiate(annihilationEffect, junk.transform.position, Quaternion.identity);
        }

        Destroy(junk.gameObject);
    }
}

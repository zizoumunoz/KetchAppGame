using System;
using UnityEngine;

// Swallows space objects that touch it. Regular junk adds mass, antimatter removes it.
// Mass also drains over time, faster the bigger the hole is. The hole's size on screen
// follows its mass. Needs a CircleCollider2D set to "Is Trigger" on the same object.
public class BlackHole : MonoBehaviour
{
    [Header("Mass")]
    [SerializeField] private float startMass = 10f;
    [Tooltip("Mass can't go above this, so the hole never fills the screen.")]
    [SerializeField] private float maxMass = 200f;

    [Header("Decay")]
    [Tooltip("Mass lost per second no matter how big the hole is.")]
    [SerializeField] private float baseDecay = 0.5f;
    [Tooltip("Extra mass lost per second for each point of mass. Makes big holes drain faster.")]
    [SerializeField] private float decayPerMass = 0.03f;

    [Header("Size")]
    [Tooltip("Transform scale when the hole is at its starting mass.")]
    [SerializeField] private float startScale = 1f;
    [Tooltip("Largest the hole is allowed to get on screen.")]
    [SerializeField] private float maxScale = 2.5f;
    [Tooltip("How quickly the visible size catches up to the real mass.")]
    [SerializeField] private float scaleSpeed = 6f;

    [Header("Bank Shots")]
    [Tooltip("Extra mass for each bump in the chain. 0.5 = +50% per bump.")]
    [SerializeField] private float bankShotBonus = 0.5f;

    public float Mass { get; private set; }
    public bool IsEvaporated { get; private set; }

    // Hook these up from the GameManager and UI later.
    public event Action<float> MassChanged;
    // The object swallowed and the mass it added, bank shot bonus included.
    public event Action<SpaceObject, float> Swallowed;
    // The object swallowed and how many bumps it took to get there.
    public event Action<SpaceObject, int> BankShot;
    // Antimatter reached the hole. Passes the mass it removed.
    public event Action<float> AntimatterHit;
    public event Action Evaporated;

    private void Start()
    {
        Mass = startMass;
        transform.localScale = Vector3.one * TargetScale();
        MassChanged?.Invoke(Mass);
    }

    private void Update()
    {
        if (IsEvaporated)
        {
            return;
        }

        ChangeMass(-(baseDecay + Mass * decayPerMass) * Time.deltaTime);

        float scale = Mathf.Lerp(transform.localScale.x, TargetScale(), 1f - Mathf.Exp(-scaleSpeed * Time.deltaTime));
        transform.localScale = Vector3.one * scale;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TrySwallow(other);
    }

    // Also checked while overlapping, so junk that is flicked or bumped while already over
    // the hole still gets swallowed instead of having to leave and come back in.
    private void OnTriggerStay2D(Collider2D other)
    {
        TrySwallow(other);
    }

    private void TrySwallow(Collider2D other)
    {
        if (IsEvaporated)
        {
            return;
        }

        SpaceObject spaceObject = other.GetComponentInParent<SpaceObject>();
        if (spaceObject == null)
        {
            return;
        }

        Antimatter antimatter = spaceObject.GetComponent<Antimatter>();
        if (antimatter != null)
        {
            // Antimatter always hurts, even if the player didn't swipe it in.
            AntimatterHit?.Invoke(antimatter.MassLoss);
            ChangeMass(-antimatter.MassLoss);
        }
        else if (spaceObject.IsFlicked)
        {
            float gained = spaceObject.Mass * (1f + bankShotBonus * spaceObject.BumpDepth);
            ChangeMass(gained);
            Swallowed?.Invoke(spaceObject, gained);

            if (spaceObject.BumpDepth > 0)
            {
                BankShot?.Invoke(spaceObject, spaceObject.BumpDepth);
            }
        }
        else
        {
            // Junk the player didn't swipe just drifts past.
            return;
        }

        // Deactivate right away so the stay check can't swallow it twice before Destroy runs.
        spaceObject.gameObject.SetActive(false);
        Destroy(spaceObject.gameObject);
    }

    private void ChangeMass(float amount)
    {
        Mass = Mathf.Clamp(Mass + amount, 0f, maxMass);
        MassChanged?.Invoke(Mass);

        if (Mass <= 0f)
        {
            IsEvaporated = true;
            Evaporated?.Invoke();
        }
    }

    // Area grows with mass, so radius grows with its square root. Big gains get
    // gradually smaller on screen, which keeps the hole from taking over.
    private float TargetScale()
    {
        return Mathf.Min(startScale * Mathf.Sqrt(Mass / startMass), maxScale);
    }
}

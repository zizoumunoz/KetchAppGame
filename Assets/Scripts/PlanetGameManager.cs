using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ends the game when the planet dies: stops spawning, stops the shield, then shows the game over
// panel and the play again button. Play again reloads the scene for a fresh round.
// Also handles pausing: the pause button freezes the game, and pressing it again resumes.
//
// Setup: put this on an empty GameObject (e.g. "GameManager") and fill in the slots.
public class PlanetGameManager : MonoBehaviour
{
    [Header("Gameplay")]
    [SerializeField] private PlanetHealth planet;
    [Tooltip("Optional. Stopped at game over so no more asteroids appear.")]
    [SerializeField] private AsteroidSpawner spawner;
    [Tooltip("Optional. Hidden at game over.")]
    [SerializeField] private GameObject shield;

    [Header("Pause")]
    [Tooltip("Pauses the game. Pressing it again while paused resumes.")]
    [SerializeField] private Button pauseButton;
    [Tooltip("Optional. Shown while paused (e.g. a dark overlay with \"PAUSED\"). " +
             "While it's up, tapping anywhere outside a button also resumes.")]
    [SerializeField] private GameObject pausePanel;

    [Header("Camera Wobble")]
    [Tooltip("Optional. The CameraShake on the Main Camera. Found (or added) automatically if left empty.")]
    [SerializeField] private CameraShake cameraShake;
    [Tooltip("Wobble strength when the planet is hit but survives. 1 = full strength.")]
    [Range(0f, 1f)]
    [SerializeField] private float hitWobble = 0.5f;
    [Tooltip("Wobble strength for the final hit that destroys the planet.")]
    [Range(0f, 1f)]
    [SerializeField] private float destroyedWobble = 1f;

    [Header("Money")]
    [Tooltip("Dollars earned for every asteroid the shield deflects.")]
    [Min(0)]
    [SerializeField] private int moneyPerDeflection = 1;

    [Header("Sound")]
    [Tooltip("Played every time the planet takes damage.")]
    [SerializeField] private AudioClip damageClip;
    [Range(0f, 1f)]
    [SerializeField] private float damageVolume = 1f;
    [Tooltip("Random pitch change per hit, so repeated hits don't sound identical. 0.1 = up to 10% higher or lower.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float damagePitchVariation = 0.08f;
    [Tooltip("Played every time the shield deflects something.")]
    [SerializeField] private AudioClip deflectClip;
    [Range(0f, 1f)]
    [SerializeField] private float deflectVolume = 1f;
    [Tooltip("Random pitch change per deflection, so a run of deflections doesn't sound repetitive.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float deflectPitchVariation = 0.1f;
    [Tooltip("Played every time the planet's defense guns fire.")]
    [SerializeField] private AudioClip shootClip;
    [Range(0f, 1f)]
    [SerializeField] private float shootVolume = 0.7f;
    [Tooltip("Random pitch change per shot. Rapid fire at high upgrade levels sounds better with some variation.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float shootPitchVariation = 0.1f;

    [Header("Game Over")]
    [SerializeField] private GameObject gameOverPanel;
    [Tooltip("Shown with the panel. Pressing it starts a new round.")]
    [SerializeField] private Button playAgainButton;
    [Tooltip("Seconds between the planet disappearing and the game over screen, so the player sees what happened.")]
    [Min(0f)]
    [SerializeField] private float gameOverDelay = 0.75f;

    private bool isPaused;
    private bool pausedByMenu;
    private bool isGameOver;
    private ShieldController shieldController;
    private ShieldDeflector shieldDeflector;
    private PlanetTurret planetTurret;
    private AudioSource sfxSource;

    private void Awake()
    {
        if (shield != null)
        {
            shieldController = shield.GetComponent<ShieldController>();
            shieldDeflector = shield.GetComponent<ShieldDeflector>();
        }
        planetTurret = planet.GetComponent<PlanetTurret>();

        // Sounds play from here rather than from the planet, which switches itself off when
        // destroyed and would cut the last hit's sound short. 2D, so volume doesn't depend on
        // where anything is on screen.
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        // So the wobble works without any extra setup.
        if (cameraShake == null && Camera.main != null)
        {
            cameraShake = Camera.main.GetComponent<CameraShake>();
            if (cameraShake == null)
            {
                cameraShake = Camera.main.gameObject.AddComponent<CameraShake>();
            }
        }
    }

    private void OnEnable()
    {
        planet.HealthChanged += OnPlanetHit;
        planet.Died += OnPlanetDied;
        if (shieldDeflector != null)
        {
            shieldDeflector.Deflected += OnDeflected;
        }
        if (planetTurret != null)
        {
            planetTurret.Fired += OnTurretFired;
        }
        playAgainButton.onClick.AddListener(PlayAgain);
        if (pauseButton != null)
        {
            pauseButton.onClick.AddListener(TogglePause);
        }
    }

    private void OnDisable()
    {
        planet.HealthChanged -= OnPlanetHit;
        planet.Died -= OnPlanetDied;
        if (shieldDeflector != null)
        {
            shieldDeflector.Deflected -= OnDeflected;
        }
        if (planetTurret != null)
        {
            planetTurret.Fired -= OnTurretFired;
        }
        playAgainButton.onClick.RemoveListener(PlayAgain);
        if (pauseButton != null)
        {
            pauseButton.onClick.RemoveListener(TogglePause);
        }
    }

    private void Update()
    {
        // With a pause panel up, a tap anywhere also resumes. Taps on buttons are left to the
        // buttons, otherwise tapping the pause button would resume and then pause again.
        // Not while a menu (the shop) has the game paused: taps there belong to the menu.
        if (!isPaused || pausedByMenu || pausePanel == null)
        {
            return;
        }

        Pointer pointer = Pointer.current;
        if (pointer == null || !pointer.press.wasPressedThisFrame)
        {
            return;
        }

        if (!IsOverButton(pointer.position.ReadValue()))
        {
            Resume();
        }
    }

    // Reused for UI raycasts so checking a tap doesn't create garbage.
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    // True if the screen position is on a button (or any other clickable UI control).
    // Panels, images and text don't count, so tapping the pause panel itself still resumes.
    private bool IsOverButton(Vector2 screenPosition)
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        PointerEventData data = new PointerEventData(EventSystem.current) { position = screenPosition };
        uiHits.Clear();
        EventSystem.current.RaycastAll(data, uiHits);

        foreach (RaycastResult hit in uiHits)
        {
            if (hit.gameObject.GetComponentInParent<Selectable>() != null)
            {
                return true;
            }
        }
        return false;
    }

    // Called by the pause button.
    public void TogglePause()
    {
        // While a menu is open, only the menu itself closes it.
        if (pausedByMenu)
        {
            return;
        }

        if (isPaused)
        {
            Resume();
        }
        else
        {
            Pause();
        }
    }

    public void Pause()
    {
        if (isPaused || isGameOver)
        {
            return;
        }

        isPaused = true;
        // Freezes movement, physics, spawning and timers.
        Time.timeScale = 0f;
        // Stop the shield following the finger, so it doesn't jump around while paused.
        if (shieldController != null)
        {
            shieldController.enabled = false;
        }
        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }
    }

    // Freezes the game for a menu (the shop) without showing the pause panel.
    public void PauseForMenu()
    {
        if (isGameOver)
        {
            return;
        }

        Pause();
        pausedByMenu = true;
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    // Called when that menu closes.
    public void ResumeFromMenu()
    {
        if (!pausedByMenu)
        {
            return;
        }

        pausedByMenu = false;
        Resume();
    }

    public void Resume()
    {
        if (!isPaused)
        {
            return;
        }

        isPaused = false;
        pausedByMenu = false;
        Time.timeScale = 1f;
        if (shieldController != null)
        {
            shieldController.enabled = true;
        }
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    // Pause automatically when the player leaves the app (home button, phone call, ...).
    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            Pause();
        }
    }

    private void Start()
    {
        // Time scale survives scene reloads, so make sure a new round never starts frozen.
        Time.timeScale = 1f;

        // Hidden until the game is over, however they were left in the scene.
        gameOverPanel.SetActive(false);
        playAgainButton.gameObject.SetActive(false);
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    // Health only ever goes down, so every change is a hit. The last hit wobbles harder.
    private void OnPlanetHit(int healthLeft)
    {
        if (cameraShake != null)
        {
            cameraShake.AddTrauma(healthLeft > 0 ? hitWobble : destroyedWobble);
        }

        PlaySound(damageClip, damageVolume, damagePitchVariation);
    }

    private void OnDeflected(Rigidbody2D asteroid)
    {
        Wallet.Add(moneyPerDeflection);
        PlaySound(deflectClip, deflectVolume, deflectPitchVariation);
    }

    private void OnTurretFired()
    {
        PlaySound(shootClip, shootVolume, shootPitchVariation);
    }

    private void PlaySound(AudioClip clip, float volume, float pitchVariation)
    {
        if (clip == null)
        {
            return;
        }

        sfxSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        sfxSource.PlayOneShot(clip, volume);
    }

    private void OnPlanetDied()
    {
        isGameOver = true;
        // Nothing left to pause.
        if (pauseButton != null)
        {
            pauseButton.gameObject.SetActive(false);
        }

        if (spawner != null)
        {
            spawner.enabled = false;
        }
        if (shield != null)
        {
            shield.SetActive(false);
        }

        StartCoroutine(ShowGameOver());
    }

    private IEnumerator ShowGameOver()
    {
        yield return new WaitForSeconds(gameOverDelay);

        gameOverPanel.SetActive(true);
        playAgainButton.gameObject.SetActive(true);
    }

    public void PlayAgain()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}

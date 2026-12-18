using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runs a round: waits on the start screen for the first tap, keeps score, handles pausing,
// ends the game when the black hole evaporates, shows the game over screen and restarts.
public class GameManager : MonoBehaviour
{
    [Header("Gameplay")]
    [SerializeField] private BlackHole blackHole;
    [SerializeField] private AsteroidSpawner spawner;
    [SerializeField] private SwipeController swipeController;

    [Header("Start")]
    [Tooltip("Shown until the player taps or clicks anywhere.")]
    [SerializeField] private GameObject startPanel;

    [Header("Pause")]
    [Tooltip("Pauses the game when pressed. Only shown while playing.")]
    [SerializeField] private Button pauseButton;
    [Tooltip("Shown while paused. Tapping or clicking anywhere resumes.")]
    [SerializeField] private GameObject pausePanel;

    [Header("HUD")]
    [Tooltip("Optional. Shows the score while playing.")]
    [SerializeField] private TMP_Text scoreText;
    [Tooltip("Optional. Flashes when junk is bumped into the black hole by other junk.")]
    [SerializeField] private TMP_Text bankShotText;
    [Tooltip("How long the bank shot text stays on screen.")]
    [SerializeField] private float bankShotTextDuration = 0.8f;

    [Header("Game Over")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text finalScoreText;
    [Tooltip("Pause between the hole evaporating and the panel appearing, so the player sees what happened.")]
    [SerializeField] private float gameOverDelay = 0.75f;

    [Header("Feedback")]
    [Tooltip("Optional. Found on (or added to) the main camera if left empty.")]
    [SerializeField] private CameraShake cameraShake;
    [Tooltip("Shake strength when antimatter hits the black hole. 1 = full strength.")]
    [Range(0f, 1f)]
    [SerializeField] private float antimatterShake = 0.6f;

    private int score;
    private bool waitingToStart;
    private bool isPaused;
    private Coroutine bankShotRoutine;

    private void Awake()
    {
        // Android defaults to 30 fps, which makes swiping feel sluggish.
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        // So the shake works without any Inspector setup.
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
        blackHole.Swallowed += OnSwallowed;
        blackHole.BankShot += OnBankShot;
        blackHole.AntimatterHit += OnAntimatterHit;
        blackHole.Evaporated += OnEvaporated;
        pauseButton.onClick.AddListener(Pause);
    }

    private void OnDisable()
    {
        blackHole.Swallowed -= OnSwallowed;
        blackHole.BankShot -= OnBankShot;
        blackHole.AntimatterHit -= OnAntimatterHit;
        blackHole.Evaporated -= OnEvaporated;
        pauseButton.onClick.RemoveListener(Pause);
    }

    private void Start()
    {
        // Time scale survives scene reloads, so make sure a new round never starts frozen.
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
        pauseButton.gameObject.SetActive(false);

        gameOverPanel.SetActive(false);
        if (bankShotText != null)
        {
            bankShotText.gameObject.SetActive(false);
        }
        UpdateScoreText();

        // Freeze the round until the first tap: no spawning, no swiping and no mass drain.
        waitingToStart = true;
        spawner.enabled = false;
        swipeController.enabled = false;
        blackHole.enabled = false;
        startPanel.SetActive(true);
    }

    private void Update()
    {
        if (!waitingToStart && !isPaused)
        {
            return;
        }

        // Pointer covers both a tap on a phone and a mouse click in the Editor.
        Pointer pointer = Pointer.current;
        if (pointer == null || !pointer.press.wasPressedThisFrame)
        {
            return;
        }

        if (waitingToStart)
        {
            StartGame();
        }
        else
        {
            Resume();
        }
    }

    private void StartGame()
    {
        waitingToStart = false;
        startPanel.SetActive(false);
        pauseButton.gameObject.SetActive(true);
        spawner.enabled = true;
        swipeController.enabled = true;
        blackHole.enabled = true;
    }

    // Called by the pause button.
    public void Pause()
    {
        if (isPaused || waitingToStart)
        {
            return;
        }

        isPaused = true;
        Time.timeScale = 0f;
        swipeController.enabled = false;
        pauseButton.gameObject.SetActive(false);
        pausePanel.SetActive(true);
    }

    private void Resume()
    {
        isPaused = false;
        Time.timeScale = 1f;
        swipeController.enabled = true;
        pausePanel.SetActive(false);
        pauseButton.gameObject.SetActive(true);
    }

    // Pause automatically when the player leaves the app (home button, phone call, ...).
    private void OnApplicationPause(bool paused)
    {
        if (paused && pauseButton.gameObject.activeInHierarchy)
        {
            Pause();
        }
    }

    private void OnSwallowed(SpaceObject spaceObject, float massGained)
    {
        score += Mathf.RoundToInt(massGained);
        UpdateScoreText();
    }

    private void OnAntimatterHit(float massLost)
    {
        if (cameraShake != null)
        {
            cameraShake.AddTrauma(antimatterShake);
        }
    }

    private void OnBankShot(SpaceObject spaceObject, int bumps)
    {
        if (bankShotText == null)
        {
            return;
        }

        if (bankShotRoutine != null)
        {
            StopCoroutine(bankShotRoutine);
        }
        bankShotRoutine = StartCoroutine(ShowBankShot(bumps));
    }

    private IEnumerator ShowBankShot(int bumps)
    {
        bankShotText.text = bumps > 1 ? $"BANK SHOT x{bumps}!" : "BANK SHOT!";
        bankShotText.gameObject.SetActive(true);

        yield return new WaitForSeconds(bankShotTextDuration);

        bankShotText.gameObject.SetActive(false);
        bankShotRoutine = null;
    }

    private void OnEvaporated()
    {
        spawner.enabled = false;
        swipeController.enabled = false;
        pauseButton.gameObject.SetActive(false);
        blackHole.gameObject.SetActive(false);

        StartCoroutine(ShowGameOver());
    }

    private IEnumerator ShowGameOver()
    {
        yield return new WaitForSeconds(gameOverDelay);

        if (scoreText != null)
        {
            scoreText.gameObject.SetActive(false);
        }
        if (bankShotText != null)
        {
            bankShotText.gameObject.SetActive(false);
        }

        finalScoreText.text = $"Score: {score}";
        gameOverPanel.SetActive(true);
    }

    // Hook this up to the Retry button's OnClick.
    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void UpdateScoreText()
    {
        if (scoreText != null)
        {
            scoreText.text = score.ToString();
        }
    }
}

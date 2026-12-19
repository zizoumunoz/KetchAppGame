using UnityEngine;
using UnityEngine.UI;

// Opens and closes the shop. The shop button toggles the shop panel, and the game is paused
// while it's open so asteroids don't hit the planet while the player shops.
//
// Setup: on any always-active object (e.g. the GameManager or the Canvas). Fill in the slots.
public class ShopMenu : MonoBehaviour
{
    [Tooltip("Opens the shop, and closes it when pressed again.")]
    [SerializeField] private Button shopButton;
    [SerializeField] private GameObject shopPanel;
    [Tooltip("Optional. A button inside the shop that closes it.")]
    [SerializeField] private Button closeButton;
    [Tooltip("Pauses the game while the shop is open.")]
    [SerializeField] private PlanetGameManager gameManager;

    public bool IsOpen => shopPanel != null && shopPanel.activeSelf;

    private void OnEnable()
    {
        shopButton.onClick.AddListener(Toggle);
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(Close);
        }
    }

    private void OnDisable()
    {
        shopButton.onClick.RemoveListener(Toggle);
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Close);
        }
    }

    private void Start()
    {
        shopPanel.SetActive(false);
    }

    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    public void Open()
    {
        shopPanel.SetActive(true);
        if (gameManager != null)
        {
            gameManager.PauseForMenu();
        }
    }

    public void Close()
    {
        shopPanel.SetActive(false);
        if (gameManager != null)
        {
            gameManager.ResumeFromMenu();
        }
    }
}

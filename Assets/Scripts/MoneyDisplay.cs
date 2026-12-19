using TMPro;
using UnityEngine;

// Shows the player's money (from Wallet) in a text, and updates it whenever the money changes.
//
// Setup: on the MoneyBox. Uses the TextMeshPro text inside it automatically, or drag a
// specific text into the slot.
public class MoneyDisplay : MonoBehaviour
{
    [Tooltip("Optional. The text that shows the money. Uses the first TextMeshPro text inside this object if left empty.")]
    [SerializeField] private TMP_Text moneyText;

    [Tooltip("How the money is written. {0} is replaced by the amount.")]
    [SerializeField] private string format = "${0}";

    private void Awake()
    {
        if (moneyText == null)
        {
            moneyText = GetComponentInChildren<TMP_Text>(true);
        }
    }

    private void OnEnable()
    {
        Wallet.Changed += Show;
        Show(Wallet.Money);
    }

    private void OnDisable()
    {
        Wallet.Changed -= Show;
    }

    private void Show(int money)
    {
        if (moneyText != null)
        {
            moneyText.text = string.Format(format, money.ToString("N0"));
        }
    }
}

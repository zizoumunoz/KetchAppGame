using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A buy button for one upgrade in the shop. Pressing it buys the next level if the player can
// afford it and it isn't maxed out. Shows the current level in a separate text next to it.
// The price is read from the button's own label ("Bigger Shield $10" costs 10), so changing the
// label changes the price.
//
// Setup: on the buy button (e.g. BiggerShieldButton). Drag the level text (NumberOfUpgrade)
// into Level Text.
[RequireComponent(typeof(Button))]
public class ShopUpgradeButton : MonoBehaviour
{
    [Tooltip("Which upgrade this button buys. Must match the upgrade's code name, e.g. ShieldLength.")]
    [SerializeField] private string upgradeName = ShieldLength.UpgradeName;

    [Tooltip("Most levels that can be bought.")]
    [Min(1)]
    [SerializeField] private int maxLevel = 5;

    [Tooltip("Read the price from the first \"$number\" in the button's label.")]
    [SerializeField] private bool priceFromLabel = true;
    [Tooltip("Price used when not reading it from the label, or if the label has no $ price.")]
    [Min(0)]
    [SerializeField] private int price = 10;

    [Tooltip("Shows the current level, e.g. the NumberOfUpgrade text next to the button.")]
    [SerializeField] private TMP_Text levelText;
    [Tooltip("How the level is written. {0} = current level, {1} = max level. E.g. \"{0}/{1}\".")]
    [SerializeField] private string levelFormat = "{0}";

    private Button button;
    private TMP_Text label;
    private string originalLabel;

    private void Awake()
    {
        button = GetComponent<Button>();
        label = GetComponentInChildren<TMP_Text>(true);
        originalLabel = label != null ? label.text : null;

        if (priceFromLabel && originalLabel != null)
        {
            Match match = Regex.Match(originalLabel, @"\$\s*([\d,]+)");
            if (match.Success && int.TryParse(match.Groups[1].Value.Replace(",", ""), out int labelPrice))
            {
                price = labelPrice;
            }
            else
            {
                Debug.LogWarning($"ShopUpgradeButton: no \"$price\" found in \"{originalLabel}\", using {price}.", this);
            }
        }
    }

    private void OnEnable()
    {
        button.onClick.AddListener(Buy);
        Wallet.Changed += OnMoneyChanged;
        Upgrades.Changed += OnUpgradeChanged;
        Refresh();
    }

    private void OnDisable()
    {
        button.onClick.RemoveListener(Buy);
        Wallet.Changed -= OnMoneyChanged;
        Upgrades.Changed -= OnUpgradeChanged;
    }

    private void Buy()
    {
        Upgrades.TryBuy(upgradeName, price, maxLevel);
        // Refresh happens through the Changed events.
    }

    private void OnMoneyChanged(int money) => Refresh();

    private void OnUpgradeChanged(string upgrade, int level)
    {
        if (upgrade == upgradeName)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        int level = Upgrades.GetLevel(upgradeName);
        bool maxed = level >= maxLevel;

        if (levelText != null)
        {
            levelText.text = string.Format(levelFormat, level, maxLevel);
        }

        // Greyed out when maxed or too expensive, so the player can see why it won't buy.
        button.interactable = !maxed && Wallet.Money >= price;

        if (label != null && originalLabel != null)
        {
            label.text = maxed ? Regex.Replace(originalLabel, @"\$\s*[\d,]+", "MAX") : originalLabel;
        }
    }
}

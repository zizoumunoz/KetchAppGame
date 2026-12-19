using System;
using UnityEngine;

// Every upgrade the player has bought, by name (e.g. "ShieldLength"), saved on the device with
// PlayerPrefs like the Wallet. Each upgrade is just a level: 0 = not bought yet.
public static class Upgrades
{
    // Raised with the upgrade's name and its new level whenever one is bought.
    public static event Action<string, int> Changed;

    public static int GetLevel(string upgrade) => PlayerPrefs.GetInt(Key(upgrade), 0);

    // Buys the next level if it isn't maxed out and the player can pay. Returns true on success.
    public static bool TryBuy(string upgrade, int cost, int maxLevel)
    {
        int level = GetLevel(upgrade);
        if (level >= maxLevel || !Wallet.TrySpend(cost))
        {
            return false;
        }

        level++;
        PlayerPrefs.SetInt(Key(upgrade), level);
        PlayerPrefs.Save();
        Changed?.Invoke(upgrade, level);
        return true;
    }

    private static string Key(string upgrade) => "Upgrade_" + upgrade;

#if UNITY_EDITOR
    // Handy while testing.
    [UnityEditor.MenuItem("Tools/Upgrades/Reset Shield Length")]
    private static void ResetShieldLength() => ResetUpgrade(ShieldLength.UpgradeName);

    [UnityEditor.MenuItem("Tools/Upgrades/Reset Defense Guns")]
    private static void ResetDefenseGuns() => ResetUpgrade(PlanetTurret.UpgradeName);

    private static void ResetUpgrade(string upgrade)
    {
        PlayerPrefs.DeleteKey(Key(upgrade));
        PlayerPrefs.Save();
        Changed?.Invoke(upgrade, 0);
        Debug.Log($"{upgrade} upgrade reset to level 0.");
    }
#endif
}

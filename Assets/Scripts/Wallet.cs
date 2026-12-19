using System;
using UnityEngine;

// The player's money. Saved on the device with PlayerPrefs, so it carries over between rounds
// and survives closing the app (it's wiped if the app is uninstalled or its data is cleared).
public static class Wallet
{
    private const string MoneyKey = "Money";

    // Raised with the new amount every time the money changes.
    public static event Action<int> Changed;

    public static int Money => PlayerPrefs.GetInt(MoneyKey, 0);

    public static void Add(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        Set(Money + amount);
    }

    // For the shop later. Takes the money and returns true only if there's enough.
    public static bool TrySpend(int amount)
    {
        if (amount < 0 || Money < amount)
        {
            return false;
        }

        Set(Money - amount);
        return true;
    }

    private static void Set(int amount)
    {
        PlayerPrefs.SetInt(MoneyKey, amount);
        // Write to disk now. Android can kill a backgrounded app without warning.
        PlayerPrefs.Save();
        Changed?.Invoke(amount);
    }

#if UNITY_EDITOR
    // Handy while testing: Tools > Wallet > ...
    [UnityEditor.MenuItem("Tools/Wallet/Reset Money")]
    private static void ResetMoney()
    {
        Set(0);
        Debug.Log("Money reset to $0.");
    }

    [UnityEditor.MenuItem("Tools/Wallet/Add $100")]
    private static void AddTestMoney()
    {
        Add(100);
        Debug.Log($"Money is now ${Money}.");
    }
#endif
}

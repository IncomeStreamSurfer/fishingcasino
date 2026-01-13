using UnityEngine;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // Legacy coins field - now delegated to GoldSystem
    [System.Obsolete("Use GoldSystem.Instance instead")]
    public int coins { get { return GoldSystem.Instance != null ? GoldSystem.Instance.GetTotalGold() : 0; } }

    public int totalFishCaught = 0;
    public Dictionary<string, int> fishInventory = new Dictionary<string, int>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Ensure GoldSystem exists
            if (GoldSystem.Instance == null)
            {
                gameObject.AddComponent<GoldSystem>();
            }
        }
        else Destroy(gameObject);
    }

    /// <summary>
    /// Add coins - now delegates to GoldSystem (adds to session gold)
    /// </summary>
    public void AddCoins(int amount)
    {
        if (GoldSystem.Instance != null)
        {
            if (amount > 0)
                GoldSystem.Instance.AddSessionGold(amount);
            else if (amount < 0)
                GoldSystem.Instance.SpendGold(-amount);
        }
    }

    public void SetGoldMultiplier(float multiplier)
    {
        if (GoldSystem.Instance != null)
            GoldSystem.Instance.SetGoldMultiplier(multiplier);
    }

    public float GetGoldMultiplier()
    {
        return GoldSystem.Instance != null ? GoldSystem.Instance.GetGoldMultiplier() : 1f;
    }

    public void AddFish(FishData fish)
    {
        if (!fishInventory.ContainsKey(fish.id))
            fishInventory[fish.id] = 0;
        fishInventory[fish.id]++;
        totalFishCaught++;
    }

    /// <summary>
    /// Get total gold (session + wallet) - legacy compatibility
    /// </summary>
    public int GetCoins()
    {
        return GoldSystem.Instance != null ? GoldSystem.Instance.GetTotalGold() : 0;
    }

    /// <summary>
    /// Set coins (session gold) - for save/load and reset functionality
    /// </summary>
    public void SetCoins(int amount)
    {
        if (GoldSystem.Instance != null)
        {
            GoldSystem.Instance.SetSessionGold(amount);
        }
    }

    /// <summary>
    /// Get session gold only (unsafe, lost on death)
    /// </summary>
    public int GetSessionGold()
    {
        return GoldSystem.Instance != null ? GoldSystem.Instance.GetSessionGold() : 0;
    }

    /// <summary>
    /// Get wallet gold only (safe, never lost)
    /// </summary>
    public int GetWalletGold()
    {
        return GoldSystem.Instance != null ? GoldSystem.Instance.GetWalletGold() : 0;
    }

    public int GetTotalFishCaught()
    {
        return totalFishCaught;
    }

    public void ResetOnDeath()
    {
        // Player loses fish AND session gold when they die
        Debug.Log($"DEATH PENALTY: Lost {totalFishCaught} fish and session gold!");

        // GoldSystem handles gold loss
        if (GoldSystem.Instance != null)
        {
            GoldSystem.Instance.OnPlayerDeath();
        }

        totalFishCaught = 0;
        fishInventory.Clear();
    }

    // Reset fish stats only - keeps gold and cosmetics
    public void ResetFishStats()
    {
        Debug.Log($"Resetting fish stats - lost {totalFishCaught} fish.");
        totalFishCaught = 0;
        fishInventory.Clear();
    }

    /// <summary>
    /// Get unsaved gold (session gold that will be lost on death)
    /// </summary>
    public int GetUnsavedGold()
    {
        return GoldSystem.Instance != null ? GoldSystem.Instance.GetSessionGold() : 0;
    }

    /// <summary>
    /// Get saved gold (wallet gold that is safe)
    /// </summary>
    public int GetSavedGold()
    {
        return GoldSystem.Instance != null ? GoldSystem.Instance.GetWalletGold() : 0;
    }

    /// <summary>
    /// Lose all unsaved gold (called on game over)
    /// </summary>
    public void LoseUnsavedGold()
    {
        if (GoldSystem.Instance != null)
        {
            int lost = GoldSystem.Instance.GetSessionGold();
            GoldSystem.Instance.OnPlayerDeath();
            Debug.Log("Lost " + lost + " unsaved gold on game over!");
        }
    }
}

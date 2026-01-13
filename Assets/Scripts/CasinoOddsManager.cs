using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Casino-style odds manager for fish gold values.
/// Implements "scratch card" style variance with ~48-52% return rate.
/// Entry cost is $1 = 100g, with variable payouts based on RNG multipliers.
/// </summary>
public class CasinoOddsManager : MonoBehaviour
{
    public static CasinoOddsManager Instance { get; private set; }

    // ============ CASINO CONFIGURATION ============
    // Entry cost in gold equivalent ($1 = 100g)
    public const int ENTRY_COST_GOLD = 100;

    // Target return rate (50% = fair, <50% = house edge)
    private const float TARGET_RETURN_RATE = 0.50f; // 50% average return

    // ============ BASE VALUES (before multipliers) ============
    // These are the "face value" that gets modified by RNG
    private Dictionary<Rarity, RarityConfig> rarityConfigs = new Dictionary<Rarity, RarityConfig>();

    // ============ SESSION TRACKING ============
    private int sessionGoldSpent = 0;      // Entry fees paid
    private int sessionGoldEarned = 0;     // Gold from fish catches
    private int sessionCatchCount = 0;     // Total fish caught this session
    private int sessionJackpotCount = 0;   // Number of jackpot multipliers hit
    private float sessionStartTime;

    // Last catch info for display
    private int lastCatchBaseValue = 0;
    private float lastCatchMultiplier = 1f;
    private int lastCatchFinalValue = 0;
    private bool lastCatchWasJackpot = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateInstance()
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("CasinoOddsManager");
            go.AddComponent<CasinoOddsManager>();
        }
    }

    // ============ MULTIPLIER TIERS ============
    // Scratch card style - most are low, some are big
    private readonly MultiplierTier[] commonMultipliers = new MultiplierTier[]
    {
        new MultiplierTier(0.1f, 0.3f, 25f),   // 25% chance: 0.1x-0.3x (bust)
        new MultiplierTier(0.3f, 0.6f, 35f),   // 35% chance: 0.3x-0.6x (small loss)
        new MultiplierTier(0.6f, 1.0f, 25f),   // 25% chance: 0.6x-1.0x (break even)
        new MultiplierTier(1.0f, 1.5f, 10f),   // 10% chance: 1.0x-1.5x (small win)
        new MultiplierTier(1.5f, 2.5f, 4f),    // 4% chance: 1.5x-2.5x (nice win)
        new MultiplierTier(2.5f, 5.0f, 1f),    // 1% chance: 2.5x-5.0x (big win!)
    };

    private readonly MultiplierTier[] uncommonMultipliers = new MultiplierTier[]
    {
        new MultiplierTier(0.2f, 0.5f, 15f),   // 15% chance: 0.2x-0.5x (bust)
        new MultiplierTier(0.5f, 0.8f, 30f),   // 30% chance: 0.5x-0.8x (small loss)
        new MultiplierTier(0.8f, 1.2f, 30f),   // 30% chance: 0.8x-1.2x (break even)
        new MultiplierTier(1.2f, 2.0f, 15f),   // 15% chance: 1.2x-2.0x (nice win)
        new MultiplierTier(2.0f, 4.0f, 8f),    // 8% chance: 2.0x-4.0x (big win)
        new MultiplierTier(4.0f, 8.0f, 2f),    // 2% chance: 4.0x-8.0x (jackpot!)
    };

    private readonly MultiplierTier[] rareMultipliers = new MultiplierTier[]
    {
        new MultiplierTier(0.3f, 0.6f, 10f),   // 10% chance: 0.3x-0.6x (bad luck)
        new MultiplierTier(0.6f, 1.0f, 25f),   // 25% chance: 0.6x-1.0x (small loss)
        new MultiplierTier(1.0f, 1.5f, 35f),   // 35% chance: 1.0x-1.5x (decent)
        new MultiplierTier(1.5f, 2.5f, 20f),   // 20% chance: 1.5x-2.5x (nice win)
        new MultiplierTier(2.5f, 5.0f, 8f),    // 8% chance: 2.5x-5.0x (big win!)
        new MultiplierTier(5.0f, 10.0f, 2f),   // 2% chance: 5.0x-10.0x (JACKPOT!)
    };

    private readonly MultiplierTier[] epicMultipliers = new MultiplierTier[]
    {
        new MultiplierTier(0.5f, 0.8f, 5f),    // 5% chance: 0.5x-0.8x (unlucky)
        new MultiplierTier(0.8f, 1.2f, 20f),   // 20% chance: 0.8x-1.2x (break even)
        new MultiplierTier(1.2f, 2.0f, 40f),   // 40% chance: 1.2x-2.0x (good)
        new MultiplierTier(2.0f, 3.5f, 25f),   // 25% chance: 2.0x-3.5x (great!)
        new MultiplierTier(3.5f, 6.0f, 8f),    // 8% chance: 3.5x-6.0x (amazing!)
        new MultiplierTier(6.0f, 10.0f, 2f),   // 2% chance: 6.0x-10.0x (MEGA JACKPOT!)
    };

    private readonly MultiplierTier[] legendaryMultipliers = new MultiplierTier[]
    {
        new MultiplierTier(0.8f, 1.2f, 10f),   // 10% chance: 0.8x-1.2x (break even)
        new MultiplierTier(1.2f, 2.0f, 30f),   // 30% chance: 1.2x-2.0x (good)
        new MultiplierTier(2.0f, 3.0f, 35f),   // 35% chance: 2.0x-3.0x (great)
        new MultiplierTier(3.0f, 5.0f, 18f),   // 18% chance: 3.0x-5.0x (amazing!)
        new MultiplierTier(5.0f, 8.0f, 5f),    // 5% chance: 5.0x-8.0x (legendary!)
        new MultiplierTier(8.0f, 15.0f, 2f),   // 2% chance: 8.0x-15.0x (ULTRA JACKPOT!)
    };

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            InitializeRarityConfigs();
            StartNewSession();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void InitializeRarityConfigs()
    {
        // Base values per rarity (before multipliers)
        // These represent the "expected" value range
        rarityConfigs[Rarity.Common] = new RarityConfig(3, 8);        // 3-8g base
        rarityConfigs[Rarity.Uncommon] = new RarityConfig(20, 50);    // 20-50g base
        rarityConfigs[Rarity.Rare] = new RarityConfig(75, 150);       // 75-150g base
        rarityConfigs[Rarity.Epic] = new RarityConfig(500, 1500);     // 500-1500g base
        rarityConfigs[Rarity.Legendary] = new RarityConfig(3000, 8000); // 3000-8000g base
        rarityConfigs[Rarity.Mythic] = new RarityConfig(50000, 150000); // 50k-150k base
    }

    public void StartNewSession()
    {
        sessionGoldSpent = 0;
        sessionGoldEarned = 0;
        sessionCatchCount = 0;
        sessionJackpotCount = 0;
        sessionStartTime = Time.time;
        Debug.Log("[CASINO] New session started!");
    }

    /// <summary>
    /// Called when player pays entry fee (deducts gold)
    /// </summary>
    public void PayEntryFee()
    {
        sessionGoldSpent += ENTRY_COST_GOLD;
        if (GameManager.Instance != null)
        {
            // Actually deduct the entry cost
            GameManager.Instance.AddCoins(-ENTRY_COST_GOLD);
        }
        Debug.Log($"[CASINO] Entry fee paid: {ENTRY_COST_GOLD}g (Session total: {sessionGoldSpent}g)");
    }

    /// <summary>
    /// Check if player can afford to fish
    /// </summary>
    public bool CanAffordToFish()
    {
        if (GameManager.Instance == null) return true;
        return GameManager.Instance.GetCoins() >= ENTRY_COST_GOLD;
    }

    /// <summary>
    /// Calculate dynamic gold value for a caught fish with casino-style variance
    /// </summary>
    public int CalculateCasinoGoldValue(FishData fish)
    {
        if (!rarityConfigs.ContainsKey(fish.rarity))
        {
            // Fallback to base coin value
            return fish.coinValue;
        }

        RarityConfig config = rarityConfigs[fish.rarity];

        // Step 1: Roll base value within rarity range
        int baseValue = Random.Range(config.minBaseGold, config.maxBaseGold + 1);

        // Step 2: Roll multiplier based on rarity
        float multiplier = GetRandomMultiplier(fish.rarity);

        // Step 3: Calculate final value
        int finalValue = Mathf.RoundToInt(baseValue * multiplier);

        // Minimum payout is 1g
        finalValue = Mathf.Max(1, finalValue);

        // Track jackpots (multiplier >= 3x)
        bool isJackpot = multiplier >= 3.0f;
        if (isJackpot)
        {
            sessionJackpotCount++;
        }

        // Store last catch info
        lastCatchBaseValue = baseValue;
        lastCatchMultiplier = multiplier;
        lastCatchFinalValue = finalValue;
        lastCatchWasJackpot = isJackpot;

        // Track session earnings
        sessionGoldEarned += finalValue;
        sessionCatchCount++;

        Debug.Log($"[CASINO] {fish.fishName}: Base {baseValue}g x {multiplier:F2} = {finalValue}g" +
                  (isJackpot ? " JACKPOT!" : ""));

        return finalValue;
    }

    float GetRandomMultiplier(Rarity rarity)
    {
        MultiplierTier[] tiers;

        switch (rarity)
        {
            case Rarity.Common:
                tiers = commonMultipliers;
                break;
            case Rarity.Uncommon:
                tiers = uncommonMultipliers;
                break;
            case Rarity.Rare:
                tiers = rareMultipliers;
                break;
            case Rarity.Epic:
                tiers = epicMultipliers;
                break;
            case Rarity.Legendary:
            case Rarity.Mythic:
                tiers = legendaryMultipliers;
                break;
            default:
                return 1.0f;
        }

        // Roll for tier
        float roll = Random.Range(0f, 100f);
        float cumulative = 0f;

        foreach (var tier in tiers)
        {
            cumulative += tier.chance;
            if (roll <= cumulative)
            {
                // Return random value within tier range
                return Random.Range(tier.minMultiplier, tier.maxMultiplier);
            }
        }

        // Fallback
        return 1.0f;
    }

    // ============ SESSION STATS ============

    public int GetSessionGoldSpent() => sessionGoldSpent;
    public int GetSessionGoldEarned() => sessionGoldEarned;
    public int GetNetProfitLoss() => sessionGoldEarned - sessionGoldSpent;
    public int GetSessionCatchCount() => sessionCatchCount;
    public int GetJackpotCount() => sessionJackpotCount;

    public float GetReturnRate()
    {
        if (sessionGoldSpent <= 0) return 0f;
        return (float)sessionGoldEarned / sessionGoldSpent;
    }

    public float GetSessionDuration()
    {
        return Time.time - sessionStartTime;
    }

    // ============ LAST CATCH INFO ============

    public int GetLastCatchBaseValue() => lastCatchBaseValue;
    public float GetLastCatchMultiplier() => lastCatchMultiplier;
    public int GetLastCatchFinalValue() => lastCatchFinalValue;
    public bool WasLastCatchJackpot() => lastCatchWasJackpot;

    public string GetMultiplierDisplay()
    {
        if (lastCatchMultiplier < 0.5f)
            return $"{lastCatchMultiplier:F1}x";
        else if (lastCatchMultiplier < 1.0f)
            return $"{lastCatchMultiplier:F1}x";
        else if (lastCatchMultiplier < 2.0f)
            return $"{lastCatchMultiplier:F1}x";
        else if (lastCatchMultiplier < 5.0f)
            return $"{lastCatchMultiplier:F1}x!";
        else
            return $"{lastCatchMultiplier:F1}x JACKPOT!";
    }

    public Color GetMultiplierColor()
    {
        if (lastCatchMultiplier < 0.5f)
            return new Color(0.6f, 0.3f, 0.3f); // Dark red - bad
        else if (lastCatchMultiplier < 1.0f)
            return new Color(0.8f, 0.5f, 0.3f); // Orange - loss
        else if (lastCatchMultiplier < 1.5f)
            return new Color(0.8f, 0.8f, 0.5f); // Yellow - break even
        else if (lastCatchMultiplier < 2.5f)
            return new Color(0.5f, 0.9f, 0.5f); // Green - win
        else if (lastCatchMultiplier < 5.0f)
            return new Color(0.3f, 0.7f, 1.0f); // Blue - big win
        else
            return new Color(1f, 0.85f, 0.2f);  // Gold - jackpot!
    }

    // ============ HELPER CLASSES ============

    private class RarityConfig
    {
        public int minBaseGold;
        public int maxBaseGold;

        public RarityConfig(int min, int max)
        {
            minBaseGold = min;
            maxBaseGold = max;
        }
    }

    private struct MultiplierTier
    {
        public float minMultiplier;
        public float maxMultiplier;
        public float chance; // Percentage chance (0-100)

        public MultiplierTier(float min, float max, float pct)
        {
            minMultiplier = min;
            maxMultiplier = max;
            chance = pct;
        }
    }
}

using UnityEngine;

/// <summary>
/// Gold System - Manages two types of gold:
/// 1. Session Gold (Unsafe) - Gold earned this session, lost on death
/// 2. Wallet Gold (Safe) - Deposited with Wetsuit Pete, never lost, can be withdrawn as real money
/// </summary>
public class GoldSystem : MonoBehaviour
{
    public static GoldSystem Instance { get; private set; }

    // Session Gold - earned during current session, lost on death
    private int sessionGold = 0;

    // Wallet Gold - deposited and safe, never lost, connects to real money system
    private int walletGold = 0;

    // Gold multiplier for buffs (Ice Queen's Ring, etc.)
    private float goldMultiplier = 1.0f;

    // Events for UI updates
    public delegate void GoldChangedHandler();
    public event GoldChangedHandler OnGoldChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateInstance()
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("GoldSystem");
            go.AddComponent<GoldSystem>();
        }
    }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Add gold to session (unsafe) balance. This gold is at risk until deposited.
    /// </summary>
    public void AddSessionGold(int amount)
    {
        int finalAmount = Mathf.RoundToInt(amount * goldMultiplier);
        sessionGold += finalAmount;

        if (goldMultiplier > 1f)
            Debug.Log($"[GoldSystem] Session gold: {sessionGold} (+{finalAmount} with {goldMultiplier}x multiplier!)");
        else
            Debug.Log($"[GoldSystem] Session gold: {sessionGold} (+{finalAmount})");

        OnGoldChanged?.Invoke();
    }

    /// <summary>
    /// Deposit session gold into wallet (safe storage)
    /// </summary>
    public int DepositToWallet(int amount)
    {
        if (amount <= 0) return 0;

        int actualDeposit = Mathf.Min(amount, sessionGold);
        if (actualDeposit <= 0) return 0;

        sessionGold -= actualDeposit;
        walletGold += actualDeposit;

        Debug.Log($"[GoldSystem] Deposited {actualDeposit}g to wallet. Session: {sessionGold}, Wallet: {walletGold}");
        OnGoldChanged?.Invoke();

        return actualDeposit;
    }

    /// <summary>
    /// Deposit ALL session gold into wallet
    /// </summary>
    public int DepositAllToWallet()
    {
        return DepositToWallet(sessionGold);
    }

    /// <summary>
    /// Spend gold - prioritizes session gold first, then wallet gold
    /// </summary>
    public bool SpendGold(int amount)
    {
        if (amount <= 0) return true;
        if (GetTotalGold() < amount) return false;

        // First spend from session gold
        if (sessionGold >= amount)
        {
            sessionGold -= amount;
        }
        else
        {
            // Use all session gold, then take from wallet
            int remaining = amount - sessionGold;
            sessionGold = 0;
            walletGold -= remaining;
        }

        Debug.Log($"[GoldSystem] Spent {amount}g. Session: {sessionGold}, Wallet: {walletGold}");
        OnGoldChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Called on player death - loses ALL session gold!
    /// </summary>
    public void OnPlayerDeath()
    {
        int lostGold = sessionGold;
        sessionGold = 0;

        Debug.Log($"[GoldSystem] DEATH PENALTY: Lost {lostGold} session gold! Wallet preserved: {walletGold}");
        OnGoldChanged?.Invoke();
    }

    /// <summary>
    /// Set gold multiplier (from buffs like Ice Queen's Ring)
    /// </summary>
    public void SetGoldMultiplier(float multiplier)
    {
        goldMultiplier = multiplier;
        Debug.Log($"[GoldSystem] Gold multiplier set to {multiplier}x!");
    }

    public float GetGoldMultiplier() => goldMultiplier;

    // Getters
    public int GetSessionGold() => sessionGold;
    public int GetWalletGold() => walletGold;
    public int GetTotalGold() => sessionGold + walletGold;

    /// <summary>
    /// Legacy compatibility - returns total gold (session + wallet)
    /// </summary>
    public int GetCoins() => GetTotalGold();

    /// <summary>
    /// Legacy compatibility - adds to session gold
    /// </summary>
    public void AddCoins(int amount)
    {
        if (amount > 0)
            AddSessionGold(amount);
        else if (amount < 0)
            SpendGold(-amount);
    }

    // For save/load system
    public void SetSessionGold(int amount)
    {
        sessionGold = Mathf.Max(0, amount);
        OnGoldChanged?.Invoke();
    }

    public void SetWalletGold(int amount)
    {
        walletGold = Mathf.Max(0, amount);
        OnGoldChanged?.Invoke();
    }
}

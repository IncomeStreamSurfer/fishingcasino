using UnityEngine;
using System;

/// <summary>
/// FundsManager - Handles real money deposits and gold conversion for the Fishing Casino
/// Tracks Real Balance (would connect to payment processor)
/// Converts real money to game gold (1 USD = 100 gold as entry)
/// Manages Session Gold (at risk) vs Wallet Gold (safe, deposited with Pete)
///
/// NOTE: This is a SIMULATED system for demonstration purposes.
/// In production, this would connect to a real payment processor.
/// </summary>
public class FundsManager : MonoBehaviour
{
    public static FundsManager Instance { get; private set; }

    // ============ REAL MONEY BALANCE ============
    // This would be connected to a payment processor in production
    [Header("Real Money (Simulated)")]
    [SerializeField] private float realBalanceUSD = 0f;
    [SerializeField] private float totalDeposited = 0f;
    [SerializeField] private float totalWithdrawn = 0f;

    // ============ GAME CURRENCY ============
    [Header("Game Currency")]
    [SerializeField] private int sessionGold = 0;      // Gold at risk during gameplay
    [SerializeField] private int walletGold = 0;       // Safe gold, deposited with Pete

    // ============ CONVERSION RATES ============
    [Header("Conversion Rates")]
    public const float USD_TO_GOLD_RATE = 100f;        // 1 USD = 100 gold
    public const float GOLD_TO_USD_RATE = 0.01f;       // 100 gold = 1 USD
    public const float MINIMUM_DEPOSIT = 1f;           // $1 minimum buy-in
    public const float MINIMUM_WITHDRAWAL = 10f;       // $10 minimum withdrawal
    public const int SESSION_ENTRY_FEE = 100;          // 100 gold to start a session (=$1)

    // ============ TEST MODE ============
    [Header("Test Mode")]
    public bool testModeEnabled = true;                // Enable test/debug features
    private float testBalance = 0f;                    // Fake balance for testing

    // ============ EVENTS ============
    public event Action<float> OnRealBalanceChanged;
    public event Action<int> OnSessionGoldChanged;
    public event Action<int> OnWalletGoldChanged;
    public event Action<string> OnTransactionComplete;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateInstance()
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("FundsManager");
            go.AddComponent<FundsManager>();
        }
    }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadFunds();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // In test mode, start with some fake balance
        if (testModeEnabled && testBalance == 0f)
        {
            AddTestFunds(10f); // Start with $10 test funds
        }
    }

    // ============ DEPOSIT SYSTEM ============

    /// <summary>
    /// Simulate depositing real money (would connect to payment processor)
    /// </summary>
    public bool DepositRealMoney(float amountUSD)
    {
        if (amountUSD < MINIMUM_DEPOSIT)
        {
            Debug.LogWarning($"Minimum deposit is ${MINIMUM_DEPOSIT}");
            OnTransactionComplete?.Invoke($"Minimum deposit is ${MINIMUM_DEPOSIT}");
            return false;
        }

        // In production, this would process payment through Stripe, PayPal, etc.
        // For now, simulate the deposit
        realBalanceUSD += amountUSD;
        totalDeposited += amountUSD;

        Debug.Log($"[FUNDS] Deposited ${amountUSD:F2}. New balance: ${realBalanceUSD:F2}");
        OnRealBalanceChanged?.Invoke(realBalanceUSD);
        OnTransactionComplete?.Invoke($"Deposited ${amountUSD:F2} successfully!");

        SaveFunds();
        return true;
    }

    /// <summary>
    /// Convert real money balance to game gold
    /// </summary>
    public bool ConvertToGold(float amountUSD)
    {
        if (amountUSD > realBalanceUSD)
        {
            Debug.LogWarning("Insufficient real balance for conversion");
            OnTransactionComplete?.Invoke("Insufficient balance!");
            return false;
        }

        int goldAmount = Mathf.FloorToInt(amountUSD * USD_TO_GOLD_RATE);
        realBalanceUSD -= amountUSD;
        walletGold += goldAmount;

        Debug.Log($"[FUNDS] Converted ${amountUSD:F2} to {goldAmount}g. Wallet: {walletGold}g");
        OnRealBalanceChanged?.Invoke(realBalanceUSD);
        OnWalletGoldChanged?.Invoke(walletGold);
        OnTransactionComplete?.Invoke($"Converted ${amountUSD:F2} to {goldAmount} gold!");

        SaveFunds();
        return true;
    }

    /// <summary>
    /// Withdraw gold back to real money
    /// </summary>
    public bool WithdrawToRealMoney(int goldAmount)
    {
        float usdAmount = goldAmount * GOLD_TO_USD_RATE;

        if (usdAmount < MINIMUM_WITHDRAWAL)
        {
            Debug.LogWarning($"Minimum withdrawal is ${MINIMUM_WITHDRAWAL}");
            OnTransactionComplete?.Invoke($"Minimum withdrawal is ${MINIMUM_WITHDRAWAL}");
            return false;
        }

        if (goldAmount > walletGold)
        {
            Debug.LogWarning("Insufficient wallet gold for withdrawal");
            OnTransactionComplete?.Invoke("Insufficient gold in wallet!");
            return false;
        }

        walletGold -= goldAmount;
        realBalanceUSD += usdAmount;
        totalWithdrawn += usdAmount;

        Debug.Log($"[FUNDS] Withdrew {goldAmount}g (${usdAmount:F2}). Real balance: ${realBalanceUSD:F2}");
        OnWalletGoldChanged?.Invoke(walletGold);
        OnRealBalanceChanged?.Invoke(realBalanceUSD);
        OnTransactionComplete?.Invoke($"Withdrew {goldAmount}g (${usdAmount:F2})!");

        SaveFunds();
        return true;
    }

    // ============ SESSION MANAGEMENT ============

    /// <summary>
    /// Start a gambling session - moves gold from wallet to session (at risk)
    /// </summary>
    public bool StartSession(int goldAmount = SESSION_ENTRY_FEE)
    {
        if (goldAmount > walletGold)
        {
            Debug.LogWarning("Insufficient wallet gold to start session");
            OnTransactionComplete?.Invoke("Need more gold! Deposit funds first.");
            return false;
        }

        walletGold -= goldAmount;
        sessionGold += goldAmount;

        Debug.Log($"[SESSION] Started with {goldAmount}g. Session: {sessionGold}g, Wallet: {walletGold}g");
        OnWalletGoldChanged?.Invoke(walletGold);
        OnSessionGoldChanged?.Invoke(sessionGold);
        OnTransactionComplete?.Invoke($"Session started! {goldAmount}g at risk.");

        SaveFunds();
        return true;
    }

    /// <summary>
    /// Deposit session gold with Pete (move from at-risk to safe)
    /// </summary>
    public bool DepositWithPete(int goldAmount)
    {
        if (goldAmount > sessionGold)
        {
            goldAmount = sessionGold; // Deposit all available
        }

        if (goldAmount <= 0) return false;

        sessionGold -= goldAmount;
        walletGold += goldAmount;

        Debug.Log($"[PETE] Deposited {goldAmount}g with Pete. Session: {sessionGold}g, Wallet: {walletGold}g");
        OnSessionGoldChanged?.Invoke(sessionGold);
        OnWalletGoldChanged?.Invoke(walletGold);
        OnTransactionComplete?.Invoke($"Deposited {goldAmount}g with Pete - SAFE!");

        SaveFunds();
        return true;
    }

    /// <summary>
    /// Withdraw gold from Pete for the session
    /// </summary>
    public bool WithdrawFromPete(int goldAmount)
    {
        if (goldAmount > walletGold)
        {
            goldAmount = walletGold; // Withdraw all available
        }

        if (goldAmount <= 0) return false;

        walletGold -= goldAmount;
        sessionGold += goldAmount;

        Debug.Log($"[PETE] Withdrew {goldAmount}g from Pete. Session: {sessionGold}g, Wallet: {walletGold}g");
        OnWalletGoldChanged?.Invoke(walletGold);
        OnSessionGoldChanged?.Invoke(sessionGold);
        OnTransactionComplete?.Invoke($"Withdrew {goldAmount}g - now at risk!");

        SaveFunds();
        return true;
    }

    /// <summary>
    /// Add gold winnings to session (from fishing, gambling, etc.)
    /// </summary>
    public void AddSessionGold(int amount)
    {
        sessionGold += amount;
        OnSessionGoldChanged?.Invoke(sessionGold);
        SaveFunds();
    }

    /// <summary>
    /// Remove gold from session (losses, purchases, etc.)
    /// </summary>
    public bool SpendSessionGold(int amount)
    {
        if (amount > sessionGold)
        {
            return false;
        }

        sessionGold -= amount;
        OnSessionGoldChanged?.Invoke(sessionGold);
        SaveFunds();
        return true;
    }

    /// <summary>
    /// Called when player dies - loses all session gold!
    /// </summary>
    public void OnPlayerDeath()
    {
        int lostGold = sessionGold;
        sessionGold = 0;

        Debug.Log($"[DEATH] Lost {lostGold}g! Wallet gold safe: {walletGold}g");
        OnSessionGoldChanged?.Invoke(sessionGold);
        OnTransactionComplete?.Invoke($"DEATH! Lost {lostGold}g! Wallet gold is safe.");

        SaveFunds();
    }

    // ============ TEST MODE FUNCTIONS ============

    /// <summary>
    /// Add fake money for testing purposes - CLEARLY MARKED AS TEST ONLY
    /// </summary>
    public void AddTestFunds(float amountUSD)
    {
        if (!testModeEnabled)
        {
            Debug.LogWarning("[TEST MODE DISABLED] Cannot add test funds");
            return;
        }

        testBalance += amountUSD;
        realBalanceUSD += amountUSD;

        Debug.Log($"[TEST ONLY] Added ${amountUSD:F2} fake balance. Total test: ${testBalance:F2}");
        OnRealBalanceChanged?.Invoke(realBalanceUSD);
        OnTransactionComplete?.Invoke($"[TEST] Added ${amountUSD:F2} fake money!");

        SaveFunds();
    }

    /// <summary>
    /// Add test gold directly to session
    /// </summary>
    public void AddTestGold(int amount)
    {
        if (!testModeEnabled)
        {
            Debug.LogWarning("[TEST MODE DISABLED] Cannot add test gold");
            return;
        }

        sessionGold += amount;
        Debug.Log($"[TEST ONLY] Added {amount}g to session. Total session: {sessionGold}g");
        OnSessionGoldChanged?.Invoke(sessionGold);
    }

    /// <summary>
    /// Reset all test funds
    /// </summary>
    public void ResetTestFunds()
    {
        if (!testModeEnabled) return;

        realBalanceUSD -= testBalance;
        testBalance = 0f;

        Debug.Log("[TEST] Reset all test funds");
        OnRealBalanceChanged?.Invoke(realBalanceUSD);
    }

    // ============ GETTERS ============

    public float GetRealBalance() => realBalanceUSD;
    public int GetSessionGold() => sessionGold;
    public int GetWalletGold() => walletGold;
    public int GetTotalGold() => sessionGold + walletGold;
    public float GetTotalDeposited() => totalDeposited;
    public float GetTotalWithdrawn() => totalWithdrawn;
    public float GetTestBalance() => testBalance;
    public bool IsTestMode() => testModeEnabled;

    /// <summary>
    /// Get gold value in USD
    /// </summary>
    public float GetGoldValueUSD(int gold)
    {
        return gold * GOLD_TO_USD_RATE;
    }

    /// <summary>
    /// Check if player can afford something
    /// </summary>
    public bool CanAfford(int goldAmount)
    {
        return sessionGold >= goldAmount;
    }

    /// <summary>
    /// Check if player has enough for minimum buy-in
    /// </summary>
    public bool CanStartSession()
    {
        return walletGold >= SESSION_ENTRY_FEE || realBalanceUSD >= MINIMUM_DEPOSIT;
    }

    // ============ PERSISTENCE ============

    private void SaveFunds()
    {
        PlayerPrefs.SetFloat("Casino_RealBalance", realBalanceUSD);
        PlayerPrefs.SetFloat("Casino_TotalDeposited", totalDeposited);
        PlayerPrefs.SetFloat("Casino_TotalWithdrawn", totalWithdrawn);
        PlayerPrefs.SetInt("Casino_SessionGold", sessionGold);
        PlayerPrefs.SetInt("Casino_WalletGold", walletGold);
        PlayerPrefs.SetFloat("Casino_TestBalance", testBalance);
        PlayerPrefs.Save();
    }

    private void LoadFunds()
    {
        realBalanceUSD = PlayerPrefs.GetFloat("Casino_RealBalance", 0f);
        totalDeposited = PlayerPrefs.GetFloat("Casino_TotalDeposited", 0f);
        totalWithdrawn = PlayerPrefs.GetFloat("Casino_TotalWithdrawn", 0f);
        sessionGold = PlayerPrefs.GetInt("Casino_SessionGold", 0);
        walletGold = PlayerPrefs.GetInt("Casino_WalletGold", 0);
        testBalance = PlayerPrefs.GetFloat("Casino_TestBalance", 0f);

        Debug.Log($"[FUNDS] Loaded - Real: ${realBalanceUSD:F2}, Session: {sessionGold}g, Wallet: {walletGold}g");
    }

    /// <summary>
    /// Clear all saved data (for testing)
    /// </summary>
    public void ClearAllData()
    {
        realBalanceUSD = 0f;
        totalDeposited = 0f;
        totalWithdrawn = 0f;
        sessionGold = 0;
        walletGold = 0;
        testBalance = 0f;

        PlayerPrefs.DeleteKey("Casino_RealBalance");
        PlayerPrefs.DeleteKey("Casino_TotalDeposited");
        PlayerPrefs.DeleteKey("Casino_TotalWithdrawn");
        PlayerPrefs.DeleteKey("Casino_SessionGold");
        PlayerPrefs.DeleteKey("Casino_WalletGold");
        PlayerPrefs.DeleteKey("Casino_TestBalance");

        Debug.Log("[FUNDS] All data cleared!");
        OnRealBalanceChanged?.Invoke(0f);
        OnSessionGoldChanged?.Invoke(0);
        OnWalletGoldChanged?.Invoke(0);
    }
}

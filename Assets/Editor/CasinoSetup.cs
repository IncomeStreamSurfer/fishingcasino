using UnityEngine;
using UnityEditor;

/// <summary>
/// Editor helper for setting up the Casino system in the scene
/// </summary>
public class CasinoSetup : EditorWindow
{
    [MenuItem("Tools/Fishing Casino/Setup Casino System")]
    public static void SetupCasinoSystem()
    {
        // Check for existing managers
        bool hasFundsManager = Object.FindObjectOfType<FundsManager>() != null;
        bool hasCasinoMenu = Object.FindObjectOfType<CasinoMainMenu>() != null;
        bool hasDepositUI = Object.FindObjectOfType<DepositUI>() != null;
        bool hasCasinoEffects = Object.FindObjectOfType<CasinoUIEffects>() != null;

        // Create CasinoSystems holder if needed
        GameObject casinoSystemsObj = GameObject.Find("CasinoSystems");
        if (casinoSystemsObj == null)
        {
            casinoSystemsObj = new GameObject("CasinoSystems");
            Undo.RegisterCreatedObjectUndo(casinoSystemsObj, "Create CasinoSystems");
        }

        // Add FundsManager
        if (!hasFundsManager)
        {
            casinoSystemsObj.AddComponent<FundsManager>();
            Debug.Log("[Casino Setup] Added FundsManager");
        }
        else
        {
            Debug.Log("[Casino Setup] FundsManager already exists");
        }

        // Add CasinoMainMenu
        if (!hasCasinoMenu)
        {
            casinoSystemsObj.AddComponent<CasinoMainMenu>();
            Debug.Log("[Casino Setup] Added CasinoMainMenu");
        }
        else
        {
            Debug.Log("[Casino Setup] CasinoMainMenu already exists");
        }

        // Add DepositUI
        if (!hasDepositUI)
        {
            casinoSystemsObj.AddComponent<DepositUI>();
            Debug.Log("[Casino Setup] Added DepositUI");
        }
        else
        {
            Debug.Log("[Casino Setup] DepositUI already exists");
        }

        // Add CasinoUIEffects
        if (!hasCasinoEffects)
        {
            casinoSystemsObj.AddComponent<CasinoUIEffects>();
            Debug.Log("[Casino Setup] Added CasinoUIEffects");
        }
        else
        {
            Debug.Log("[Casino Setup] CasinoUIEffects already exists");
        }

        // Select the created object
        Selection.activeGameObject = casinoSystemsObj;

        EditorUtility.DisplayDialog("Casino Setup Complete",
            "Casino system components have been added to the scene.\n\n" +
            "Components added to 'CasinoSystems' object:\n" +
            "- FundsManager (handles real money and gold)\n" +
            "- CasinoMainMenu (flashy intro screen)\n" +
            "- DepositUI (in-game deposit panel)\n" +
            "- CasinoUIEffects (visual effects)\n\n" +
            "Press Play to test the casino menu!",
            "OK");
    }

    [MenuItem("Tools/Fishing Casino/Remove Casino System")]
    public static void RemoveCasinoSystem()
    {
        if (!EditorUtility.DisplayDialog("Remove Casino System",
            "Are you sure you want to remove all casino system components?",
            "Yes, Remove", "Cancel"))
        {
            return;
        }

        // Find and destroy the CasinoSystems object
        GameObject casinoSystemsObj = GameObject.Find("CasinoSystems");
        if (casinoSystemsObj != null)
        {
            Undo.DestroyObjectImmediate(casinoSystemsObj);
            Debug.Log("[Casino Setup] Removed CasinoSystems object");
        }

        // Also remove any standalone components
        var fundsManager = Object.FindObjectOfType<FundsManager>();
        if (fundsManager != null) Undo.DestroyObjectImmediate(fundsManager.gameObject);

        var casinoMenu = Object.FindObjectOfType<CasinoMainMenu>();
        if (casinoMenu != null) Undo.DestroyObjectImmediate(casinoMenu.gameObject);

        var depositUI = Object.FindObjectOfType<DepositUI>();
        if (depositUI != null) Undo.DestroyObjectImmediate(depositUI.gameObject);

        var casinoEffects = Object.FindObjectOfType<CasinoUIEffects>();
        if (casinoEffects != null) Undo.DestroyObjectImmediate(casinoEffects.gameObject);

        EditorUtility.DisplayDialog("Casino System Removed",
            "All casino system components have been removed from the scene.",
            "OK");
    }

    [MenuItem("Tools/Fishing Casino/Clear Casino Save Data")]
    public static void ClearCasinoData()
    {
        if (!EditorUtility.DisplayDialog("Clear Casino Data",
            "Are you sure you want to clear all saved casino data?\n\n" +
            "This will reset:\n" +
            "- Real money balance\n" +
            "- Session gold\n" +
            "- Wallet gold\n" +
            "- Test funds",
            "Yes, Clear All", "Cancel"))
        {
            return;
        }

        PlayerPrefs.DeleteKey("Casino_RealBalance");
        PlayerPrefs.DeleteKey("Casino_TotalDeposited");
        PlayerPrefs.DeleteKey("Casino_TotalWithdrawn");
        PlayerPrefs.DeleteKey("Casino_SessionGold");
        PlayerPrefs.DeleteKey("Casino_WalletGold");
        PlayerPrefs.DeleteKey("Casino_TestBalance");
        PlayerPrefs.Save();

        Debug.Log("[Casino Setup] All casino save data cleared");

        EditorUtility.DisplayDialog("Data Cleared",
            "All casino save data has been cleared from PlayerPrefs.",
            "OK");
    }

    [MenuItem("Tools/Fishing Casino/Documentation")]
    public static void ShowDocumentation()
    {
        EditorUtility.DisplayDialog("Fishing Casino Documentation",
            "=== FISHING CASINO SYSTEM ===\n\n" +
            "MAIN MENU:\n" +
            "- CasinoMainMenu.cs displays the flashy intro\n" +
            "- Shows $1 minimum buy-in requirement\n" +
            "- Deposit funds or start playing\n\n" +
            "FUNDS SYSTEM:\n" +
            "- FundsManager.cs handles all money\n" +
            "- Real Balance: Simulated real money (USD)\n" +
            "- Session Gold: Gold at risk during play\n" +
            "- Wallet Gold: Safe gold deposited with Pete\n\n" +
            "CONVERSION RATES:\n" +
            "- $1 USD = 100 gold\n" +
            "- 100 gold = $1 USD\n" +
            "- $1 minimum deposit\n" +
            "- $10 minimum withdrawal\n\n" +
            "TEST MODE:\n" +
            "- Open console with ~ or F12\n" +
            "- 'deposit 100' - Add $100 test funds\n" +
            "- 'addgold 1000' - Add 1000g to session\n" +
            "- 'wallet' - Show all balances\n" +
            "- 'casino' - Show all casino commands\n\n" +
            "IN-GAME:\n" +
            "- Press P to open deposit panel\n" +
            "- Top-right shows Session/Wallet/Real balance",
            "OK");
    }
}
